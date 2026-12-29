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
            var cycle = new HordeCycle(60f, _ => 180f);
            Assert.That(SecondsUntilHorde(cycle), Is.EqualTo(60f).Within(0.2f));
            Assert.That(cycle.Round, Is.EqualTo(1));
        }

        [Test]
        public void AMinuteAtMostPassesFromTheEndOfAHordeToTheNextOne()
        {
            var cycle = new HordeCycle();
            Assert.That(SecondsUntilHorde(cycle), Is.EqualTo(HordeRest.First).Within(0.2f));
            float before = float.MaxValue;
            for (int round = 1; round <= 12; round++)
            {
                DefeatWholeHorde(cycle);
                Assert.That(cycle.Phase, Is.EqualTo(HordePhase.Preparation));
                float rest = SecondsUntilHorde(cycle);
                Assert.That(rest, Is.InRange(HordeRest.Shortest - 0.2f, 60.2f), "round " + round);
                Assert.That(cycle.Round, Is.EqualTo(round + 1));
                if (HordePlan.HasBoss(round)) Assert.That(rest, Is.EqualTo(HordeRest.Longest).Within(0.2f), "a Colossus has just fallen");
                else Assert.That(rest, Is.LessThanOrEqualTo(before + 0.2f), "round " + round);
                before = rest;
            }
        }

        [Test]
        public void TheClockNeverStartsWhileAZombieIsStanding()
        {
            var cycle = new HordeCycle(1f, _ => 180f);
            SecondsUntilHorde(cycle);
            Release(cycle);
            for (int i = 0; i < 5; i++) cycle.ReportDefeated();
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
            Assert.That(HordePlan.ForRound(1).Total, Is.EqualTo(6));
            Assert.That(HordePlan.ForRound(1).Runners, Is.EqualTo(1), "somebody hurries from the first night");
            Assert.That(HordePlan.ForRound(1).Brutes, Is.Zero);
            Assert.That(HordePlan.ForRound(4).Brutes, Is.Zero);
            Assert.That(HordePlan.ForRound(5).Bosses, Is.EqualTo(1));
            for (int round = 2; round <= 40; round++)
            {
                int growth = HordePlan.ForRound(round).Total - HordePlan.ForRound(round - 1).Total;
                Assert.That(growth, Is.InRange(2, 3), "round " + round);
            }
        }

        [Test]
        public void EveryRoundIsHarderThanTheOneBefore()
        {
            for (int round = 2; round <= 200; round++)
            {
                HordePlan plan = HordePlan.ForRound(round), before = HordePlan.ForRound(round - 1);
                Assert.That(plan.Total, Is.GreaterThan(before.Total), "round " + round);
                Assert.That(Sum(plan, s => s.Health * plan.Strength.Health), Is.GreaterThan(Sum(before, s => s.Health * before.Strength.Health)), "health to beat, round " + round);
                Assert.That(Sum(plan, s => s.Damage * plan.Strength.Damage), Is.GreaterThan(Sum(before, s => s.Damage * before.Strength.Damage)), "damage of everybody, round " + round);
                Assert.That(plan.Strength.Health, Is.GreaterThan(before.Strength.Health), "round " + round);
                Assert.That(plan.Strength.Damage, Is.GreaterThanOrEqualTo(before.Strength.Damage));
                Assert.That(plan.Strength.Pace, Is.GreaterThanOrEqualTo(before.Strength.Pace));
                Assert.That(plan.Strength.SpawnInterval, Is.LessThanOrEqualTo(before.Strength.SpawnInterval).And.GreaterThan(0.3f));
            }
        }

        [Test]
        public void TheFirstRoundAsksForCareAndCanBeBeaten()
        {
            RoundStrength first = HordePlan.ForRound(1).Strength;
            Assert.That(first.Health, Is.InRange(1.05f, 1.2f));
            Assert.That(first.Damage, Is.InRange(1.05f, 1.2f));
            Assert.That(first.Pace, Is.InRange(1f, 1.06f));
        }

        private static float Sum(HordePlan plan, System.Func<ZombieStats, float> value)
        {
            float sum = 0f;
            foreach (ZombieKind kind in System.Enum.GetValues(typeof(ZombieKind))) sum += plan.Count(kind) * value(ZombieStats.For(kind));
            return sum;
        }

        [Test]
        public void SpawnOrderMatchesThePlan()
        {
            for (int round = 1; round <= 30; round++)
            {
                HordePlan plan = HordePlan.ForRound(round);
                var counts = new int[ZombieCatalog.Kinds];
                for (int i = 0; i < plan.Total; i++) counts[(int)plan.KindAt(i)]++;
                int total = 0;
                for (int kind = 0; kind < counts.Length; kind++)
                {
                    Assert.That(counts[kind], Is.EqualTo(plan.Count((ZombieKind)kind)), "round " + round + " " + (ZombieKind)kind);
                    total += counts[kind];
                }
                Assert.That(total, Is.EqualTo(plan.Total));
                Assert.That(plan.KindAt(0), Is.EqualTo(ZombieKind.Walker), "round " + round);
            }
        }

        [Test]
        public void EveryRoundUpToTheEleventhBringsSomebodyNew()
        {
            var known = new HashSet<ZombieKind>();
            for (int round = 1; round <= 11; round++)
            {
                HordePlan plan = HordePlan.ForRound(round);
                int before = known.Count;
                for (int i = 0; i < plan.Total; i++) known.Add(plan.KindAt(i));
                Assert.That(known.Count, Is.GreaterThan(before), "round " + round);
            }
            Assert.That(known.Count, Is.EqualTo(ZombieCatalog.Kinds));
        }

        [Test]
        public void NoTwoHordesInARowAreTheSame()
        {
            ZombieKind[] last = { ZombieKind.Leaper, ZombieKind.Spitter, ZombieKind.Shielded, ZombieKind.Burrower, ZombieKind.Shade };
            for (int round = 12; round <= 60; round++)
            {
                HordePlan plan = HordePlan.ForRound(round), before = HordePlan.ForRound(round - 1);
                int here = 0, changed = 0;
                foreach (ZombieKind kind in last)
                {
                    if (plan.Count(kind) > 0) here++;
                    if (plan.Count(kind) > 0 != before.Count(kind) > 0) changed++;
                }
                Assert.That(here, Is.EqualTo(3), "round " + round);
                Assert.That(changed, Is.EqualTo(2), "one goes and another one comes, round " + round);
            }
        }

        [Test]
        public void NoKindTakesOverAHordeNorArrivesInOneBlock()
        {
            for (int round = 6; round <= 40; round++)
            {
                HordePlan plan = HordePlan.ForRound(round);
                Assert.That(plan.Walkers, Is.GreaterThanOrEqualTo(plan.Total * 0.2), "round " + round);
                for (int i = 3; i < plan.Total; i++)
                    if (plan.KindAt(i) != ZombieKind.Walker)
                        Assert.That(plan.KindAt(i) == plan.KindAt(i - 1) && plan.KindAt(i) == plan.KindAt(i - 2), Is.False, "round " + round + " place " + i);
            }
        }

        [Test]
        public void WhoeverIsCalledByAScreamAlsoHasToFall()
        {
            var cycle = new HordeCycle(1f, _ => 180f);
            Assert.That(cycle.TryReinforce(), Is.False, "nobody comes during the preparation");
            SecondsUntilHorde(cycle);
            Release(cycle);
            Assert.That(cycle.TryReinforce(), Is.True);
            Assert.That(cycle.Remaining, Is.EqualTo(7));
            for (int i = 0; i < 6; i++) cycle.ReportDefeated();
            Assert.That(cycle.Phase, Is.EqualTo(HordePhase.Horde));
            cycle.ReportDefeated();
            Assert.That(cycle.Phase, Is.EqualTo(HordePhase.Preparation));
            Assert.That(cycle.TryReinforce(), Is.False);
        }

        [Test]
        public void EveryDangerCanBeOutrunFromTheMomentItIsSeen()
        {
            // The survivor walks at 4.5 m/s. Both bodies start next to each other.
            const float walking = 4.5f;
            Assert.That(Burst.Warning * walking, Is.GreaterThan(Burst.Radius));
            Assert.That(Burst.WarningAfterFall * walking + 0.9f, Is.GreaterThan(Burst.Radius));
            foreach (ZombieKind kind in System.Enum.GetValues(typeof(ZombieKind)))
            {
                Assert.That(ZombieStats.For(kind).SpeedAt(HordePlan.ForRound(200).Strength.Pace, true), Is.LessThan(walking), kind.ToString());
                Assert.That(ZombieStats.SlamWarning * walking, Is.GreaterThan(ZombieStats.For(kind).SlamRadius), kind.ToString());
                Assert.That(ZombieCatalog.Advice(kind), Is.Not.Empty);
            }
            Assert.That(ZombieStats.For(ZombieKind.Crawler).Speed, Is.LessThan(walking * Grab.Pace));
            // From the moment in which the ring stops following.
            Assert.That((Pounce.Warning - Pounce.Follows + Pounce.Flight) * walking, Is.GreaterThan(Pounce.Radius * 1.5f));
            Assert.That(Spit.FlightSeconds * walking * Spit.PuddlePace, Is.GreaterThan(Spit.Radius), "even with the feet in the mud");
            Assert.That(Burrow.Warning * walking, Is.GreaterThan(Burrow.Radius * 1.5f));
            Assert.That(Burrow.Speed, Is.LessThan(walking));
        }

        [Test]
        public void OnlyWalkersLoseALegAndNeverInTheFirstRound()
        {
            Assert.That(LostLeg.Happens(ZombieKind.Walker, 2, 0f), Is.True);
            Assert.That(LostLeg.Happens(ZombieKind.Walker, 2, LostLeg.Chance), Is.False);
            Assert.That(LostLeg.Happens(ZombieKind.Walker, 1, 0f), Is.False);
            Assert.That(LostLeg.Happens(ZombieKind.Crawler, 5, 0f), Is.False);
            Assert.That(Ambush.LurkersAfter(0), Is.Zero);
            Assert.That(Ambush.LurkersAfter(20), Is.EqualTo(4));
        }

        [Test]
        public void AHeavyBlowTakesAnArmOffOnlySomeOfThem()
        {
            Assert.That(LostLimb.OnHeavyBlow(ZombieKind.Walker, 0.5f, 0f), Is.EqualTo(Limb.LeftArm));
            Assert.That(LostLimb.OnHeavyBlow(ZombieKind.Walker, 0.5f, LostLimb.WalkerArmChance), Is.EqualTo(Limb.None));
            Assert.That(LostLimb.OnHeavyBlow(ZombieKind.Armed, 0.9f, 0f), Is.EqualTo(Limb.RightArm), "the tool goes with it");
            Assert.That(LostLimb.OnHeavyBlow(ZombieKind.Brute, 0.9f, 0f), Is.EqualTo(Limb.None), "too strong yet");
            Assert.That(LostLimb.OnHeavyBlow(ZombieKind.Brute, 0.3f, 0f), Is.EqualTo(Limb.LeftArm));
            foreach (ZombieKind whole in new[] { ZombieKind.Bloater, ZombieKind.Colossus, ZombieKind.Runner, ZombieKind.Screamer })
                Assert.That(LostLimb.OnHeavyBlow(whole, 0.1f, 0f), Is.EqualTo(Limb.None), whole.ToString());
            Assert.That(LostLimb.DamageWithout(Limb.None), Is.EqualTo(1f));
            Assert.That(LostLimb.DamageWithout(Limb.RightArm), Is.LessThan(LostLimb.DamageWithout(Limb.LeftArm)));
        }

        [Test]
        public void TheLastBlowNeverTakesWhatWasAlreadyMissing()
        {
            foreach (ZombieKind kind in System.Enum.GetValues(typeof(ZombieKind)))
                for (float pick = 0f; pick <= 1f; pick += 0.02f)
                {
                    Limb limb = LostLimb.OnFall(kind, true, Limb.LeftArm, true, 0f, pick);
                    Assert.That(limb, Is.Not.EqualTo(Limb.LeftArm).And.Not.EqualTo(Limb.Leg), kind + " " + pick);
                    Assert.That(limb == Limb.None, Is.EqualTo(!LostLimb.ComesApart(kind)), kind + " " + pick);
                }
            Assert.That(LostLimb.OnFall(ZombieKind.Walker, false, Limb.None, false, LostLimb.LightFallChance, 0f), Is.EqualTo(Limb.None));
            Assert.That(LostLimb.OnFall(ZombieKind.Walker, true, Limb.None, false, LostLimb.LightFallChance, 0f), Is.EqualTo(Limb.Head));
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
            var cycle = new HordeCycle(0.1f, _ => 1f);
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
            var cycle = new HordeCycle(60f, _ => 180f);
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
