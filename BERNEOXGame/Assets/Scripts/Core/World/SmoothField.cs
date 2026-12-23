using System;

namespace Berneox.Survival
{
    /// <summary>
    /// A measure of the ground taken every metre or so and read smoothly in between. What costs much to
    /// measure, like the distance to every trail, is then read for each pixel of a large picture for little.
    /// </summary>
    public sealed class SmoothField
    {
        private readonly float[] values;
        private readonly int cells;
        private readonly float half, scale;

        /// <param name="size">Side, in metres, of a square around the centre of the forest.</param>
        public SmoothField(float size, int cells, Func<float, float, float> measure)
        {
            this.cells = cells;
            half = size * 0.5f;
            scale = cells / size;
            values = new float[(cells + 1) * (cells + 1)];
            for (int row = 0, i = 0; row <= cells; row++)
                for (int column = 0; column <= cells; column++, i++) values[i] = measure(column / scale - half, row / scale - half);
        }

        /// <summary>Beyond its edge the field keeps the value of the edge.</summary>
        public float At(float x, float z)
        {
            float u = Math.Max(0f, Math.Min(cells, (x + half) * scale)), v = Math.Max(0f, Math.Min(cells, (z + half) * scale));
            int column = Math.Min(cells - 1, (int)u), row = Math.Min(cells - 1, (int)v), at = row * (cells + 1) + column;
            u -= column;
            v -= row;
            float low = values[at] + (values[at + 1] - values[at]) * u, high = values[at + cells + 1] + (values[at + cells + 2] - values[at + cells + 1]) * u;
            return low + (high - low) * v;
        }
    }
}
