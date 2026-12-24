using System;
using System.Collections.Generic;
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

        // ---- Powers ----------------------------------------------------------------------

        private const int Timed = MemoryLevels.FirstTimedLevel, Large = 9;

        private static MemoryPouch Full()
        {
            MemoryPouch pouch = new MemoryPouch();
            foreach (MemoryPower power in Enum.GetValues(typeof(MemoryPower))) pouch.Add(power);
            return pouch;
        }

        private static int[] Those(MemoryGame game, MemoryCard state) => Enumerable.Range(0, game.Size.Cards).Where(i => game[i] == state).ToArray();

        [Test]
        public void EachPowerHasItsNumberOfPairsInARow()
        {
            MemoryGame game = new MemoryGame(Timed, true, 1);
            var won = new List<(int, MemoryPower)>();
            game.PowerWon += power => won.Add((game.Streak, power));
            Match(game);
            Assert.That(won, Is.Empty);
            Match(game); Match(game); Match(game);
            Assert.That(won, Is.EqualTo(new[] { (2, MemoryPower.Eye), (3, MemoryPower.Bolt), (4, MemoryPower.Clock) }));
            Assert.That(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }.Select(streak => MemoryPowers.WonBy(streak, true)),
                Is.EqualTo(new MemoryPower?[] { null, MemoryPower.Eye, MemoryPower.Bolt, MemoryPower.Clock, null, MemoryPower.Eye, MemoryPower.Bolt, MemoryPower.Clock }), "the way begins again");
            Assert.That(new[] { 1, 2, 3, 4, 5, 6 }.Select(streak => MemoryPowers.WonBy(streak, false)),
                Is.EqualTo(new MemoryPower?[] { null, MemoryPower.Eye, MemoryPower.Bolt, null, MemoryPower.Eye, MemoryPower.Bolt }), "more time is of no use without a limit");
            Assert.That(MemoryPowers.WonBy(0, true), Is.Null);
        }

        [Test]
        public void AMistakeBeginsTheWayAgain()
        {
            MemoryGame game = new MemoryGame(Timed, true, 2);
            Match(game);
            Fail(game);
            Match(game);
            Assert.That(game.Has(MemoryPower.Eye), Is.False);
            Match(game);
            Assert.That(game.Has(MemoryPower.Eye));
        }

        [Test]
        public void OnlyOneOfEachIsKeptAndItGoesToTheNextLevel()
        {
            MemoryPouch pouch = new MemoryPouch();
            MemoryGame game = new MemoryGame(Large, true, 3, pouch);
            int won = 0;
            game.PowerWon += _ => won++;
            Solve(game);
            Assert.That((won, pouch.held.Sum(), pouch.held.Max()), Is.EqualTo((3, 3, 1)), "fifteen pairs in a row, and still one of each");
            game = new MemoryGame(Timed, true, 4, pouch);
            Assert.That(game.Has(MemoryPower.Eye) && game.Has(MemoryPower.Bolt) && game.Has(MemoryPower.Clock));
            Match(game);
            Assert.That(game.Use(MemoryPower.Clock));
            Assert.That(game.Has(MemoryPower.Clock), Is.False);
            Assert.That(game.Use(MemoryPower.Clock), Is.False, "it is spent");
            Match(game); Match(game); Match(game);
            Assert.That(game.Has(MemoryPower.Clock), "and it can be won again");
        }

        [Test]
        public void TheEyeShowsWhatIsLeftWhileTheClockWaits()
        {
            MemoryGame game = new MemoryGame(Timed, true, 5, Full());
            Match(game);
            int open = Those(game, MemoryCard.Down)[0];
            game.Touch(open);
            game.Tick(1);
            int[] solved = Those(game, MemoryCard.Solved);
            Assert.That(game.Use(MemoryPower.Eye));
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Peeking));
            Assert.That(Those(game, MemoryCard.Down), Is.Empty);
            Assert.That(Those(game, MemoryCard.Solved), Is.EqualTo(solved));
            Assert.That(game.Touch(Those(game, MemoryCard.Up)[1]), Is.False);
            game.Tick(MemoryPowers.EyeSeconds(Timed) - Frame);
            Assert.That((game.Phase, game.Elapsed), Is.EqualTo((MemoryPhase.Peeking, 1.0)));
            game.Tick(2 * Frame);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Playing));
            Assert.That(Those(game, MemoryCard.Up), Is.EqualTo(new[] { open }), "the card that was turned stays turned");
            Assert.That(Those(game, MemoryCard.Solved), Is.EqualTo(solved));
            game.Touch(Stranger(game, open, MemoryCard.Down));
            Assert.That(game.Mistakes, Is.Zero, "what is only seen with the eye can be forgotten");
        }

        private static int Stranger(MemoryGame game, int card, MemoryCard state) => Those(game, state).First(i => game.DrawingOf(i) != game.DrawingOf(card));

        [Test]
        public void LookingBeforeTheFirstCardIsAlreadyPlaying()
        {
            MemoryGame game = new MemoryGame(Timed, true, 6, Full());
            game.Use(MemoryPower.Eye);
            game.Tick(MemoryPowers.EyeSeconds(Timed) + Frame);
            game.Tick(3);
            Assert.That(game.Elapsed, Is.EqualTo(3), "nobody studies the board with the clock stopped");
        }

        [Test]
        public void TheEyeStaysOpenALittleLessInEachLevel()
        {
            for (int level = 2; level <= 40; level++) Assert.That(MemoryPowers.EyeSeconds(level), Is.LessThanOrEqualTo(MemoryPowers.EyeSeconds(level - 1)));
            for (int level = 1; level <= 99; level++) Assert.That(MemoryPowers.EyeSeconds(level), Is.InRange(0.85, 1.5));
        }

        [Test]
        public void TheBoltBringsThePartnerOfTheCardThatIsTurned()
        {
            MemoryGame game = new MemoryGame(Timed, true, 7, Full());
            Match(game);
            int open = Those(game, MemoryCard.Down)[0], partner = Partner(game, open);
            game.Touch(open);
            (int, int) struck = default;
            game.Struck += (a, b) => struck = (a, b);
            Assert.That(game.Use(MemoryPower.Bolt));
            Assert.That(struck, Is.EqualTo((open, partner)));
            Assert.That((game[open], game[partner], game.PairsFound), Is.EqualTo((MemoryCard.Solved, MemoryCard.Solved, 2)));
            Assert.That((game.Streak, game.Mistakes, game.PowersUsed), Is.EqualTo((1, 0, 1)), "the streak neither grows nor ends");
            Match(game);
            Assert.That(game.Streak, Is.EqualTo(2));
        }

        [Test]
        public void TheBoltLooksForWhatThePlayerHasNotSeen()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                MemoryGame game = new MemoryGame(3, true, seed, Full());
                // Six cards of three pairs have been seen.
                for (int i = 0; i < 3; i++) Fail(game, i);
                int[] before = Those(game, MemoryCard.Down);
                var seen = new HashSet<int>(shown);
                int a = -1, b = -1;
                game.Struck += (one, other) => (a, b) = (one, other);
                Assert.That(game.Use(MemoryPower.Bolt));
                Assert.That(before, Does.Contain(a).And.Contain(b));
                Assert.That(game.DrawingOf(a), Is.EqualTo(game.DrawingOf(b)));
                int Known(int card) => (seen.Contains(card) ? 1 : 0) + (seen.Contains(Partner(game, card)) ? 1 : 0);
                Assert.That(Known(a), Is.EqualTo(before.Min(Known)), "seed " + seed);
            }
        }

        private static readonly List<int> shown = new List<int>();

        /// <summary>Two different cards that nobody had touched yet, and which ones were touched so far.</summary>
        private static void Fail(MemoryGame game, int turn)
        {
            if (turn == 0) shown.Clear();
            int first = Those(game, MemoryCard.Down).First(i => !shown.Contains(i));
            int second = Those(game, MemoryCard.Down).First(i => !shown.Contains(i) && game.DrawingOf(i) != game.DrawingOf(first));
            game.Touch(first);
            game.Touch(second);
            game.Tick(1.01);
            shown.Add(first);
            shown.Add(second);
        }

        [Test]
        public void TheSameSeedStrikesTheSamePair()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var struck = new List<(int, int)>();
                for (int time = 0; time < 2; time++)
                {
                    MemoryGame game = new MemoryGame(Large, true, seed, Full());
                    game.Struck += (a, b) => struck.Add((a, b));
                    game.Use(MemoryPower.Bolt);
                }
                Assert.That(struck[1], Is.EqualTo(struck[0]));
            }
        }

        [Test]
        public void APowerWaitsForTheCardsThatAreBeingCompared()
        {
            foreach (MemoryPower power in new[] { MemoryPower.Eye, MemoryPower.Bolt })
            {
                MemoryPouch pouch = Full();
                MemoryGame game = new MemoryGame(3, true, 8, pouch);
                int first = 0, other = Stranger(game, 0);
                game.Touch(first);
                game.Touch(other);
                Assert.That(game.Use(power), "it is asked for");
                Assert.That((game.Phase, game.Waiting, pouch.Has(power), game.PowersUsed), Is.EqualTo((MemoryPhase.Comparing, (MemoryPower?)power, true, 0)), "and not spent yet");
                Assert.That((game[first], game[other], Those(game, MemoryCard.Down).Length), Is.EqualTo((MemoryCard.Up, MemoryCard.Up, game.Size.Cards - 2)));
                game.Tick(MemoryLevels.LookOf(3) + Frame);
                Assert.That((game.Waiting, pouch.Has(power), game.PowersUsed), Is.EqualTo(((MemoryPower?)null, false, 1)));
                Assert.That(game.Phase, Is.EqualTo(power == MemoryPower.Eye ? MemoryPhase.Peeking : MemoryPhase.Playing));
            }
        }

        [Test]
        public void APowerThatWaitedForTheEndIsNotSpent()
        {
            MemoryPouch pouch = Full();
            pouch.Take(MemoryPower.Clock);
            MemoryGame game = new MemoryGame(Timed, true, 9, pouch);
            Match(game);
            game.Tick(game.Limit.Value - 0.1);
            int open = Those(game, MemoryCard.Down)[0];
            game.Touch(open);
            game.Touch(Stranger(game, open, MemoryCard.Down));
            game.Use(MemoryPower.Bolt);
            game.Tick(0.2);
            Assert.That((game.Phase, game.Waiting, pouch.Has(MemoryPower.Bolt)), Is.EqualTo((MemoryPhase.TimeUp, (MemoryPower?)null, true)));
            Assert.That(game.Use(MemoryPower.Bolt) || game.Use(MemoryPower.Eye) || game.Use(MemoryPower.Clock), Is.False, "the level is over");
            game.GoOn();
            game.Tick(1);
            Assert.That(game.PairsFound, Is.EqualTo(1));
            Assert.That(game.Use(MemoryPower.Bolt), "and it still works afterwards");
        }

        [Test]
        public void TheClockGivesTenSecondsWhereThereIsALimit()
        {
            MemoryPouch pouch = Full();
            MemoryGame calm = new MemoryGame(Large, false, 10, pouch);
            Assert.That(calm.Use(MemoryPower.Clock), Is.False);
            Assert.That(pouch.Has(MemoryPower.Clock), "it is kept for another level");

            MemoryGame game = new MemoryGame(Timed, true, 10, pouch);
            double limit = game.Limit.Value;
            game.Touch(0);
            game.Touch(Stranger(game, 0));
            Assert.That(game.Use(MemoryPower.Clock));
            Assert.That((game.Limit.Value, game.Phase), Is.EqualTo((limit + 10.0, MemoryPhase.Comparing)), "it does not have to wait");
            game.Tick(limit + 1);
            Assert.That(game.IsOver, Is.False);
            game.Tick(9);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.TimeUp));
        }

        [Test]
        public void NobodyRunsOutOfTimeWithTheClockInHand()
        {
            MemoryPouch pouch = Full();
            MemoryGame game = new MemoryGame(Timed, true, 14, pouch);
            double limit = game.Limit.Value;
            game.Touch(0);
            game.Tick(limit - 0.5);
            game.Tick(1);
            Assert.That((game.Phase, game.Limit.Value, game.Elapsed), Is.EqualTo((MemoryPhase.Playing, limit + 10, limit + 0.5)), "it goes off by itself");
            Assert.That((pouch.Has(MemoryPower.Clock), game.PowersUsed), Is.EqualTo((false, 1)));
            game.Tick(10);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.TimeUp));

            game = new MemoryGame(Timed, true, 14, Full());
            game.Touch(0);
            game.Tick(limit + 60);
            Assert.That((game.Phase, game.Elapsed), Is.EqualTo((MemoryPhase.TimeUp, limit + 10)), "but ten seconds are ten seconds");
        }

        [Test]
        public void TheLastPairCanBeSolvedWithTheBolt()
        {
            MemoryGame game = new MemoryGame(1, true, 11, Full());
            Match(game); Match(game);
            game.Use(MemoryPower.Bolt);
            Assert.That(game.Phase, Is.EqualTo(MemoryPhase.Won));
            Assert.That(game.Result.powers, Is.EqualTo(1));
        }

        // ---- Jokers ----------------------------------------------------------------------

        [Test]
        public void JokersComeInLevelsThatAreAlwaysTheSame()
        {
            Assert.That(Enumerable.Range(1, 24).Where(MemoryLevels.HasJokers), Is.EqualTo(new[] { 8, 12, 16, 20, 24 }));
            for (int level = 1; level <= 24; level++)
            for (int seed = 0; seed < 10; seed++)
            {
                MemoryGame game = new MemoryGame(level, true, seed);
                Assert.That(Enumerable.Range(0, game.Size.Cards).Count(game.IsJoker), Is.EqualTo(MemoryLevels.HasJokers(level) ? 2 : 0));
            }
        }

        [Test]
        public void AJokerJoinsAnyCardWithItsPartner()
        {
            foreach (bool jokerFirst in new[] { true, false })
            {
                MemoryGame game = new MemoryGame(MemoryLevels.FirstJokerLevel, true, 12);
                int joker = Enumerable.Range(0, game.Size.Cards).First(game.IsJoker), card = Enumerable.Range(0, game.Size.Cards).First(i => !game.IsJoker(i)), partner = Partner(game, card);
                (int, int, int) joined = default;
                game.JokerJoined += (a, b, c) => joined = (a, b, c);
                game.Touch(jokerFirst ? joker : card);
                game.Touch(jokerFirst ? card : joker);
                Assert.That(joined, Is.EqualTo((joker, card, partner)));
                Assert.That(Those(game, MemoryCard.Solved), Is.EquivalentTo(new[] { joker, card, partner }));
                Assert.That((game.Phase, game.PairsFound, game.Streak, game.Mistakes), Is.EqualTo((MemoryPhase.Playing, 1, 1, 0)));
            }
        }

        [Test]
        public void TwoJokersAreAlsoAPairAndOneAloneIsNeverLeft()
        {
            MemoryGame game = new MemoryGame(MemoryLevels.FirstJokerLevel, true, 13);
            int[] jokers = Enumerable.Range(0, game.Size.Cards).Where(game.IsJoker).ToArray();
            game.Touch(jokers[0]);
            game.Touch(jokers[1]);
            Assert.That(game.PairsFound, Is.EqualTo(1));
            Solve(game);
            Assert.That((game.Phase, game.PairsFound), Is.EqualTo((MemoryPhase.Won, game.Size.Pairs)));

            game = new MemoryGame(MemoryLevels.FirstJokerLevel, true, 13, Full());
            game.Touch(jokers[0]);
            game.Touch(Enumerable.Range(0, game.Size.Cards).First(i => !game.IsJoker(i)));
            for (int card = 0; card < game.Size.Cards; card++)
                if (game[card] == MemoryCard.Down && !game.IsJoker(card) && game.PairsFound < game.Size.Pairs - 2) { game.Touch(card); game.Touch(Partner(game, card)); }
            // The other joker is turned, and the bolt takes the last pair that it could have joined.
            game.Touch(jokers[1]);
            Assert.That(game.Use(MemoryPower.Bolt));
            Assert.That((game.Phase, game.PairsFound), Is.EqualTo((MemoryPhase.Won, game.Size.Pairs)), "the joker does not stay alone");
        }

        // ---- Whatever anybody does ---------------------------------------------------------

        [Test]
        public void NoWayOfPlayingBreaksTheBoardNorLeavesItWithoutAnEnd()
        {
            for (int seed = 0; seed < 600; seed++)
            {
                Random random = new Random(seed);
                MemoryPouch pouch = seed % 2 == 0 ? Full() : new MemoryPouch();
                MemoryGame game = new MemoryGame(1 + seed % 24, seed % 3 > 0, seed, pouch);
                int cards = game.Size.Cards;
                var solved = new HashSet<int>();
                int before = pouch.held.Sum();
                game.PowerWon += _ => before++;
                game.PowerUsed += _ =>
                {
                    before--;
                    Assert.That(game.Phase == MemoryPhase.Playing || game.Limit.HasValue, "seed " + seed);
                };
                game.Struck += (a, b) => Assert.That(solved.Contains(a) || solved.Contains(b), Is.False, "the bolt fell on a solved card, seed " + seed);
                for (int step = 0; step < 6000 && game.Phase != MemoryPhase.Won; step++)
                {
                    foreach (int card in Those(game, MemoryCard.Solved)) solved.Add(card);
                    int dice = random.Next(20);
                    if (dice < 11) game.Touch(random.Next(cards));
                    else if (dice < 14 && Those(game, MemoryCard.Up).Length == 1) game.Touch(Partner(game, Those(game, MemoryCard.Up)[0]));
                    else if (dice == 14 && random.Next(6) == 0) game.Use((MemoryPower)random.Next(MemoryPowers.Count));
                    else game.Tick(random.NextDouble() * 0.6);
                    if (game.Phase == MemoryPhase.TimeUp) Assert.That(game.GoOn());
                    Assert.That(solved.All(card => game[card] == MemoryCard.Solved), "a solved card came back, seed " + seed);
                    Assert.That(pouch.held.Sum(), Is.EqualTo(before));
                    Assert.That(pouch.held.All(held => held >= 0 && held <= MemoryPouch.Most));
                    int up = Those(game, MemoryCard.Up).Length;
                    if (game.Phase != MemoryPhase.Peeking) Assert.That(up, Is.LessThanOrEqualTo(game.Phase == MemoryPhase.Comparing ? 2 : 1), "seed " + seed);
                }
                Assert.That((game.Phase, game.PairsFound), Is.EqualTo((MemoryPhase.Won, game.Size.Pairs)), "seed " + seed);
            }
        }

        // ---- What is kept ----------------------------------------------------------------

        [Test]
        public void EachPowerHasItsPriceInTheRecordsAndTheLevelCountsAllTheSame()
        {
            MemoryRecords records = new MemoryRecords();
            MemoryResult clean = new MemoryResult { level = 3, timed = true, won = true, milliseconds = 40000, mistakes = 2 };
            records.Register(clean);
            MemoryResult helped = new MemoryResult { level = 4, timed = true, won = true, milliseconds = 31000, mistakes = 0, powers = 1 };
            Assert.That((helped.RecordMilliseconds, helped.RecordMistakes), Is.EqualTo((41000, 1)));
            Assert.That(records.Register(helped), Is.EqualTo(MemoryRecordKind.Level), "the first one on its board only sets what there is to beat");
            helped.level = 3;
            Assert.That(records.Register(helped), Is.EqualTo(MemoryRecordKind.Mistakes));
            Assert.That(records.timed.sizes[2].bestMilliseconds, Is.EqualTo(40000));
            Assert.That(records.timed.sizes[2].fewestMistakes, Is.EqualTo(1), "with help nobody has solved it without a mistake");
            helped.milliseconds = 29999;
            Assert.That(records.Register(helped), Is.EqualTo(MemoryRecordKind.Time), "being much better is still a record");
        }

        [Test]
        public void WhatIsKeptIsCheckedAndOldRecordsStillServe()
        {
            MemoryRecords old = new MemoryRecords { pouch = null };
            old.timed.highestLevel = 12;
            old.Check();
            Assert.That((old.timed.NextLevel, old.pouch.held.Sum()), Is.EqualTo((13, 0)));

            MemoryRecords edited = new MemoryRecords { pouch = new MemoryPouch { held = new[] { 900, -4 }, told = new[] { 7, 7, 7, 7, 7, 7 } } };
            edited.Check();
            Assert.That(edited.pouch.held, Is.EqualTo(new[] { 1, 0, 0 }));
            Assert.That(edited.pouch.told, Is.EqualTo(new[] { 1, 1, 1, 1 }));
            edited.pouch = new MemoryPouch { held = null, told = null };
            edited.Check();
            Assert.That(edited.pouch.Add(MemoryPower.Clock));
        }

        [Test]
        public void EachPowerIsExplainedOnce()
        {
            MemoryPouch pouch = new MemoryPouch();
            Assert.That(pouch.TellOf(MemoryPower.Bolt));
            Assert.That(pouch.TellOf(MemoryPower.Bolt), Is.False);
            Assert.That(pouch.TellOf(MemoryPower.Eye) && pouch.TellOfRecords());
            Assert.That(pouch.TellOfRecords(), Is.False);
        }
    }
}
