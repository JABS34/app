using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Choices.Tests
{
    public sealed class ChoicesTests
    {
        private static readonly string[] Categories = { "superpoderes", "viajes", "comida", "imposibles", "vida" };

        private static List<Dilemma> Bank() =>
            (from category in Categories
             from n in Enumerable.Range(0, 30)
             select new Dilemma { id = category + n, category = category, first = "a" + n, second = "b" + n }).ToList();

        /// <summary>Plays a round as the screen does: every dilemma counts as seen when it appears.</summary>
        private static List<Dilemma> Play(List<Dilemma> bank, int category, ChoicesRecords records, Random random)
        {
            List<Dilemma> drawn = ChoicesDraw.Draw(bank, category, records, random);
            records.StartRound();
            foreach (Dilemma dilemma in drawn) records.See(dilemma, bank);
            return drawn;
        }

        [Test]
        public void NothingComesBackUntilItsCategoryRunsOut()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                List<Dilemma> bank = Bank();
                ChoicesRecords records = new ChoicesRecords();
                Random random = new Random(seed);
                Dictionary<string, List<string>> shown = Categories.ToDictionary(c => c, _ => new List<string>());
                for (int round = 0; round < 40; round++)
                {
                    // Mixed rounds and rounds of one category, in any order.
                    List<Dilemma> drawn = Play(bank, random.Next(-1, 5), records, random);
                    Assert.That(drawn.Count, Is.EqualTo(10));
                    Assert.That(drawn.Distinct().Count(), Is.EqualTo(10));
                    foreach (Dilemma dilemma in drawn) shown[dilemma.category].Add(dilemma.id);
                }
                for (int c = 0; c < Categories.Length; c++)
                {
                    List<string> all = shown[Categories[c]];
                    for (int start = 0; start < all.Count; start += 30)
                        Assert.That(all.Skip(start).Take(30).Distinct().Count(), Is.EqualTo(Math.Min(30, all.Count - start)));
                    Assert.That(records.completed[c], Is.EqualTo(all.Count / 30));
                    Assert.That(records.SeenIn(c, bank), Is.EqualTo(all.Count % 30));
                }
            }
        }

        [Test]
        public void TwoRoundsInARowShareNothing()
        {
            List<Dilemma> bank = Bank();
            ChoicesRecords records = new ChoicesRecords();
            Random random = new Random(3);
            List<Dilemma> before = Play(bank, 2, records, random);
            for (int round = 0; round < 30; round++)
            {
                List<Dilemma> now = Play(bank, 2, records, random);
                Assert.That(now.Intersect(before), Is.Empty);
                Assert.That(now.All(d => d.category == "comida"));
                before = now;
            }
        }

        [Test]
        public void EveryDilemmaHasTheSameChance()
        {
            List<Dilemma> bank = Bank();
            Dictionary<string, int> times = bank.ToDictionary(d => d.id, _ => 0);
            Random random = new Random(11);
            for (int round = 0; round < 6000; round++)
                foreach (Dilemma dilemma in ChoicesDraw.Draw(bank, DilemmaCategories.All, new ChoicesRecords(), random)) times[dilemma.id]++;
            // 400 times each, more or less.
            Assert.That(times.Values.Min(), Is.GreaterThan(300));
            Assert.That(times.Values.Max(), Is.LessThan(500));
        }

        [Test]
        public void BothOptionsAppearInBothPlaces()
        {
            int swapped = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                ChoicesGame game = new ChoicesGame(Bank().Take(10), seed);
                foreach (ChoicesTurn turn in game.Turns)
                {
                    Assert.That(new[] { turn.Upper, turn.Lower }, Is.EquivalentTo(new[] { turn.Dilemma.first, turn.Dilemma.second }));
                    if (turn.Upper == turn.Dilemma.second) swapped++;
                }
            }
            Assert.That(swapped, Is.InRange(400, 600));
        }

        [TestCase(0, false), TestCase(4, false), TestCase(5, true), TestCase(10, true)]
        public void ARoundCountsWhenHalfOfItHasBeenChosen(int chosen, bool counts)
        {
            ChoicesGame game = new ChoicesGame(Bank().Take(10), 3);
            for (int i = 0; !game.IsFinished; i++)
            {
                game.Choose(i < chosen ? Choice.Upper : Choice.Skipped);
                game.Next();
            }
            Assert.That(game.Needed, Is.EqualTo(5));
            Assert.That(game.IsPlayed, Is.EqualTo(counts));
        }

        [Test]
        public void ADilemmaIsSettledOnlyOnce()
        {
            ChoicesGame game = new ChoicesGame(Bank().Take(3), 1);
            Assert.That(game.Current.Choice, Is.EqualTo(Choice.None), "nothing is chosen beforehand");
            game.Next();
            Assert.That(game.Index, Is.Zero, "it cannot be left without an answer");
            Assert.That(game.Choose(Choice.None), Is.False);
            Assert.That(game.Choose(Choice.Lower));
            Assert.That(game.Choose(Choice.Upper), Is.False);
            Assert.That(game.Current.Chosen, Is.EqualTo(game.Current.Lower));
            Assert.That(game.Current.Rejected, Is.EqualTo(game.Current.Upper));
            game.Next();
            Assert.That(game.Choose(Choice.Skipped));
            Assert.That(game.Current.Chosen, Is.Null);
            game.Next();
            game.Choose(Choice.Upper);
            game.Next();
            Assert.That(game.IsFinished);
            Assert.That(game.Choose(Choice.Upper), Is.False);
            Assert.That(game.Chosen, Is.EqualTo(2));
        }

        [Test]
        public void AShortBankIsNotEnough()
        {
            Assert.That(ChoicesDraw.IsEnough(Bank()));
            Assert.That(ChoicesDraw.IsEnough(Bank().Take(149).ToList()), Is.False);
            Assert.That(ChoicesDraw.IsEnough(new List<Dilemma>()), Is.False);
            Assert.Throws<ArgumentException>(() => ChoicesDraw.Draw(new List<Dilemma>(), DilemmaCategories.All, new ChoicesRecords(), new Random(1)));
            Assert.That(Bank()[0].IsReviewed, Is.False);
        }
    }
}
