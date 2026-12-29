using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// The country beyond the city: the camp in the middle, farms, woods and hills around it, and the community of
    /// Valle Claro in the north-east. Everything is placed by hand, so that the map can be learnt.
    /// </summary>
    public static class Countryside
    {
        private const float FireX = 4.4f, FireZ = -15.4f, PondX = 45f, PondZ = 44f, PondRadius = 11f;
        /// <summary>The middle of the community, and how far its fences reach.</summary>
        public const float TownX = 54f, TownZ = 72f, TownRadius = 21f;

        public static Zone Make()
        {
            var cables = new[]
            {
                new ZipRoute("Torre de vigilancia", -38.4f, -44.8f, -12.4f, -30.6f),
                new ZipRoute("Torre de agua", 20.4f, 51.6f, 16f, 24f),
                new ZipRoute("Mina cerrada", -20f, 46.6f, -14.6f, 22.4f)
            };
            return new Zone(ZoneId.Countryside, "Campo", 90f)
            {
                HasCamp = true,
                YardX = 0f, YardZ = -27f, YardRadius = 7.5f,
                ClearingX = 0f, ClearingZ = -21f, ClearingRadius = 16f,
                FireX = FireX, FireZ = FireZ,
                PondX = PondX, PondZ = PondZ, PondRadius = PondRadius,
                StartX = 0f, StartZ = -20f,
                Landmarks = Places(), Trails = Ways(), Cables = cables, Furniture = Things(cables), Cars = Wrecks(),
                Hills = new[]
                {
                    // Around the camp, so that the first look already finds them.
                    new Hill(-13f, -3f, 11f, 3.4f), new Hill(16f, 7f, 10f, 2.6f), new Hill(0f, -52f, 15f, 5f), new Hill(-3f, 22f, 10f, 2.4f),
                    new Hill(-30f, -4f, 9f, -1.7f), new Hill(19f, 33f, 9f, 2f), new Hill(13f, -44f, 11f, 3f),
                    // The high ground of the edges.
                    new Hill(-27f, 70f, 17f, 7f), new Hill(33f, -56f, 14f, 5f), new Hill(62f, 26f, 13f, 5f), new Hill(-64f, -30f, 16f, 6.4f),
                    new Hill(-68f, 36f, 15f, 5.6f), new Hill(8f, 64f, 12f, 4.2f), new Hill(64f, -62f, 18f, 7f), new Hill(-18f, -68f, 15f, 5.4f),
                    new Hill(-50f, 76f, 13f, 5f), new Hill(78f, 6f, 13f, 5f), new Hill(-80f, -44f, 14f, 6f), new Hill(24f, -76f, 13f, 4.6f), new Hill(80f, -42f, 13f, 5f),
                    new Hill(60f, 4f, 9f, -1.6f), new Hill(-58f, 14f, 10f, 3f), new Hill(-52f, -78f, 12f, 4f), new Hill(56f, -34f, 10f, 2.4f)
                },
                Level = new[] { new Hill(TownX, TownZ + 2f, 14f, 0.9f), new Hill(PlaceOfSawmillX - 8f, PlaceOfSawmillZ, 5f, 1.2f) },
                Trees = 285, Rocks = 52, DryBushes = 54, BerryBushes = 20,
                Orchard = Fruit(), Species = Species,
                Points = new Dictionary<string, Spot>
                {
                    { "fire", new Spot("", FireX - 2.6f, FireZ + 2.6f, 130f) }, { "garden", new Spot("", 52.4f, 64.4f, 200f) }, { "stall", new Spot("", 59.4f, 74.4f, 200f) }
                }
            };
        }

        private const float PlaceOfSawmillX = 74f, PlaceOfSawmillZ = -22f;

        private static Landmark[] Places() => new[]
        {
            new Landmark("Cabaña del guardabosques", "Place_Cabin", -25f, -24f, 90f, 7.5f, LootKind.Home, 1f, "cabin"),
            new Landmark("Granero viejo", "Place_Barn", 30f, -20f, 270f, 8.5f, LootKind.Farm, 0.8f, "barn"),
            new Landmark("Granja abandonada", "Place_Farmhouse", 42f, -2f, 270f, 7.5f, LootKind.Home, 1.8f, "farm"),
            new Landmark("Molino", "Place_Windmill", 47f, -43f, 315f, 6f, LootKind.Farm, 3.4f, "windmill"),
            new Landmark("Pozo de piedra", "Place_Well", 19.6f, -4.2f, 230f, 3f, LootKind.Lost, 0.6f, "well"),
            new Landmark("Capilla del bosque", "Place_Chapel", -34f, 18f, 135f, 8f, LootKind.Lost, 2f, "chapel"),
            new Landmark("Cementerio", "Place_Graveyard", -47f, 31f, 135f, 9f, LootKind.Lost, 2f, "graveyard"),
            new Landmark("Tienda de carretera", "Place_Shop", 12f, 45f, 180f, 9f, LootKind.Shop, 0f, "shop"),
            new Landmark("Autobús perdido", "Place_Bus", -9f, 38f, 70f, 5.6f, LootKind.Travel, 0.8f, "wreck"),
            new Landmark("Torre de vigilancia", "Place_Lookout", -45f, -46f, 45f, 5f, LootKind.Lookout, 4.5f, "lookout"),
            new Landmark("Casa del árbol", "Place_Treehouse", -15f, 14f, 135f, 5f, LootKind.Travel, 0.4f, "treehouse"),
            new Landmark("Caravana", "Place_Camper", 25f, 23f, 225f, 5f, LootKind.Travel, 1.2f, "camper"),
            new Landmark("Invernadero", "Place_Greenhouse", 49f, 17f, 270f, 5.5f, LootKind.Garden, 1f, "greenhouse"),
            new Landmark("Ruinas antiguas", "Place_Ruins", -51f, -9f, 90f, 7f, LootKind.Lost, 3.4f, "ruins"),
            new Landmark("Mina cerrada", "Place_Mine", -26f, 54f, 180f, 7f, LootKind.Mine, 0f, "mine"),
            new Landmark("Muelle del lago", "Place_Dock", 36.7f, 35.7f, 45f, 3f, LootKind.Lake, 0f, "dock"),
            new Landmark("Torre de agua", "Place_WaterTower", 25f, 56f, 200f, 4f, LootKind.Mine, 0f, "watertower"),
            // The outer ring.
            new Landmark("Puesto de control", "Place_Checkpoint", 0f, -77f, 0f, 7f, LootKind.Travel, 0f, "checkpoint"),
            new Landmark("Aserradero", "Place_Sawmill", PlaceOfSawmillX, PlaceOfSawmillZ, 270f, 7.5f, LootKind.Farm, 1.2f, "sawmill"),
            new Landmark("Cantera", "Place_Quarry", -70f, -68f, 45f, 7.5f, LootKind.Mine, -2.2f, "quarry"),
            new Landmark("Laboratorio de campaña", "Place_Lab", -76f, 4f, 90f, 7.5f, LootKind.Clinic, 2.6f, "lab"),
            new Landmark("Campamento perdido", "Place_Camp", -72f, 63f, 135f, 6.5f, LootKind.Travel, 3f, "camp"),
            new Landmark("Antena", "Place_Antenna", -4f, 79f, 180f, 5f, LootKind.Lookout, 6f, "antenna"),
            // Valle Claro.
            new Landmark("Casa comunal", "Place_Hall", 54f, 79f, 180f, 7.5f, LootKind.Home, 0.9f, "hall"),
            new Landmark("Enfermería", "Place_Clinic", 71f, 70f, 270f, 5.5f, LootKind.Clinic, 0.9f, "clinic"),
            new Landmark("Taller de Valle Claro", "Place_Workshop", 37f, 77f, 90f, 5.5f, LootKind.Travel, 0.9f, "workshop")
        };

        private static Trail[] Ways() => new[]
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
            new Trail(1.0f, 12f, 36f, 21f, 38f, 22.5f, 48f, 24.5f, 52f),
            // Towards the outer ring.
            new Trail(1.6f, 9f, -23f, 11.5f, -33f, 8f, -47f, 3f, -59f, 0f, -70f),
            new Trail(1.2f, 36f, 8f, 50f, 7f, 62f, -7f, 67f, -20f),
            new Trail(1.1f, -31f, -40f, -38f, -55f, -52f, -62f, -63f, -66f),
            new Trail(1.1f, -33f, -9f, -37f, 6f, -53f, 6f, -68f, 4f),
            new Trail(1f, -21f, 41f, -31f, 42f, -41f, 43f, -54f, 53f, -66f, 60f),
            new Trail(1.1f, -5f, 33f, -1.5f, 46f, -3f, 60f, -4f, 73f),
            new Trail(1.5f, 22.5f, 48f, 31f, 58f, 41f, 64f, 52f, 66f, 54f, 71.5f),
            new Trail(1.2f, 52f, 66f, 60f, 68f, 65f, 70f),
            new Trail(1.2f, 41f, 64f, 44f, 72f, 42f, 77f)
        };

        /// <summary>Camp furniture, signs, the fences of the community and the mast and the post of every cable.</summary>
        private static Spot[] Things(ZipRoute[] cables)
        {
            var all = new List<Spot>
            {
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
                new Spot("Prop_Scarecrow", -28f, -7f, 160f),
                // Valle Claro: a gate, a fence of trunks, light and a vegetable garden.
                new Spot("Prop_Gate", 35.4f, 61.4f, 60f),
                new Spot("Prop_Palisade", 41.4f, 58f, 0f), new Spot("Prop_Palisade", 45.4f, 57.6f, 0f), new Spot("Prop_Palisade", 49.4f, 57.4f, 0f), new Spot("Prop_Palisade", 53.4f, 57.4f, 0f),
                new Spot("Prop_Palisade", 57.4f, 57.6f, 0f), new Spot("Prop_Palisade", 61.4f, 58f, 354f), new Spot("Prop_Palisade", 65.3f, 58.9f, 342f), new Spot("Prop_Palisade", 69f, 60.6f, 328f),
                new Spot("Prop_Palisade", 32f, 67f, 100f), new Spot("Prop_Palisade", 31.4f, 71f, 96f), new Spot("Prop_Palisade", 31f, 75f, 92f), new Spot("Prop_Palisade", 31f, 79f, 90f),
                new Spot("Prop_Lamppost", 45.6f, 67.6f, 0f), new Spot("Prop_Lamppost", 60f, 63.4f, 180f), new Spot("Prop_Lamppost", 63.6f, 76.4f, 90f), new Spot("Prop_Lamppost", 47f, 85f, 0f),
                new Spot("Prop_Garden", 49f, 62f, 0f), new Spot("Prop_Garden", 55.6f, 61.6f, 0f), new Spot("Prop_Table", 60f, 72.6f, 20f), new Spot("Prop_Supplies", 47f, 74f, 100f),
                new Spot("Prop_Tent_A", 66f, 79f, 250f), new Spot("Prop_Tent_B", 72.6f, 80f, 200f), new Spot("Prop_HayBale", 41.6f, 84f, 40f), new Spot("Prop_Tower", 41f, 69.6f, 240f),
                // Along the new trails.
                new Spot("Prop_Lamppost", 5f, -57f, 90f), new Spot("Prop_Signpost", 12.6f, -30f, 160f), new Spot("Prop_Signpost", 33.4f, 54.8f, 210f), new Spot("Prop_Signpost", 38.4f, 10.6f, 250f),
                new Spot("Prop_Signpost", -39.4f, 8.4f, 90f), new Spot("Log_Mossy", -57f, -50f, 20f), new Spot("Log_Mossy", 66f, 14f, 120f), new Spot("Log_Mossy", -60f, 49f, 75f), new Spot("Log_Mossy", 20f, -66f, 40f),
                new Spot("Rock_Tall", -58f, -76f, 70f, 1.3f), new Spot("Rock_Tall", 78f, 30f, 150f, 1.3f), new Spot("Rock_Tall", -80f, 26f, 10f, 1.2f), new Spot("Rock_Tall", 48f, -72f, 220f, 1.2f), new Spot("Rock_Tall", -14f, 66f, 60f),
                new Spot("Omen_Effigy", -47.5f, 9.4f, 200f), new Spot("Omen_Totem", 66.4f, -8.4f, 40f), new Spot("Omen_Grave", -45f, -54.4f, 120f), new Spot("Prop_Scarecrow", 1.6f, 52f, 200f), new Spot("Omen_Effigy", -48.6f, 53f, 160f),
                new Spot("Prop_HayBale", 60f, -14f, 60f), new Spot("Prop_Cart", 61f, -26f, 200f), new Spot("Prop_Fence", 54f, 11f, 10f), new Spot("Prop_Fence", 57.2f, 10.2f, 16f)
            };
            foreach (ZipRoute route in cables)
            {
                all.Add(new Spot(ZipRoute.Mast, route.FromX, route.FromZ, route.Turn));
                all.Add(new Spot(ZipRoute.Post, route.ToX, route.ToZ, route.Turn));
            }
            return all.ToArray();
        }

        private static Spot[] Wrecks() => new[]
        {
            new Spot("Wreck_Car", 15.5f, -14f, 25f), new Spot("Wreck_Car", -10f, -6f, 115f), new Spot("Wreck_Car", 21f, 32f, 200f),
            new Spot("Wreck_Car", -20f, 33.5f, 60f), new Spot("Wreck_Car", 33f, 9.5f, 310f), new Spot("Wreck_Car", -34f, -33f, 40f),
            new Spot("Wreck_Car", -8.6f, -68f, 20f), new Spot("Wreck_Car", 9f, -71f, 150f), new Spot("Wreck_Car", 58f, -2f, 230f), new Spot("Wreck_Car", -58f, -56.6f, 100f), new Spot("Wreck_Car", -46f, 47f, 45f),
            new Spot("Wreck_Car", 26f, 62f, 330f)
        };

        private static Spot[] Fruit()
        {
            var trees = new Spot[8];
            for (int i = 0; i < trees.Length; i++)
            {
                int row = i / 4, column = i % 4;
                trees[i] = new Spot("Tree_Fruit", 50f + row * 5.5f, -14f - column * 5f, column * 97f + row * 40f, 1f + (column + row) % 3 * 0.06f);
            }
            return trees;
        }

        // Where hardly anything lives: the graveyard, the ruins, the quarry and the lost camp.
        private static readonly Hill[] Dead = { new Hill(-47f, 31f, 17f, 0f), new Hill(-51f, -9f, 14f, 0f), new Hill(-70f, -68f, 18f, 0f), new Hill(-72f, 63f, 15f, 0f) };

        /// <summary>Each part of the map has its own trees, which also tells the player where they are.</summary>
        private static string Species(Random random, float x, float z)
        {
            double chance = random.NextDouble();
            if (ForestPlan.Distance(x, z, PondX, PondZ) < PondRadius + 9f) return chance < 0.6 ? ForestPlan.Willows[0] : ForestPlan.Pick(random, ForestPlan.Twisted);
            foreach (Hill land in Dead)
                if (ForestPlan.Distance(x, z, land.X, land.Z) < land.Radius)
                    return chance < 0.5 ? ForestPlan.Pick(random, ForestPlan.Bare) : ForestPlan.Pick(random, chance < 0.85 ? ForestPlan.Twisted : ForestPlan.Pines);
            // The community looks after its trees.
            if (ForestPlan.Distance(x, z, TownX, TownZ) < TownRadius + 6f) return ForestPlan.Pick(random, chance < 0.6 ? ForestPlan.Leafy : ForestPlan.Birches);
            if (x < -18f) return ForestPlan.Pick(random, chance < 0.62 ? ForestPlan.Pines : chance < 0.88 ? ForestPlan.Twisted : ForestPlan.Birches);
            if (z > 26f) return ForestPlan.Pick(random, chance < 0.5 ? ForestPlan.Birches : chance < 0.8 ? ForestPlan.Twisted : ForestPlan.Pines);
            if (x > 18f) return ForestPlan.Pick(random, chance < 0.25 ? ForestPlan.Maples : chance < 0.65 ? ForestPlan.Twisted : chance < 0.8 ? ForestPlan.Leafy : ForestPlan.Pines);
            return ForestPlan.Pick(random, chance < 0.4 ? ForestPlan.Pines : chance < 0.75 ? ForestPlan.Twisted : chance < 0.9 ? ForestPlan.Leafy : ForestPlan.Birches);
        }
    }
}
