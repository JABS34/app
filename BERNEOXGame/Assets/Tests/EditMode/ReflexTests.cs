using System;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Reflex.Tests
{
    public sealed class ReflexTests
    {
        private const double Frame = 1.0 / 60.0;
        private double now;

        [SetUp]
        public void SetUp() => now = 0.0;

        private void Advance(ReflexGame game, double seconds)
        {
            for (double end = now + seconds; now < end; now += Frame) game.Tick(now);
        }

        /// <summary>Runs until symbols are visible and returns the cell of the signal, or -1.</summary>
        private int NextWave(ReflexGame game)
        {
            while (game.Phase == ReflexPhase.Waiting) { now += Frame; game.Tick(now); }
            now += Frame;
            game.Tick(now);
            return SignalCell(game);
        }

        private static int SignalCell(ReflexGame game) => Array.FindIndex(Cells(game), s => s == ReflexSymbol.Signal);
        private static ReflexSymbol[] Cells(ReflexGame game) => Enumerable.Range(0, ReflexGame.CellCount).Select(i => game[i]).ToArray();

        private void Hit(ReflexGame game, int times, double reaction = 0.2)
        {
            for (int target = game.Hits + times; game.Hits < target;)
            {
                int cell = NextWave(game);
                if (cell >= 0) game.Touch(cell, now += reaction);
                else while (game.Phase == ReflexPhase.Showing) { now += Frame; game.Tick(now); }
            }
        }

        [Test]
        public void ReactionIsMeasuredFromTheFrameThatShowsTheSignal()
        {
            ReflexGame game = new ReflexGame(ReflexMode.Normal, 1);
            Hit(game, 1, 0.3);
            Assert.That(game.Result.averageReactionMs, Is.EqualTo(300));
        }

        [Test]
        public void TouchInTheFrameOfAppearanceIsNotAReaction()
        {
            ReflexGame game = new ReflexGame(ReflexMode.Normal, 1);
            while (game.Phase == ReflexPhase.Waiting) { now += Frame; game.Tick(now); }
            game.Touch(SignalCell(game), now);
            Assert.That(game.Hits, Is.Zero);
            Assert.That(game.Phase, Is.EqualTo(ReflexPhase.Showing));
        }

        [Test]
        public void ThreeLateSignalsEndTheGame()
        {
            ReflexGame game = new ReflexGame(ReflexMode.Normal, 2);
            Advance(game, 30.0);
            Assert.That(game.Phase, Is.EqualTo(ReflexPhase.Finished));
            Assert.That(game.Lives, Is.Zero);
            Assert.That(game.Mistakes, Is.EqualTo(ReflexGame.StartingLives));
            Assert.That(game.Score, Is.Zero);
        }

        [Test]
        public void TouchingAnotherSymbolCostsALifeAndTheStreak()
        {
            ReflexGame game = new ReflexGame(ReflexMode.Normal, 3);
            Hit(game, 5);
            int decoy;
            while (true)
            {
                int signal = NextWave(game);
                decoy = Array.FindIndex(Cells(game), s => s != ReflexSymbol.None && s != ReflexSymbol.Signal);
                if (decoy >= 0) break;
                game.Touch(signal, now + 0.2);
            }
            game.Touch(decoy, now + 0.2);
            Assert.That(game.Lives, Is.EqualTo(ReflexGame.StartingLives - 1));
            Assert.That(game.Streak, Is.Zero);
            Assert.That(game.BestStreak, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void EmptyCellsAndGroupsWithoutSignalAreFree()
        {
            ReflexGame game = new ReflexGame(ReflexMode.Normal, 4);
            Hit(game, 5);
            int passed = 0;
            game.WaveEnded += (outcome, _) => { if (outcome == ReflexOutcome.LetPass) passed++; };
            Hit(game, 40);
            Assert.That(passed, Is.GreaterThan(0));
            NextWave(game);
            game.Touch(Array.FindIndex(Cells(game), s => s == ReflexSymbol.None), now);
            Assert.That(game.Lives, Is.EqualTo(ReflexGame.StartingLives));
            Assert.That(game.Mistakes, Is.Zero);
        }

        [Test]
        public void SignalsGetShorterDownToALimitAndOnlyInNormalMode()
        {
            ReflexGame normal = new ReflexGame(ReflexMode.Normal, 5);
            Assert.That(normal.SignalSeconds, Is.EqualTo(ReflexGame.SlowestSignal));
            Hit(normal, 10);
            Assert.That(normal.SignalSeconds, Is.EqualTo(ReflexGame.SlowestSignal * ReflexGame.LevelFactor).Within(1e-9));
            Hit(normal, 140);
            Assert.That(normal.SignalSeconds, Is.EqualTo(ReflexGame.FastestSignal));

            ReflexGame calm = new ReflexGame(ReflexMode.Calm, 5);
            Hit(calm, 60);
            Assert.That(calm.SignalSeconds, Is.EqualTo(ReflexGame.CalmSignal));
        }

        [Test]
        public void TenInARowDoubleThePointsUntilAMistake()
        {
            ReflexGame game = new ReflexGame(ReflexMode.Calm, 6);
            Hit(game, 10, 0.9);
            Assert.That(game.Score, Is.EqualTo(10 * 150));
            Hit(game, 1, 0.9);
            Assert.That(game.LastPoints, Is.EqualTo(300));
            while (game.Lives == ReflexGame.StartingLives) { now += Frame; game.Tick(now); }
            Hit(game, 1, 0.9);
            Assert.That(game.LastPoints, Is.EqualTo(150));
        }

        [Test]
        public void NoOtherSymbolFollowsASignalInItsCellTooSoon()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                now = 0.0;
                ReflexGame game = new ReflexGame(ReflexMode.Normal, seed);
                double[] signalLeft = Enumerable.Repeat(-10.0, ReflexGame.CellCount).ToArray();
                double shortest = double.MaxValue;
                game.WaveShown += () =>
                {
                    for (int i = 0; i < ReflexGame.CellCount; i++)
                        if (game[i] != ReflexSymbol.None && game[i] != ReflexSymbol.Signal) shortest = Math.Min(shortest, now - signalLeft[i]);
                };
                game.WaveEnded += (outcome, cell) => { if (outcome == ReflexOutcome.Hit) signalLeft[cell] = now; };
                Hit(game, 80);
                Assert.That(shortest, Is.GreaterThanOrEqualTo(0.3));
            }
        }

        [Test]
        public void PausingEmptiesTheBoardWithoutPenalty()
        {
            ReflexGame game = new ReflexGame(ReflexMode.Normal, 7);
            NextWave(game);
            game.Suspend();
            Assert.That(Cells(game), Is.All.EqualTo(ReflexSymbol.None));
            now += 60.0;
            game.Tick(now);
            Assert.That(game.Phase, Is.EqualTo(ReflexPhase.Waiting));
            Advance(game, ReflexGame.StartDelay - 0.1);
            Assert.That(game.Phase, Is.EqualTo(ReflexPhase.Waiting));
            Advance(game, 0.2);
            Assert.That(game.Phase, Is.EqualTo(ReflexPhase.Showing));
            Assert.That(game.Lives, Is.EqualTo(ReflexGame.StartingLives));
        }

        [Test]
        public void RecordsAreKeptApartAndAveragesNeedEnoughHits()
        {
            ReflexRecords records = new ReflexRecords();
            ReflexResult lucky = new ReflexResult { mode = ReflexMode.Normal, score = 380, hits = 2, mistakes = 0, bestStreak = 2, averageReactionMs = 90 };
            Assert.That(records.Register(lucky), Is.EqualTo(ReflexRecordKind.None));
            Assert.That(records.normal.bestReactionMs, Is.Zero);
            Assert.That(records.normal.bestAccuracy, Is.Zero);

            ReflexResult solid = new ReflexResult { mode = ReflexMode.Normal, score = 5000, hits = 27, mistakes = 3, bestStreak = 15, averageReactionMs = 420 };
            Assert.That(solid.Accuracy, Is.EqualTo(90));
            Assert.That(records.Register(solid), Is.EqualTo(ReflexRecordKind.Score | ReflexRecordKind.Streak));
            solid.averageReactionMs = 400;
            Assert.That(records.Register(solid), Is.EqualTo(ReflexRecordKind.Reaction));
            Assert.That(records.normal.gamesPlayed, Is.EqualTo(3));
            Assert.That(records.calm.gamesPlayed, Is.Zero);
        }
    }
}
