using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// A long job cut into small steps, the most urgent first, that takes a few milliseconds of each frame
    /// instead of stopping the screen until it ends.
    /// </summary>
    public sealed class StepQueue
    {
        private readonly List<Step> steps = new List<Step>();
        private bool sorted = true;

        /// <summary>Everything that was ever asked for.</summary>
        public int Asked { get; private set; }
        public int Left => steps.Count;

        /// <param name="order">The lowest goes first. Those that tie go as they came.</param>
        public void Add(float order, Action work)
        {
            steps.Add(new Step { Order = order, Place = Asked++, Work = work });
            sorted = false;
        }

        /// <summary>How many steps go before that order.</summary>
        public int LeftBefore(float order)
        {
            int count = 0;
            foreach (Step step in steps) if (step.Order < order) count++;
            return count;
        }

        /// <summary>Works until the time runs out. There is always at least one step, so it always ends.</summary>
        /// <param name="clock">Seconds, from any moment.</param>
        public void Run(double seconds, Func<double> clock)
        {
            double until = clock() + seconds;
            while (steps.Count > 0)
            {
                if (!sorted)
                {
                    // Backwards, because taking the last one of a list moves nothing.
                    steps.Sort((a, b) => a.Order != b.Order ? b.Order.CompareTo(a.Order) : b.Place.CompareTo(a.Place));
                    sorted = true;
                }
                Action work = steps[steps.Count - 1].Work;
                steps.RemoveAt(steps.Count - 1);
                work();
                if (clock() >= until) return;
            }
        }

        private struct Step
        {
            public float Order;
            public int Place;
            public Action Work;
        }
    }
}
