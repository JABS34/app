using System;

namespace Berneox.Progress
{
    /// <summary>
    /// When a streak deserves an answer from the screen. The marks are always the same, so whoever plays knows
    /// what comes next: nothing here depends on luck.
    /// </summary>
    public static class Streaks
    {
        public static readonly int[] Piano = { 10, 25, 50, 100 };
        public static readonly int[] Memory = { 2, 4, 6, 8 };
        public static readonly int[] Trivia = { 3, 5, 7, 10 };
        private static readonly string[] Words = { string.Empty, "¡Genial!", "¡En racha!", "¡Imparable!", "¡De leyenda!" };

        /// <summary>How many marks a streak has passed.</summary>
        public static int Level(int streak, int[] marks)
        {
            int level = 0;
            while (level < marks.Length && streak >= marks[level]) level++;
            return level;
        }

        /// <summary>It has just got to a mark. After the last one there is another every so many.</summary>
        public static bool IsMark(int streak, int[] marks)
        {
            int last = marks[marks.Length - 1];
            return streak > last ? streak % last == 0 : Array.IndexOf(marks, streak) >= 0;
        }

        public static string Word(int level) => Words[Math.Max(0, Math.Min(level, Words.Length - 1))];
    }
}
