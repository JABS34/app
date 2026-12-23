using System.Linq;
using NUnit.Framework;

namespace Berneox.Memory.Tests
{
    public sealed class MemoryTests
    {
        private const double Frame = 1.0 / 60.0;

        private static int[] Drawings(MemoryGame game) => Enumerable.Range(0, game.Size.Cards).Select(game.DrawingOf).ToArray();
        private static int Partner(MemoryGame game, int card) => Enumerable.Range(0, game.Size.Cards).First(i => i != card && game.DrawingOf(i) == game.DrawingOf(card));
        private static int Stranger(MemoryGame game, int card) => Enumerable.Range(0, game.Size.Cards).First(i => game.DrawingOf(i) != game.DrawingOf(card));

        private static void Solve(MemoryGame game)
        {
            for (int i = 0; i < game.Size.Cards; i++)
                if (game[i] == MemoryCard.Down) { game.Touch(i); game.Touch(Partner(game, i)); }
        }

        [Test]
        public void EveryCardHasExactlyOnePartnerInEveryLevel()
        {
            for (int level = 1; level <= 12; level++)
            for (int seed = 0; seed < 30; seed++)
            {
                MemoryGame game = new MemoryGame(level, true, seed);
                Assert.That(Drawings(game).GroupBy(d => d).All(g => g.Count() == 2 && g.Key < MemoryLevels.Drawings));
                Assert.That(game.Size.Cards, Is.EqualTo(game.Size.Pairs * 2));
            }
        }

        [Test]
        public void TheDealChangesFromGameToGame()
        {
            Assert.That(Enumerable.Range(0, 50).Select(seed => string.Join(",", Drawings(new MemoryGame(3, true, seed)))).Distinct().Count(), Is.EqualTo(50));
        }

        [Test]
        public void APairStaysAndTheLastOneWins()
        {
            MemoryGame game = new MemoryGame(1, true, 1);
            game.Touch(0);
            game.Touch(Partner(game, 0));
            Assert.That(game[0], Is.EqualTo(MemoryCard.Solved));
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Playing));
            Solve(game);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Won));
            Assert.That(game.Mistakes, Is.Zero);
            Assert.That(game.Result.won);
        }

        [Test]
        public void AThirdCardDuringTheComparisonDoesNothing()
        {
            MemoryGame game = new MemoryGame(2, true, 2);
            int other = Stranger(game, 0);
            game.Touch(0);
            game.Touch(other);
            int third = Enumerable.Range(0, game.Size.Cards).First(i => game[i] == MemoryCard.Down);
            Assert.That(game.Touch(third), Is.False);
            Assert.That(game[third], Is.EqualTo(MemoryCard.Down));
            game.Tick(MemoryLevels.LookOf(2) + Frame);
            Assert.That(game[0], Is.EqualTo(MemoryCard.Down));
            Assert.That(game[other], Is.EqualTo(MemoryCard.Down));
            Assert.That(game.Touch(third));
        }

        [Test]
        public void TouchingTheSameOrASolvedCardDoesNothing()
        {
            MemoryGame game = new MemoryGame(1, true, 3);
            game.Touch(0);
            Assert.That(game.Touch(0), Is.False);
            int partner = Partner(game, 0);
            game.Touch(partner);
            Assert.That(game.Touch(partner), Is.False);
            Assert.That(game.PairsFound, Is.EqualTo(1));
        }

        [Test]
        public void OnlyForgettingCountsAsAMistake()
        {
            MemoryGame game = new MemoryGame(3, true, 4);
            int other = Stranger(game, 0);
            game.Touch(0);
            game.Touch(other);
            Assert.That(game.Mistakes, Is.Zero, "nobody could know");
            game.Tick(1.0);

            // The partner of this card was seen a moment ago, and another one is chosen.
            game.Touch(Partner(game, 0));
            int wrong = Enumerable.Range(0, game.Size.Cards).First(i => i != other && game[i] == MemoryCard.Down && game.DrawingOf(i) != game.DrawingOf(0));
            game.Touch(wrong);
            Assert.That(game.Mistakes, Is.EqualTo(1));
        }

        [Test]
        public void TheClockWaitsForTheFirstCard()
        {
            MemoryGame game = new MemoryGame(6, true, 5);
            game.Tick(500.0);
            Assert.That(game.Elapsed, Is.Zero);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Playing));
            game.Touch(0);
            game.Tick(1.5);
            Assert.That(game.Elapsed, Is.EqualTo(1.5));
        }

        [Test]
        public void OnlyTimedGamesFromTheSixthLevelHaveALimit()
        {
            Assert.That(MemoryLevels.LimitOf(5, true), Is.Null);
            Assert.That(MemoryLevels.LimitOf(6, true), Is.EqualTo(42.0));
            Assert.That(MemoryLevels.LimitOf(6, false), Is.Null);
            Assert.That(MemoryLevels.LimitOf(9, true), Is.EqualTo(105.0));
            Assert.That(MemoryLevels.LimitOf(10, true), Is.LessThan(105.0));
            Assert.That(MemoryLevels.LimitOf(16, true), Is.EqualTo(60.0));
            Assert.That(MemoryLevels.LimitOf(17, true), Is.EqualTo(59.0));
            Assert.That(MemoryLevels.LimitOf(99, true), Is.EqualTo(36.0));
            Assert.That(MemoryLevels.SizeOf(5, true).Cards, Is.EqualTo(30));
            Assert.That(MemoryLevels.SizeOf(6, true).Cards, Is.EqualTo(12), "the clock is new, so the board is easier");
            Assert.That(MemoryLevels.SizeOf(99, true).Cards, Is.EqualTo(30));

            MemoryGame game = new MemoryGame(6, true, 6);
            game.Touch(0);
            game.Tick(43.0);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.TimeUp));
            Assert.That(game.Touch(1), Is.False);
            Assert.That(game.Result.won, Is.False);
        }

        [Test]
        public void NoLevelIsEasierThanTheOneBefore()
        {
            for (int level = 2; level <= 60; level++)
            {
                Assert.That(MemoryLevels.SizeOf(level, false).Cards, Is.GreaterThanOrEqualTo(MemoryLevels.SizeOf(level - 1, false).Cards), "level " + level);
                // With the clock the large board comes back in the ninth level, and from there it only gets shorter.
                if (level > 9 && level <= 40) Assert.That(MemoryLevels.LimitOf(level, true), Is.LessThan(MemoryLevels.LimitOf(level - 1, true)), "level " + level);
            }
        }

        [Test]
        public void EachLevelGivesALittleLessTimeToLearnTheCards()
        {
            for (int level = 2; level <= 40; level++)
            {
                Assert.That(MemoryLevels.LookOf(level), Is.LessThanOrEqualTo(MemoryLevels.LookOf(level - 1)));
                if (level <= 10) Assert.That(MemoryLevels.LookOf(level), Is.LessThan(MemoryLevels.LookOf(level - 1)));
            }
            Assert.That(MemoryLevels.LookOf(1), Is.EqualTo(1.0));
            Assert.That(MemoryLevels.LookOf(99), Is.EqualTo(0.55));
        }

        [Test]
        public void CardsOnlyChangePlacesFromTheTenthLevelAndMoreOftenLater()
        {
            Assert.That(MemoryLevels.MovesEvery(9), Is.Zero);
            Assert.That(MemoryLevels.MovesEvery(10), Is.EqualTo(4));
            Assert.That(MemoryLevels.MovesEvery(13), Is.EqualTo(3));
            Assert.That(MemoryLevels.MovesEvery(99), Is.EqualTo(2));
            MemoryGame early = new MemoryGame(9, false, 1);
            early.CardsMoved += (a, b) => Assert.Fail("not yet");
            for (int i = 0; i < 12; i++) Fail(early);
        }

        [Test]
        public void TwoCardsThatMoveAreFaceDownAndTheBoardStillHasItsPairs()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                MemoryGame game = new MemoryGame(MemoryLevels.FirstMovingLevel, false, seed);
                int[] before = Drawings(game);
                int moved = 0;
                game.CardsMoved += (a, b) =>
                {
                    moved++;
                    Assert.That((game[a], game[b]), Is.EqualTo((MemoryCard.Down, MemoryCard.Down)));
                    Assert.That((game.DrawingOf(a), game.DrawingOf(b)), Is.EqualTo((before[b], before[a])));
                    Assert.That(before[a], Is.Not.EqualTo(before[b]), "nobody would notice");
                };
                for (int i = 0; i < 4; i++) Fail(game);
                Assert.That(moved, Is.EqualTo(1));
                Assert.That(Drawings(game).GroupBy(d => d).All(g => g.Count() == 2));
                Solve(game);
                Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Won));
            }
        }

        [Test]
        public void TheLastPairNeverMoves()
        {
            MemoryGame game = new MemoryGame(99, false, 4);
            // Down to two pairs, which can still be mixed up, and then to one, which cannot be failed.
            while (game.PairsFound < game.Size.Pairs - 2) Match(game);
            for (int i = 0; i < 6; i++) Fail(game);
            Match(game);
            game.CardsMoved += (a, b) => Assert.Fail("there is nothing to mix up");
            Match(game);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Won));
        }

        /// <summary>Shows two different cards and waits until they are covered.</summary>
        private static void Fail(MemoryGame game)
        {
            int first = Enumerable.Range(0, game.Size.Cards).First(i => game[i] == MemoryCard.Down);
            game.Touch(first);
            game.Touch(Enumerable.Range(0, game.Size.Cards).First(i => game[i] == MemoryCard.Down && game.DrawingOf(i) != game.DrawingOf(first)));
            game.Tick(1.01);
        }

        private static void Match(MemoryGame game)
        {
            int first = Enumerable.Range(0, game.Size.Cards).First(i => game[i] == MemoryCard.Down);
            game.Touch(first);
            game.Touch(Partner(game, first));
        }

        [Test]
        public void RecordsAreKeptApartAndLostLevelsDoNotCount()
        {
            MemoryRecords records = new MemoryRecords();
            MemoryResult result = new MemoryResult { level = 2, timed = true, won = true, milliseconds = 30000, mistakes = 4 };
            Assert.That(records.Register(result), Is.EqualTo(MemoryRecordKind.Level));
            result.milliseconds = 25000;
            result.mistakes = 5;
            Assert.That(records.Register(result), Is.EqualTo(MemoryRecordKind.Time));
            Assert.That(records.timed.sizes[1].fewestMistakes, Is.EqualTo(4));
            Assert.That(records.timed.NextLevel, Is.EqualTo(3));
            Assert.That(records.relaxed.NextLevel, Is.EqualTo(1));

            result.level = 7;
            result.won = false;
            Assert.That(records.Register(result), Is.EqualTo(MemoryRecordKind.None));
            Assert.That(records.timed.highestLevel, Is.EqualTo(2));
        }

        [Test]
        public void AStreakCountsPairsInARowAndEndsWithAMistake()
        {
            MemoryGame game = new MemoryGame(MemoryLevels.FirstTimedLevel, false, 3);
            game.Touch(0);
            game.Touch(Partner(game, 0));
            Assert.That(game.Streak, Is.EqualTo(1));
            int first = Enumerable.Range(0, game.Size.Cards).First(i => game[i] == MemoryCard.Down);
            game.Touch(first);
            game.Touch(Partner(game, first));
            Assert.That(game.Streak, Is.EqualTo(2));
            int[] left = Enumerable.Range(0, game.Size.Cards).Where(i => game[i] == MemoryCard.Down).ToArray();
            game.Touch(left[0]);
            game.Touch(left.First(i => i != left[0] && game.DrawingOf(i) != game.DrawingOf(left[0])));
            Assert.That(game.Streak, Is.Zero);
        }

        [Test]
        public void MoreTimeKeepsTheBoardAsItWas()
        {
            MemoryGame game = new MemoryGame(MemoryLevels.FirstTimedLevel, true, 3);
            Assert.That(game.GoOn(), Is.False);
            game.Touch(0);
            game.Touch(Partner(game, 0));
            double limit = game.Limit.Value, more = game.MoreTime;
            int open = Enumerable.Range(0, game.Size.Cards).First(i => game[i] == MemoryCard.Down);
            game.Tick(limit - 0.1);
            game.Touch(open);
            game.Touch(Enumerable.Range(0, game.Size.Cards).First(i => game[i] == MemoryCard.Down && game.DrawingOf(i) != game.DrawingOf(open)));
            game.Tick(1);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.TimeUp));

            Assert.That(more, Is.GreaterThanOrEqualTo(MemoryGame.LeastMoreTime));
            Assert.That(game.GoOn(), Is.True);
            Assert.That((game.Phase, game.PairsFound, game.Limit.Value), Is.EqualTo((MemoryPhase.Comparing, 1, limit + more)));
            game.Tick(MemoryLevels.LookOf(MemoryLevels.FirstTimedLevel) + 0.1);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Playing));
            Assert.That(game[open], Is.EqualTo(MemoryCard.Down));
            Solve(game);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Won));
        }
    }
}
