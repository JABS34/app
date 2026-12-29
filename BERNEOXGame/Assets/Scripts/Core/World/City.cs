using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// The city where everything begins: three streets each way, blocks of flats that nobody lives in any more and
    /// a few doors that still open.
    /// </summary>
    public static class City
    {
        /// <summary>Half the width of a street, and how much farther the pavement reaches.</summary>
        public const float Street = 4.5f, Pavement = 2.5f;
        private const float Border = 72f;
        private static readonly float[] Along = { -36f, 0f, 36f }, Across = { -40f, 0f, 40f };
        // The squares of green that are left: the main square and the playground.
        private const float SquareX = 18f, SquareZ = -20f, SquareRadius = 10.5f, YardX = -57f, YardZ = 57f, YardRadius = 11f;

        public static Zone Make() => new Zone(ZoneId.City, "Ciudad", Border)
        {
            IsFlat = true, IsPaved = true,
            StartX = -54.3f, StartZ = -55.3f, StartTurn = 0f,
            Landmarks = new[]
            {
                new Landmark("Tu casa", "Place_Home", -52f, -54f, 0f, 6f, LootKind.Home, 0f, "home"),
                new Landmark("Taller mecánico", "Place_Garage", 18f, -54f, 0f, 7f, LootKind.Garage, 0f, "garage"),
                new Landmark("Supermercado", "Place_Market", -17.5f, -20f, 90f, 9.5f, LootKind.Shop, 0f, "market"),
                new Landmark("Plaza central", "Place_Fountain", SquareX, SquareZ, 0f, 4.5f, LootKind.Lost, 0f, "square"),
                new Landmark("Farmacia", "Place_Pharmacy", 50.5f, -20f, 270f, 6f, LootKind.Clinic, 0f, "pharmacy"),
                new Landmark("Gasolinera", "Place_Shop", -54f, 20f, 90f, 9f, LootKind.Garage, 0f, "gas"),
                new Landmark("Refugio San Martín", "Place_Refuge", -18f, 20f, 90f, 11f, LootKind.Home, 0f, "refuge"),
                new Landmark("Hospital", "Place_Hospital", 53.5f, 20f, 270f, 10.5f, LootKind.Clinic, 0f, "hospital"),
                new Landmark("Terminal de buses", "Place_Station", 55f, 57f, 180f, 9f, LootKind.Travel, 0f, "station")
            },
            Trails = Streets(), Furniture = Things(), Cars = Wrecks(), Paint = Lines(), Backdrop = Skyline(),
            Trees = 24, Rocks = 9, DryBushes = 16, BerryBushes = 2,
            Species = (random, x, z) => ForestPlan.Pick(random, random.NextDouble() < 0.5 ? ForestPlan.Leafy : random.NextDouble() < 0.6 ? ForestPlan.Bare : ForestPlan.Maples),
            Green = GreenAt
        };

        private static Trail[] Streets()
        {
            var all = new List<Trail>();
            foreach (float x in Along) all.Add(new Trail(Street, x, -Border - 8f, x, Border + 8f));
            foreach (float z in Across) all.Add(new Trail(Street, -Border - 8f, z, Border + 8f, z));
            return all.ToArray();
        }

        private static float GreenAt(float x, float z)
        {
            foreach (float street in Along) if (Math.Abs(x - street) < Street + Pavement) return 0f;
            foreach (float street in Across) if (Math.Abs(z - street) < Street + Pavement) return 0f;
            if (ForestPlan.Distance(x, z, SquareX, SquareZ) < SquareRadius || ForestPlan.Distance(x, z, YardX, YardZ) < YardRadius) return 1f;
            // Weeds in the cracks of the rest.
            return 0.14f;
        }

        /// <summary>From 0 on the green to 1 where there is concrete under the feet.</summary>
        public static float ConcreteAt(float x, float z)
        {
            float green = Math.Min(ForestPlan.Distance(x, z, SquareX, SquareZ) - SquareRadius, ForestPlan.Distance(x, z, YardX, YardZ) - YardRadius);
            return Math.Max(0f, Math.Min(1f, 0.5f + green));
        }

        private static Spot[] Things()
        {
            var all = new List<Spot>
            {
                // Blocks nobody can enter.
                new Spot("City_Flats_B", -65f, -60f, 0f), new Spot("City_Office", -51f, -67.4f, 0f),
                new Spot("City_Flats_A", -23f, -56f, 0f), new Spot("City_Flats_B", -12f, -56f, 0f), new Spot("City_Office", -17f, -68f, 0f),
                new Spot("City_Flats_B", 12f, -66.6f, 180f), new Spot("City_Flats_A", 24f, -67f, 180f),
                new Spot("City_Flats_C", 51f, -53f, 0f), new Spot("City_Office", 66f, -56f, 0f), new Spot("City_Flats_A", 52f, -66.6f, 180f),
                new Spot("City_Flats_A", -50f, -26f, 90f), new Spot("City_Flats_B", -50f, -13f, 90f), new Spot("City_Office", -66f, -20f, 0f),
                new Spot("City_Flats_A", 65f, -27f, 180f), new Spot("City_Flats_B", 65f, -13f, 0f),
                new Spot("City_Office", -67f, 15f, 0f), new Spot("City_Flats_B", -67f, 28f, 90f),
                new Spot("City_Flats_C", 18f, 27.4f, 0f), new Spot("City_Flats_A", 18f, 12.4f, 180f),
                new Spot("City_Flats_B", 67.4f, 12f, 0f), new Spot("City_Flats_B", 67.4f, 27.6f, 0f),
                new Spot("City_Flats_A", -23f, 53f, 180f), new Spot("City_Flats_B", -12f, 53f, 180f), new Spot("City_Office", -17f, 66f, 0f),
                new Spot("City_Flats_C", 18f, 52.6f, 180f), new Spot("City_Office", 18f, 65.4f, 0f),
                new Spot("City_Flats_B", 68f, 67f, 180f),
                // The playground and the square.
                new Spot("City_Swings", -59f, 58f, 30f), new Spot("City_Slide", -52.6f, 61f, 200f), new Spot("City_Bench", -51f, 53f, 140f),
                new Spot("City_Bench", 12.6f, -16f, 300f), new Spot("City_Bench", 23.6f, -15f, 60f), new Spot("City_Bench", 13f, -25f, 220f), new Spot("City_Kiosk", 24.6f, -25.6f, 320f),
                // What people threw across the street to stop them.
                new Spot("City_Barricade", -36f, -22f, 0f), new Spot("City_Barricade", -20f, -40f, 90f), new Spot("City_Barricade", 0f, 11f, 180f), new Spot("City_Barricade", 21f, 0f, 90f),
                new Spot("City_Barricade", 36f, -44.6f, 0f), new Spot("City_Barricade", 36f, 47.6f, 0f), new Spot("City_Barricade", -52f, 0f, 90f), new Spot("City_Barricade", -14f, 40f, 270f),
                new Spot("City_Dumpster", -43.4f, -58.6f, 90f), new Spot("City_Dumpster", 8.4f, -47.6f, 0f), new Spot("City_Dumpster", -27.6f, -8.6f, 0f), new Spot("City_Dumpster", 43.6f, -10f, 270f),
                new Spot("City_Dumpster", 8.6f, 8f, 90f), new Spot("City_Dumpster", -43.6f, 32.6f, 270f), new Spot("City_Dumpster", 44f, 32f, 90f), new Spot("City_Dumpster", 29f, 47.4f, 0f),
                new Spot("City_Hydrant", -5.6f, -30f, 0f), new Spot("City_Hydrant", 30.6f, -14f, 0f), new Spot("City_Hydrant", -30.4f, 28f, 0f), new Spot("City_Hydrant", 41.6f, 50f, 0f),
                new Spot("City_Crash", -3.4f, -21f, 24f), new Spot("City_Crash", 38f, 23f, 160f),
                new Spot("City_Phone", -42f, -46f, 180f), new Spot("City_Phone", 7f, 33f, 270f), new Spot("City_Phone", 30f, -33f, 90f)
            };
            // A lamp every so often, on the pavement, and the lights of each crossing.
            foreach (float x in Along)
                for (int i = 0; i < 8; i++)
                {
                    float z = -63f + i * 18f, side = i % 2 == 0 ? 1f : -1f;
                    if (Clear(z, Across)) all.Add(new Spot("City_Lamp", x + side * (Street + 0.9f), z, side > 0f ? 270f : 90f));
                }
            foreach (float z in Across)
                for (int i = 0; i < 7; i++)
                {
                    float x = -54f + i * 18f, side = i % 2 == 0 ? 1f : -1f;
                    if (Clear(x, Along)) all.Add(new Spot("City_Lamp", x, z + side * (Street + 0.9f), side > 0f ? 180f : 0f));
                }
            foreach (float x in Along)
                foreach (float z in Across)
                {
                    all.Add(new Spot("City_Signal", x + Street + 0.8f, z + Street + 0.8f, 180f));
                    all.Add(new Spot("City_Signal", x - Street - 0.8f, z - Street - 0.8f, 0f));
                }
            // Every street ends in a wall of containers.
            foreach (float x in Along) { all.Add(new Spot("City_Containers", x, Border + 1.2f, 180f)); all.Add(new Spot("City_Containers", x, -Border - 1.2f, 0f)); }
            foreach (float z in Across) { all.Add(new Spot("City_Containers", Border + 1.2f, z, 270f)); all.Add(new Spot("City_Containers", -Border - 1.2f, z, 90f)); }
            return all.ToArray();
        }

        private static bool Clear(float at, float[] streets)
        {
            foreach (float street in streets) if (Math.Abs(at - street) < Street + Pavement + 1f) return false;
            return true;
        }

        private static Spot[] Wrecks() => new[]
        {
            new Spot("Wreck_Car", -38f, -47f, 12f), new Spot("Wreck_Taxi", -34f, -31f, 190f), new Spot("Wreck_Van", -26f, -42f, 80f), new Spot("Wreck_Car", -8f, -38f, 100f),
            new Spot("Wreck_Taxi", 2f, -50f, 8f), new Spot("Wreck_Car", -2f, -9f, 170f), new Spot("Wreck_Van", 2.4f, -31f, 350f), new Spot("Wreck_Car", 14f, -38f, 265f),
            new Spot("Wreck_Taxi", 28f, -42f, 95f), new Spot("Wreck_Car", 34f, -30f, 185f), new Spot("Wreck_Van", 38f, -8f, 20f), new Spot("Wreck_Car", 48f, -2f, 80f),
            new Spot("Wreck_Taxi", 12f, 2f, 275f), new Spot("Wreck_Car", -12f, -2f, 95f), new Spot("Wreck_Van", -30f, 2f, 250f), new Spot("Wreck_Car", -38f, 12f, 5f),
            new Spot("Wreck_Taxi", -34f, 30f, 170f), new Spot("Wreck_Car", -2.6f, 30f, 15f), new Spot("Wreck_Van", 2f, 52f, 185f), new Spot("Wreck_Car", 12f, 38f, 100f),
            new Spot("Wreck_Taxi", 28f, 42f, 260f), new Spot("Wreck_Car", 34f, 12f, 200f), new Spot("Wreck_Car", 50f, 38f, 85f), new Spot("Wreck_Van", -50f, 42f, 100f), new Spot("Wreck_Car", -27f, -14f, 0f)
        };

        /// <summary>What was painted on the asphalt: a crossing at each side of every corner and a line in the middle.</summary>
        private static Spot[] Lines()
        {
            var all = new List<Spot>();
            foreach (float x in Along)
                foreach (float z in Across)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        all.Add(new Spot("City_Crossing", x, z + side * (Street + 1.7f), 0f));
                        all.Add(new Spot("City_Crossing", x + side * (Street + 1.7f), z, 90f));
                    }
            for (float at = -68f; at <= 68f; at += 4f)
            {
                if (Clear(at, Across)) foreach (float x in Along) all.Add(new Spot("City_Line", x, at, 0f));
                if (Clear(at, Along)) foreach (float z in Across) all.Add(new Spot("City_Line", at, z, 90f));
            }
            // The kerbs, block by block.
            float[] columns = { -Border, Along[0], Along[1], Along[2], Border }, rows = { -Border, Across[0], Across[1], Across[2], Border };
            for (int side = 0; side < 2; side++)
            {
                float[] street = side == 0 ? Along : Across, blocks = side == 0 ? rows : columns;
                foreach (float middle in street)
                    for (int block = 0; block < 4; block++)
                    {
                        float from = blocks[block] + (block == 0 ? 0f : Street), to = blocks[block + 1] - (block == 3 ? 0f : Street);
                        for (float at = from + 1f; at < to; at += 2f)
                            for (int edge = -1; edge <= 1; edge += 2)
                                all.Add(side == 0 ? new Spot("City_Kerb", middle + edge * Street, at, 0f) : new Spot("City_Kerb", at, middle + edge * Street, 90f));
                    }
            }
            return all.ToArray();
        }

        /// <summary>Two rows of dark blocks beyond the containers.</summary>
        private static Spot[] Skyline()
        {
            var all = new List<Spot>();
            for (int side = 0; side < 4; side++)
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 9 + row * 2; i++)
                    {
                        float x = -72f - row * 18f + i * 18f, z = Border + 11f + row * 17f;
                        float turn = 180f;
                        for (int quarter = 0; quarter < side; quarter++) { (x, z) = (z, -x); turn += 90f; }
                        all.Add(new Spot("City_Far_" + "ABC"[(i * 2 + side + row) % 3], x, z, turn % 360f, 0.95f + (i * 7 + side * 3) % 5 * 0.06f + row * 0.18f));
                    }
            return all.ToArray();
        }
    }
}
