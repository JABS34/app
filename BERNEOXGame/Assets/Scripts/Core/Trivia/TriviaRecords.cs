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
        /// <summary>Questions that must not come out yet, the oldest first.</summary>
        public List<string> recent = new List<string>();

        public void Check()
        {
            gamesPlayed = Saved.Count(gamesPlayed);
            bestTimedScore = Saved.Count(bestTimedScore);
            bestRelaxedScore = Saved.Count(bestRelaxedScore);
            bestStreak = Saved.Count(bestStreak, TriviaDraw.QuestionsPerGame);
            hits = Saved.Counts(hits, TriviaCategories.Count);
            asked = Saved.Counts(asked, TriviaCategories.Count);
            for (int i = 0; i < hits.Length; i++) hits[i] = Math.Min(hits[i], asked[i]);
            recent = Saved.Names(recent, TriviaDraw.QuestionsPerGame * TriviaDraw.GamesWithoutRepeating);
        }

        public int BestScore(bool timed) => timed ? bestTimedScore : bestRelaxedScore;

        /// <summary>Call when a game starts: a question that was seen counts as seen even if the game is left.</summary>
        public void Remember(IEnumerable<TriviaQuestion> drawn)
        {
            recent.AddRange(drawn.Select(q => q.id));
            int extra = recent.Count - TriviaDraw.QuestionsPerGame * TriviaDraw.GamesWithoutRepeating;
            if (extra > 0) recent.RemoveRange(0, extra);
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
            }
            gamesPlayed++;
            return beaten;
        }
    }
}
