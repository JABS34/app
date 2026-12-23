using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Pass;
using Berneox.Progress;
using Berneox.Wallet;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class PassTests
    {
        private static TicketWallet Wallet(bool gold = false)
        {
            TicketWallet wallet = new TicketWallet();
            if (gold) wallet.Settle("a", 0, 0, new[] { SeasonPass.Id });
            return wallet;
        }

        private static PassState At(int level) => new PassState { points = SeasonPass.PointsFor(level) };

        // ---- The levels and what they give

        [Test]
        public void EachLevelAsksForALittleMoreThanTheOneBefore()
        {
            Assert.That((SeasonPass.PointsFor(0), SeasonPass.PointsFor(1), SeasonPass.PointsFor(2)), Is.EqualTo((0, 100, 225)));
            for (int level = 1; level <= SeasonPass.Levels; level++)
            {
                Assert.That(SeasonPass.PointsFor(level) - SeasonPass.PointsFor(level - 1), Is.EqualTo(SeasonPass.CostOf(level)));
                Assert.That(SeasonPass.LevelAt(SeasonPass.PointsFor(level)), Is.EqualTo(level));
                Assert.That(SeasonPass.LevelAt(SeasonPass.PointsFor(level) - 1), Is.EqualTo(level - 1));
                if (level > 1) Assert.That(SeasonPass.CostOf(level), Is.GreaterThan(SeasonPass.CostOf(level - 1)));
            }
            Assert.That(SeasonPass.LevelAt(int.MaxValue), Is.EqualTo(SeasonPass.Levels));
        }

        [Test]
        public void TheBarFillsBetweenLevelsAndIsFullAtTheEnd()
        {
            Assert.That(SeasonPass.ShareAt(0), Is.Zero);
            Assert.That(SeasonPass.ShareAt(50), Is.EqualTo(0.5f));
            Assert.That(SeasonPass.ShareAt(100), Is.Zero);
            Assert.That(SeasonPass.ShareAt(SeasonPass.PointsFor(SeasonPass.Levels)), Is.EqualTo(1f));
            for (int points = 0; points < 8000; points += 7) Assert.That(SeasonPass.ShareAt(points), Is.InRange(0f, 1f));
        }

        [Test]
        public void EveryLevelGivesSomethingAndEveryLookIsInOnePlaceOnly()
        {
            for (int level = 1; level <= SeasonPass.Levels; level++)
            {
                Assert.That(SeasonPass.RewardOf(level, true), Is.Not.Null, "gold " + level);
                foreach (bool gold in new[] { false, true })
                {
                    PassReward reward = SeasonPass.RewardOf(level, gold);
                    if (reward == null) continue;
                    Assert.That((reward.Level, reward.IsGold), Is.EqualTo((level, gold)));
                    Assert.That(reward.Look != null ^ reward.Tickets > 0, reward.Name);
                }
            }
            List<string> given = SeasonPass.Rewards(false).Concat(SeasonPass.Rewards(true)).Where(r => r.Look != null).Select(r => r.Look.Id).ToList();
            Assert.That(given, Is.Unique);
            Assert.That(given, Is.EquivalentTo(Looks.All.Where(l => !l.IsFirst).Select(l => l.Id)));
            Assert.That(SeasonPass.RewardOf(0, false), Is.Null);
            Assert.That(SeasonPass.RewardOf(SeasonPass.Levels + 1, true), Is.Null);
        }

        [Test]
        public void WhoeverDoesNotPayAlsoGetsSomethingOfEachKindToWear()
        {
            Assert.That(SeasonPass.Rewards(false).Where(r => r.Look != null).Select(r => r.Look.Kind).Distinct().Count(), Is.EqualTo(Looks.Kinds));
            Assert.That(SeasonPass.Rewards(false).Sum(r => r.Tickets), Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void EachKindHasOneLookThatEverybodyHasAndTheRightColours()
        {
            foreach (LookKind kind in Enum.GetValues(typeof(LookKind)))
            {
                Assert.That(Looks.Of(kind).Count(l => l.IsFirst), Is.EqualTo(1), kind.ToString());
                int colors = kind == LookKind.Keys ? 4 : kind == LookKind.Fire ? 2 : 1;
                Assert.That(Looks.Of(kind).Where(l => !l.IsFirst).All(l => l.Colors.Count == colors), kind.ToString());
            }
            Assert.That(Looks.All.Select(l => l.Id), Is.Unique);
            Assert.That(Looks.All.Select(l => l.Name), Is.Unique);
        }

        // ---- The points

        [Test]
        public void PlayingGivesPointsOnce()
        {
            PassState pass = new PassState();
            PlayerRecords records = new PlayerRecords();
            Assert.That(pass.Gain(records, 0), Is.Zero);
            records.Piano.totalKeys = 95;
            records.Survival.totalZombies = 3;
            Assert.That(pass.Gain(records, 1), Is.EqualTo(9 * 2 + 3 * 4 + 120));
            Assert.That(pass.Gain(records, 1), Is.Zero, "the same again");
            records.Piano.totalKeys = 100;
            Assert.That(pass.Gain(records, 1), Is.EqualTo(2), "what was left over counts later");
        }

        [Test]
        public void EverySourceIsMeasured()
        {
            for (int i = 0; i < PassSources.All.Count; i++)
            {
                PassSource source = PassSources.All[i];
                PlayerRecords records = new PlayerRecords();
                records.Survival.totalSeconds = i == 1 ? 60 : 0;
                records.Survival.totalZombies = i == 2 ? 1 : 0;
                records.Piano.totalKeys = i == 3 ? 10 : 0;
                records.Memory.timed.sizes[0].timesSolved = i == 4 ? 1 : 0;
                records.Trivia.hits[2] = i == 5 ? 1 : 0;
                records.Choices.rounds = i == 6 ? 1 : 0;
                int expected = i == 4 ? 3 * source.Points : source.Points;
                Assert.That(new PassState().Gain(records, i == 0 ? 1 : 0), Is.EqualTo(expected), source.Text);
            }
        }

        [Test]
        public void DeletingTheRecordsTakesNothingAwayAndGivesNothingTwice()
        {
            PassState pass = new PassState();
            PlayerRecords records = new PlayerRecords();
            records.Trivia.hits[0] = 50;
            pass.Gain(records, 0);
            int points = pass.points;
            Assert.That(pass.Gain(new PlayerRecords(), 0, out bool changed), Is.Zero);
            Assert.That(changed, "it has to be saved, although it gives nothing");
            Assert.That(pass.Gain(new PlayerRecords(), 0, out changed), Is.Zero);
            Assert.That(changed, Is.False);
            Assert.That(pass.points, Is.EqualTo(points));
            PlayerRecords again = new PlayerRecords();
            again.Trivia.hits[0] = 2;
            Assert.That(pass.Gain(again, 0), Is.EqualTo(16), "from there it counts as for anybody");
        }

        [Test]
        public void ARecordThatIsTooBigDoesNotOverflow()
        {
            PassState pass = new PassState();
            PlayerRecords records = new PlayerRecords();
            records.Survival.totalZombies = Berneox.Device.Saved.Most;
            records.Survival.totalSeconds = Berneox.Device.Saved.Most;
            foreach (var size in records.Memory.timed.sizes) size.timesSolved = Berneox.Device.Saved.Most;
            for (int i = 0; i < 3; i++) pass.Gain(records, Berneox.Device.Saved.Most);
            Assert.That(pass.points, Is.InRange(1, Berneox.Device.Saved.Most));
            Assert.That(pass.Level, Is.EqualTo(SeasonPass.Levels));
        }

        // ---- Collecting

        [Test]
        public void OnlyWhatHasBeenReachedIsCollectedAndOnce()
        {
            PassState pass = At(2);
            TicketWallet wallet = Wallet();
            Wardrobe wardrobe = new Wardrobe();
            Assert.That(pass.TryCollect(SeasonPass.RewardOf(4, false), wallet, wardrobe), Is.False);
            Assert.That(pass.TryCollect(null, wallet, wardrobe), Is.False);
            Assert.That(pass.TryCollect(SeasonPass.RewardOf(1, false), wallet, wardrobe), Is.True);
            Assert.That(pass.TryCollect(SeasonPass.RewardOf(1, false), wallet, wardrobe), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(1));
            Assert.That(pass.TryCollect(SeasonPass.RewardOf(2, false), wallet, wardrobe), Is.True);
            Assert.That(wardrobe.Worn(LookKind.Keys).Id, Is.EqualTo("teclas_menta"), "it is put on at once");
            Assert.That(pass.Pending(false), Is.Empty);
        }

        [Test]
        public void TheGoldenWayWaitsUntilItIsBoughtAndThenGivesWhatWasMissed()
        {
            PassState pass = At(5);
            Wardrobe wardrobe = new Wardrobe();
            Assert.That(pass.Pending(false).Any(r => r.IsGold), Is.False);
            Assert.That(pass.TryCollect(SeasonPass.RewardOf(1, true), Wallet(), wardrobe), Is.False);
            TicketWallet paid = Wallet(true);
            Assert.That(paid.OwnsPass);
            Assert.That(pass.Pending(true).Count(r => r.IsGold), Is.EqualTo(5));
            foreach (PassReward reward in pass.Pending(true)) Assert.That(pass.TryCollect(reward, paid, wardrobe), Is.True);
            Assert.That(pass.Pending(true), Is.Empty);
            Assert.That(wardrobe.Has(Looks.Find("chaqueta_bosque")));
        }

        [Test]
        public void EverythingCanBeCollected()
        {
            PassState pass = At(SeasonPass.Levels);
            TicketWallet wallet = Wallet(true);
            Wardrobe wardrobe = new Wardrobe();
            foreach (PassReward reward in pass.Pending(true)) pass.TryCollect(reward, wallet, wardrobe);
            pass.Check();
            wardrobe.Check();
            Assert.That(pass.Pending(true), Is.Empty);
            Assert.That(Looks.All.All(wardrobe.Has));
            Assert.That(wallet.Balance, Is.EqualTo(SeasonPass.Rewards(false).Concat(SeasonPass.Rewards(true)).Sum(r => r.Tickets)));
        }

        // ---- The account

        [Test]
        public void TheGoldenWayBelongsToTheAccount()
        {
            TicketWallet wallet = Wallet(true);
            wallet.Settle("b", 0, 0);
            Assert.That(wallet.OwnsPass, Is.False, "another account did not buy it");
            wallet.Settle("a", 0, 0, new[] { SeasonPass.Id });
            Assert.That(wallet.OwnsPass);
            wallet.Settle(string.Empty, 0, 0, new string[0]);
            Assert.That(wallet.OwnsPass, "an answer that makes no sense takes nothing away");
            wallet.Forget();
            Assert.That(wallet.OwnsPass, Is.False);
        }

        [Test]
        public void OnAnotherPhoneTheLevelsComeBackButNotTheBilletesAlreadyGiven()
        {
            PassState pass = new PassState();
            pass.Remember(SeasonPass.PointsFor(5));
            Assert.That(pass.Level, Is.EqualTo(5));
            Assert.That(pass.Pending(true).All(r => r.Look != null));
            Assert.That(pass.Pending(true).Count, Is.EqualTo(5), "mint keys and forest cards for free, and three of the golden way");
            pass.Remember(10);
            pass.Remember(-5);
            Assert.That(pass.Level, Is.EqualTo(5), "an old answer takes nothing away");
            pass.points = SeasonPass.PointsFor(6);
            Assert.That(pass.Pending(true).Any(r => r.Tickets > 0), "from there everything is given");
        }

        // ---- What is kept on the phone

        [Test]
        public void WhatIsKeptIsPutBackInOrder()
        {
            PassState pass = new PassState { points = -4, seen = new[] { 7, -2 }, collected = null };
            pass.Check();
            Assert.That(pass.points, Is.Zero);
            Assert.That(pass.seen, Is.EqualTo(new[] { 7, 0, 0, 0, 0, 0, 0 }));
            Assert.That(pass.collected, Is.Empty);

            Wardrobe wardrobe = new Wardrobe { owned = new List<string> { "teclas_oro", "no_existe", "teclas_oro", null }, worn = new[] { "teclas_oro", "teclas_oro", "chaqueta_roja" } };
            wardrobe.Check();
            Assert.That(wardrobe.owned, Is.EqualTo(new[] { "teclas_oro" }));
            Assert.That(wardrobe.Worn(LookKind.Keys).Id, Is.EqualTo("teclas_oro"));
            Assert.That(wardrobe.Worn(LookKind.Cards).IsFirst, "keys are not cards");
            Assert.That(wardrobe.Worn(LookKind.Jacket).IsFirst, "that jacket has not been won");
            Assert.That(wardrobe.Worn(LookKind.Fire).IsFirst);

            Wardrobe empty = new Wardrobe { owned = null, worn = null };
            empty.Check();
            Assert.That(empty.Worn(LookKind.Keys).IsFirst);
        }

        [Test]
        public void OnlyWhatIsOwnedCanBeWorn()
        {
            Wardrobe wardrobe = new Wardrobe();
            Assert.That(wardrobe.Wear(Looks.Find("fuego_azul")), Is.False);
            Assert.That(wardrobe.Wear(null), Is.False);
            wardrobe.Add(Looks.Find("fuego_azul"));
            wardrobe.Add(Looks.Find("fuego_azul"));
            Assert.That(wardrobe.owned.Count, Is.EqualTo(1));
            Assert.That(wardrobe.Wear(Looks.First(LookKind.Fire)));
            Assert.That(wardrobe.Worn(LookKind.Fire).IsFirst);
        }

        [Test]
        public void TheGoldenWayOnlyGivesLooksAndAFewBilletes()
        {
            // Billetes and colours: if one day there is anything else, this must be thought about again.
            foreach (PassReward reward in SeasonPass.Rewards(true)) Assert.That(reward.Tickets > 0 || reward.Look != null);
            Assert.That(SeasonPass.Rewards(true).Sum(r => r.Tickets), Is.LessThanOrEqualTo(30));
        }
    }
}
