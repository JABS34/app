using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    /// <summary>The two lands of Zombie Survival: their heights, their streets and what stands on them.</summary>
    public sealed class LandTests
    {
        [TearDown]
        public void BackToTheCountry() => Zone.Enter(ZoneId.Countryside);

        private static IEnumerable<(float X, float Z)> Everywhere(Zone land, float step)
        {
            for (float x = -land.Border; x <= land.Border; x += step)
                for (float z = -land.Border; z <= land.Border; z += step) yield return (x, z);
        }

        [Test]
        public void TheCountryHasHillsAndHollowsAndAllOfItCanBeWalked()
        {
            Zone land = Zone.Of(ZoneId.Countryside);
            float highest = float.MinValue, lowest = float.MaxValue, steepest = 0f;
            int sloping = 0, all = 0;
            string where = "";
            foreach ((float x, float z) in Everywhere(land, 1.1f))
            {
                float high = land.Ground.HeightAt(x, z), steep = land.Ground.SteepnessAt(x, z);
                highest = Math.Max(highest, high);
                lowest = Math.Min(lowest, high);
                if (steep > steepest) { steepest = steep; where = $"{x:0.0}, {z:0.0}"; }
                all++;
                if (steep > 0.08f) sloping++;
            }
            Assert.That(highest, Is.InRange(5f, 11f));
            Assert.That(lowest, Is.InRange(-4f, -1.2f));
            Assert.That(steepest, Is.LessThanOrEqualTo(Relief.Steepest), "too steep at " + where);
            Assert.That(sloping / (float)all, Is.GreaterThan(0.45f), "most of the country has to go up or down");
        }

        [Test]
        public void TheFirstLookAlreadyFindsAHill()
        {
            Zone land = Zone.Of(ZoneId.Countryside);
            Assert.That(Everywhere(land, 1.5f).Where(p => ForestPlan.Distance(p.X, p.Z, 0f, -8f) < 24f && p.Z > -14f).Max(p => land.Ground.HeightAt(p.X, p.Z)), Is.GreaterThan(2.5f));
        }

        [Test]
        public void HousesCampAndWaterStandOnLevelGround()
        {
            Zone land = Zone.Of(ZoneId.Countryside);
            foreach (Landmark place in land.Landmarks)
                for (float angle = 0f; angle < 6.3f; angle += 0.4f)
                    for (float away = 0f; away <= place.Radius * 0.8f; away += 1f)
                        Assert.That(land.Ground.HeightAt(place.Spot.X + (float)Math.Cos(angle) * away, place.Spot.Z + (float)Math.Sin(angle) * away), Is.EqualTo(place.Level).Within(0.12f), place.Name);
            foreach ((float x, float z) in Everywhere(land, 0.9f))
            {
                if (ForestPlan.Distance(x, z, land.YardX, land.YardZ) > land.YardRadius && ForestPlan.Distance(x, z, land.PondX, land.PondZ) > land.PondRadius && ForestPlan.Distance(x, z, land.FireX, land.FireZ) > 4f) continue;
                Assert.That(land.Ground.HeightAt(x, z), Is.EqualTo(0f).Within(0.02f), $"{x}, {z}");
            }
        }

        [Test]
        public void TheGroundHasNoSteps()
        {
            Relief ground = Zone.Of(ZoneId.Countryside).Ground;
            for (float x = -90f; x < 90f; x += 7.3f)
                for (float along = -90f; along < 90f; along += 0.05f)
                    Assert.That(Math.Abs(ground.HeightAt(x, along + 0.05f) - ground.HeightAt(x, along)), Is.LessThan(0.06f), $"{x}, {along}");
        }

        [Test]
        public void TheCityIsFlatAndEveryDoorGivesToAStreet()
        {
            Zone.Enter(ZoneId.City);
            Zone land = Zone.Current;
            foreach ((float x, float z) in Everywhere(land, 6f)) Assert.That(land.Ground.HeightAt(x, z), Is.EqualTo(0f));
            Assert.That(land.Landmarks.Select(p => p.Spot.Model), Is.Unique);
            foreach (Landmark place in land.Landmarks)
            {
                Assert.That(ForestPlan.DistanceToTrail(place.Spot.X, place.Spot.Z), Is.InRange(place.Radius * 0.6f, 17f), place.Name);
                Assert.That(land.Find(place.Key), Is.SameAs(place));
                foreach (Landmark other in land.Landmarks)
                    if (other != place) Assert.That(place.Spot.DistanceTo(other.Spot.X, other.Spot.Z), Is.GreaterThan(place.Radius + other.Radius), place.Name + " / " + other.Name);
            }
            var plan = new ForestPlan();
            Assert.That(plan.Trees.Count, Is.EqualTo(land.Trees));
            foreach (Spot tree in plan.Trees.Concat(plan.Plants).Concat(plan.Bushes)) Assert.That(ForestPlan.DistanceToTrail(tree.X, tree.Z), Is.GreaterThan(0f), tree.Model);
        }

        [Test]
        public void EveryPlaceHasItsOwnKey()
        {
            foreach (ZoneId id in Enum.GetValues(typeof(ZoneId)))
            {
                Assert.That(Zone.Of(id).Landmarks.Select(p => p.Key), Is.Unique);
                Assert.That(Zone.Of(id).Landmarks.All(p => !string.IsNullOrEmpty(p.Key)), Is.True);
            }
        }
    }
}
