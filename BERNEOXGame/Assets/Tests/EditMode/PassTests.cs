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

        private static DailyState Days(int completed) => new DailyState { completed = completed };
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
            given.AddRange(Looks.All.Where(l => DayTrail.StepOf(l) > 0).Select(l => l.Id));
            Assert.That(given, Is.Unique, "those of the way of the days are not in the pass");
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
            Assert.That(pass.Gain(records, Days(0)), Is.Zero);
            records.Piano.totalKeys = 95;
            records.Survival.totalZombies = 3;
            Assert.That(pass.Gain(records, Days(1)), Is.EqualTo(9 * 2 + 3 * 4 + 120));
            Assert.That(pass.Gain(records, Days(1)), Is.Zero, "the same again");
            records.Piano.totalKeys = 100;
            Assert.That(pass.Gain(records, Days(1)), Is.EqualTo(2), "what was left over counts later");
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
                records.Chess.movesMade = i == 5 ? 5 : 0;
                records.Chess.matesSolved = i == 7 ? 1 : 0;
                records.Story.done = i == 8 ? 1 : 0;
                int expected = i == 4 ? 3 * source.Points : source.Points;
                Assert.That(new PassState().Gain(records, new DailyState { completed = i == 0 ? 1 : 0, missions = i == 6 ? 1 : 0 }), Is.EqualTo(expected), source.Text);
            }
        }

        [Test]
        public void DeletingTheRecordsTakesNothingAwayAndGivesNothingTwice()
        {
            PassState pass = new PassState();
            PlayerRecords records = new PlayerRecords();
            records.Chess.movesMade = 50;
            pass.Gain(records, Days(0));
            int points = pass.points;
            Assert.That(pass.Gain(new PlayerRecords(), Days(0), out bool changed), Is.Zero);
            Assert.That(changed, "it has to be saved, although it gives nothing");
            Assert.That(pass.Gain(new PlayerRecords(), Days(0), out changed), Is.Zero);
            Assert.That(changed, Is.False);
            Assert.That(pass.points, Is.EqualTo(points));
            PlayerRecords again = new PlayerRecords();
            again.Chess.movesMade = 5;
            Assert.That(pass.Gain(again, Days(0)), Is.EqualTo(12), "from there it counts as for anybody");
        }

        [Test]
        public void ARecordThatIsTooBigDoesNotOverflow()
        {
            PassState pass = new PassState();
            PlayerRecords records = new PlayerRecords();
            records.Survival.totalZombies = Berneox.Device.Saved.Most;
            records.Survival.totalSeconds = Berneox.Device.Saved.Most;
            foreach (var size in records.Memory.timed.sizes) size.timesSolved = Berneox.Device.Saved.Most;
            for (int i = 0; i < 3; i++) pass.Gain(records, new DailyState { completed = Berneox.Device.Saved.Most, missions = Berneox.Device.Saved.Most });
            Assert.That(pass.points, Is.InRange(1, Berneox.Device.Saved.Most));
            Assert.That(pass.Level, Is.EqualTo(SeasonPass.Levels));
        }

        [Test]
        public void EachMissionAndEachDayGivePointsOnceAndNothingForThePast()
        {
            PassState old = new PassState { seen = new[] { 9, 0, 0, 0, 0, 0 } };
            old.Check();
            Assert.That(old.Gain(new PlayerRecords(), new DailyState { completed = 9 }), Is.Zero, "somebody who had already completed nine days");
            Assert.That(old.Gain(new PlayerRecords(), new DailyState { completed = 9, missions = 2 }), Is.EqualTo(60));
            DailyState whole = new DailyState { completed = 10, missions = 3 };
            Assert.That(old.Gain(new PlayerRecords(), whole), Is.EqualTo(150), "the third one and the day");
            Assert.That(old.Gain(new PlayerRecords(), whole), Is.Zero);
        }

        // ---- The way of the days

        [Test]
        public void EveryFifthDayOfTheFirstMonthGivesALookOfAnotherKind()
        {
            List<Look> prizes = Enumerable.Range(0, 400).Select(DayTrail.LookAt).Where(l => l != null).ToList();
            Assert.That(prizes.Count, Is.EqualTo(Looks.Kinds));
            Assert.That(prizes.Select(l => l.Kind), Is.Unique);
            foreach (Look look in prizes)
            {
                Assert.That(DayTrail.LookAt(DayTrail.StepOf(look)), Is.SameAs(look));
                Assert.That(DayTrail.StepOf(look) % TicketGifts.CardSize, Is.Zero, "at the end of a card");
            }
            Assert.That(new[] { DayTrail.StepOf(null), DayTrail.StepOf(Looks.Find("teclas_oro")) }, Is.All.Zero);
        }

        [Test]
        public void TheLooksOfTheWayAreGivenOnceAndNeverLost()
        {
            Wardrobe wardrobe = new Wardrobe();
            Assert.That(DayTrail.Pending(4, wardrobe), Is.Empty);
            foreach (int days in new[] { 5, 6, 5, 0, 10 })
                foreach (Look look in DayTrail.Pending(days, wardrobe)) wardrobe.Add(look);
            Assert.That(wardrobe.owned.Count, Is.EqualTo(2));
            Assert.That(DayTrail.Pending(10, wardrobe), Is.Empty);
            Assert.That(DayTrail.Pending(10_000, wardrobe).Count, Is.EqualTo(2), "whoever had walked it before this version finds them all");
        }

        // ---- Trying a look

        [Test]
        public void ALookThatIsTriedIsNeitherWonNorSaved()
        {
            Wardrobe wardrobe = new Wardrobe();
            wardrobe.Add(Looks.Find("teclas_menta"));
            LookTrial trial = new LookTrial();
            Look lava = Looks.Find("teclas_lava"), mint = wardrobe.Worn(LookKind.Keys);
            Assert.That(trial.Begin(lava, wardrobe), Is.True);
            Assert.That(trial.Over(mint), Is.SameAs(lava));
            Assert.That(trial.Over(wardrobe.Worn(LookKind.Fire)).IsFirst, "the rest goes on as it was");
            Assert.That(wardrobe.Has(lava) || wardrobe.Worn(LookKind.Keys) != mint, Is.False);
            Assert.That(trial.ComeBack("memory"), Is.Null, "the keys have not been seen yet");
            Assert.That(trial.ComeBack("piano"), Is.SameAs(lava));
            Assert.That(trial.Over(mint), Is.SameAs(mint), "what was worn is back");
            Assert.That(trial.ComeBack("piano"), Is.Null);
        }

        [Test]
        public void OnlyOneLookIsTriedAtATimeAndEveryKindGoesBack()
        {
            Wardrobe wardrobe = new Wardrobe();
            LookTrial trial = new LookTrial();
            Assert.That(trial.Begin(null, wardrobe), Is.False);
            Assert.That(trial.Begin(Looks.First(LookKind.Keys), wardrobe), Is.False, "that one is already theirs");
            foreach (Look look in Looks.All.Where(l => !l.IsFirst))
            {
                Assert.That(trial.Begin(look, wardrobe), Is.True);
                Assert.That(Looks.All.Where(l => l.IsFirst).Count(l => trial.Over(l) != l), Is.EqualTo(1));
                string game = LookTrial.GameOf(look.Kind);
                Assert.That(trial.ComeBack(game.Length == 0 ? "chess" : game), Is.SameAs(look));
                Assert.That(trial.Look, Is.Null);
            }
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
            Assert.That(Looks.All.Where(l => DayTrail.StepOf(l) == 0).All(wardrobe.Has));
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
            Assert.That(pass.seen, Is.EqualTo(new[] { 7, 0, 0, 0, 0, 0, 0, 0, 0 }));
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
