using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the floor of the forest: flat where the run happens, rising into hills beyond the border,
/// painted with a map of trails, fallen leaves and shade, and with the water of the pond.
/// </summary>
public static class ForestGround
{
    public const int WaterLayer = 4;
    private const int MapPixels = 512;
    private const float MapSize = 160f;
    private const float Reach = 100f;
    // Lamps are chosen per object, so the floor is cut into pieces that each find their own.
    private const float PieceSize = 20f;
    private const int PondSides = 40;
    private static readonly float[] PondRings = { 0f, 0.35f, 0.62f, 0.80f, 0.91f, 1f };

    /// <summary>Height of the floor. Always zero where characters can walk.</summary>
    public static float HeightAt(float x, float z)
    {
        float beyond = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - ForestPlan.Border - 4f;
        if (beyond <= 0f) return 0f;
        float wave = 1f + 0.35f * Mathf.Sin(x * 0.09f + 1f) + 0.3f * Mathf.Sin(z * 0.11f + 2f);
        return Mathf.Min(beyond * 0.32f, 8f) * wave;
    }

    /// <summary>The bones of the ground: the shore, which stops people. The rest is raised in steps.</summary>
    /// <returns>The paint of the floor, still without its map, or null when it takes none.</returns>
    public static Material Build(SurvivalWorld world, SceneryView view)
    {
        Material shared = BerneoxModels.GetMaterial("Ground");
        bool painted = shared != null && shared.HasProperty("_MapTex");
        Material paint = painted ? new Material(shared) : shared;
        Transform floor = new GameObject("Forest floor").transform;
        floor.SetParent(world.transform, false);
        for (float x = -Reach; x < Reach; x += PieceSize)
        {
            float left = x;
            world.Later(SurvivalWorld.First, () =>
            {
                for (float z = -Reach; z < Reach; z += PieceSize) view.Add(CreatePiece(floor, left, z, paint));
            });
        }
        CreatePond(world.transform, view);
        return painted ? paint : null;
    }

    public static void ShowMap(Material paint, Color32[] pixels)
    {
        Texture2D map = new Texture2D(MapPixels, MapPixels, TextureFormat.RGBA32, true, true) { name = "Forest map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        map.SetPixels32(pixels);
        map.Apply(true, true);
        paint.SetTexture("_MapTex", map);
    }

    private static Renderer CreatePiece(Transform parent, float left, float back, Material paint)
    {
        bool flat = Mathf.Max(Mathf.Abs(left), Mathf.Abs(left + PieceSize)) <= ForestPlan.Border + 4f
            && Mathf.Max(Mathf.Abs(back), Mathf.Abs(back + PieceSize)) <= ForestPlan.Border + 4f;
        int cells = flat ? 1 : 5;
        var points = new Vector3[(cells + 1) * (cells + 1)];
        var normals = new Vector3[points.Length];
        var uv = new Vector2[points.Length];
        var triangles = new int[cells * cells * 6];
        for (int i = 0, n = 0; i <= cells; i++)
            for (int j = 0; j <= cells; j++, n++)
            {
                float x = left + PieceSize * i / cells, z = back + PieceSize * j / cells;
                points[n] = new Vector3(x, HeightAt(x, z), z);
                normals[n] = new Vector3(HeightAt(x - 1f, z) - HeightAt(x + 1f, z), 2f, HeightAt(x, z - 1f) - HeightAt(x, z + 1f)).normalized;
                uv[n] = new Vector2(x, z) / 124f;
            }
        for (int i = 0, t = 0; i < cells; i++)
            for (int j = 0; j < cells; j++)
            {
                int a = i * (cells + 1) + j, b = a + cells + 1;
                triangles[t++] = a; triangles[t++] = a + 1; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = a + 1; triangles[t++] = b + 1;
            }
        return CreateSurface("Floor", parent, new Mesh { name = "Floor", vertices = points, normals = normals, uv = uv, triangles = triangles }, paint);
    }

    private static void CreatePond(Transform parent, SceneryView view)
    {
        int around = PondSides + 1;
        var points = new Vector3[PondRings.Length * around];
        var normals = new Vector3[points.Length];
        var colors = new Color[points.Length];
        var triangles = new int[(PondRings.Length - 1) * PondSides * 6];
        for (int ring = 0; ring < PondRings.Length; ring++)
            for (int side = 0; side < around; side++)
            {
                float angle = side * Mathf.PI * 2f / PondSides, away = ForestPlan.PondRadius * PondRings[ring] * PondShape(angle);
                points[ring * around + side] = new Vector3(Mathf.Sin(angle) * away, 0f, Mathf.Cos(angle) * away);
                normals[ring * around + side] = Vector3.up;
                float shore = Mathf.InverseLerp(0.35f, 1f, PondRings[ring]);
                colors[ring * around + side] = new Color(shore, shore, shore, 1f);
            }
        for (int ring = 0, t = 0; ring < PondRings.Length - 1; ring++)
            for (int side = 0; side < PondSides; side++)
            {
                int a = ring * around + side, b = a + around;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = b; triangles[t++] = b + 1;
            }
        Renderer surface = CreateSurface("Pond", parent, new Mesh { name = "Pond", vertices = points, normals = normals, colors = colors, triangles = triangles }, WaterPaint());
        Transform water = surface.transform;
        water.localPosition = new Vector3(ForestPlan.PondX, 0.03f, ForestPlan.PondZ);
        view.Add(surface);
        PlanarMirror.Create(water, water.position.y, () => MirrorSeen(water.position));

        // Nobody swims. The camera ignores this layer, so it can look across the water.
        const int walls = 18;
        for (int i = 0; i < walls; i++)
        {
            GameObject wall = new GameObject("Shore") { layer = WaterLayer };
            wall.transform.SetParent(water, false);
            float angle = i * 360f / walls;
            Quaternion turn = Quaternion.Euler(0f, angle, 0f);
            wall.transform.localPosition = turn * Vector3.forward * (ForestPlan.PondRadius * PondShape(angle * Mathf.Deg2Rad) - 0.6f) + Vector3.up * 1.2f;
            wall.transform.localRotation = turn;
            wall.AddComponent<BoxCollider>().size = new Vector3(ForestPlan.PondRadius * 2f * Mathf.Tan(Mathf.PI / walls) + 0.1f, 2.6f, 0.6f);
        }
    }

    private const float MirrorReach = 20f;

    /// <summary>The pond only shows the forest upside down to whoever is close, which is when it can be told.</summary>
    private static float MirrorSeen(Vector3 pond)
    {
        Camera eye = Camera.main;
        if (eye == null) return 0f;
        Vector3 way = eye.transform.position - pond;
        return new Vector2(way.x, way.z).magnitude < ForestPlan.PondRadius + MirrorReach ? 1f : 0f;
    }

    private static float PondShape(float angle) => 1f + 0.035f * Mathf.Sin(angle * 3f + 0.7f) + 0.025f * Mathf.Sin(angle * 5f + 2f);

    private static Material WaterPaint()
    {
        Material water = BerneoxModels.GetMaterial("Water");
        if (water == null || water.HasProperty("_Deep")) return water;
        return new Material(water) { color = new Color(0.16f, 0.36f, 0.42f) };
    }

    private static Renderer CreateSurface(string name, Transform parent, Mesh mesh, Material paint)
    {
        GameObject surface = new GameObject(name);
        surface.transform.SetParent(parent, false);
        mesh.RecalculateBounds();
        surface.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer view = surface.AddComponent<MeshRenderer>();
        view.sharedMaterial = paint;
        view.shadowCastingMode = ShadowCastingMode.Off;
        return view;
    }

    // ---- The painted map ------------------------------------------------------------------------

    /// <summary>Only numbers, so it can be done in another thread while the forest is raised in this one.</summary>
    public static Color32[] PaintMap(ForestPlan plan, PlaceBook book)
    {
        var earth = new float[MapPixels * MapPixels];
        var litter = new float[earth.Length];
        var shade = new float[earth.Length];
        var fresh = new float[earth.Length];
        // Measured once every metre: at every pixel it would keep whoever waits for the forest waiting.
        var trails = new SmoothField(MapSize, 160, ForestPlan.DistanceToTrail);
        var thickness = new SmoothField(MapSize, 80, plan.Density);
        for (int row = 0, i = 0; row < MapPixels; row++)
            for (int column = 0; column < MapPixels; column++, i++)
            {
                float x = ToMetres(column), z = ToMetres(row), density = thickness.At(x, z);
                earth[i] = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.5f, 0.9f, trails.At(x, z)));
                litter[i] = Mathf.Clamp01((density - 0.45f) * 0.9f);
                fresh[i] = Mathf.Clamp01(1.05f - density * 0.55f + 0.18f * Mathf.Sin(x * 0.31f) * Mathf.Sin(z * 0.27f));
            }
        Stamp(earth, ForestPlan.YardX, ForestPlan.YardZ, ForestPlan.YardRadius - 0.6f, 2f, 0.86f);
        Stamp(earth, ForestPlan.FireX, ForestPlan.FireZ, 1.6f, 2.6f, 1f);
        Stamp(earth, ForestPlan.PondX, ForestPlan.PondZ, ForestPlan.PondRadius + 0.2f, 1.8f, 0.95f);
        foreach (Landmark place in ForestPlan.Landmarks) Stamp(earth, place.Spot.X, place.Spot.Z, place.Radius * 0.35f, place.Radius * 0.5f, 0.62f);
        foreach (Spot tree in plan.Trees)
        {
            Stamp(litter, tree.X, tree.Z, 0.6f, 2.6f, 0.8f);
            Stamp(shade, tree.X, tree.Z, 0.2f, 1.7f, 0.75f);
        }
        foreach (Spot tree in plan.BorderTrees) Stamp(shade, tree.X, tree.Z, 0.8f, 3f, 0.7f);
        foreach (Spot rock in plan.Rocks) Stamp(shade, rock.X, rock.Z, 0.35f, 0.8f, 0.7f);
        foreach (Spot bush in plan.Bushes) Stamp(shade, bush.X, bush.Z, 0.2f, 0.7f, 0.6f);
        foreach (Spot car in ForestPlan.Cars) StampSolids(shade, book, car);
        foreach (Spot item in ForestPlan.Furniture) StampSolids(shade, book, item);
        foreach (Landmark place in ForestPlan.Landmarks) StampSolids(shade, book, place.Spot);

        var pixels = new Color32[earth.Length];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(ToByte(earth[i]), ToByte(litter[i]), ToByte(shade[i]), ToByte(fresh[i]));
        return pixels;
    }

    private static float ToMetres(int pixel) => ((pixel + 0.5f) / MapPixels - 0.5f) * MapSize;
    private static byte ToByte(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);

    /// <summary>A round mark that is full up to a radius and then fades. The strongest mark wins.</summary>
    private static void Stamp(float[] into, float x, float z, float full, float fade, float strength)
    {
        ForPixels(x, z, full + fade, (i, px, pz) =>
        {
            float away = ForestPlan.Distance(x, z, px, pz) - full;
            into[i] = Mathf.Max(into[i], strength * (1f - Mathf.SmoothStep(0f, 1f, away / fade)));
        });
    }

    /// <summary>Shade under and around the walls of a structure.</summary>
    private static void StampSolids(float[] into, PlaceBook book, Spot spot)
    {
        PlaceFacts facts = book.Find(spot.Model);
        if (facts == null) return;
        Quaternion turn = Quaternion.Euler(0f, spot.Turn, 0f);
        foreach (PlaceSolid solid in facts.solids)
        {
            Vector3 center = new Vector3(spot.X, 0f, spot.Z) + turn * solid.Center * spot.Scale;
            if (solid.Center.y - solid.Size.y * 0.5f > 0.6f) continue;
            Quaternion back = Quaternion.Inverse(turn * Quaternion.Euler(0f, solid.turn, 0f));
            float halfX = solid.Size.x * 0.5f * spot.Scale, halfZ = solid.Size.z * 0.5f * spot.Scale;
            ForPixels(center.x, center.z, Mathf.Sqrt(halfX * halfX + halfZ * halfZ) + 1.3f, (i, px, pz) =>
            {
                Vector3 local = back * new Vector3(px - center.x, 0f, pz - center.z);
                float dx = Mathf.Max(0f, Mathf.Abs(local.x) - halfX), dz = Mathf.Max(0f, Mathf.Abs(local.z) - halfZ);
                into[i] = Mathf.Max(into[i], 0.9f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(dx * dx + dz * dz) / 1.3f)));
            });
        }
    }

    private static void ForPixels(float x, float z, float reach, System.Action<int, float, float> visit)
    {
        const float scale = MapPixels / MapSize;
        int left = Mathf.Max(0, Mathf.FloorToInt((x - reach) * scale + MapPixels * 0.5f)), right = Mathf.Min(MapPixels - 1, Mathf.CeilToInt((x + reach) * scale + MapPixels * 0.5f));
        int low = Mathf.Max(0, Mathf.FloorToInt((z - reach) * scale + MapPixels * 0.5f)), high = Mathf.Min(MapPixels - 1, Mathf.CeilToInt((z + reach) * scale + MapPixels * 0.5f));
        for (int row = low; row <= high; row++)
            for (int column = left; column <= right; column++)
                visit(row * MapPixels + column, ToMetres(column), ToMetres(row));
    }
}
