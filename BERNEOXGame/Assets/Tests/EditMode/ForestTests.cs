using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class ForestTests
    {
        private static readonly ForestPlan Plan = new ForestPlan();

        [Test]
        public void TheSameSeedGivesTheSameForest()
        {
            var again = new ForestPlan();
            Assert.That(again.Trees, Is.EqualTo(Plan.Trees));
            Assert.That(again.Plants.Count, Is.EqualTo(Plan.Plants.Count));
            Assert.That(new ForestPlan(8).Trees, Is.Not.EqualTo(Plan.Trees));
        }

        [Test]
        public void EveryStructureIsDifferentAndHasItsOwnGround()
        {
            Landmark[] places = ForestPlan.Landmarks;
            Assert.That(places.Select(p => p.Spot.Model), Is.Unique);
            Assert.That(places.Select(p => p.Name), Is.Unique);
            for (int i = 0; i < places.Length; i++)
            {
                Spot a = places[i].Spot;
                Assert.That(Math.Abs(a.X), Is.LessThan(ForestPlan.Border), places[i].Name);
                Assert.That(Math.Abs(a.Z), Is.LessThan(ForestPlan.Border), places[i].Name);
                Assert.That(a.DistanceTo(ForestPlan.YardX, ForestPlan.YardZ), Is.GreaterThan(ForestPlan.YardRadius + places[i].Radius + 4f), places[i].Name);
                for (int j = i + 1; j < places.Length; j++)
                    Assert.That(a.DistanceTo(places[j].Spot.X, places[j].Spot.Z), Is.GreaterThan(places[i].Radius + places[j].Radius), places[i].Name + " / " + places[j].Name);
            }
        }

        [Test]
        public void WhereTwoGroundsMeetTheNearestStructureCounts()
        {
            foreach (Landmark place in ForestPlan.Landmarks)
                Assert.That(ForestPlan.PlaceAt(place.Spot.X, place.Spot.Z, 4f), Is.SameAs(place), place.Name);
            Assert.That(ForestPlan.PlaceAt(ForestPlan.YardX, ForestPlan.YardZ, 4f), Is.Null);
        }

        [Test]
        public void ATrailReachesEveryStructure()
        {
            foreach (Landmark place in ForestPlan.Landmarks)
                Assert.That(ForestPlan.DistanceToTrail(place.Spot.X, place.Spot.Z), Is.LessThan(place.Radius + 3f), place.Name);
        }

        [Test]
        public void TrailsCrossNoStructureAndNoTree()
        {
            foreach (Trail trail in ForestPlan.Trails)
                for (int i = 0; i + 3 < trail.Points.Length; i += 2)
                    for (float t = 0f; t <= 1f; t += 0.05f)
                    {
                        float x = trail.Points[i] + (trail.Points[i + 2] - trail.Points[i]) * t, z = trail.Points[i + 1] + (trail.Points[i + 3] - trail.Points[i + 1]) * t;
                        Assert.That(ForestPlan.IsWater(x, z, 0.5f), Is.False, $"water at {x}, {z}");
                        foreach (Landmark place in ForestPlan.Landmarks)
                            Assert.That(place.Spot.DistanceTo(x, z), Is.GreaterThan(Math.Min(place.Radius * 0.62f, 5f)), $"{place.Name} at {x}, {z}");
                    }
            foreach (Spot tree in Plan.Trees) Assert.That(ForestPlan.DistanceToTrail(tree.X, tree.Z), Is.GreaterThan(0.5f));
        }

        [Test]
        public void TheClearingAndTheYardStayOpen()
        {
            foreach (Spot tree in Plan.Trees) Assert.That(tree.DistanceTo(ForestPlan.ClearingX, ForestPlan.ClearingZ), Is.GreaterThan(ForestPlan.ClearingRadius));
            IEnumerable<Spot> all = Plan.Trees.Concat(Plan.Rocks).Concat(Plan.Bushes).Concat(Plan.Plants).Concat(ForestPlan.Furniture).Concat(ForestPlan.Cars);
            foreach (Spot item in all) Assert.That(item.DistanceTo(ForestPlan.YardX, ForestPlan.YardZ), Is.GreaterThan(ForestPlan.YardRadius), item.Model);
        }

        [Test]
        public void TheSignsAreFoundFromTheTrailsAndNeverBlockThem()
        {
            Spot[] signs = ForestPlan.Furniture.Where(s => s.Model.StartsWith("Omen_") || s.Model == "Prop_Scarecrow").ToArray();
            Assert.That(signs.Length, Is.GreaterThanOrEqualTo(14));
            foreach (Spot sign in signs)
            {
                float trail = ForestPlan.DistanceToTrail(sign.X, sign.Z);
                Assert.That(trail, Is.InRange(0.9f, 16f), $"{sign.Model} at {sign.X}, {sign.Z}");
                Assert.That(ForestPlan.PlaceAt(sign.X, sign.Z), Is.Null, $"{sign.Model} at {sign.X}, {sign.Z}");
                Assert.That(ForestPlan.IsWater(sign.X, sign.Z, 2f), Is.False);
                foreach (Spot other in ForestPlan.Furniture)
                    if (!other.Model.StartsWith("Plant_") && (other.X != sign.X || other.Z != sign.Z)) Assert.That(sign.DistanceTo(other.X, other.Z), Is.GreaterThan(2.4f), $"{sign.Model} and {other.Model} at {sign.X}, {sign.Z}");
            }
        }

        [Test]
        public void MoreThanAThirdOfTheForestIsDead()
        {
            int dead = Plan.Trees.Count(t => t.Model.StartsWith("Tree_Bare") || t.Model.StartsWith("Tree_Twisted"));
            Assert.That(dead / (float)Plan.Trees.Count, Is.InRange(0.33f, 0.7f));
        }

        [Test]
        public void ThereIsRoomToWalkBetweenTrees()
        {
            for (int i = 0; i < Plan.Trees.Count; i++)
                for (int j = i + 1; j < Plan.Trees.Count; j++)
                    Assert.That(Plan.Trees[i].DistanceTo(Plan.Trees[j].X, Plan.Trees[j].Z), Is.GreaterThan(3f));
        }

        [Test]
        public void TheFirstMinutesHaveEverythingClose()
        {
            int Near(IEnumerable<Spot> spots, string model) => spots.Count(s => s.Model.StartsWith(model) && s.DistanceTo(ForestPlan.ClearingX, ForestPlan.ClearingZ) < 24f);
            Assert.That(Near(Plan.Trees, "Tree_"), Is.GreaterThanOrEqualTo(10));
            Assert.That(Near(Plan.Bushes, "Bush_Dry"), Is.GreaterThanOrEqualTo(6));
            Assert.That(Near(Plan.Rocks, "Rock_"), Is.GreaterThanOrEqualTo(5));
            Assert.That(Near(ForestPlan.Cars, "Wreck"), Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void TheForestIsFullButNotEndless()
        {
            Assert.That(Plan.Trees.Count, Is.InRange(240, 310));
            Assert.That(Plan.Trees.Select(t => t.Model).Distinct().Count(), Is.GreaterThanOrEqualTo(10));
            Assert.That(Plan.Plants.Count, Is.InRange(5000, 9500));
            Assert.That(Plan.Plants.Select(p => p.Model).Distinct().Count(), Is.GreaterThanOrEqualTo(10));
            foreach (Spot tree in Plan.BorderTrees) Assert.That(ForestPlan.IsInside(tree.X, tree.Z), Is.False);
        }

        [Test]
        public void SearchingAlwaysFindsSomethingUseful()
        {
            foreach (LootKind kind in Enum.GetValues(typeof(LootKind)))
                for (double roll = 0.0; roll < 1.0; roll += 0.01)
                {
                    ItemCost early = ForestLoot.Find(kind, roll, 0), late = ForestLoot.Find(kind, roll, 9);
                    Assert.That(early.Amount, Is.InRange(1, 10));
                    Assert.That(late.Item, Is.EqualTo(early.Item));
                    Assert.That(late.Amount, Is.GreaterThan(early.Amount));
                    Assert.That(ItemCatalog.IsWeapon(early.Item), Is.False);
                }
            Assert.That(ForestLoot.Find(LootKind.Home, 1.0, 0).Amount, Is.GreaterThan(0));
            Assert.That(ForestPlan.Landmarks.Select(p => ForestLoot.FirstFind(p.Loot)).Where(i => i.HasValue).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void ZombiesFindTheWayAroundAHouse()
        {
            var ways = new WayMap(30f);
            ways.BlockBox(0f, 0f, 14f, 6f, 30f, 0.5f);
            Assert.That(ways.IsFree(0f, 0f), Is.False);
            Assert.That(ways.IsOpen(0f, -10f, 0f, 10f), Is.False);
            ways.Aim(0f, 10f, 50f);
            float x = 0f, z = -10f, walked = 0f;
            while (ForestPlan.Distance(x, z, 0f, 10f) > 1.2f && walked < 60f)
            {
                Assert.That(ways.TryDirection(x, z, out float dx, out float dz), Is.True, $"lost at {x}, {z}");
                x += dx * 0.25f;
                z += dz * 0.25f;
                walked += 0.25f;
                Assert.That(Math.Abs(x * Math.Cos(Math.PI / 6) - z * Math.Sin(Math.PI / 6)) < 7f
                    && Math.Abs(x * Math.Sin(Math.PI / 6) + z * Math.Cos(Math.PI / 6)) < 3f, Is.False, $"through the wall at {x}, {z}");
            }
            Assert.That(walked, Is.InRange(20f, 34f));
        }

        [Test]
        public void TheWayWorksWhenTheSurvivorTouchesAWall()
        {
            var ways = new WayMap(20f);
            ways.BlockBox(0f, 0f, 6f, 6f, 0f, 0.5f);
            ways.Aim(0f, 3.4f, 40f);
            Assert.That(ways.TryDirection(0f, -8f, out _, out _), Is.True);
            Assert.That(ways.TryDirection(200f, 0f, out _, out _), Is.False);
            ways.Aim(0f, 15f, 4f);
            Assert.That(ways.TryDirection(0f, -15f, out _, out _), Is.False, "too far to be part of the search");
        }

        [Test]
        public void TheThirdBlowInARowIsHeavy()
        {
            var combo = new StrikeCombo();
            Assert.That(combo.Next(0f, 0.5f), Is.EqualTo(1));
            Assert.That(combo.Next(0.5f, 0.5f), Is.EqualTo(2));
            Assert.That(combo.Next(1.4f, 0.5f), Is.EqualTo(3));
            Assert.That(combo.IsHeavy, Is.True);
            Assert.That(combo.Next(1.9f, 0.5f), Is.EqualTo(1), "after a heavy blow the chain starts again");
            Assert.That(combo.Next(3.5f, 0.5f), Is.EqualTo(1), "a pause breaks the chain");
            combo.Next(4f, 0.5f);
            combo.Break();
            Assert.That(combo.Next(4.1f, 0.5f), Is.EqualTo(1));
        }
    }
}
