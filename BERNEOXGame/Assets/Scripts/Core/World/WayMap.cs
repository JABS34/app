using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// Which square metres can be walked, and the shortest way from any of them to the survivor.
    /// One search from the survivor serves the whole horde, however many zombies follow it.
    /// </summary>
    public sealed class WayMap
    {
        private const int Straight = 5, Diagonal = 7;
        private const int Unknown = int.MaxValue;
        private const int LookAhead = 5;
        private static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] StepZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly int half;
        private readonly int size;
        private readonly bool[] blocked;
        /// <summary>What has been built during the run. It can be taken away again.</summary>
        private readonly List<int> built = new List<int>();
        private readonly bool[] land;
        private readonly int[] cost;
        private readonly List<int>[] queue = new List<int>[Diagonal + 1];
        private readonly List<int> reached = new List<int>();

        /// <param name="border">Metres from the centre to the edge, on each axis.</param>
        public WayMap(float border)
        {
            half = (int)Math.Ceiling(border);
            size = half * 2 + 1;
            blocked = new bool[size * size];
            land = new bool[size * size];
            cost = new int[size * size];
            for (int i = 0; i < cost.Length; i++) cost[i] = Unknown;
            for (int i = 0; i < queue.Length; i++) queue[i] = new List<int>();
        }

        public bool IsFree(float x, float z) => TryCell(x, z, out int cell) && !blocked[cell];

        /// <summary>Closes the cells that a round obstacle covers, counting the body of who walks.</summary>
        public void BlockCircle(float x, float z, float radius) =>
            Block(x, z, radius, (cx, cz) => ForestPlan.Distance(x, z, cx, cz) <= radius);

        /// <summary>Closes the cells that a turned box covers, counting the body of who walks.</summary>
        /// <param name="turn">Degrees around the vertical.</param>
        public void BlockBox(float x, float z, float width, float depth, float turn, float margin)
        {
            double angle = turn * Math.PI / 180.0;
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            float halfWidth = width * 0.5f + margin, halfDepth = depth * 0.5f + margin;
            Block(x, z, halfWidth + halfDepth, (cx, cz) =>
            {
                float dx = cx - x, dz = cz - z;
                return Math.Abs(dx * cos - dz * sin) <= halfWidth && Math.Abs(dx * sin + dz * cos) <= halfDepth;
            });
        }

        /// <summary>Forgets every wall that was built, and leaves only the land.</summary>
        public void ClearBuilt()
        {
            foreach (int cell in built) blocked[cell] = land[cell];
            built.Clear();
        }

        /// <summary>Closes one square metre with something that has been built.</summary>
        public void Build(float x, float z)
        {
            if (!TryCell(x, z, out int cell) || blocked[cell]) return;
            blocked[cell] = true;
            built.Add(cell);
        }

        /// <summary>True when the last search found a way from there, or from the square beside it, to the point aimed at.</summary>
        public bool IsReached(float x, float z) => TryCell(x, z, out int cell) && (cost[cell] != Unknown || Next(cell) >= 0);

        /// <summary>Finds the way to a point from everywhere within the given distance.</summary>
        public void Aim(float x, float z, float range)
        {
            foreach (int cell in reached) cost[cell] = Unknown;
            reached.Clear();
            foreach (List<int> bucket in queue) bucket.Clear();
            if (!TryFreeCell(x, z, out int start)) return;

            int limit = (int)(range * Straight);
            cost[start] = 0;
            reached.Add(start);
            queue[0].Add(start);
            for (int distance = 0, idle = 0; distance <= limit && idle < queue.Length; distance++)
            {
                List<int> bucket = queue[distance % queue.Length];
                if (bucket.Count == 0) { idle++; continue; }
                idle = 0;
                for (int i = 0; i < bucket.Count; i++)
                {
                    int cell = bucket[i];
                    if (cost[cell] != distance) continue;
                    Expand(cell, distance);
                }
                bucket.Clear();
            }
        }

        /// <summary>Direction to walk from a place to get closer to the point aimed at.</summary>
        public bool TryDirection(float x, float z, out float towardsX, out float towardsZ)
        {
            towardsX = towardsZ = 0f;
            if (!TryCell(x, z, out int cell)) return false;
            int best = Next(cell);
            if (best < 0) return false;
            // Looks some steps ahead so that the path is not a staircase.
            int goal = best;
            for (int step = 0, current = best; step < LookAhead; step++)
            {
                current = Next(current);
                if (current < 0 || !IsStraight(x, z, current)) break;
                goal = current;
            }
            towardsX = goal % size - half - x;
            towardsZ = goal / size - half - z;
            float length = (float)Math.Sqrt(towardsX * towardsX + towardsZ * towardsZ);
            if (length < 0.001f) return false;
            towardsX /= length;
            towardsZ /= length;
            return true;
        }

        /// <summary>True when nothing stands on the straight line between two places.</summary>
        public bool IsOpen(float fromX, float fromZ, float toX, float toZ)
        {
            float length = ForestPlan.Distance(fromX, fromZ, toX, toZ);
            int steps = Math.Max(1, (int)(length * 2f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (!IsFree(fromX + (toX - fromX) * t, fromZ + (toZ - fromZ) * t)) return false;
            }
            return true;
        }

        private bool IsStraight(float x, float z, int cell) => IsOpen(x, z, cell % size - half, cell / size - half);

        private void Expand(int cell, int distance)
        {
            int column = cell % size, row = cell / size;
            for (int i = 0; i < StepX.Length; i++)
            {
                int nextColumn = column + StepX[i], nextRow = row + StepZ[i];
                if (nextColumn < 0 || nextRow < 0 || nextColumn >= size || nextRow >= size) continue;
                int next = nextRow * size + nextColumn;
                if (blocked[next]) continue;
                // A diagonal step between two obstacles would cut a corner.
                if (i > 3 && (blocked[row * size + nextColumn] || blocked[nextRow * size + column])) continue;
                int total = distance + (i > 3 ? Diagonal : Straight);
                if (total >= cost[next]) continue;
                if (cost[next] == Unknown) reached.Add(next);
                cost[next] = total;
                queue[total % queue.Length].Add(next);
            }
        }

        private int Next(int cell)
        {
            int column = cell % size, row = cell / size, best = -1, bestCost = cost[cell];
            for (int i = 0; i < StepX.Length; i++)
            {
                int nextColumn = column + StepX[i], nextRow = row + StepZ[i];
                if (nextColumn < 0 || nextRow < 0 || nextColumn >= size || nextRow >= size) continue;
                int next = nextRow * size + nextColumn;
                if (cost[next] >= bestCost) continue;
                best = next;
                bestCost = cost[next];
            }
            return best;
        }

        private void Block(float x, float z, float reach, Func<float, float, bool> covers)
        {
            int wide = (int)Math.Ceiling(reach) + 1, column = (int)Math.Round(x) + half, row = (int)Math.Round(z) + half;
            for (int r = Math.Max(0, row - wide); r <= Math.Min(size - 1, row + wide); r++)
                for (int c = Math.Max(0, column - wide); c <= Math.Min(size - 1, column + wide); c++)
                    if (covers(c - half, r - half)) blocked[r * size + c] = land[r * size + c] = true;
        }

        private bool TryCell(float x, float z, out int cell)
        {
            int column = (int)Math.Round(x) + half, row = (int)Math.Round(z) + half;
            cell = row * size + column;
            return column >= 0 && row >= 0 && column < size && row < size;
        }

        /// <summary>The survivor may be touching a wall, whose cells count as closed.</summary>
        private bool TryFreeCell(float x, float z, out int cell)
        {
            if (TryCell(x, z, out cell) && !blocked[cell]) return true;
            float nearest = float.MaxValue;
            for (int dz = -3; dz <= 3; dz++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    if (!TryCell(x + dx, z + dz, out int candidate) || blocked[candidate]) continue;
                    float away = ForestPlan.Distance(x, z, candidate % size - half, candidate / size - half);
                    if (away >= nearest) continue;
                    nearest = away;
                    cell = candidate;
                }
            return nearest < float.MaxValue;
        }
    }
}
