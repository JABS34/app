using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The forest drawn from above for the small map: trails with a border, water with its shore, the crown of
/// every tree and the roof of every house. Each edge is measured instead of copied from pixels, so it stays
/// smooth when the map turns.
/// </summary>
public sealed class ForestChart
{
    /// <summary>Metres that it covers, on each side.</summary>
    public static float Size => ForestGround.MapSize;
    private const float Metre = 4f;
    private static int PixelsOf(float metres) => Mathf.RoundToInt(metres * Metre / 4f) * 4;

    private static readonly Color32 Meadow = BerneoxPalette.Hex(0x5E8C50), Thicket = BerneoxPalette.Hex(0x2F5D45), Beyond = BerneoxPalette.Hex(0x16271F);
    private static readonly Color32 Trail = BerneoxPalette.Hex(0xE2C690), TrailEdge = BerneoxPalette.Hex(0x77603D);
    private static readonly Color32 Sand = BerneoxPalette.Hex(0xE9D8A6), Water = BerneoxPalette.Hex(0x62BBD2), Deep = BerneoxPalette.Hex(0x33789E);
    private static readonly Color32 Lawn = BerneoxPalette.Hex(0x6E8450), Concrete = BerneoxPalette.Hex(0x8C8982), Asphalt = BerneoxPalette.Hex(0x4A4C55), Kerb = BerneoxPalette.Hex(0xC9C4B8);
    private static readonly Color32 Stone = BerneoxPalette.Hex(0xAEB3B8), Shrub = BerneoxPalette.Hex(0x86B25C), Wall = BerneoxPalette.Hex(0x2B1C14), Car = BerneoxPalette.Hex(0x9A6A4C);

    /// <summary>Colour of the crown of each family of trees.</summary>
    private static readonly (string Family, Color32 Crown)[] Crowns =
    {
        ("Tree_Pine", BerneoxPalette.Hex(0x2E7A5C)), ("Tree_Leafy", BerneoxPalette.Hex(0x74B25A)), ("Tree_Birch", BerneoxPalette.Hex(0xB2CC68)),
        ("Tree_Maple", BerneoxPalette.Hex(0xE08A48)), ("Tree_Willow", BerneoxPalette.Hex(0x7FC19A)), ("Tree_Bare", BerneoxPalette.Hex(0x8B7A64)), ("Tree_Twisted", BerneoxPalette.Hex(0x7A6A5C)),
        ("Tree_Fruit", BerneoxPalette.Hex(0x93BE52)), ("Tree_", BerneoxPalette.Hex(0x5E9A54))
    };

    /// <summary>What has a roof. The rest is drawn wall by wall.</summary>
    private static readonly Dictionary<string, Color32> Roofs = new Dictionary<string, Color32>
    {
        { "Place_Cabin", BerneoxPalette.Hex(0xC4714C) }, { "Place_Barn", BerneoxPalette.Hex(0xB9483E) }, { "Place_Farmhouse", BerneoxPalette.Hex(0x8297B4) },
        { "Place_Chapel", BerneoxPalette.Hex(0x9C89BC) }, { "Place_Shop", BerneoxPalette.Hex(0xDFAE52) }, { "Place_Bus", BerneoxPalette.Hex(0xF0B53F) },
        { "Place_Camper", BerneoxPalette.Hex(0xF0E2C6) }, { "Place_Greenhouse", BerneoxPalette.Hex(0xB2E3DA) }, { "Place_Windmill", BerneoxPalette.Hex(0xD9C7A6) },
        { "Place_WaterTower", BerneoxPalette.Hex(0xA9B8C2) }, { "Place_Treehouse", BerneoxPalette.Hex(0xC98D55) }, { "Place_Lookout", BerneoxPalette.Hex(0xC98D55) }
    };

    private static readonly Color32 Brick = BerneoxPalette.Hex(0xA8745C);
    /// <summary>The blocks of a city that nobody can enter.</summary>
    private static bool IsBlock(string model) => model.StartsWith("City_Flats", StringComparison.Ordinal) || model.StartsWith("City_Office", StringComparison.Ordinal);

    private readonly float Extent = Size;
    private readonly int Pixels = PixelsOf(Size);
    private readonly Color32[] pixels;

    private ForestChart() => pixels = new Color32[Pixels * Pixels];

    /// <summary>Only numbers, so it can be done in another thread while the forest is raised in this one.</summary>
    public static Color32[] Paint(ForestPlan plan, PlaceBook book)
    {
        ForestChart chart = new ForestChart();
        chart.PaintGround(plan);
        foreach (Spot rock in plan.Rocks) chart.Blob(rock.X, rock.Z, 0.95f * rock.Scale, Stone);
        foreach (Spot bush in plan.Bushes) chart.Blob(bush.X, bush.Z, 0.8f * bush.Scale, Shrub);
        foreach (Spot car in ForestPlan.Cars) chart.Block(car.X, car.Z, 1f, 2f, car.Turn, Car);
        foreach (Spot thing in ForestPlan.Furniture) if (IsBlock(thing.Model)) chart.Building(book, thing);
        foreach (Landmark place in ForestPlan.Landmarks) chart.Building(book, place.Spot);
        foreach (Spot tree in plan.BorderTrees) if (Mathf.Max(Mathf.Abs(tree.X), Mathf.Abs(tree.Z)) < chart.Extent * 0.5f) chart.Tree(tree, 0.55f);
        foreach (Spot tree in plan.Trees) chart.Tree(tree, 0f);
        return chart.pixels;
    }

    public static Texture2D ToPicture(Color32[] pixels)
    {
        int side = PixelsOf(Size);
        Texture2D drawing = new Texture2D(side, side, TextureFormat.RGB24, false) { name = "Small map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        drawing.SetPixels32(pixels);
        drawing.Apply(false, true);
        return drawing;
    }

    private void PaintGround(ForestPlan plan)
    {
        var trails = new SmoothField(Extent, Mathf.RoundToInt(Extent), ForestPlan.DistanceToTrail);
        Zone land = Zone.Current;
        Relief ground = land.Ground;
        var density = new SmoothField(Extent, 40, plan.Density);
        for (int row = 0, i = 0; row < Pixels; row++)
        {
            float z = ToMetres(row);
            for (int column = 0; column < Pixels; column++, i++)
            {
                float x = ToMetres(column);
                Color32 color = land.IsPaved ? Color32.Lerp(Lawn, Concrete, City.ConcreteAt(x, z)) : Color32.Lerp(Meadow, Thicket, density.At(x, z));
                // The light comes from the north-west: one side of every hill shines and the other one darkens.
                if (!land.IsFlat)
                {
                    ground.SlopeAt(x, z, out float alongX, out float alongZ);
                    float light = Mathf.Clamp((alongX - alongZ) * 0.85f, -0.42f, 0.36f) + Mathf.Clamp(ground.HeightAt(x, z) * 0.018f, -0.05f, 0.14f);
                    color = Color32.Lerp(color, light > 0f ? (Color32)Color.white : Wall, Mathf.Abs(light));
                }
                float way = trails.At(x, z);
                // The yard and the ground of the campfire are one more piece of trail.
                if (land.HasCamp) way = Mathf.Min(way, Mathf.Min(ForestPlan.Distance(x, z, land.YardX, land.YardZ) - land.YardRadius, ForestPlan.Distance(x, z, land.FireX, land.FireZ) - 2.2f));
                if (way < 1f)
                {
                    color = Color32.Lerp(color, land.IsPaved ? Kerb : TrailEdge, Inside(way - 0.5f) * 0.8f);
                    color = Color32.Lerp(color, land.IsPaved ? Asphalt : Trail, Inside(way));
                }
                float shore = land.PondRadius > 0f ? ForestPlan.Distance(x, z, land.PondX, land.PondZ) - land.PondRadius : 99f;
                if (shore < 1.6f)
                {
                    color = Color32.Lerp(color, Sand, Inside(shore - 0.9f));
                    color = Color32.Lerp(color, Color32.Lerp(Water, Deep, Mathf.Clamp01(-shore / 8f)), Inside(shore));
                }
                float outside = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - ForestPlan.Border;
                pixels[i] = outside > 0f ? Color32.Lerp(color, Beyond, 0.35f + Mathf.Clamp01(outside / 9f) * 0.65f) : color;
            }
        }
    }

    // ---- Things ---------------------------------------------------------------------------------

    private void Tree(Spot tree, float dark)
    {
        Color32 crown = default;
        foreach ((string family, Color32 color) in Crowns)
            if (tree.Model.StartsWith(family, StringComparison.Ordinal)) { crown = color; break; }
        float radius = 1.75f * tree.Scale;
        Disc(tree.X + 0.55f, tree.Z - 0.65f, radius, Wall, 0.38f * (1f - dark));
        Disc(tree.X, tree.Z, radius, Color32.Lerp(Color32.Lerp(crown, Wall, 0.42f), Beyond, dark), 1f);
        Disc(tree.X - 0.12f, tree.Z + 0.16f, radius * 0.8f, Color32.Lerp(crown, Beyond, dark), 1f);
        Disc(tree.X - 0.4f, tree.Z + 0.5f, radius * 0.4f, Color32.Lerp(Color32.Lerp(crown, Color.white, 0.34f), Beyond, dark), 0.85f);
    }

    private void Blob(float x, float z, float radius, Color32 color)
    {
        Disc(x + 0.25f, z - 0.3f, radius, Wall, 0.35f);
        Disc(x, z, radius, Color32.Lerp(color, Wall, 0.35f), 1f);
        Disc(x - 0.12f, z + 0.16f, radius * 0.7f, color, 1f);
    }

    private void Building(PlaceBook book, Spot spot)
    {
        PlaceFacts facts = book.Find(spot.Model);
        if (facts == null || facts.solids.Length == 0) return;
        Quaternion turn = Quaternion.Euler(0f, spot.Turn, 0f);
        Vector3 at = new Vector3(spot.X, 0f, spot.Z);
        Color32 roof = Brick;
        if (!IsBlock(spot.Model) && !Roofs.TryGetValue(spot.Model, out roof))
        {
            foreach (PlaceSolid solid in facts.solids)
            {
                Vector3 center = at + turn * solid.Center * spot.Scale;
                Block(center.x, center.z, solid.Size.x * 0.5f * spot.Scale, solid.Size.z * 0.5f * spot.Scale, spot.Turn + solid.turn, Stone);
            }
            return;
        }
        // The roof covers everything that rises from the ground.
        Bounds all = default;
        bool any = false;
        foreach (PlaceSolid solid in facts.solids)
        {
            if (solid.Size.y < 1f && solid.Center.y < 1f) continue;
            float angle = solid.turn * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(angle)), s = Mathf.Abs(Mathf.Sin(angle));
            Bounds one = new Bounds(solid.Center, new Vector3(solid.Size.x * c + solid.Size.z * s, solid.Size.y, solid.Size.x * s + solid.Size.z * c));
            if (any) all.Encapsulate(one); else all = one;
            any = true;
        }
        if (!any) return;
        Vector3 middle = at + turn * all.center * spot.Scale;
        float halfX = all.extents.x * spot.Scale + 0.25f, halfZ = all.extents.z * spot.Scale + 0.25f;
        Slab(middle.x + 0.8f, middle.z - 0.9f, halfX, halfZ, spot.Turn, Wall, 0.4f);
        Slab(middle.x, middle.z, halfX + 0.3f, halfZ + 0.3f, spot.Turn, Wall, 1f);
        Slab(middle.x, middle.z, halfX, halfZ, spot.Turn, Color32.Lerp(roof, Wall, 0.26f), 1f);
        // One slope of the roof takes the light.
        bool wide = halfX > halfZ;
        Vector3 slope = turn * (wide ? new Vector3(0f, 0f, halfZ * 0.5f) : new Vector3(halfX * 0.5f, 0f, 0f));
        if (slope.z - slope.x < 0f) slope = -slope;
        Slab(middle.x + slope.x, middle.z + slope.z, wide ? halfX : halfX * 0.5f, wide ? halfZ * 0.5f : halfZ, spot.Turn, Color32.Lerp(roof, Color.white, 0.1f), 1f);
    }

    private void Block(float x, float z, float halfX, float halfZ, float turn, Color32 color)
    {
        Slab(x + 0.25f, z - 0.3f, halfX + 0.1f, halfZ + 0.1f, turn, Wall, 0.4f);
        Slab(x, z, halfX + 0.2f, halfZ + 0.2f, turn, Color32.Lerp(color, Wall, 0.6f), 1f);
        Slab(x, z, halfX, halfZ, turn, color, 1f);
    }

    // ---- Shapes ---------------------------------------------------------------------------------

    private float ToMetres(int pixel) => (pixel + 0.5f) / Metre - Extent * 0.5f;
    /// <summary>How much of a pixel lies inside of an edge at that distance.</summary>
    private static float Inside(float distance) => Mathf.Clamp01(0.5f - distance * Metre);

    private void Disc(float x, float z, float radius, Color32 color, float alpha) =>
        Paint(x, z, radius, color, alpha, (dx, dz) => Mathf.Sqrt(dx * dx + dz * dz) - radius);

    private void Slab(float x, float z, float halfX, float halfZ, float turn, Color32 color, float alpha)
    {
        float angle = turn * Mathf.Deg2Rad, c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        Paint(x, z, Mathf.Sqrt(halfX * halfX + halfZ * halfZ), color, alpha, (dx, dz) => Mathf.Max(Mathf.Abs(dx * c - dz * s) - halfX, Mathf.Abs(dx * s + dz * c) - halfZ));
    }

    private void Paint(float x, float z, float reach, Color32 color, float alpha, Func<float, float, float> distance)
    {
        int left = Mathf.Max(0, ToPixel(x - reach) - 1), right = Mathf.Min(Pixels - 1, ToPixel(x + reach) + 1);
        int low = Mathf.Max(0, ToPixel(z - reach) - 1), high = Mathf.Min(Pixels - 1, ToPixel(z + reach) + 1);
        for (int row = low; row <= high; row++)
            for (int column = left; column <= right; column++)
            {
                float covered = Inside(distance(ToMetres(column) - x, ToMetres(row) - z)) * alpha;
                if (covered <= 0f) continue;
                int i = row * Pixels + column;
                pixels[i] = Color32.Lerp(pixels[i], color, covered);
            }
    }

    private int ToPixel(float metres) => Mathf.FloorToInt((metres + Extent * 0.5f) * Metre);
}
