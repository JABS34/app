using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Trivia
{
    /// <summary>What a game starts with: its questions, and others that have not been seen lately to change them for.</summary>
    public sealed class TriviaHand
    {
        public List<TriviaQuestion> Questions;
        /// <summary>In random order. Empty when there are so few questions that using them would bring some back too soon.</summary>
        public List<TriviaQuestion> Spares;
    }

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
        /// <summary>A game can show one question more than it asks: the one that the player changed for another.</summary>
        public const int MostSeenPerGame = QuestionsPerGame + 1;
        /// <summary>Questions needed to have others to change them for.</summary>
        public const int EnoughToChange = QuestionsPerGame + MostSeenPerGame * GamesWithoutRepeating + 1;

        public static bool IsEnough(IReadOnlyCollection<TriviaQuestion> available) => available.Count >= Enough;

        /// <param name="recent">Questions of the last games, which must not come out.</param>
        public static List<TriviaQuestion> Draw(IReadOnlyCollection<TriviaQuestion> available, ICollection<string> recent, Random random) =>
            Deal(available, recent, random).Questions;

        /// <param name="recent">Questions of the last games, the oldest first, which must not come out.</param>
        public static TriviaHand Deal(IReadOnlyCollection<TriviaQuestion> available, ICollection<string> recent, Random random)
        {
            if (!IsEnough(available)) throw new ArgumentException("Faltan preguntas para una partida", nameof(available));
            HashSet<string> waiting = new HashSet<string>(recent);
            List<TriviaQuestion> left = available.Where(q => !waiting.Contains(q.id)).ToList();
            // A bank that has lost questions since the last game: the oldest ones come back before their time.
            foreach (string id in recent)
            {
                if (left.Count >= QuestionsPerGame) break;
                TriviaQuestion back = available.FirstOrDefault(q => q.id == id);
                if (back != null && !left.Contains(back)) left.Add(back);
            }
            List<TriviaQuestion> drawn = new List<TriviaQuestion>();
            while (drawn.Count < QuestionsPerGame)
            {
                int next = random.Next(left.Count);
                drawn.Add(left[next]);
                left.RemoveAt(next);
            }
            return new TriviaHand
            {
                // It keeps the order of the draw among those of the same difficulty.
                Questions = drawn.OrderBy(q => q.difficulty).ToList(),
                Spares = available.Count < EnoughToChange ? new List<TriviaQuestion>() : left.OrderBy(_ => random.Next()).ToList()
            };
        }
    }
}
