using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class BoonTests
    {
        private static BoonSet Learn(int seed, params BoonId[] wanted)
        {
            var boons = new BoonSet(new Random(seed));
            foreach (BoonId id in wanted) Force(boons, id);
            return boons;
        }

        /// <summary>Asks for choices until the one that is wanted comes up.</summary>
        private static void Force(BoonSet boons, BoonId id)
        {
            for (int seed = 0; seed < 4000; seed++)
            {
                boons.Grant();
                if (boons.Offer.Contains(id)) { Assert.That(boons.Take(id), Is.True); return; }
                boons.Pass();
            }
            Assert.Fail(id + " never comes up");
        }

        [Test]
        public void EveryBoonHasANameAndSaysWhatEachLevelDoes()
        {
            var names = new HashSet<string>();
            for (int i = 0; i < BoonCatalog.Count; i++)
            {
                BoonInfo info = BoonCatalog.Get((BoonId)i);
                Assert.That((int)info.Id, Is.EqualTo(i), "the table follows the order of the list");
                Assert.That(names.Add(info.Name), Is.True, info.Name);
                for (int level = 1; level <= info.Levels; level++)
                {
                    Assert.That(info.Text(level), Does.EndWith("."), info.Name);
                    Assert.That(info.Text(level).Length, Is.LessThanOrEqualTo(62), info.Name + " has to fit in its card");
                }
            }
            Assert.That(BoonCatalog.Count, Is.EqualTo(Enum.GetValues(typeof(BoonId)).Length));
        }

        [Test]
        public void EachChoiceAsksForMoreExperience()
        {
            var boons = new BoonSet(new Random(1));
            Assert.That(boons.Needed, Is.EqualTo(6));
            boons.AddExperience(5);
            Assert.That(boons.Owed, Is.Zero);
            boons.AddExperience(1);
            Assert.That(new[] { boons.Owed, boons.Experience, boons.Needed }, Is.EqualTo(new[] { 1, 0, 9 }));
            boons.AddExperience(24);
            Assert.That(new[] { boons.Owed, boons.Experience }, Is.EqualTo(new[] { 3, 3 }), "a Colossus can fill it twice");
        }

        [Test]
        public void ThereAreAlwaysThreeDifferentCardsAndTheyWait()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var boons = new BoonSet(new Random(seed));
                for (int turn = 0; turn < 12; turn++)
                {
                    boons.Grant();
                    BoonId[] cards = boons.Offer.ToArray();
                    Assert.That(cards.Distinct().Count(), Is.EqualTo(BoonSet.Cards), "seed " + seed + " turn " + turn);
                    Assert.That(boons.Offer.ToArray(), Is.EqualTo(cards), "looking again does not change them");
                    foreach (BoonId id in cards) Assert.That(boons.CanLearn(id), Is.True);
                    if (turn < 2) Assert.That(cards.Any(c => BoonCatalog.Get(c).IsShowy), Is.True, "the first ones have to be seen");
                    Assert.That(boons.Take(cards[seed % 3]), Is.True);
                    Assert.That(boons.Owed, Is.Zero);
                }
            }
        }

        [Test]
        public void NothingCanBeLearnedWithoutAChoice()
        {
            var boons = new BoonSet(new Random(3));
            Assert.That(boons.Offer, Is.Empty);
            Assert.That(boons.Take(BoonId.Edge), Is.False);
            Assert.That(boons.Change(), Is.False);
            boons.Grant();
            BoonId missing = Enumerable.Range(0, BoonCatalog.Count).Select(i => (BoonId)i).First(id => !boons.Offer.Contains(id));
            Assert.That(boons.Take(missing), Is.False, "only what is on the table");
            Assert.That(boons.Take(boons.Offer[0]), Is.True);
        }

        [Test]
        public void TheCardsChangeOnceInARunAndForOthers()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var boons = new BoonSet(new Random(seed));
                boons.Grant();
                BoonId[] first = boons.Offer.ToArray();
                Assert.That(boons.Change(), Is.True);
                Assert.That(boons.Offer.Intersect(first), Is.Empty);
                Assert.That(boons.Offer.Count, Is.EqualTo(BoonSet.Cards));
                Assert.That(boons.CanChange, Is.False);
                Assert.That(boons.Change(), Is.False);
            }
        }

        [Test]
        public void ASurvivorCarriesSixAndThenOnlyMakesThemGrow()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var random = new Random(seed);
                var boons = new BoonSet(new Random(seed));
                for (int turn = 0; turn < 80; turn++)
                {
                    boons.Grant();
                    if (boons.TryHealInstead()) continue;
                    Assert.That(boons.Offer, Is.Not.Empty);
                    boons.Take(boons.Offer[random.Next(boons.Offer.Count)]);
                    Assert.That(boons.Carried.Count(id => BoonCatalog.Get(id).Rarity != BoonRarity.Combined), Is.LessThanOrEqualTo(BoonSet.Places));
                    foreach (BoonId id in boons.Carried) Assert.That(boons.LevelOf(id), Is.InRange(1, BoonCatalog.Get(id).Levels));
                }
                Assert.That(boons.Owed, Is.Zero, "when everything is learned it heals and never gets stuck");
            }
        }

        [Test]
        public void ACombinedOneIsOnlyPromisedWhileItCanStillBeReached()
        {
            // The two halves have to fit among the places that are left.
            BoonId[] others = { BoonId.LongArm, BoonId.Boots, BoonId.Breath, BoonId.Edge, BoonId.KeenEye, BoonId.PickUp };
            BoonInfo medic = BoonCatalog.Get(BoonId.FieldMedic);
            Assert.That(Learn(1, others.Take(4).ToArray()).PartnerOf(BoonId.FirstAid), Is.SameAs(medic), "with two places left");
            Assert.That(Learn(2, others.Take(5).ToArray()).PartnerOf(BoonId.FirstAid), Is.Null, "taking the first half leaves no place for the second");
            Assert.That(Learn(3, others.Take(5).Append(BoonId.FirstAid).ToArray()).PartnerOf(BoonId.FirstAid), Is.Null, "all the places are taken");
            BoonSet both = Learn(4, others.Take(4).Append(BoonId.FirstAid).Append(BoonId.Cook).ToArray());
            Assert.That(both.PartnerOf(BoonId.FirstAid), Is.SameAs(medic), "with both halves carried no place is needed");
            Assert.That(both.PartnerOf(BoonId.Cook), Is.SameAs(medic));
            Assert.That(both.PartnerOf(BoonId.SureBlow), Is.Null);
        }

        [Test]
        public void WhateverIsPromisedCanBeLearned()
        {
            for (int seed = 0; seed < 80; seed++)
            {
                var random = new Random(seed);
                var boons = new BoonSet(new Random(seed));
                for (int turn = 0; turn < 8; turn++) { boons.Grant(); if (boons.Offer.Count > 0) boons.Take(boons.Offer[random.Next(boons.Offer.Count)]); }
                foreach (BoonId id in boons.Carried.ToArray())
                {
                    BoonInfo joined = boons.PartnerOf(id);
                    if (joined == null) continue;
                    while (boons.LevelOf(joined.First) < joined.FirstLevel) Force(boons, joined.First);
                    while (boons.LevelOf(joined.Second) < joined.SecondLevel) Force(boons, joined.Second);
                    Force(boons, joined.Id);
                    Assert.That(boons.Has(joined.Id), Is.True, "seed " + seed + ": " + joined.Name);
                }
            }
        }

        [Test]
        public void ACombinedOneIsOnTheTableAsSoonAsItsTwoHalvesAreReady()
        {
            for (int i = 0; i < BoonCatalog.Count; i++)
            {
                BoonInfo joined = BoonCatalog.Get((BoonId)i);
                if (joined.Rarity != BoonRarity.Combined) continue;
                var halves = Enumerable.Repeat(joined.First, joined.FirstLevel).Concat(Enumerable.Repeat(joined.Second, joined.SecondLevel)).ToArray();
                BoonSet boons = Learn(i, halves.Take(halves.Length - 1).ToArray());
                Assert.That(boons.CanLearn(joined.Id), Is.False, joined.Name);
                Assert.That(boons.PartnerOf(joined.First), Is.SameAs(joined));
                Force(boons, halves.Last());
                boons.Grant();
                Assert.That(boons.Offer.Contains(joined.Id), Is.True, joined.Name);
                Assert.That(boons.Take(joined.Id), Is.True);
                Assert.That(boons.CanLearn(joined.Id), Is.False);
            }
        }

        [Test]
        public void EveryLevelIsBetterThanTheOneBefore()
        {
            float[] Figures(BoonSet b) => new[]
            {
                b.Power, -b.CooldownShare, b.ExtraReach, b.PaceShare, b.ExtraHealth, -b.EffortShare, -b.DamageTaken, b.SureEvery == 0 ? -100 : -b.SureEvery, b.SureShare,
                b.NailDamage, b.NailSeconds, b.FoodShare, b.ShoveRadius, b.ShoveDamage, -b.LimpPace, b.RestHealing, b.FightHealing, b.FoxBite,
                b.FurySeconds, b.FuryGain, b.LootChance, b.ExtraGathered, b.PickUpRadius
            };
            for (int i = 0; i < BoonCatalog.Count; i++)
            {
                BoonInfo info = BoonCatalog.Get((BoonId)i);
                if (info.Id == BoonId.LastBreath) continue;
                var boons = info.Rarity == BoonRarity.Combined
                    ? Learn(7, Enumerable.Repeat(info.First, info.FirstLevel).Concat(Enumerable.Repeat(info.Second, info.SecondLevel)).ToArray()) : Learn(7);
                for (int level = 1; level <= info.Levels; level++)
                {
                    float[] before = Figures(boons);
                    Force(boons, info.Id);
                    float[] after = Figures(boons);
                    Assert.That(after.Zip(before, (a, b) => a - b).Min(), Is.GreaterThanOrEqualTo(-0.0001f), info.Name + " " + level);
                    Assert.That(after.Zip(before, (a, b) => a - b).Max(), Is.GreaterThan(0f), info.Name + " " + level);
                }
            }
        }

        [Test]
        public void NothingOfWhatIsLearnedIsMagic()
        {
            string[] words = { "rayo", "fuego", "llama", "brasa", "luciérnaga", "hielo", "helad", "escarcha", "semilla", "explot", "mágic", "onda", "imán" };
            for (int i = 0; i < BoonCatalog.Count; i++)
            {
                BoonInfo info = BoonCatalog.Get((BoonId)i);
                for (int level = 1; level <= info.Levels; level++)
                    foreach (string word in words) Assert.That((info.Name + " " + info.Text(level)).ToLowerInvariant(), Does.Not.Contain(word));
            }
        }

        [Test]
        public void WithoutBoonsEverythingIsAsBefore()
        {
            var boons = new BoonSet(new Random(5));
            Assert.That(new[] { boons.Power, boons.CooldownShare, boons.PaceShare, boons.EffortShare, boons.DamageTaken, boons.LimpPace, boons.FuryGain, boons.FoodShare, boons.SureShare }, Is.All.EqualTo(1f));
            Assert.That(new[] { boons.ExtraReach, boons.ExtraHealth, boons.NailDamage, boons.ShoveDamage, boons.RestHealing, boons.FightHealing, boons.FoxBite, boons.LootChance, boons.PickUpRadius }, Is.All.Zero);
            Assert.That(new[] { boons.SureEvery, boons.ExtraGathered }, Is.All.Zero);
        }

        [Test]
        public void ARunOfTenHordesGivesTimeToBuildSomething()
        {
            var boons = new BoonSet(new Random(2));
            for (int round = 1; round <= 10; round++)
            {
                HordePlan plan = HordePlan.ForRound(round);
                for (int i = 0; i < plan.Total; i++) boons.AddExperience(BoonSet.ExperienceOf(plan.KindAt(i)));
                if (round == 2) Assert.That(boons.Filled, Is.InRange(1, 2), "two hordes");
                if (round == 5) Assert.That(boons.Filled, Is.InRange(4, 7), "the first Colossus");
            }
            Assert.That(boons.Filled, Is.InRange(9, 13));
        }
    }

    public sealed class FuryTests
    {
        [Test]
        public void FuryFillsWithBlowsAndDoesNotFeedItself()
        {
            var fury = new FuryMeter();
            Assert.That(fury.TryStart(), Is.False, "not before it is full");
            for (int i = 0; i < 40; i++) fury.Add(FuryMeter.PerBlow);
            Assert.That(fury.Charge, Is.EqualTo(FuryMeter.Full));
            Assert.That(fury.TryStart(8f), Is.True);
            fury.Add(50f);
            Assert.That(fury.Charge, Is.Zero);
            Assert.That(fury.Tick(4f), Is.False);
            Assert.That(fury.Remaining, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(fury.Tick(4.1f), Is.True, "it says when it ends");
            Assert.That(fury.Tick(1f), Is.False, "only once");
            fury.Add(5f);
            Assert.That(fury.Charge, Is.EqualTo(5f));
        }

        [Test]
        public void AStreakGrowsWhileTheyFallAndIsLostWithTime()
        {
            var streak = new KillStreak();
            Assert.That(streak.Add() || streak.Add(), Is.False);
            Assert.That(streak.IsShown, Is.False);
            Assert.That(streak.Add(), Is.True);
            Assert.That(streak.Word, Is.Not.Empty);
            streak.Tick(KillStreak.Window - 0.1f);
            streak.Add();
            Assert.That(streak.Count, Is.EqualTo(4), "each one gives the whole time again");
            streak.Tick(KillStreak.Window);
            Assert.That(streak.Count, Is.Zero);
            Assert.That(streak.Best, Is.EqualTo(4));
            Assert.That(streak.Style, Is.EqualTo(2 + 3));
        }

        [Test]
        public void StyleNeverIsWorthMoreThanTheZombies()
        {
            var streak = new KillStreak();
            for (int i = 0; i < 500; i++) streak.Add();
            Assert.That(streak.Style, Is.LessThanOrEqualTo(500 * KillStreak.MostPerZombie));
            RunResult made = new RunResult { zombiesDefeated = 3, style = 999999, bestStreak = 50 }.Checked();
            Assert.That(new[] { made.style, made.bestStreak }, Is.EqualTo(new[] { 30, 3 }));
        }

        [Test]
        public void TheLastBreathWorksOnlyOnce()
        {
            var vitals = new SurvivorVitals();
            vitals.KeepLastBreath();
            Assert.That(vitals.TakeDamage(500f), Is.True);
            Assert.That(vitals.IsAlive, Is.True);
            Assert.That(vitals.Health, Is.EqualTo(30f).Within(0.01f));
            Assert.That(vitals.TakeDamage(500f), Is.False, "a moment without danger");
            vitals.Tick(5f, 0f);
            vitals.TakeDamage(500f);
            Assert.That(vitals.IsAlive, Is.False);
        }

        [Test]
        public void MoreHealthClosesSomeWounds()
        {
            var vitals = new SurvivorVitals();
            vitals.TakeDamage(70f);
            vitals.Grow(20f);
            Assert.That(vitals.MaximumHealth, Is.EqualTo(120f));
            Assert.That(vitals.Health, Is.EqualTo(70f));
        }

        [Test]
        public void TheBlowsThatBeginFromAMovementAreWorthIt()
        {
            Assert.That(SpecialBlow.Charge.Damage, Is.GreaterThan(1f).And.LessThan(StrikeCombo.HeavyDamage));
            Assert.That(SpecialBlow.Spin.Arc, Is.EqualTo(-1f), "all the way round");
            Assert.That(SpecialBlow.ChargeSeconds, Is.GreaterThanOrEqualTo(SpecialBlow.Charge.WindUp), "it lands at the end of the leap");
        }
    }
}
