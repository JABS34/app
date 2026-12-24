using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Choices
{
    /// <summary>Chooses the dilemmas of a round at random. None comes back until its category runs out.</summary>
    public static class ChoicesDraw
    {
        public const int DilemmasPerRound = 10;
        /// <summary>Dilemmas that a version needs to offer the game.</summary>
        public const int Enough = 150;
        // One round of a category with all of its spares and the next one, so that two rounds in a row are never alike.
        private const int EnoughInCategory = DilemmasPerRound * 2 + PairGame.Spares;

        public static bool IsEnough(IReadOnlyCollection<Dilemma> available)
        {
            for (int i = 0; i < DilemmaCategories.Count; i++)
                if (available.Count(d => DilemmaCategories.IndexOf(d.category) == i) < EnoughInCategory) return false;
            return available.Count >= Enough;
        }

        /// <param name="category">Position of the category, or <see cref="DilemmaCategories.All"/>.</param>
        /// <param name="spares">How many more are wanted, if there are, for those that get swapped.</param>
        public static List<Dilemma> Draw(IReadOnlyCollection<Dilemma> available, int category, ChoicesRecords records, Random random, int spares = 0)
        {
            // The last round stays out even when its category has just started again.
            List<Dilemma> pool = available
                .Where(d => (category == DilemmaCategories.All || DilemmaCategories.IndexOf(d.category) == category) && !records.last.Contains(d.id)).ToList();
            if (pool.Count < DilemmasPerRound) throw new ArgumentException("Faltan decisiones para una ronda", nameof(available));
            // The seen ones only complete a round in which their category runs out.
            return Shuffled(pool.Where(d => !records.seen.Contains(d.id)), random)
                .Concat(Shuffled(pool.Where(d => records.seen.Contains(d.id)), random))
                .Take(DilemmasPerRound + spares).ToList();
        }

        private static List<Dilemma> Shuffled(IEnumerable<Dilemma> dilemmas, Random random)
        {
            List<Dilemma> left = dilemmas.ToList();
            for (int i = left.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (left[i], left[other]) = (left[other], left[i]);
            }
            return left;
        }
    }
}
