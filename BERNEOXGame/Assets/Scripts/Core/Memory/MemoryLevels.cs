using System;

namespace Berneox.Memory
{
    /// <summary>Board of a level, in cards.</summary>
    public readonly struct MemorySize
    {
        public readonly int Columns;
        public readonly int Rows;

        public MemorySize(int columns, int rows)
        {
            Columns = columns;
            Rows = rows;
        }

        public int Cards => Columns * Rows;
        public int Pairs => Cards / 2;
        public override string ToString() => Columns + " × " + Rows;
    }

    /// <summary>Which board each level uses and how long it allows. The figures are provisional.</summary>
    public static class MemoryLevels
    {
        public const int FirstTimedLevel = 6;
        /// <summary>The drawing of the jokers. Below it are those of the fifteen pairs that the largest board needs.</summary>
        public const int Joker = 15;
        public const int Drawings = Joker + 1;

        private const double SecondsPerPair = 7.0;
        // It falls quickly to a minute and from there little by little, so that there is always a harder level.
        private const double Minute = 60.0;
        private const double ShortestLimit = 36.0;
        private const double LevelFactor = 0.92;
        private const double SecondsPerLevel = 1.0;
        // The timed levels start again from an easier board, so that the clock is the only novelty.
        private const int EasiestTimedSize = 1;

        /// <summary>From here on two cards change places now and then, in sight of everybody.</summary>
        public const int FirstMovingLevel = 10;
        private const int SlowestMoves = 4, FastestMoves = 2, LevelsPerMove = 3;
        private const double LongestLook = 1.0, ShortestLook = 0.55, LookStep = 0.05;

        /// <summary>From here on, one level of each four has two jokers.</summary>
        public const int FirstJokerLevel = 8;
        private const int LevelsPerJoker = 4;

        public static readonly MemorySize[] Sizes =
        {
            new MemorySize(2, 3), new MemorySize(3, 4), new MemorySize(4, 4), new MemorySize(4, 5), new MemorySize(5, 6)
        };

        /// <summary>Without a clock there is nothing new in the sixth level, so the board stays as large as it was.</summary>
        public static int SizeIndex(int level, bool timed) => level < FirstTimedLevel || !timed
            ? Math.Min(Sizes.Length, level) - 1
            : Math.Min(Sizes.Length - 1, EasiestTimedSize + level - FirstTimedLevel);

        public static MemorySize SizeOf(int level, bool timed) => Sizes[SizeIndex(level, timed)];

        /// <summary>Seconds that two different cards stay face up. Each level there is a little less to learn them.</summary>
        public static double LookOf(int level) => Math.Max(ShortestLook, LongestLook - LookStep * (level - 1));

        /// <summary>After how many failed pairs two cards change places, or 0 when they never do.</summary>
        public static int MovesEvery(int level) =>
            level < FirstMovingLevel ? 0 : Math.Max(FastestMoves, SlowestMoves - (level - FirstMovingLevel) / LevelsPerMove);

        /// <summary>
        /// A joker joins any card with its partner. They take the place of one pair, in levels that are always the
        /// same ones, so that whoever plays knows when they come.
        /// </summary>
        public static bool HasJokers(int level) => level >= FirstJokerLevel && level % LevelsPerJoker == 0;

        /// <summary>Seconds allowed, or null when the level has no limit.</summary>
        public static double? LimitOf(int level, bool timed)
        {
            if (!timed || level < FirstTimedLevel) return null;
            double limit = SizeOf(level, true).Pairs * SecondsPerPair;
            int lastNewSize = FirstTimedLevel + Sizes.Length - 1 - EasiestTimedSize;
            if (level <= lastNewSize) return limit;
            int toAMinute = (int)Math.Ceiling(Math.Log(Minute / limit) / Math.Log(LevelFactor)), more = level - lastNewSize;
            return more < toAMinute ? limit * Math.Pow(LevelFactor, more) : Math.Max(ShortestLimit, Minute - SecondsPerLevel * (more - toAMinute));
        }
    }
}
