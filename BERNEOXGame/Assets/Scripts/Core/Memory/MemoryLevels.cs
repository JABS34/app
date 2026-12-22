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
        /// <summary>Different drawings needed for the largest board.</summary>
        public const int Drawings = 15;

        private const double SecondsPerPair = 7.0;
        private const double ShortestLimit = 60.0;
        private const double LevelFactor = 0.92;
        // The timed levels start again from an easier board, so that the clock is the only novelty.
        private const int EasiestTimedSize = 1;

        public static readonly MemorySize[] Sizes =
        {
            new MemorySize(2, 3), new MemorySize(3, 4), new MemorySize(4, 4), new MemorySize(4, 5), new MemorySize(5, 6)
        };

        public static int SizeIndex(int level) => level < FirstTimedLevel
            ? level - 1
            : Math.Min(Sizes.Length - 1, EasiestTimedSize + level - FirstTimedLevel);

        public static MemorySize SizeOf(int level) => Sizes[SizeIndex(level)];

        /// <summary>Seconds allowed, or null when the level has no limit.</summary>
        public static double? LimitOf(int level, bool timed)
        {
            if (!timed || level < FirstTimedLevel) return null;
            double limit = SizeOf(level).Pairs * SecondsPerPair;
            int lastNewSize = FirstTimedLevel + Sizes.Length - 1 - EasiestTimedSize;
            return level <= lastNewSize ? limit : Math.Max(ShortestLimit, limit * Math.Pow(LevelFactor, level - lastNewSize));
        }
    }
}
