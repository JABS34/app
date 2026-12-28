using System.Collections.Generic;
using Berneox.Piano;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The ground and the sea under the road of the piano: one surface from the city to the stars, laid in strips that are
/// shaped and painted as they come. Two strips that touch agree in their edge, because both ask the same map, so nobody can
/// tell where one landscape ends and the next one begins.
/// </summary>
public sealed class PianoGround
{
    /// <summary>How the ground of a landscape looks: its colour, that of its patches and that of the edge of the road.</summary>
    private struct Tone
    {
        public Color Base, Patch, Verge;
        /// <summary>Waves of the wind or the water, whether its grain is of grass, and how wet it is.</summary>
        public float Ripple, Tuft, Wet;
    }

    private sealed class Strip
    {
        public int Number;
        /// <summary>The triangles are always the same: they are only given once.</summary>
        public bool HasLand, HasSea;
        public GameObject Land, Sea;
        public Mesh LandMesh, SeaMesh;
        public readonly Vector3[] Points = new Vector3[Rows * Columns], Normals = new Vector3[Rows * Columns], SeaPoints = new Vector3[SeaRows * SeaColumns];
        public readonly Color[] Colors = new Color[Rows * Columns], SeaColors = new Color[SeaRows * SeaColumns];
        public readonly Vector2[] Kinds = new Vector2[Rows * Columns];
    }

    private const float Long = (float)PianoLand.Long;
    private const int Rows = 7, SeaRows = 5;
    /// <summary>Metres from the edge of the road of each line of points: close where the eye is.</summary>
    private static readonly float[] Across = { 0f, 3f, 5.5f, 8.5f, 13f, 19f, 27f, 38f, 56f, 84f, 124f, 180f };
    /// <summary>The first two are the foot and the crest of the wall that the sea makes when it opens.</summary>
    private static readonly float[] SeaAcross = { 0f, 0f, 7f, 18f, 60f, 180f };
    private static readonly int Columns = Across.Length * 2, SeaColumns = SeaAcross.Length * 2;
    /// <summary>Metres from the edge of the road to that wall.</summary>
    private const float Aisle = 8.5f;
    /// <summary>To feel how the ground leans, it is asked again this far.</summary>
    private const float Feel = 0.7f;
    private static readonly Color Shore = Rgb(0xE2C48E);
    private static readonly Tone[] Tones =
    {
        // The city: asphalt after the rain.
        new Tone { Base = Rgb(0x2B2C42), Patch = Rgb(0x3A3A58), Verge = Rgb(0x34344E), Wet = 0.9f },
        new Tone { Base = Rgb(0x3E6430), Patch = Rgb(0x6A8A3A), Verge = Rgb(0x57803A), Tuft = 1f },
        // Under the bridge there is only sand.
        new Tone { Base = Rgb(0xD2B27A), Patch = Rgb(0xBE9A66), Verge = Rgb(0xC9B276), Ripple = 0.7f, Tuft = 0.2f },
        new Tone { Base = Rgb(0xE9F1FC), Patch = Rgb(0xC2D5EF), Verge = Rgb(0xF4F9FF), Ripple = 0.45f, Wet = 0.16f },
        new Tone { Base = Rgb(0x86B04A), Patch = Rgb(0xB9BE4C), Verge = Rgb(0xD9BC48), Tuft = 0.9f },
        new Tone { Base = Rgb(0xD98F56), Patch = Rgb(0xC46A3E), Verge = Rgb(0xEDB478), Ripple = 1f },
        new Tone { Base = Rgb(0x7CC0AE), Patch = Rgb(0x5C9C96), Verge = Rgb(0xA8D8BC), Ripple = 0.9f },
        new Tone { Base = Rgb(0x3C3270), Patch = Rgb(0x54428C), Verge = Rgb(0x54428C) }
    };

    private static int[] landTriangles, seaTriangles;

    private readonly Transform parent;
    private readonly Material ground, water;
    private readonly float half;
    private readonly List<Strip> laid = new List<Strip>(10);
    private readonly Stack<Strip> spare = new Stack<Strip>(10);
    private PianoLand land;

    /// <param name="half">From the middle of the road to its edge.</param>
    public PianoGround(Transform parent, Material ground, Material water, float half)
    {
        this.parent = parent;
        this.ground = ground;
        this.water = water;
        this.half = half;
    }

    public void Begin(PianoLand map)
    {
        Clear();
        land = map;
    }

    public void Clear()
    {
        for (int i = laid.Count - 1; i >= 0; i--) GiveBack(i);
    }

    public void Lay(int number)
    {
        Strip strip = spare.Count > 0 ? spare.Pop() : Make();
        strip.Number = number;
        Shape(strip);
        strip.Land.SetActive(true);
        laid.Add(strip);
    }

    /// <summary>Takes back the strips that end before a metre of the road.</summary>
    public void Leave(float metres)
    {
        for (int i = laid.Count - 1; i >= 0; i--)
            if ((laid[i].Number + 1) * Long < metres) GiveBack(i);
    }

    private void GiveBack(int index)
    {
        Strip strip = laid[index];
        strip.Land.SetActive(false);
        strip.Sea.SetActive(false);
        spare.Push(strip);
        laid[index] = laid[laid.Count - 1];
        laid.RemoveAt(laid.Count - 1);
    }

    private Strip Make()
    {
        Strip strip = new Strip { LandMesh = new Mesh { name = "Land" }, SeaMesh = new Mesh { name = "Sea" } };
        strip.LandMesh.MarkDynamic();
        strip.SeaMesh.MarkDynamic();
        strip.Land = Show("Land", strip.LandMesh, ground);
        strip.Sea = Show("Sea", strip.SeaMesh, water);
        return strip;
    }

    private GameObject Show(string name, Mesh mesh, Material material)
    {
        GameObject body = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        body.transform.SetParent(parent, false);
        body.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer surface = body.GetComponent<MeshRenderer>();
        surface.sharedMaterial = material;
        // What it would throw a shadow on is itself.
        surface.shadowCastingMode = ShadowCastingMode.Off;
        body.SetActive(false);
        return body;
    }

    private void Shape(Strip strip)
    {
        double start = strip.Number * PianoLand.Long;
        float deepest = -1f;
        int point = 0;
        for (int row = 0; row < Rows; row++)
        {
            double metres = start + PianoLand.Long * row / (Rows - 1);
            PianoSpot spot = land.At(metres), ahead = land.At(metres + Feel);
            float sea = (float)PianoLand.SeaAt(spot);
            deepest = Mathf.Max(deepest, sea - (float)PianoLand.GroundAt(spot));
            for (int column = 0; column < Columns; column++, point++)
            {
                int side = column < Across.Length ? -1 : 1;
                float across = Across[side < 0 ? Across.Length - 1 - column : column - Across.Length];
                float high = (float)land.HeightAt(spot, metres, across, side);
                float beside = (float)land.HeightAt(spot, metres, across + Feel, side), on = (float)land.HeightAt(ahead, metres + Feel, across, side);
                strip.Points[point] = new Vector3(side * (half + across), high, (float)(metres - start));
                strip.Normals[point] = new Vector3(-side * (beside - high) / Feel, 1f, -(on - high) / Feel).normalized;
                Paint(strip, point, spot, metres, across, side, high, high - sea);
            }
        }
        Mesh mesh = strip.LandMesh;
        mesh.vertices = strip.Points;
        mesh.normals = strip.Normals;
        mesh.colors = strip.Colors;
        mesh.uv = strip.Kinds;
        if (!strip.HasLand) mesh.triangles = landTriangles ??= Net(Rows, Columns);
        strip.HasLand = true;
        mesh.RecalculateBounds();
        strip.Land.transform.localPosition = new Vector3(0f, 0f, (float)start);
        bool wet = deepest > -0.6f;
        strip.Sea.SetActive(wet);
        if (wet) ShapeSea(strip, start);
    }

    private void Paint(Strip strip, int point, in PianoSpot spot, double metres, float across, int side, float high, float over)
    {
        ref readonly Tone a = ref Tones[(int)spot.Left];
        ref readonly Tone b = ref Tones[(int)spot.Right];
        float share = (float)PianoLand.ShareAt(spot, metres, across, side);
        float patch = (float)PianoLand.Smooth(0.42, 0.68, PianoLand.Noise(side * (across + 5f) / 7.5, metres / 9.0)), verge = 0.75f * (1f - (float)PianoLand.Smooth(0.5, 5, across));
        Color color = Color.Lerp(Color.Lerp(Color.Lerp(a.Base, a.Patch, patch), a.Verge, verge), Color.Lerp(Color.Lerp(b.Base, b.Patch, patch), b.Verge, verge), share);
        float wetness = Mathf.Lerp(a.Wet, b.Wet, share), ripple = Mathf.Lerp(a.Ripple, b.Ripple, share), tuft = Mathf.Lerp(a.Tuft, b.Tuft, share);
        // Where the land meets the sea there is always a beach, and the last wave has just wet it.
        float beach = 1f - Mathf.Clamp01(Mathf.Abs(over) / 2.6f);
        if (beach > 0f)
        {
            color = Color.Lerp(color, Shore, beach * 0.85f);
            wetness = Mathf.Max(wetness, 1f - Mathf.Clamp01(Mathf.Abs(over - 0.2f) / 0.8f));
            tuft *= 1f - beach;
        }
        color = color.linear;
        color.a = wetness;
        strip.Colors[point] = color;
        strip.Kinds[point] = new Vector2(ripple, tuft);
    }

    private void ShapeSea(Strip strip, double start)
    {
        int point = 0;
        for (int row = 0; row < SeaRows; row++)
        {
            double metres = start + PianoLand.Long * row / (SeaRows - 1);
            PianoSpot spot = land.At(metres);
            float level = (float)PianoLand.SeaAt(spot), apart = (float)PianoLand.PartingAt(spot), hangs = apart > 0f ? (float)PianoLand.CurtainAt(spot) : 0f;
            for (int column = 0; column < SeaColumns; column++, point++)
            {
                int side = column < SeaAcross.Length ? -1 : 1, from = side < 0 ? SeaAcross.Length - 1 - column : column - SeaAcross.Length;
                float across = SeaAcross[from] + Aisle * apart, high = level;
                if (from == 0 && hangs > 0f) high = Mathf.Lerp(level, Mathf.Min(level, (float)land.HeightAt(spot, metres, across, side) - 0.4f), hangs);
                strip.SeaPoints[point] = new Vector3(side * (from < 2 ? (half + Aisle) * apart : half + across), high, (float)(metres - start));
                // Lighter near the shore and beside the bridge, where the eye is, and with foam in the crest of the wall.
                float deep = level - (float)land.HeightAt(spot, metres, across, side);
                float shore = Mathf.Max(0.72f * (1f - Mathf.Clamp01(deep / 3.4f)), 0.5f * (1f - Mathf.Clamp01(across / 40f)));
                if (from == 1) shore = Mathf.Max(shore, apart);
                strip.SeaColors[point] = new Color(shore, from == 0 ? apart : from == 1 ? apart * 0.55f : 0f, 0f, 1f);
            }
        }
        Mesh mesh = strip.SeaMesh;
        mesh.vertices = strip.SeaPoints;
        mesh.colors = strip.SeaColors;
        if (!strip.HasSea) mesh.triangles = seaTriangles ??= Net(SeaRows, SeaColumns, SeaAcross.Length - 1);
        strip.HasSea = true;
        mesh.RecalculateBounds();
        strip.Sea.transform.localPosition = new Vector3(0f, 0f, (float)start);
    }

    /// <param name="gap">The column after which nothing is sewn: there the sea opens.</param>
    private static int[] Net(int rows, int columns, int gap = -1)
    {
        var corners = new int[(rows - 1) * (gap < 0 ? columns - 1 : columns - 2) * 6];
        int at = 0;
        for (int row = 0; row < rows - 1; row++)
            for (int column = 0; column < columns - 1; column++)
            {
                if (column == gap) continue;
                int near = row * columns + column, far = near + columns;
                corners[at++] = near;
                corners[at++] = far;
                corners[at++] = far + 1;
                corners[at++] = near;
                corners[at++] = far + 1;
                corners[at++] = near + 1;
            }
        return corners;
    }

    public void Destroy()
    {
        Clear();
        while (spare.Count > 0)
        {
            Strip strip = spare.Pop();
            Object.Destroy(strip.LandMesh);
            Object.Destroy(strip.SeaMesh);
        }
    }

    private static Color Rgb(int value) => BerneoxPalette.Hex(value);
}
