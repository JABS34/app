using System;
using System.Collections.Generic;

namespace Berneox.Trivia
{
    public enum TriviaAdviceKind
    {
        /// <summary>Every answer was right and no help was used.</summary>
        PerfectAlone,
        /// <summary>Every answer was right, with this many helps.</summary>
        Perfect,
        /// <summary>This many points were missing to equal the record.</summary>
        NearRecord,
        /// <summary>This many helps were left without use.</summary>
        HelpsLeft,
        /// <summary>The book of this subject gives more points.</summary>
        Practice,
        /// <summary>The longest streak was cut at this question, counted from 1.</summary>
        BrokenStreak
    }

    /// <summary>Something that could go better in the next game, for the page of results.</summary>
    public readonly struct TriviaAdvice
    {
        public readonly TriviaAdviceKind Kind;
        public readonly int Number;

        public TriviaAdvice(TriviaAdviceKind kind, int number)
        {
            Kind = kind;
            Number = number;
        }

        /// <summary>Farther than this, the record is not a near miss.</summary>
        public const int Near = 300;
        private const int Most = 2;
        /// <summary>A shorter streak is not worth a word.</summary>
        private const int WorthyStreak = 3;

        /// <summary>The two most useful ones for a finished game, the most useful first.</summary>
        /// <param name="bestBefore">Record before this game, or 0 if there was none.</param>
        /// <param name="practice">Subject to practise after it, or -1.</param>
        public static List<TriviaAdvice> For(TriviaGame game, int bestBefore, int practice)
        {
            List<TriviaAdvice> all = new List<TriviaAdvice>();
            int used = 0;
            for (int i = 0; i < TriviaGame.HelpCount; i++)
                if (game.StateOf((TriviaHelp)i) == TriviaHelpState.Spent) used++;
            if (game.Hits == game.Count) all.Add(new TriviaAdvice(used == 0 ? TriviaAdviceKind.PerfectAlone : TriviaAdviceKind.Perfect, used));
            if (game.Score < bestBefore && bestBefore - game.Score <= Near) all.Add(new TriviaAdvice(TriviaAdviceKind.NearRecord, bestBefore - game.Score));
            // With everything right the helps were not needed.
            if (game.Hits < game.Count && game.HelpsLeft > 0) all.Add(new TriviaAdvice(TriviaAdviceKind.HelpsLeft, game.HelpsLeft));
            if (practice >= 0) all.Add(new TriviaAdvice(TriviaAdviceKind.Practice, practice));
            int cut = LongestStreakCut(game);
            if (cut >= 0) all.Add(new TriviaAdvice(TriviaAdviceKind.BrokenStreak, cut + 1));
            if (all.Count > Most) all.RemoveRange(Most, all.Count - Most);
            return all;
        }

        /// <summary>Place of the mistake that ended the longest streak, or -1 if nothing did or it was short.</summary>
        private static int LongestStreakCut(TriviaGame game)
        {
            int streak = 0, longest = WorthyStreak - 1, cut = -1;
            for (int i = 0; i < game.Count; i++)
            {
                if (game.MarkOf(i) == TriviaMark.Right) { streak++; continue; }
                if (game.MarkOf(i) != TriviaMark.Wrong) continue;
                if (streak > longest)
                {
                    longest = streak;
                    cut = i;
                }
                streak = 0;
            }
            // One that got to the end without a mistake was longer than any of those.
            return streak > longest ? -1 : cut;
        }
    }
}
