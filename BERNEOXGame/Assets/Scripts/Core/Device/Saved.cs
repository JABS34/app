using System;
using System.Collections.Generic;

namespace Berneox.Device
{
    /// <summary>
    /// Something kept on the phone as text. The text may come from an older version, be cut short or have
    /// been edited by hand, so nothing in it is used before it has been checked.
    /// </summary>
    public interface ISaved
    {
        /// <summary>Puts back within its limits whatever is missing or makes no sense.</summary>
        void Check();
    }

    public static class Saved
    {
        /// <summary>Far beyond what anybody can play, and far below the point where sums would overflow.</summary>
        public const int Most = 100_000_000;

        public static int Count(int value, int most = Most) => value < 0 ? 0 : value > most ? most : value;

        /// <summary>Counters of a fixed length: those that are missing are zero and those left over are forgotten.</summary>
        public static int[] Counts(int[] values, int length)
        {
            int[] whole = values != null && values.Length == length ? values : new int[length];
            for (int i = 0; i < length; i++) whole[i] = values != null && i < values.Length ? Count(values[i]) : 0;
            return whole;
        }

        /// <summary>Names without gaps or repetitions, keeping the last ones when there are too many.</summary>
        public static List<string> Names(List<string> values, int most)
        {
            List<string> whole = new List<string>();
            if (values == null) return whole;
            HashSet<string> known = new HashSet<string>();
            foreach (string value in values)
                if (!string.IsNullOrEmpty(value) && known.Add(value)) whole.Add(value);
            if (whole.Count > most) whole.RemoveRange(0, whole.Count - most);
            return whole;
        }
    }
}
