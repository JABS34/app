using System;
using Berneox.Device;

namespace Berneox.Memory
{
    /// <summary>What pairs in a row give, from the easiest to win to the hardest.</summary>
    public enum MemoryPower
    {
        /// <summary>Every card that is left shows its face for a moment, and meanwhile the clock waits.</summary>
        Eye,
        /// <summary>Solves the pair of the card that is turned, or else the one that the player knows least.</summary>
        Bolt,
        /// <summary>More time. Only where there is a limit.</summary>
        Clock
    }

    /// <summary>
    /// How the powers are won and what they cost. Nothing here depends on luck and nothing is for sale: each one
    /// comes with its own number of pairs in a row, always the same.
    /// </summary>
    public static class MemoryPowers
    {
        public const int Count = 3;
        public const double MoreSeconds = 10;
        /// <summary>The eye stays open a little longer than two cards that are compared.</summary>
        private const double EyeBonus = 0.35;

        /// <summary>What each power used adds to the figures that become records. The level counts all the same.</summary>
        public const int RecordMilliseconds = 10000, RecordMistakes = 1;

        private const int FirstMark = 2;

        /// <summary>Pairs in a row that win it.</summary>
        public static int MarkOf(MemoryPower power) => FirstMark + (int)power;

        /// <summary>Without a limit there is no use for more time.</summary>
        public static bool IsFor(MemoryPower power, bool hasLimit) => hasLimit || power != MemoryPower.Clock;

        /// <summary>How far the streak is on the way to the powers. After the last one the way begins again.</summary>
        public static int Step(int streak, bool hasLimit)
        {
            int length = MarkOf(hasLimit ? MemoryPower.Clock : MemoryPower.Bolt);
            return streak <= 0 ? 0 : (streak - 1) % length + 1;
        }

        /// <summary>The power that a streak has just got to, or null.</summary>
        public static MemoryPower? WonBy(int streak, bool hasLimit)
        {
            int step = Step(streak, hasLimit);
            return step < FirstMark ? (MemoryPower?)null : (MemoryPower)(step - FirstMark);
        }

        /// <summary>Seconds that the eye stays open. Less in each level, like everything else.</summary>
        public static double EyeSeconds(int level) => MemoryLevels.LookOf(level) + EyeBonus;
    }

    /// <summary>
    /// The powers that the player keeps, one of each at most. They go from one level to the next, so the last pairs
    /// of a board also help with the one that comes after.
    /// </summary>
    [Serializable]
    public sealed class MemoryPouch : ISaved
    {
        /// <summary>One of each: who already has it must use it before winning it again.</summary>
        public const int Most = 1;

        public int[] held = new int[MemoryPowers.Count];
        /// <summary>Which ones have been explained already, and at the end what they do to the records.</summary>
        public int[] told = new int[MemoryPowers.Count + 1];

        public bool Has(MemoryPower power) => held[(int)power] > 0;

        /// <summary>Returns false when there was one already.</summary>
        public bool Add(MemoryPower power)
        {
            if (held[(int)power] >= Most) return false;
            held[(int)power]++;
            return true;
        }

        public bool Take(MemoryPower power)
        {
            if (held[(int)power] <= 0) return false;
            held[(int)power]--;
            return true;
        }

        /// <summary>True only the first time that it is asked for each power.</summary>
        public bool TellOf(MemoryPower power) => Tell((int)power);
        public bool TellOfRecords() => Tell(MemoryPowers.Count);

        private bool Tell(int what)
        {
            if (told[what] > 0) return false;
            told[what] = 1;
            return true;
        }

        public void Check()
        {
            held = Saved.Counts(held, MemoryPowers.Count);
            told = Saved.Counts(told, MemoryPowers.Count + 1);
            for (int i = 0; i < held.Length; i++) held[i] = Saved.Count(held[i], Most);
            for (int i = 0; i < told.Length; i++) told[i] = Saved.Count(told[i], 1);
        }
    }
}
