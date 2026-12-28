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

        public Landmark(string name, string model, float x, float z, float turn, float radius, LootKind loot)
        {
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
        /// <summary>The survivor cannot go beyond this distance from the centre, on each axis.</summary>
        public const float Border = 62f;
        public const float YardX = 0f, YardZ = -27f, YardRadius = 7.5f;
        public const float ClearingX = 0f, ClearingZ = -21f, ClearingRadius = 16f;
        public const float FireX = 4.4f, FireZ = -15.4f;
        public const float PondX = 45f, PondZ = 44f, PondRadius = 11f;

        public static readonly Landmark[] Landmarks =
        {
            new Landmark("Cabaña del guardabosques", "Place_Cabin", -25f, -24f, 90f, 7.5f, LootKind.Home),
            new Landmark("Granero viejo", "Place_Barn", 30f, -20f, 270f, 8.5f, LootKind.Farm),
            new Landmark("Granja abandonada", "Place_Farmhouse", 42f, -2f, 270f, 7.5f, LootKind.Home),
            new Landmark("Molino", "Place_Windmill", 47f, -43f, 315f, 6f, LootKind.Farm),
            new Landmark("Pozo de piedra", "Place_Well", 19.6f, -4.2f, 230f, 3f, LootKind.Lost),
            new Landmark("Capilla del bosque", "Place_Chapel", -34f, 18f, 135f, 8f, LootKind.Lost),
            new Landmark("Cementerio", "Place_Graveyard", -47f, 31f, 135f, 9f, LootKind.Lost),
            new Landmark("Tienda de carretera", "Place_Shop", 12f, 45f, 180f, 9f, LootKind.Shop),
            new Landmark("Autobús perdido", "Place_Bus", -9f, 38f, 70f, 5.6f, LootKind.Travel),
            new Landmark("Torre de vigilancia", "Place_Lookout", -45f, -46f, 45f, 5f, LootKind.Lookout),
            new Landmark("Casa del árbol", "Place_Treehouse", -15f, 14f, 135f, 5f, LootKind.Travel),
            new Landmark("Caravana", "Place_Camper", 25f, 23f, 225f, 5f, LootKind.Travel),
            new Landmark("Invernadero", "Place_Greenhouse", 49f, 17f, 270f, 5.5f, LootKind.Garden),
            new Landmark("Ruinas antiguas", "Place_Ruins", -51f, -9f, 90f, 7f, LootKind.Lost),
            new Landmark("Mina cerrada", "Place_Mine", -26f, 54f, 180f, 7f, LootKind.Mine),
            new Landmark("Muelle del lago", "Place_Dock", 36.7f, 35.7f, 45f, 3f, LootKind.Lake),
            new Landmark("Torre de agua", "Place_WaterTower", 25f, 56f, 200f, 4f, LootKind.Mine)
        };

        public static readonly Trail[] Trails =
        {
            new Trail(1.5f, 0f, -12f, 1f, -5f, 4f, 2f),
            new Trail(1.3f, 4f, 2f, 13f, -2.5f, 20f, -9f, 22f, -20f),
            new Trail(1.3f, 9f, -23f, 16f, -22f, 22f, -20f),
            new Trail(1.2f, 20f, -9f, 28f, -5f, 36.5f, -2f),
            new Trail(1.2f, 22f, -20f, 23f, -31f, 33f, -40f, 42f, -38f),
            new Trail(1.3f, -9f, -21f, -18f, -24f),
            new Trail(1.0f, -18f, -24f, -19f, -33f, -31f, -40f, -41.5f, -42.5f),
            new Trail(1.1f, -18f, -24f, -21f, -14f, -33f, -9f, -43.5f, -9f),
            new Trail(1.2f, 4f, 2f, -5f, 6f, -10.5f, 9.5f, -20f, 11f, -28.5f, 12.5f),
            new Trail(1.0f, -28.5f, 12.5f, -25f, 21f, -32f, 28f, -42.5f, 26.5f),
            new Trail(1.4f, 4f, 2f, 5f, 14f, 5f, 27f, 12f, 36f),
            new Trail(1.2f, 5f, 27f, -5f, 33f, -16f, 33f, -21f, 41f, -26f, 48.5f),
            new Trail(1.1f, 4f, 2f, 14f, 10f, 20.5f, 18.5f),
            new Trail(1.0f, 20.5f, 18.5f, 29f, 16f, 32f, 26f, 34.7f, 33.7f),
            new Trail(1.0f, 36.5f, -2f, 36f, 8f, 43f, 16.5f),
            new Trail(1.0f, 12f, 36f, 21f, 38f, 22.5f, 48f, 24.5f, 52f)
        };

        /// <summary>Camp furniture, signs, wrecks and other things that are always in the same place.</summary>
        public static readonly Spot[] Furniture = WithCables(
            new Spot("Prop_Campfire", FireX, FireZ),
            new Spot("Prop_Seat", FireX - 2.1f, FireZ + 0.6f, 100f),
            new Spot("Prop_Seat", FireX + 0.5f, FireZ + 2.2f, 190f),
            new Spot("Prop_Tent_A", 9.2f, -17.6f, 290f),
            new Spot("Prop_Tent_B", 8.6f, -12.4f, 235f),
            new Spot("Prop_Supplies", 10.6f, -21.6f, 280f),
            new Spot("Prop_Lamppost", -8.8f, -25f, 0f),
            new Spot("Prop_Lamppost", 8.9f, -29f, 180f),
            new Spot("Prop_Lamppost", 2.2f, -4f, 0f),
            new Spot("Prop_Lamppost", -6f, 8.4f, 90f),
            new Spot("Prop_Lamppost", 7f, 25f, 180f),
            new Spot("Prop_Signpost", 6.3f, 3.6f, 200f),
            new Spot("Prop_Signpost", 21f, -11f, 230f),
            new Spot("Prop_Signpost", -19.5f, -20.5f, 120f),
            new Spot("Prop_Signpost", 3.2f, 28.6f, 170f),
            new Spot("Tree_Ancient", 0f, -46f, 0f, 1.25f),
            new Spot("Prop_Scarecrow", 33f, -33f, 330f),
            new Spot("Plant_Pumpkins", 31f, -34f, 20f), new Spot("Plant_Pumpkins", 34.5f, -31.5f, 140f),
            new Spot("Plant_Pumpkins", 35f, -35f, 260f), new Spot("Plant_Pumpkins", 37f, -32.5f, 80f),
            new Spot("Prop_HayBale", 21.8f, -13.5f, 15f), new Spot("Prop_HayBale", 23.4f, -12.6f, 70f),
            new Spot("Prop_HayBale", 24f, -27.6f, 100f),
            new Spot("Prop_Cart", 20.4f, -26.4f, 60f), new Spot("Prop_Cart", -29f, 46f, 300f),
            new Spot("Prop_Fence", 28.4f, -36.5f, 90f), new Spot("Prop_Fence", 28.4f, -33.3f, 90f),
            new Spot("Prop_Fence", 39.8f, -36.2f, 90f), new Spot("Prop_Fence", 39.8f, -33f, 90f),
            new Spot("Prop_Fence", 39.8f, -29.8f, 90f), new Spot("Prop_Fence", 33.4f, -9.6f, 0f),
            new Spot("Prop_Fence", 36.6f, -9.6f, 0f), new Spot("Prop_Fence", 34.6f, 5.4f, 0f),
            new Spot("Log_Mossy", -13f, -9f, 35f), new Spot("Log_Mossy", 12f, 9f, 110f), new Spot("Log_Mossy", -38f, -21f, 70f),
            new Spot("Log_Mossy", -6f, 23f, 15f), new Spot("Log_Mossy", 30f, 9f, 150f), new Spot("Log_Mossy", -18f, -47f, 100f),
            new Spot("Log_Mossy", 16f, -39f, 60f), new Spot("Log_Mossy", -51f, 12f, 25f),
            new Spot("Rock_Tall", -12f, 25f, 20f), new Spot("Rock_Tall", -39f, 47f, 200f, 1.2f), new Spot("Rock_Tall", 58f, -7f, 90f),
            new Spot("Rock_Tall", -56f, -29f, 40f, 1.25f), new Spot("Rock_Tall", 13f, -52f, 300f),
            // Signs that somebody else lives here. They stand beside the trails, where they are found without looking for them.
            new Spot("Omen_Effigy", -1.8f, -1f, 165f), new Spot("Omen_Effigy", -30.5f, 6f, 60f), new Spot("Omen_Effigy", 28f, 31.5f, 110f),
            new Spot("Omen_Totem", 13.4f, 1.6f, 200f), new Spot("Omen_Totem", -22.5f, 28.4f, 150f), new Spot("Omen_Totem", -27.5f, -34f, 30f),
            new Spot("Omen_Grave", 19.8f, 12.2f, 300f), new Spot("Omen_Grave", -36.5f, 32.4f, 200f), new Spot("Omen_Grave", -10f, -35.5f, 40f),
            new Spot("Omen_Ring", -4.6f, -39.8f, 0f), new Spot("Omen_Ring", -40f, -1.4f, 70f),
            new Spot("Omen_Swing", 31.2f, 1.2f, 160f),
            new Spot("Prop_Scarecrow", 25.6f, -11.2f, 250f), new Spot("Prop_Scarecrow", -16.4f, -15.6f, 140f), new Spot("Prop_Scarecrow", 8.7f, 19.5f, 270f),
            new Spot("Prop_Scarecrow", -28f, -7f, 160f)
        );

        /// <summary>The mast and the post of every cable stand among the rest.</summary>
        private static Spot[] WithCables(params Spot[] camp)
        {
            var all = new List<Spot>(camp);
            foreach (ZipRoute route in ZipRoute.All)
            {
                all.Add(new Spot(ZipRoute.Mast, route.FromX, route.FromZ, route.Turn));
                all.Add(new Spot(ZipRoute.Post, route.ToX, route.ToZ, route.Turn));
            }
            return all.ToArray();
        }

        private static readonly Spot[] Wrecks =
        {
            new Spot("Wreck_Car", 15.5f, -14f, 25f), new Spot("Wreck_Car", -10f, -6f, 115f), new Spot("Wreck_Car", 21f, 32f, 200f),
            new Spot("Wreck_Car", -20f, 33.5f, 60f), new Spot("Wreck_Car", 33f, 9.5f, 310f), new Spot("Wreck_Car", -34f, -33f, 40f)
        };

        private static readonly string[] Pines = { "Tree_Pine_A", "Tree_Pine_B", "Tree_Pine_C" };
        private static readonly string[] Leafy = { "Tree_Leafy_A", "Tree_Leafy_B" };
        private static readonly string[] Birches = { "Tree_Birch_A", "Tree_Birch_B" };
        private static readonly string[] Bare = { "Tree_Bare_A", "Tree_Bare_B" };
        private static readonly string[] Twisted = { "Tree_Twisted_A", "Tree_Twisted_B" };
        private static readonly string[] Maples = { "Tree_Maple" };
        private static readonly string[] Willows = { "Tree_Willow" };

        private readonly List<Spot> trees = new List<Spot>();
        private readonly List<Spot> rocks = new List<Spot>();
        private readonly List<Spot> bushes = new List<Spot>();
        private readonly List<Spot> plants = new List<Spot>();
        private readonly List<Spot> borderTrees = new List<Spot>();
        private readonly float phase;

        public ForestPlan(int seed = 7)
        {
            var random = new Random(seed);
            phase = (float)random.NextDouble() * 50f;
            // First what the first minutes need, close to the clearing, and then the rest of the forest.
            Ring(random, trees, 11, 17.2f, 21.5f, 3.4f, () => Pick(random, Pines, Twisted, Leafy));
            Ring(random, bushes, 6, 14.5f, 20f, 2.2f, () => "Bush_Dry_" + "AB"[random.Next(2)]);
            Ring(random, rocks, 5, 14.5f, 21f, 2.2f, () => "Rock_" + "ABC"[random.Next(3)]);
            Orchard();
            Scatter(random, trees, 160, 3.4f, 1.1f, (x, z) => Species(random, x, z));
            Scatter(random, rocks, 30, 2.4f, 0.9f, (x, z) => "Rock_" + "ABC"[random.Next(3)]);
            Scatter(random, bushes, 34, 2f, 0.7f, (x, z) => "Bush_Dry_" + "AB"[random.Next(2)]);
            Scatter(random, bushes, 12, 2f, 0.7f, (x, z) => "Bush_Berry");
            PlantBorder(random);
            Undergrowth(random);
        }

        public static IReadOnlyList<Spot> Cars => Wrecks;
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

        public static bool IsWater(float x, float z, float margin = 0f) => Distance(x, z, PondX, PondZ) < PondRadius + margin;

        /// <summary>True when nothing tall stands there: neither structures, furniture nor water.</summary>
        public static bool IsFree(float x, float z, float margin)
        {
            if (IsWater(x, z, margin)) return false;
            foreach (Landmark place in Landmarks) if (place.Spot.DistanceTo(x, z) < place.Radius + margin) return false;
            foreach (Spot item in Furniture) if (item.DistanceTo(x, z) < 1.7f * item.Scale + margin) return false;
            foreach (Spot car in Wrecks) if (car.DistanceTo(x, z) < 2.6f + margin) return false;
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
            return (float)Math.Max(0.0, Math.Min(1.0, 0.5 + wave * 0.19));
        }

        private static string Pick(Random random, params string[][] families)
        {
            string[] family = families[random.Next(families.Length)];
            return family[random.Next(family.Length)];
        }

        /// <summary>Each part of the map has its own trees, which also tells the player where they are.</summary>
        private static string Species(Random random, float x, float z)
        {
            double chance = random.NextDouble();
            if (Distance(x, z, PondX, PondZ) < PondRadius + 9f) return chance < 0.6 ? Willows[0] : Pick(random, Twisted);
            if (Distance(x, z, -47f, 31f) < 17f || Distance(x, z, -51f, -9f) < 14f) return chance < 0.5 ? Pick(random, Bare) : chance < 0.85 ? Pick(random, Twisted) : Pick(random, Pines);
            if (x < -18f) return chance < 0.62 ? Pick(random, Pines) : chance < 0.88 ? Pick(random, Twisted) : Pick(random, Birches);
            if (z > 26f) return chance < 0.5 ? Pick(random, Birches) : chance < 0.8 ? Pick(random, Twisted) : Pick(random, Pines);
            if (x > 18f) return chance < 0.25 ? Maples[0] : chance < 0.65 ? Pick(random, Twisted) : chance < 0.8 ? Pick(random, Leafy) : Pick(random, Pines);
            return chance < 0.4 ? Pick(random, Pines) : chance < 0.75 ? Pick(random, Twisted) : chance < 0.9 ? Pick(random, Leafy) : Pick(random, Birches);
        }

        private void Orchard()
        {
            for (int row = 0; row < 2; row++)
                for (int column = 0; column < 4; column++)
                    trees.Add(new Spot("Tree_Fruit", 50f + row * 5.5f, -14f - column * 5f, column * 97f + row * 40f, 1f + (column + row) % 3 * 0.06f));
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
                if (random.NextDouble() > 0.12 + Density(x, z)) continue;
                if (Distance(x, z, ClearingX, ClearingZ) < ClearingRadius) continue;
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

        private void Undergrowth(Random random)
        {
            const float step = 1.55f;
            const float outer = Border + 5f;
            for (float gx = -outer; gx < outer; gx += step)
                for (float gz = -outer; gz < outer; gz += step)
                {
                    float x = gx + (float)random.NextDouble() * step, z = gz + (float)random.NextDouble() * step;
                    double chance = random.NextDouble();
                    float density = Density(x, z), trail = DistanceToTrail(x, z), size = 0.8f + (float)random.NextDouble() * 0.5f;
                    float yard = Distance(x, z, YardX, YardZ);
                    if (yard < YardRadius + 0.3f || trail < -0.15f || Distance(x, z, FireX, FireZ) < 2.6f) continue;
                    float shore = Distance(x, z, PondX, PondZ) - PondRadius;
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

                    bool camp = Distance(x, z, ClearingX, ClearingZ) < ClearingRadius;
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
            foreach (Spot car in Wrecks) if (car.DistanceTo(x, z) < 1.9f) return false;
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
