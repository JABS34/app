using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Trivia
{
    /// <summary>
    /// Chooses the questions of a game. Every game has the same number of each difficulty, so that
    /// scores can be compared, and goes from easy to hard.
    /// </summary>
    public static class TriviaDraw
    {
        public const int QuestionsPerGame = 10;
        /// <summary>A question does not come back in this many games after its own.</summary>
        public const int GamesWithoutRepeating = 2;

        // How many easy, medium and hard questions a game has.
        private static readonly int[] PerDifficulty = { 4, 4, 2 };

        /// <summary>Whether there are questions to play over and over without repeating too soon.</summary>
        public static bool IsEnough(IReadOnlyCollection<TriviaQuestion> available)
        {
            for (int i = 0; i < PerDifficulty.Length; i++)
                if (available.Count(q => q.difficulty == i + 1) < PerDifficulty[i] * (GamesWithoutRepeating + 1)) return false;
            return true;
        }

        /// <param name="recent">Questions of the last games, which must not come out.</param>
        public static List<TriviaQuestion> Draw(IReadOnlyCollection<TriviaQuestion> available, ICollection<string> recent, Random random)
        {
            if (!IsEnough(available)) throw new ArgumentException("Faltan preguntas para una partida", nameof(available));
            List<TriviaQuestion> drawn = new List<TriviaQuestion>();
            for (int i = 0; i < PerDifficulty.Length; i++)
            {
                List<TriviaQuestion> left = available.Where(q => q.difficulty == i + 1 && !recent.Contains(q.id)).OrderBy(_ => random.Next()).ToList();
                for (int n = 0; n < PerDifficulty[i]; n++)
                {
                    // The subject seen the least in this game goes first, so that all of them appear.
                    TriviaQuestion next = left.OrderBy(q => drawn.Count(d => d.category == q.category)).First();
                    left.Remove(next);
                    drawn.Add(next);
                }
            }
            return drawn;
        }
    }
}
