using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A round window to the sky: the sun crosses it by day and the moon by night, over a hill. Where it is tells how much
/// is left at a glance, and the shape of what shines says whether it is day or night without relying on colour.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SkyDial : MaskableGraphic
{
    private const int Sides = 36, Disc = 18, Stars = 5;
    /// <summary>Where the hill is and how high the arch goes, in radii of the window.</summary>
    private const float Ground = -0.3f, Wide = 0.66f, High = 0.92f, SunSize = 0.23f, MoonSize = 0.25f;
    private static readonly Vector2[] StarPlaces = { new Vector2(-0.52f, 0.34f), new Vector2(-0.18f, 0.72f), new Vector2(0.3f, 0.62f), new Vector2(0.62f, 0.2f), new Vector2(0.06f, 0.2f) };

    private float way = -1f;
    private bool isSun;
    private Color top, low, light;

    /// <param name="share">0 when it rises and 1 when it sets.</param>
    public void Show(bool sun, float share, Color up, Color down, Color glow)
    {
        if (sun == isSun && Mathf.Abs(share - way) < 0.006f && Near(up, top) && Near(down, low)) return;
        isSun = sun;
        way = share;
        top = up;
        low = down;
        light = glow;
        SetVerticesDirty();
    }

    private static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (way < 0f) return;
        Rect area = rectTransform.rect;
        Vector2 middle = area.center;
        float radius = Mathf.Min(area.width, area.height) * 0.5f;

        // The sky, in slices from the bottom to the top.
        for (int i = 0; i <= Sides / 2; i++)
        {
            float angle = Mathf.PI * (i / (Sides * 0.5f) - 0.5f), y = Mathf.Sin(angle), x = Mathf.Cos(angle);
            Color shade = Color.Lerp(low, top, Mathf.InverseLerp(Ground, 0.9f, y));
            int at = mesh.currentVertCount;
            Add(mesh, middle, radius, new Vector2(-x, y), shade);
            Add(mesh, middle, radius, new Vector2(x, y), shade);
            if (i > 0) Join(mesh, at - 2, at - 1, at + 1, at);
        }
        if (!isSun)
            for (int i = 0; i < Stars; i++) Round(mesh, middle, radius, StarPlaces[i], 0.035f + 0.012f * (i % 3), 4, light.WithAlpha(0.8f), light.WithAlpha(0.8f));

        float turn = Mathf.PI * (1f - way);
        Vector2 place = new Vector2(Mathf.Cos(turn) * Wide, Ground + Mathf.Sin(turn) * High);
        if (isSun)
        {
            Round(mesh, middle, radius, place, SunSize * 1.75f, Disc, light.WithAlpha(0.5f), light.WithAlpha(0f));
            Round(mesh, middle, radius, place, SunSize, Disc, light, light);
        }
        else Crescent(mesh, middle, radius, place);

        // The hill hides whatever has not risen yet.
        Color earth = BerneoxPalette.Night;
        int first = mesh.currentVertCount;
        const int steps = 12;
        float edge = Mathf.Sqrt(1f - Ground * Ground);
        for (int i = 0; i <= steps; i++)
        {
            float share = i / (float)steps, x = Mathf.Lerp(-edge, edge, share);
            float crest = Ground + 0.1f * Mathf.Sin(share * 7f + 0.6f) * Mathf.Sin(share * Mathf.PI);
            Add(mesh, middle, radius, new Vector2(x, crest), earth);
            Add(mesh, middle, radius, new Vector2(x, -Mathf.Sqrt(Mathf.Max(0f, 1f - x * x))), earth);
            if (i > 0) Join(mesh, first + i * 2 - 2, first + i * 2, first + i * 2 + 1, first + i * 2 - 1);
        }
    }

    private void Crescent(VertexHelper mesh, Vector2 middle, float radius, Vector2 place)
    {
        int first = mesh.currentVertCount;
        for (int i = 0; i <= Disc; i++)
        {
            float angle = Mathf.PI * (i / (float)Disc - 0.5f), limb = Mathf.Cos(angle) * MoonSize, y = Mathf.Sin(angle) * MoonSize;
            Add(mesh, middle, radius, place + new Vector2(-limb, y), light);
            Add(mesh, middle, radius, place + new Vector2(limb * 0.32f, y), light);
            if (i > 0) Join(mesh, first + i * 2 - 2, first + i * 2 - 1, first + i * 2 + 1, first + i * 2);
        }
    }

    private static void Round(VertexHelper mesh, Vector2 middle, float radius, Vector2 place, float size, int sides, Color inside, Color outside)
    {
        int heart = mesh.currentVertCount;
        Add(mesh, middle, radius, place, inside);
        for (int i = 0; i < sides; i++)
        {
            float angle = Mathf.PI * 2f * i / sides;
            Add(mesh, middle, radius, place + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size, outside);
            mesh.AddTriangle(heart, heart + 1 + (i + 1) % sides, heart + 1 + i);
        }
    }

    private static void Add(VertexHelper mesh, Vector2 middle, float radius, Vector2 at, Color shade)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = middle + at * radius;
        vertex.color = shade;
        mesh.AddVert(vertex);
    }

    private static void Join(VertexHelper mesh, int a, int b, int c, int d)
    {
        mesh.AddTriangle(a, b, c);
        mesh.AddTriangle(a, c, d);
    }
}
