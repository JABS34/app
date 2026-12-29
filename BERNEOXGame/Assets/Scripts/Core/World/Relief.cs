using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>A round hill, or a hollow when its height is negative.</summary>
    public readonly struct Hill
    {
        public readonly float X, Z, Radius, Height;

        public Hill(float x, float z, float radius, float height)
        {
            X = x;
            Z = z;
            Radius = radius;
            Height = height;
        }
    }

    /// <summary>
    /// The heights of a zone. Hills and hollows cross the land, and everything that has to stand straight (houses,
    /// the camp, the water, the ends of a cable) gets a level piece of ground, each at its own height.
    /// They are kept in a grid with the same triangles that are drawn and walked on, so that whatever is
    /// placed on it touches the ground exactly.
    /// </summary>
    public sealed class Relief
    {
        /// <summary>Metres between two points of the grid.</summary>
        public const float Cell = 1.25f;
        /// <summary>The steepest that can be walked, in metres up for each metre ahead.</summary>
        public const float Steepest = 0.72f;
        /// <summary>From here on nothing is built.</summary>
        public const float SteepestToBuild = 0.3f;
        // Beyond the border the land rises, and the grid goes on a little farther than what is drawn.
        private const float Margin = 41f;
        private const float RiseFrom = 4f;
        // Metres that a level piece of ground takes to join the land around it: a little, and more the higher it is.
        private const float ShortestSlope = 3.5f, SlopePerMetre = 2.9f;
        // A little less than the steepest, because a slope that goes across the grid adds up from both sides.
        private const float Gentle = 0.62f, Diagonal = 1.41421356f;
        private const int MostPasses = 60;
        private const float CableWidth = 1.6f, CableFade = 7f;

        private readonly Zone zone;
        private readonly int side;
        private readonly float half;
        private readonly float[] heights;
        private readonly Level[] level;

        public Relief(Zone zone)
        {
            this.zone = zone;
            half = (float)Math.Ceiling((zone.Border + Margin) / Cell) * Cell;
            side = (int)Math.Round(half * 2f / Cell) + 1;
            level = LevelGround();
            heights = new float[side * side];
            if (zone.IsFlat) return;
            var firm = new bool[side * side];
            for (int row = 0, i = 0; row < side; row++)
                for (int column = 0; column < side; column++, i++)
                    heights[i] = Shape(column * Cell - half, row * Cell - half, out firm[i]);
            for (int pass = 0; pass < MostPasses && Ease(firm, pass % 2 == 0); pass++) { }
        }

        /// <summary>Where the ground is steeper than what can be walked, the high side gives a little earth to the low one.</summary>
        private bool Ease(bool[] firm, bool forward)
        {
            bool moved = false;
            for (int n = 0; n < heights.Length; n++)
            {
                int i = forward ? n : heights.Length - 1 - n, column = i % side;
                if (i + side >= heights.Length) continue;
                if (column + 1 < side)
                {
                    moved |= Ease(firm, i, i + 1, Gentle * Cell);
                    moved |= Ease(firm, i, i + side + 1, Gentle * Cell * Diagonal);
                }
                if (column > 0) moved |= Ease(firm, i, i + side - 1, Gentle * Cell * Diagonal);
                moved |= Ease(firm, i, i + side, Gentle * Cell);
            }
            return moved;
        }

        private bool Ease(bool[] firm, int a, int b, float most)
        {
            float step = heights[b] - heights[a], spare = Math.Abs(step) - most;
            if (spare <= 0.002f || firm[a] && firm[b]) return false;
            if (step < 0f) spare = -spare;
            if (firm[a]) heights[b] -= spare;
            else if (firm[b]) heights[a] += spare;
            else
            {
                heights[a] += spare * 0.5f;
                heights[b] -= spare * 0.5f;
            }
            return true;
        }

        /// <summary>Metres above the camp, on the same triangle that is drawn there.</summary>
        public float HeightAt(float x, float z)
        {
            float column = Math.Max(0f, Math.Min(side - 1.001f, (x + half) / Cell)), row = Math.Max(0f, Math.Min(side - 1.001f, (z + half) / Cell));
            int c = (int)column, r = (int)row, i = r * side + c;
            float u = column - c, v = row - r, right = heights[i + 1], ahead = heights[i + side];
            // Every square is cut from its right corner to the one ahead.
            return u + v <= 1f
                ? heights[i] + (right - heights[i]) * u + (ahead - heights[i]) * v
                : heights[i + side + 1] + (ahead - heights[i + side + 1]) * (1f - u) + (right - heights[i + side + 1]) * (1f - v);
        }

        /// <summary>Metres that the ground climbs towards +X and towards +Z for each metre.</summary>
        public void SlopeAt(float x, float z, out float alongX, out float alongZ)
        {
            alongX = (HeightAt(x + 0.6f, z) - HeightAt(x - 0.6f, z)) / 1.2f;
            alongZ = (HeightAt(x, z + 0.6f) - HeightAt(x, z - 0.6f)) / 1.2f;
        }

        /// <summary>Metres that the ground climbs for each metre, whichever way.</summary>
        public float SteepnessAt(float x, float z)
        {
            SlopeAt(x, z, out float alongX, out float alongZ);
            return (float)Math.Sqrt(alongX * alongX + alongZ * alongZ);
        }

        /// <summary>The land as it would be without anything on it.</summary>
        private float Wild(float x, float z)
        {
            float land = 0f;
            foreach (Hill hill in zone.Hills)
            {
                float away = ForestPlan.Distance(x, z, hill.X, hill.Z) / hill.Radius;
                if (away < 1f) land += hill.Height * (1f - away * away) * (1f - away * away);
            }
            // Between the hills the ground is never a table either.
            land += 0.34f * (float)Math.Sin(x * 0.21 + 0.7) * (float)Math.Sin(z * 0.19 + 1.9) + 0.22f * (float)Math.Sin((x + z) * 0.13 + 3.1);
            float beyond = Math.Max(Math.Abs(x), Math.Abs(z)) - zone.Border - RiseFrom;
            if (beyond > 0f) land += Math.Min(beyond * 0.32f, 8f) * (1f + 0.35f * (float)Math.Sin(x * 0.09 + 1.0) + 0.3f * (float)Math.Sin(z * 0.11 + 2.0));
            return land;
        }

        /// <param name="firm">True where it has to stay as it is.</param>
        private float Shape(float x, float z, out bool firm)
        {
            float land = Wild(x, z);
            // Whoever is on a level piece of ground stands on its height. Between two of them the nearest one rules.
            float open = 1f, pull = 0f, sum = 0f;
            foreach (Level flat in level) Join(ForestPlan.Distance(x, z, flat.Ground.X, flat.Ground.Z) - flat.Ground.Radius, flat.Fade, flat.Ground.Height, ref open, ref pull, ref sum);
            foreach (ZipRoute cable in zone.Cables)
                Join(cable.DistanceTo(x, z) - CableWidth, CableFade, zone.LevelAt(cable.FromX, cable.FromZ) * (1f - cable.Along(x, z)) + zone.LevelAt(cable.ToX, cable.ToZ) * cable.Along(x, z), ref open, ref pull, ref sum);
            firm = open < 0.0005f;
            return sum <= 0f ? land : land * open + pull / sum * (1f - open);
        }

        private static void Join(float outside, float fade, float height, ref float open, ref float pull, ref float sum)
        {
            if (outside >= fade) return;
            float share = outside <= 0f ? 0f : outside / fade, weight = 1f - share * share * (3f - 2f * share);
            open *= 1f - weight;
            float strength = weight / (1.0001f - weight);
            pull += strength * height;
            sum += strength;
        }

        /// <summary>Every piece of ground that has to be level, with the metres it needs to join the land around it.</summary>
        private Level[] LevelGround()
        {
            var all = new List<Level>
            {
                Join(new Hill(zone.YardX, zone.YardZ, zone.YardRadius + 2.5f, 0f)),
                Join(new Hill(zone.FireX, zone.FireZ, 5.5f, 0f))
            };
            if (zone.PondRadius > 0f) all.Add(Join(new Hill(zone.PondX, zone.PondZ, zone.PondRadius + 1.8f, 0f)));
            foreach (Landmark place in zone.Landmarks) all.Add(Join(new Hill(place.Spot.X, place.Spot.Z, place.Radius + 0.6f, place.Level)));
            foreach (Hill flat in zone.Level) all.Add(Join(flat));
            return all.ToArray();
        }

        private Level Join(Hill flat)
        {
            float most = 0f;
            for (int i = 0; i < 16; i++)
            {
                double angle = i * Math.PI / 8.0;
                for (float away = flat.Radius; away <= flat.Radius + 9f; away += 4.5f)
                    most = Math.Max(most, Math.Abs(Wild(flat.X + (float)Math.Cos(angle) * away, flat.Z + (float)Math.Sin(angle) * away) - flat.Height));
            }
            return new Level(flat, ShortestSlope + SlopePerMetre * most);
        }

        private readonly struct Level
        {
            public readonly Hill Ground;
            public readonly float Fade;

            public Level(Hill ground, float fade)
            {
                Ground = ground;
                Fade = fade;
            }
        }
    }
}
