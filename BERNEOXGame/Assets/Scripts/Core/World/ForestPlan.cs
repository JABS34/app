using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>One thing standing in the forest: which model, where, and how it is turned and scaled.</summary>
    public readonly struct Spot
    {
        public readonly string Model;
        public readonly float X;
        public readonly float Z;
        /// <summary>Degrees around the vertical. Zero looks towards +Z.</summary>
        public readonly float Turn;
        public readonly float Scale;

        public Spot(string model, float x, float z, float turn = 0f, float scale = 1f)
        {
            Model = model;
            X = x;
            Z = z;
            Turn = turn;
            Scale = scale;
        }

        public float DistanceTo(float x, float z) => ForestPlan.Distance(X, Z, x, z);
    }

    /// <summary>A structure with a name that the player can find, and the ground it needs around it.</summary>
    public sealed class Landmark
    {
        public readonly string Name;
        public readonly Spot Spot;
        public readonly float Radius;
        public readonly LootKind Loot;
        /// <summary>Height of the level ground on which it stands.</summary>
        public readonly float Level;
        /// <summary>How the story calls it.</summary>
        public readonly string Key;

        public Landmark(string name, string model, float x, float z, float turn, float radius, LootKind loot, float level = 0f, string key = null)
        {
            Level = level;
            Key = key;
            Name = name;
            Spot = new Spot(model, x, z, turn);
            Radius = radius;
            Loot = loot;
        }
    }

    /// <summary>A trodden way through the trees.</summary>
    public sealed class Trail
    {
        public readonly float HalfWidth;
        public readonly float[] Points;

        public Trail(float halfWidth, params float[] points)
        {
            HalfWidth = halfWidth;
            Points = points;
        }

        /// <summary>Metres from a place to the edge of the trail. Negative on the trail.</summary>
        public float DistanceTo(float x, float z)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i + 3 < Points.Length; i += 2)
            {
                float ax = Points[i], az = Points[i + 1], bx = Points[i + 2] - ax, bz = Points[i + 3] - az;
                float along = ((x - ax) * bx + (z - az) * bz) / (bx * bx + bz * bz);
                along = Math.Max(0f, Math.Min(1f, along));
                nearest = Math.Min(nearest, ForestPlan.Distance(x, z, ax + bx * along, az + bz * along));
            }
            return nearest - HalfWidth;
        }
    }

    /// <summary>
    /// Where everything stands. Structures and trails are placed by hand so the map can be learnt;
    /// trees, rocks and undergrowth are scattered around them, always the same way for the same seed.
    /// </summary>
    public sealed class ForestPlan
    {
        private static Zone Land => Zone.Current;

        /// <summary>The survivor cannot go beyond this distance from the centre, on each axis.</summary>
        public static float Border => Land.Border;
        public static float YardX => Land.YardX;
        public static float YardZ => Land.YardZ;
        public static float YardRadius => Land.YardRadius;
        public static float ClearingX => Land.ClearingX;
        public static float ClearingZ => Land.ClearingZ;
        public static float ClearingRadius => Land.ClearingRadius;
        public static float FireX => Land.FireX;
        public static float FireZ => Land.FireZ;
        public static float PondX => Land.PondX;
        public static float PondZ => Land.PondZ;
        public static float PondRadius => Land.PondRadius;
        public static Landmark[] Landmarks => Land.Landmarks;
        public static Trail[] Trails => Land.Trails;
        /// <summary>Camp furniture, signs and other things that are always in the same place.</summary>
        public static Spot[] Furniture => Land.Furniture;

        internal static readonly string[] Pines = { "Tree_Pine_A", "Tree_Pine_B", "Tree_Pine_C" };
        internal static readonly string[] Leafy = { "Tree_Leafy_A", "Tree_Leafy_B" };
        internal static readonly string[] Birches = { "Tree_Birch_A", "Tree_Birch_B" };
        internal static readonly string[] Bare = { "Tree_Bare_A", "Tree_Bare_B" };
        internal static readonly string[] Twisted = { "Tree_Twisted_A", "Tree_Twisted_B" };
        internal static readonly string[] Maples = { "Tree_Maple" };
        internal static readonly string[] Willows = { "Tree_Willow" };

        private readonly List<Spot> trees = new List<Spot>();
        private readonly List<Spot> rocks = new List<Spot>();
        private readonly List<Spot> bushes = new List<Spot>();
        private readonly List<Spot> plants = new List<Spot>();
        private readonly List<Spot> borderTrees = new List<Spot>();
        private readonly float phase;
        private readonly Zone zone;

        public ForestPlan(int seed = 7)
        {
            var random = new Random(seed);
            zone = Zone.Current;
            phase = (float)random.NextDouble() * 50f;
            // First what the first minutes need, close to the clearing, and then the rest of the forest.
            if (zone.HasCamp)
            {
                Ring(random, trees, 11, 17.2f, 21.5f, 3.4f, () => Pick(random, Pines, Twisted, Leafy));
                Ring(random, bushes, 6, 14.5f, 20f, 2.2f, () => "Bush_Dry_" + "AB"[random.Next(2)]);
                Ring(random, rocks, 5, 14.5f, 21f, 2.2f, () => "Rock_" + "ABC"[random.Next(3)]);
            }
            trees.AddRange(zone.Orchard);
            Scatter(random, trees, zone.Trees, 3.4f, 1.1f, (x, z) => zone.Species(random, x, z));
            Scatter(random, rocks, zone.Rocks, 2.4f, 0.9f, (x, z) => "Rock_" + "ABC"[random.Next(3)]);
            Scatter(random, bushes, zone.DryBushes, 2f, 0.7f, (x, z) => "Bush_Dry_" + "AB"[random.Next(2)]);
            Scatter(random, bushes, zone.BerryBushes, 2f, 0.7f, (x, z) => "Bush_Berry");
            if (zone.Backdrop.Length > 0) borderTrees.AddRange(zone.Backdrop); else PlantBorder(random);
            Undergrowth(random);
        }

        public static IReadOnlyList<Spot> Cars => Land.Cars;
        /// <summary>Trees that can be worked.</summary>
        public IReadOnlyList<Spot> Trees => trees;
        public IReadOnlyList<Spot> Rocks => rocks;
        /// <summary>Bushes that give fibre or berries.</summary>
        public IReadOnlyList<Spot> Bushes => bushes;
        /// <summary>Grass, flowers, ferns and the like, which only decorate.</summary>
        public IReadOnlyList<Spot> Plants => plants;
        /// <summary>Trees out of reach that close the edge of the map.</summary>
        public IReadOnlyList<Spot> BorderTrees => borderTrees;

        public static float Distance(float ax, float az, float bx, float bz) =>
            (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        public static float DistanceToTrail(float x, float z)
        {
            float nearest = float.MaxValue;
            foreach (Trail trail in Trails) nearest = Math.Min(nearest, trail.DistanceTo(x, z));
            return nearest;
        }

        public static bool IsInside(float x, float z) => Math.Abs(x) <= Border && Math.Abs(z) <= Border;

        public static bool IsWater(float x, float z, float margin = 0f) => Distance(x, z, PondX, PondZ) < PondRadius + margin && PondRadius > 0f;

        /// <summary>True when nothing tall stands there: neither structures, furniture nor water.</summary>
        public static bool IsFree(float x, float z, float margin)
        {
            if (IsWater(x, z, margin)) return false;
            foreach (Landmark place in Landmarks) if (place.Spot.DistanceTo(x, z) < place.Radius + margin) return false;
            foreach (Spot item in Furniture) if (item.DistanceTo(x, z) < 1.7f * item.Scale + margin) return false;
            foreach (Spot car in Cars) if (car.DistanceTo(x, z) < 2.6f + margin) return false;
            return ZipRoute.DistanceToNearest(x, z) >= ZipRoute.Clear + margin - 0.8f;
        }

        /// <summary>The structure whose ground contains a place, the nearest if there are two, or null in the open forest.</summary>
        public static Landmark PlaceAt(float x, float z, float margin = 0f)
        {
            Landmark nearest = null;
            float least = margin;
            foreach (Landmark place in Landmarks)
            {
                float away = place.Spot.DistanceTo(x, z) - place.Radius;
                if (away >= least) continue;
                least = away;
                nearest = place;
            }
            return nearest;
        }

        /// <summary>From 0 in a meadow to 1 in a thicket, changing slowly across the map.</summary>
        public float Density(float x, float z)
        {
            double wave = Math.Sin(x * 0.083 + phase) + Math.Sin(z * 0.071 + phase * 1.7) + Math.Sin((x + z) * 0.047 + phase * 0.6)
                + 0.6 * Math.Sin((x - z) * 0.13 + phase * 2.3);
            float thick = (float)Math.Max(0.0, Math.Min(1.0, 0.5 + wave * 0.19));
            return zone.Green == null ? thick : thick * zone.Green(x, z);
        }

        internal static string Pick(Random random, params string[][] families)
        {
            string[] family = families[random.Next(families.Length)];
            return family[random.Next(family.Length)];
        }

        private void Ring(Random random, List<Spot> into, int count, float from, float to, float spacing, Func<string> model)
        {
            for (int attempt = 0, placed = 0; attempt < 900 && placed < count; attempt++)
            {
                double angle = random.NextDouble() * Math.PI * 2.0;
                float away = from + (float)random.NextDouble() * (to - from);
                if (TryPlace(random, into, ClearingX + (float)Math.Cos(angle) * away, ClearingZ + (float)Math.Sin(angle) * away, spacing, 0.6f, model())) placed++;
            }
        }

        private void Scatter(Random random, List<Spot> into, int count, float spacing, float trailMargin, Func<float, float, string> model)
        {
            for (int attempt = 0, placed = 0; attempt < count * 60 && placed < count; attempt++)
            {
                float x = ((float)random.NextDouble() * 2f - 1f) * (Border - 2f), z = ((float)random.NextDouble() * 2f - 1f) * (Border - 2f);
                float thick = Density(x, z);
                if (random.NextDouble() > (zone.Green == null ? 0.12 : 0.0) + thick) continue;
                if (zone.HasCamp && Distance(x, z, ClearingX, ClearingZ) < ClearingRadius) continue;
                if (TryPlace(random, into, x, z, spacing, trailMargin, model(x, z))) placed++;
            }
        }

        private bool TryPlace(Random random, List<Spot> into, float x, float z, float spacing, float trailMargin, string model)
        {
            if (!IsInside(x, z) || !IsFree(x, z, 0.8f) || DistanceToTrail(x, z) < trailMargin) return false;
            if (Crowded(trees, x, z, spacing) || Crowded(rocks, x, z, 2.2f) || Crowded(bushes, x, z, 1.8f)) return false;
            into.Add(new Spot(model, x, z, (float)random.NextDouble() * 360f, 0.86f + (float)random.NextDouble() * 0.34f));
            return true;
        }

        private static bool Crowded(List<Spot> spots, float x, float z, float spacing)
        {
            for (int i = 0; i < spots.Count; i++) if (spots[i].DistanceTo(x, z) < spacing) return true;
            return false;
        }

        private void PlantBorder(Random random)
        {
            for (int side = 0; side < 4; side++)
                for (int row = 0; row < 4; row++)
                    for (float along = -Border - 3f; along < Border + 4f + row * 4f; along += 3.9f + row * 0.7f)
                    {
                        float x = along + (float)random.NextDouble() * 2f, z = Border + 2.4f + row * 4.2f + (float)random.NextDouble() * 2f;
                        for (int turn = 0; turn < side; turn++) (x, z) = (z, -x);
                        borderTrees.Add(new Spot(Pines[random.Next(3)], x, z, (float)random.NextDouble() * 360f, 1.15f + (float)random.NextDouble() * 0.5f + row * 0.1f));
                    }
        }

        // Up to here from the centre the undergrowth is at its thickest.
        private const float Thick = 64f;

        private void Undergrowth(Random random)
        {
            const float step = 1.55f;
            float outer = Border + (zone.Green == null ? 5f : 0f);
            for (float gx = -outer; gx < outer; gx += step)
                for (float gz = -outer; gz < outer; gz += step)
                {
                    float x = gx + (float)random.NextDouble() * step, z = gz + (float)random.NextDouble() * step;
                    double chance = random.NextDouble();
                    float density = Density(x, z), trail = DistanceToTrail(x, z), size = 0.8f + (float)random.NextDouble() * 0.5f;
                    // Far from the camp, where fewer pass, less of it is worked out.
                    if (Math.Max(Math.Abs(x), Math.Abs(z)) > Thick && chance * 7.0 % 1.0 > 0.62) continue;
                    if (zone.Green != null && chance * 11.0 % 1.0 > zone.Green(x, z)) continue;
                    float yard = Distance(x, z, YardX, YardZ);
                    if (zone.HasCamp && (yard < YardRadius + 0.3f || Distance(x, z, FireX, FireZ) < 2.6f) || trail < -0.15f) continue;
                    float shore = PondRadius > 0f ? Distance(x, z, PondX, PondZ) - PondRadius : 99f;
                    if (shore < 0f)
                    {
                        if (shore < -1.4f && shore > -5.5f && chance < 0.16) AddPlant(random, "Plant_Lilies", x, z, size);
                        continue;
                    }
                    if (shore < 1.6f)
                    {
                        if (chance < 0.6 && PlaceAt(x, z) == null) AddPlant(random, "Plant_Reeds", x, z, size);
                        continue;
                    }
                    Landmark place = PlaceAt(x, z, -0.6f);
                    // Around a structure only a few weeds grow, away from its walls.
                    if (place != null && (chance > 0.35 || place.Spot.DistanceTo(x, z) < place.Radius * 0.82f)) continue;
                    if (!IsClearOfFurniture(x, z)) continue;

                    bool camp = zone.HasCamp && Distance(x, z, ClearingX, ClearingZ) < ClearingRadius;
                    double second = random.NextDouble();
                    if (chance < (camp ? 0.42 : 0.62)) AddPlant(random, second < 0.62 ? "Plant_Grass_A" : "Plant_Grass_B", x, z, camp ? size * 0.8f : size);
                    else if (camp) { if (chance > 0.95) AddPlant(random, Flower(x, z), x, z, size); }
                    else if (chance < 0.70) AddPlant(random, density > 0.52f ? "Plant_Fern" : Flower(x, z), x, z, size);
                    else if (chance < 0.735 && density < 0.6f) AddPlant(random, Flower(x, z), x, z, size);
                    else if (chance < 0.755) AddPlant(random, density > 0.72f && second < 0.3 ? "Plant_Mushroom_Glow" : "Plant_Mushroom_Red", x, z, size);
                    else if (chance < 0.772 && trail > 0.8f) AddPlant(random, second < 0.6 ? "Plant_Thorns" : x > 18f ? "Bush_Gold" : "Bush_Green", x, z, size);
                }
        }

        private static bool IsClearOfFurniture(float x, float z)
        {
            foreach (Spot item in Furniture) if (item.DistanceTo(x, z) < 1.2f) return false;
            foreach (Spot car in Cars) if (car.DistanceTo(x, z) < 1.9f) return false;
            return true;
        }

        /// <summary>Flowers of one colour grow together.</summary>
        private static string Flower(float x, float z)
        {
            double wave = Math.Sin(x * 0.19 + 1.3) + Math.Sin(z * 0.16 + x * 0.05);
            return wave > 0.55 ? "Plant_Flower_Violet" : wave > -0.5 ? "Plant_Flower_White" : "Plant_Flower_Yellow";
        }

        private void AddPlant(Random random, string model, float x, float z, float scale) =>
            plants.Add(new Spot(model, x, z, (float)random.NextDouble() * 360f, scale));
    }
}
