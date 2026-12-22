using System;

namespace Berneox.Reflex
{
    public enum ReflexMode
    {
        /// <summary>The signal lasts less as the hits add up.</summary>
        Normal,
        /// <summary>Longer signals that never speed up.</summary>
        Calm
    }

    public enum ReflexPhase
    {
        Waiting,
        Showing,
        Finished
    }

    /// <summary>What a cell shows. Only the signal must be touched.</summary>
    public enum ReflexSymbol
    {
        None,
        Signal,
        Triangle,
        Cross,
        Square
    }

    public enum ReflexOutcome
    {
        Hit,
        WrongSymbol,
        TooLate,
        LetPass
    }

    /// <summary>
    /// Rules of Reflex: a 3 x 3 board where the signal is touched and the other symbols are let pass.
    /// Every time is in seconds and comes from the caller, so the rules can be tested without a clock.
    /// </summary>
    public sealed class ReflexGame
    {
        public const int CellCount = 9;
        public const int StartingLives = 3;
        public const int HitsPerLevel = 10;
        public const int DoublingStreak = 10;
        public const double SlowestSignal = 1.2;
        public const double FastestSignal = 0.45;
        public const double CalmSignal = 1.8;
        public const double LevelFactor = 0.92;
        /// <summary>Shortest pause between two groups of symbols, so a late finger never lands on a new one.</summary>
        public const double ShortestGap = 0.45;
        public const double LongestGap = 0.9;
        public const double StartDelay = 1.2;

        private const int PlainWaves = 5;
        private const int MaximumCompanions = 3;
        private const double EmptyWaveChance = 0.22;
        private const int PointsPerHit = 100;
        private const int SpeedPoints = 100;

        private readonly ReflexSymbol[] cells = new ReflexSymbol[CellCount];
        private readonly Random random;
        private double nextWaveAt = double.NaN;
        private double drawnAt = double.NaN;
        private double reactionSum;
        private int waves;
        private int lastSignalCell = -1;
        private bool lastWaveHadNoSignal;

        public ReflexGame(ReflexMode mode, int seed)
        {
            Mode = mode;
            random = new Random(seed);
        }

        public ReflexMode Mode { get; }
        public ReflexPhase Phase { get; private set; } = ReflexPhase.Waiting;
        public int Lives { get; private set; } = StartingLives;
        public int Score { get; private set; }
        public int Hits { get; private set; }
        public int Mistakes { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        /// <summary>Points of the last hit, to show them on its cell.</summary>
        public int LastPoints { get; private set; }
        public int Level => Hits / HitsPerLevel;
        public bool IsDoubling => Streak >= DoublingStreak;

        /// <summary>How long the symbols on screen last.</summary>
        public double SignalSeconds => Mode == ReflexMode.Calm
            ? CalmSignal
            : Math.Max(FastestSignal, SlowestSignal * Math.Pow(LevelFactor, Level));

        public ReflexSymbol this[int cell] => cells[cell];

        /// <summary>Raised when new symbols are on the board.</summary>
        public event Action WaveShown;
        /// <summary>Raised when a group ends, with the cell that decided it or -1.</summary>
        public event Action<ReflexOutcome, int> WaveEnded;

        public ReflexResult Result => new ReflexResult
        {
            mode = Mode,
            score = Score,
            hits = Hits,
            mistakes = Mistakes,
            bestStreak = BestStreak,
            averageReactionMs = Hits == 0 ? 0 : (int)Math.Round(1000.0 * reactionSum / Hits)
        };

        /// <summary>Call once per frame, before drawing.</summary>
        public void Tick(double now)
        {
            if (Phase == ReflexPhase.Waiting)
            {
                if (double.IsNaN(nextWaveAt)) nextWaveAt = now + StartDelay;
                if (now >= nextWaveAt) ShowWave();
                return;
            }
            if (Phase != ReflexPhase.Showing) return;
            // The first frame after showing the symbols is the first moment they can be seen.
            if (double.IsNaN(drawnAt)) { drawnAt = now; return; }
            if (now - drawnAt < SignalSeconds) return;
            int missed = Array.IndexOf(cells, ReflexSymbol.Signal);
            if (missed >= 0) Fail(ReflexOutcome.TooLate, missed, now);
            else End(ReflexOutcome.LetPass, -1, now);
        }

        /// <summary>A finger touched a cell. Empty cells and touches between groups have no effect.</summary>
        public void Touch(int cell, double now)
        {
            if (Phase != ReflexPhase.Showing || double.IsNaN(drawnAt) || cells[cell] == ReflexSymbol.None) return;
            if (cells[cell] != ReflexSymbol.Signal)
            {
                Fail(ReflexOutcome.WrongSymbol, cell, now);
                return;
            }
            double reaction = Math.Max(0.0, now - drawnAt);
            double speed = Math.Max(0.0, 1.0 - reaction / SignalSeconds);
            LastPoints = (PointsPerHit + (int)Math.Round(SpeedPoints * speed)) * (IsDoubling ? 2 : 1);
            Score += LastPoints;
            reactionSum += reaction;
            Streak++;
            BestStreak = Math.Max(BestStreak, Streak);
            Hits++;
            End(ReflexOutcome.Hit, cell, now);
        }

        /// <summary>Clears the board for a pause. The interrupted group does not count.</summary>
        public void Suspend()
        {
            if (Phase == ReflexPhase.Finished) return;
            Array.Clear(cells, 0, cells.Length);
            Phase = ReflexPhase.Waiting;
            // The next tick, once the pause is over, starts the count again.
            nextWaveAt = double.NaN;
        }

        private void Fail(ReflexOutcome outcome, int cell, double now)
        {
            Mistakes++;
            Streak = 0;
            Lives--;
            End(outcome, cell, now);
        }

        private void End(ReflexOutcome outcome, int cell, double now)
        {
            Array.Clear(cells, 0, cells.Length);
            Phase = Lives > 0 ? ReflexPhase.Waiting : ReflexPhase.Finished;
            nextWaveAt = now + ShortestGap + (LongestGap - ShortestGap) * random.NextDouble();
            WaveEnded?.Invoke(outcome, cell);
        }

        private void ShowWave()
        {
            bool plain = waves < PlainWaves;
            // Two groups in a row without a signal would only make the player wait.
            bool withoutSignal = !plain && !lastWaveHadNoSignal && random.NextDouble() < EmptyWaveChance;
            int companions = plain ? 0 : random.Next(0, Math.Min(MaximumCompanions, 1 + Level / 3) + 1);
            if (withoutSignal) companions = Math.Max(1, companions);
            else
            {
                int cell;
                do cell = random.Next(CellCount); while (cell == lastSignalCell);
                cells[cell] = ReflexSymbol.Signal;
                lastSignalCell = cell;
            }
            for (int i = 0; i < companions; i++)
            {
                int cell;
                do cell = random.Next(CellCount); while (cells[cell] != ReflexSymbol.None);
                cells[cell] = (ReflexSymbol)random.Next((int)ReflexSymbol.Triangle, (int)ReflexSymbol.Square + 1);
            }
            lastWaveHadNoSignal = withoutSignal;
            waves++;
            drawnAt = double.NaN;
            Phase = ReflexPhase.Showing;
            WaveShown?.Invoke();
        }
    }
}
