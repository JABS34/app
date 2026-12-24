using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;

namespace Berneox.Trivia
{
    [Flags]
    public enum TriviaRecordKind
    {
        None = 0,
        Score = 1,
        Streak = 2
    }

    /// <summary>Personal bests on this device, and the questions of the last games. Nothing here grants COINS.</summary>
    [Serializable]
    public sealed class TriviaRecords : ISaved
    {
        public int gamesPlayed;
        public int bestTimedScore;
        public int bestRelaxedScore;
        public int bestStreak;
        public int[] hits = new int[TriviaCategories.Count];
        public int[] asked = new int[TriviaCategories.Count];
        /// <summary>The part of the hits that needed «50 y 50» or the second chance.</summary>
        public int[] helped = new int[TriviaCategories.Count];
        /// <summary>Questions that must not come out yet, the oldest first.</summary>
        public List<string> recent = new List<string>();
        /// <summary>How many of them, at the end of the list, are of the last game.</summary>
        public int lastGame;

        /// <summary>A subject says something about the player from this many questions on.</summary>
        public const int EnoughToPractise = 3;
        /// <summary>From this share of right answers without help on, a subject needs no practice.</summary>
        private const float WellKnown = 0.75f;

        public void Check()
        {
            gamesPlayed = Saved.Count(gamesPlayed);
            bestTimedScore = Saved.Count(bestTimedScore);
            bestRelaxedScore = Saved.Count(bestRelaxedScore);
            bestStreak = Saved.Count(bestStreak, TriviaDraw.QuestionsPerGame);
            hits = Saved.Counts(hits, TriviaCategories.Count);
            asked = Saved.Counts(asked, TriviaCategories.Count);
            helped = Saved.Counts(helped, TriviaCategories.Count);
            for (int i = 0; i < hits.Length; i++)
            {
                hits[i] = Math.Min(hits[i], asked[i]);
                helped[i] = Math.Min(helped[i], hits[i]);
            }
            recent = Saved.Names(recent, TriviaDraw.MostSeenPerGame * TriviaDraw.GamesWithoutRepeating);
            // Before the helps every game had exactly ten, and nothing was written about it.
            lastGame = lastGame < TriviaDraw.QuestionsPerGame ? TriviaDraw.QuestionsPerGame : Saved.Count(lastGame, TriviaDraw.MostSeenPerGame);
        }

        public int BestScore(bool timed) => timed ? bestTimedScore : bestRelaxedScore;

        /// <summary>
        /// The subject with the smallest share of right answers without help, among those that have been asked enough,
        /// or -1 while there is none that needs it. Its book gives more points.
        /// </summary>
        public int SubjectToPractise()
        {
            int worst = -1;
            float least = WellKnown;
            for (int i = 0; i < TriviaCategories.Count; i++)
            {
                if (asked[i] < EnoughToPractise) continue;
                float share = (hits[i] - helped[i]) / (float)asked[i];
                if (share >= least) continue;
                least = share;
                worst = i;
            }
            return worst;
        }

        /// <summary>Call when a game starts: a question that was seen counts as seen even if the game is left.</summary>
        public void Remember(IEnumerable<TriviaQuestion> drawn)
        {
            int kept = Math.Min(recent.Count, Math.Max(lastGame, TriviaDraw.QuestionsPerGame));
            recent.RemoveRange(0, recent.Count - kept);
            Note(drawn);
        }

        /// <summary>Call when a question of the game changes for another: what is remembered of this game is written again.</summary>
        public void RememberAgain(IEnumerable<TriviaQuestion> seen)
        {
            int written = Math.Min(recent.Count, lastGame);
            recent.RemoveRange(recent.Count - written, written);
            Note(seen);
        }

        private void Note(IEnumerable<TriviaQuestion> seen)
        {
            int before = recent.Count;
            recent.AddRange(seen.Select(q => q.id));
            lastGame = recent.Count - before;
        }

        /// <summary>Stores a finished game and reports the bests it beat. The first one only sets the baseline.</summary>
        public TriviaRecordKind Register(TriviaGame game)
        {
            TriviaRecordKind beaten = TriviaRecordKind.None;
            int previous = BestScore(game.Timed);
            if (previous > 0 && game.Score > previous) beaten |= TriviaRecordKind.Score;
            if (bestStreak > 0 && game.BestStreak > bestStreak) beaten |= TriviaRecordKind.Streak;
            if (game.Timed) bestTimedScore = Math.Max(previous, game.Score);
            else bestRelaxedScore = Math.Max(previous, game.Score);
            bestStreak = Math.Max(bestStreak, game.BestStreak);
            for (int i = 0; i < TriviaCategories.Count; i++)
            {
                hits[i] += game.HitsIn(i);
                asked[i] += game.AskedIn(i);
                helped[i] += game.HelpedIn(i);
            }
            gamesPlayed++;
            return beaten;
        }
    }
}
