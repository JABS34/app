using System.Collections.Generic;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class HordeTests
    {
        private const float Step = 0.1f;

        [Test]
        public void FirstHordeWaitsForTheInitialPreparation()
        {
            var cycle = new HordeCycle(60f, 180f);
            Assert.That(SecondsUntilHorde(cycle), Is.EqualTo(60f).Within(0.2f));
            Assert.That(cycle.Round, Is.EqualTo(1));
        }

        [Test]
        public void ThreeMinutesPassFromTheEndOfAHordeToTheNextOne()
        {
            var cycle = new HordeCycle(1f, 180f);
            SecondsUntilHorde(cycle);
            for (int round = 1; round <= 4; round++)
            {
                DefeatWholeHorde(cycle);
                Assert.That(cycle.Phase, Is.EqualTo(HordePhase.Preparation));
                Assert.That(SecondsUntilHorde(cycle), Is.EqualTo(180f).Within(0.2f));
                Assert.That(cycle.Round, Is.EqualTo(round + 1));
            }
        }

        [Test]
        public void TheClockNeverStartsWhileAZombieIsStanding()
        {
            var cycle = new HordeCycle(1f, 180f);
            SecondsUntilHorde(cycle);
            Release(cycle);
            cycle.ReportDefeated();
            cycle.ReportDefeated();
            for (int i = 0; i < 6000; i++) cycle.Tick(Step);
            Assert.That(cycle.Phase, Is.EqualTo(HordePhase.Horde));
            Assert.That(cycle.Remaining, Is.EqualTo(1));
            Assert.That(cycle.CompletedRounds, Is.Zero);
            cycle.ReportDefeated();
            Assert.That(cycle.CompletedRounds, Is.EqualTo(1));
        }

        [Test]
        public void RoundsGrowGraduallyAndIntroduceNewZombies()
        {
            Assert.That(HordePlan.ForRound(1).Total, Is.EqualTo(3));
            Assert.That(HordePlan.ForRound(1).Runners + HordePlan.ForRound(1).Brutes, Is.Zero);
            Assert.That(HordePlan.ForRound(2).Runners, Is.Zero);
            Assert.That(HordePlan.ForRound(3).Runners, Is.GreaterThan(0));
            Assert.That(HordePlan.ForRound(4).Brutes, Is.Zero);
            Assert.That(HordePlan.ForRound(5).Bosses, Is.EqualTo(1));
            for (int round = 2; round <= 40; round++)
            {
                int growth = HordePlan.ForRound(round).Total - HordePlan.ForRound(round - 1).Total;
                Assert.That(growth, Is.InRange(2, 3), "round " + round);
                Assert.That(HordePlan.ForRound(round).HealthMultiplier,
                    Is.GreaterThanOrEqualTo(HordePlan.ForRound(round - 1).HealthMultiplier));
            }
        }

        [Test]
        public void SpawnOrderMatchesThePlan()
        {
            for (int round = 1; round <= 30; round++)
            {
                HordePlan plan = HordePlan.ForRound(round);
                var counts = new Dictionary<ZombieKind, int>
                    { { ZombieKind.Walker, 0 }, { ZombieKind.Runner, 0 }, { ZombieKind.Brute, 0 }, { ZombieKind.Colossus, 0 } };
                for (int i = 0; i < plan.Total; i++) counts[plan.KindAt(i)]++;
                Assert.That(counts[ZombieKind.Walker], Is.EqualTo(plan.Walkers), "round " + round);
                Assert.That(counts[ZombieKind.Runner], Is.EqualTo(plan.Runners), "round " + round);
                Assert.That(counts[ZombieKind.Brute], Is.EqualTo(plan.Brutes), "round " + round);
                Assert.That(counts[ZombieKind.Colossus], Is.EqualTo(plan.Bosses), "round " + round);
            }
        }

        [Test]
        public void AColossusClosesEveryFifthRound()
        {
            for (int round = 1; round <= 30; round++)
            {
                HordePlan plan = HordePlan.ForRound(round);
                Assert.That(plan.Bosses, Is.EqualTo(round % 5 == 0 ? 1 : 0), "round " + round);
                if (plan.Bosses == 0) continue;
                int entrance = 0;
                while (plan.KindAt(entrance) != ZombieKind.Colossus) entrance++;
                Assert.That(entrance, Is.InRange(plan.Total / 2, plan.Total - 2), "round " + round);
            }
        }

        [Test]
        public void NeverMoreThanTwentyFiveZombiesAtOnce()
        {
            var cycle = new HordeCycle(0.1f, 1f);
            for (int round = 1; round < 14; round++)
            {
                SecondsUntilHorde(cycle);
                DefeatWholeHorde(cycle);
            }
            SecondsUntilHorde(cycle);
            Assert.That(HordePlan.ForRound(cycle.Round).Total, Is.GreaterThan(HordeCycle.MaximumActive));
            Release(cycle);
            Assert.That(cycle.Active, Is.EqualTo(HordeCycle.MaximumActive));
            cycle.ReportDefeated();
            Release(cycle);
            Assert.That(cycle.Active, Is.EqualTo(HordeCycle.MaximumActive));
        }

        [Test]
        public void SkippingOnlyWorksDuringPreparation()
        {
            var cycle = new HordeCycle(60f, 180f);
            Assert.That(cycle.SkipPreparation(), Is.True);
            Assert.That(cycle.Round, Is.EqualTo(1));
            Assert.That(cycle.SkipPreparation(), Is.False);
        }

        private static float SecondsUntilHorde(HordeCycle cycle)
        {
            float elapsed = 0f;
            while (cycle.Phase == HordePhase.Preparation && elapsed < 1000f)
            {
                cycle.Tick(Step);
                elapsed += Step;
            }
            return elapsed;
        }

        private static void Release(HordeCycle cycle)
        {
            for (int i = 0; i < 1000; i++)
            {
                cycle.Tick(Step);
                cycle.TryReleaseZombie(out _);
            }
        }

        private static void DefeatWholeHorde(HordeCycle cycle)
        {
            int guard = 0;
            while (cycle.Phase == HordePhase.Horde && guard++ < 10000)
            {
                cycle.Tick(Step);
                if (cycle.TryReleaseZombie(out _)) cycle.ReportDefeated();
            }
        }
    }
}
