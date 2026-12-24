using System.Collections.Generic;
using System.Linq;
using Berneox.Wallet;

namespace Berneox.Pass
{
    /// <summary>
    /// The way of the days: each day with its three missions is a step, and what every step gives is known
    /// beforehand. The billetes are those of the card. The end of each of the first cards also brings a look, which
    /// is not sold nor in the pass. It has no dates: whoever misses a day, or a month, goes on from the same step.
    /// </summary>
    public static class DayTrail
    {
        /// <summary>In the order in which they come.</summary>
        public static readonly IReadOnlyList<Look> Prizes = new[] { "fuego_nieve", "teclas_luciernaga", "dorso_mora", "chaqueta_nieve" }.Select(Looks.Find).ToArray();

        /// <summary>The step that gives a look, counted from 1, or 0 when it is not of the way.</summary>
        public static int StepOf(Look look)
        {
            for (int i = 0; i < Prizes.Count; i++) if (look != null && look == Prizes[i]) return (i + 1) * TicketGifts.CardSize;
            return 0;
        }

        /// <summary>The look that a step gives, or null.</summary>
        public static Look LookAt(int step)
        {
            int card = step / TicketGifts.CardSize;
            return step % TicketGifts.CardSize == 0 && card >= 1 && card <= Prizes.Count ? Prizes[card - 1] : null;
        }

        /// <summary>Those of the steps already walked that are not in the wardrobe yet. Having them is what says that they were given.</summary>
        public static List<Look> Pending(int completed, Wardrobe wardrobe) =>
            Prizes.Where(look => StepOf(look) <= completed && !wardrobe.Has(look)).ToList();
    }
}
