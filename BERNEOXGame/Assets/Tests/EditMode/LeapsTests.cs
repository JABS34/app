using System;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class LeapsTests
    {
        [Test]
        public void AJumpAnswersAtOnceAndComesBackDown()
        {
            Assert.That(Leaps.HeightAt(0f), Is.EqualTo(0f));
            Assert.That(Leaps.HeightAt(Leaps.AirSeconds * 0.5f), Is.EqualTo(Leaps.JumpHeight).Within(0.01f));
            Assert.That(Leaps.HeightAt(Leaps.AirSeconds), Is.EqualTo(0f).Within(0.01f));
            Assert.That(Leaps.AirSeconds, Is.InRange(0.5f, 0.8f));
            // The hands of a crawler are avoided for most of the jump, and not only in one exact instant.
            float over = Enumerable.Range(0, 200).Count(i => Leaps.HeightAt(Leaps.AirSeconds * i / 200f) > Leaps.OverLow) / 200f;
            Assert.That(over, Is.GreaterThan(0.7f));
        }

        [Test]
        public void ASlideGoesFartherThanARollAndNeverStopsDead()
        {
            float metres = 0f;
            for (int i = 0; i < 100; i++) metres += Leaps.SlideSpeedAt(i / 100f) * Leaps.SlideSeconds / 100f;
            Assert.That(metres, Is.InRange(4.5f, 6.5f));
            Assert.That(Leaps.SlideSpeedAt(1f), Is.GreaterThan(4f));
            Assert.That(Leaps.SlideProtection, Is.LessThan(Leaps.SlideSeconds));
        }

        [Test]
        public void TheWayOverClearsTheEdgeAndEndsWhereItSays()
        {
            foreach (float edge in new[] { Leaps.LowestEdge, 0.6f, 1f, 1.2f, Leaps.HighestEdge })
            {
                Assert.That(Leaps.IsLow(edge), Is.True);
                Assert.That(Leaps.VaultHeight(0f, edge, 0f, 0f), Is.EqualTo(0f).Within(1e-4f));
                Assert.That(Leaps.VaultHeight(0f, edge, 0f, 1f), Is.EqualTo(0f).Within(1e-4f));
                for (float passed = 0.36f; passed <= 0.64f; passed += 0.02f) Assert.That(Leaps.VaultHeight(0f, edge, 0f, passed), Is.GreaterThanOrEqualTo(edge - 0.05f), edge + " " + passed);
                Assert.That(Leaps.VaultHeight(0f, edge, edge, 1f), Is.EqualTo(edge).Within(1e-4f), "on top of it");
            }
            float before = -1f;
            for (float passed = 0f; passed <= 1f; passed += 0.05f)
            {
                float share = Leaps.VaultShare(passed);
                Assert.That(share, Is.GreaterThan(before), "never backwards");
                before = share;
            }
            Assert.That(Leaps.VaultShare(1f), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void NobodyClimbsFromOneThingToAnotherUpToARoof()
        {
            Assert.That(Leaps.IsLow(1.6f), Is.False);
            Assert.That(Leaps.IsLow(0.2f), Is.False, "that is only a step");
            Assert.That(Leaps.HighestEdge, Is.LessThan(Leaps.HighestPerch));
            // From the highest thing, a jump does not reach the lowest roof, and what it reaches in between lets go of whoever stands on it.
            Assert.That(Leaps.HighestEdge + Leaps.JumpHeight, Is.LessThan(2.6f));
        }

        [Test]
        public void ALandingIsNoticedMoreTheFartherTheFall()
        {
            Assert.That(Leaps.Weight(0.5f), Is.EqualTo(0f));
            Assert.That(Leaps.Weight(Leaps.JumpSpeed), Is.InRange(0.2f, 0.7f));
            Assert.That(Leaps.Weight(Leaps.DropSpeed), Is.EqualTo(1f));
        }

        [Test]
        public void AFallingBlowPaysForItsRisk()
        {
            SpecialBlow drop = SpecialBlow.Of(BlowStyle.Drop);
            Assert.That(drop.Damage, Is.InRange(1.2f, StrikeCombo.HeavyDamage), "stronger than a plain one but not better than the chain");
            Assert.That(drop.Arc, Is.EqualTo(-1f), "all around");
            Assert.That(Leaps.JumpCost + Leaps.DropCost, Is.InRange(20f, 40f), "three in a row leave no strength");
            // From the top of a jump it lands well before the longest that it may take.
            Assert.That(Leaps.JumpHeight / Leaps.DropSpeed + Leaps.AirSeconds * 0.5f, Is.LessThan(Leaps.LongestDrop));
        }

        [Test]
        public void MovementsAreToldOnceOneAtATimeAndOnlyInCalm()
        {
            var lessons = new MoveLessons(0);
            Assert.That(lessons.Next(1f, true, true, true, true), Is.Null, "not as soon as it begins");
            Assert.That(lessons.Next(20f, false, true, true, true), Is.Null, "nor in the middle of a fight");
            string first = lessons.Next(20f, true, true, true, true);
            Assert.That(first, Is.Not.Null);
            Assert.That(lessons.Next(21f, true, true, true, true), Is.Null, "one at a time");
            var told = new System.Collections.Generic.HashSet<string> { first };
            for (float time = 21f; time < 400f; time += 1f)
            {
                string text = lessons.Next(time, true, true, true, true);
                if (text != null) Assert.That(told.Add(text), Is.True, text);
            }
            Assert.That(told.Count, Is.EqualTo(Enum.GetValues(typeof(MoveLesson)).Length));
            var known = new MoveLessons(lessons.Known);
            for (float time = 0f; time < 400f; time += 1f) Assert.That(known.Next(time, true, true, true, true), Is.Null);
        }

        [Test]
        public void WhoeverFindsAMovementAloneIsNotToldAboutIt()
        {
            var lessons = new MoveLessons(0);
            Assert.That(lessons.Learn(MoveLesson.Slide), Is.True);
            Assert.That(lessons.Learn(MoveLesson.Slide), Is.False);
            Assert.That(lessons.Next(20f, true, false, true, false), Is.Null);
        }

        // ---- Cables -----------------------------------------------------------------------------------

        private static readonly ForestPlan Plan = new ForestPlan();

        [Test]
        public void EveryCableEndsNearerHomeOnFreeGround()
        {
            foreach (ZipRoute route in ZipRoute.All)
            {
                Assert.That(route.Length, Is.InRange(18f, 40f), route.Name);
                foreach ((float x, float z) in new[] { (route.FromX, route.FromZ), (route.FootX, route.FootZ), (route.ToX, route.ToZ) })
                {
                    Assert.That(ForestPlan.IsInside(x, z) && !ForestPlan.IsWater(x, z, 2f), Is.True, route.Name);
                    foreach (Landmark place in ForestPlan.Landmarks) Assert.That(place.Spot.DistanceTo(x, z), Is.GreaterThan(place.Radius), route.Name + ": " + place.Name);
                }
                Assert.That(ForestPlan.Distance(route.ToX, route.ToZ, ForestPlan.YardX, ForestPlan.YardZ),
                    Is.LessThan(ForestPlan.Distance(route.FromX, route.FromZ, ForestPlan.YardX, ForestPlan.YardZ) - 15f), route.Name);
                Assert.That(ForestPlan.Landmarks.Any(l => l.Name == route.Name && l.Spot.DistanceTo(route.FromX, route.FromZ) < l.Radius + 5f), Is.True, route.Name + " begins by its place");
            }
        }

        [Test]
        public void NothingStandsInTheWayOfACable()
        {
            foreach (ZipRoute route in ZipRoute.All)
            {
                foreach (Spot tree in Plan.Trees) Assert.That(route.DistanceTo(tree.X, tree.Z), Is.GreaterThanOrEqualTo(ZipRoute.Clear), tree.Model);
                foreach (Landmark place in ForestPlan.Landmarks) Assert.That(route.DistanceTo(place.Spot.X, place.Spot.Z), Is.GreaterThan(place.Radius * 0.7f), route.Name + " over " + place.Name);
                foreach (Spot item in ForestPlan.Furniture)
                    if (!item.Model.StartsWith("Zip_")) Assert.That(route.DistanceTo(item.X, item.Z), Is.GreaterThan(1.8f * item.Scale), route.Name + " through " + item.Model);
                foreach (Spot car in ForestPlan.Cars) Assert.That(route.DistanceTo(car.X, car.Z), Is.GreaterThan(2.6f), route.Name);
            }
        }

        [Test]
        public void ARideOnlyGoesDownAndNeverDragsTheBoots()
        {
            foreach (ZipRoute route in ZipRoute.All)
            {
                float before = -1f, height = float.MaxValue;
                for (float t = 0f; t <= route.RideSeconds + 0.001f; t += route.RideSeconds / 60f)
                {
                    float share = route.ShareAt(t), cable = route.HeightAt(share);
                    Assert.That(share, Is.GreaterThan(before), route.Name);
                    Assert.That(cable - ZipRoute.Hang, Is.GreaterThan(0.45f), route.Name + " at " + share);
                    if (share < 0.8f) Assert.That(cable, Is.LessThan(height + 0.001f), route.Name);
                    before = share;
                    height = cable;
                }
                Assert.That(before, Is.EqualTo(route.EndShare).Within(0.01f));
                Assert.That(route.RideSeconds, Is.InRange(1.8f, 4f));
            }
        }
    }
}
