using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Trivia
{
    /// <summary>
    /// Chooses the questions of a game completely at random: any subject and any difficulty. The ones just
    /// seen wait for a while, and those that came out are asked from the easiest to the hardest.
    /// </summary>
    public static class TriviaDraw
    {
        public const int QuestionsPerGame = 10;
        /// <summary>A question does not come back in this many games after its own.</summary>
        public const int GamesWithoutRepeating = 2;
        /// <summary>Questions needed to play over and over without repeating too soon.</summary>
        public const int Enough = QuestionsPerGame * (GamesWithoutRepeating + 1);

        public static bool IsEnough(IReadOnlyCollection<TriviaQuestion> available) => available.Count >= Enough;

        /// <param name="recent">Questions of the last games, which must not come out.</param>
        public static List<TriviaQuestion> Draw(IReadOnlyCollection<TriviaQuestion> available, ICollection<string> recent, Random random)
        {
            if (!IsEnough(available)) throw new ArgumentException("Faltan preguntas para una partida", nameof(available));
            List<TriviaQuestion> left = available.Where(q => !recent.Contains(q.id)).ToList();
            List<TriviaQuestion> drawn = new List<TriviaQuestion>();
            while (drawn.Count < QuestionsPerGame)
            {
                int next = random.Next(left.Count);
                drawn.Add(left[next]);
                left.RemoveAt(next);
            }
            // It keeps the order of the draw among those of the same difficulty.
            return drawn.OrderBy(q => q.difficulty).ToList();
        }
    }
}
