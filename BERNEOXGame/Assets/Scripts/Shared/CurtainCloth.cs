using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The drawing of a curtain: it covers everything while it is closed and opens in the way of each game,
/// always with a soft edge. One mesh without pictures, so it costs the same as a plain rectangle.
/// </summary>
public sealed class CurtainCloth : MaskableGraphic
{
    private const int Slices = 28, Spokes = 48;
    private const int Columns = 5;

    private SceneCurtain.Opening way;
    private Vector2 middle = new Vector2(0.5f, 0.5f);
    private float open;

    public static CurtainCloth Create(Transform parent, string name, Color color)
    {
        CurtainCloth cloth = BerneoxUi.CreateRect(parent, name).Fill().gameObject.AddComponent<CurtainCloth>();
        cloth.color = color;
        return cloth;
    }

    /// <param name="share">0 covers everything and 1 nothing.</param>
    /// <param name="at">Where the light starts from, as a share of the screen.</param>
    public void Open(SceneCurtain.Opening opening, float share, Vector2? at = null)
    {
        way = opening;
        open = Mathf.Clamp01(share);
        if (at != null) middle = at.Value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (open >= 1f) return;
        Rect area = rectTransform.rect;
        // Beyond the edges, so that a moving canvas never shows a line of light there.
        area = new Rect(area.xMin - 4f, area.yMin - 4f, area.width + 8f, area.height + 8f);
        if (open <= 0f || way == SceneCurtain.Opening.Fade)
        {
            Color plain = color;
            plain.a *= 1f - open;
            Quad(mesh, new Vector2(area.xMin, area.yMin), new Vector2(area.xMin, area.yMax), new Vector2(area.xMax, area.yMax), new Vector2(area.xMax, area.yMin), plain, plain, plain, plain);
        }
        else if (way == SceneCurtain.Opening.Eyes) DrawEyes(mesh, area);
        else if (way == SceneCurtain.Opening.Doors) DrawDoors(mesh, area);
        else if (way == SceneCurtain.Opening.Card) DrawCards(mesh, area);
        else if (way == SceneCurtain.Opening.Keys) DrawKeys(mesh, area);
        else DrawLight(mesh, area);
    }

    /// <summary>Two eyelids: they part, close again for a moment, as whoever wakes up, and then open wide.</summary>
    private void DrawEyes(VertexHelper mesh, Rect area)
    {
        float first = Smooth(0f, 0.3f), blink = Smooth(0.3f, 0.46f), wide = Smooth(0.46f, 1f);
        float gap = Mathf.Lerp(0.3f * first * (1f - 0.86f * blink), 1f, wide) * area.height, soft = Mathf.Min(gap, area.height * 0.09f);
        // Closed, an eye is a line; open, almost a circle.
        float bend = Mathf.Lerp(0.95f, 0.36f, wide);
        Color clear = Fade(color, 0f);
        for (int s = -1; s <= 1; s += 2)
        for (int i = 0; i < Slices; i++)
        {
            float edge = s > 0 ? Mathf.Max(area.yMax, area.center.y + gap + soft) : Mathf.Min(area.yMin, area.center.y - gap - soft);
            LidAt(i, s, out Vector2 a, out Vector2 c);
            LidAt(i + 1, s, out Vector2 b, out Vector2 d);
            Quad(mesh, a, c, d, b, clear, color, color, clear);
            Quad(mesh, c, new Vector2(c.x, edge), new Vector2(d.x, edge), d, color, color, color, color);
        }

        // Where a lid begins to be seen and where it is already solid. In the corners of the eye both meet.
        void LidAt(int i, float side, out Vector2 thin, out Vector2 solid)
        {
            float u = i / (float)Slices * 2f - 1f, half = Mathf.Max(0f, gap * (1f - bend * u * u)), blur = Mathf.Min(soft * 0.5f, half), x = Mathf.Lerp(area.xMin, area.xMax, i / (float)Slices);
            thin = new Vector2(x, area.center.y + side * (half - blur));
            solid = new Vector2(x, area.center.y + side * (half + blur));
        }
    }

    /// <summary>First a line of light where the two leaves meet, and then they swing away.</summary>
    private void DrawDoors(VertexHelper mesh, Rect area)
    {
        float swing = Smooth(0.14f, 1f), turn = swing * Mathf.PI * 0.5f, near = Mathf.Cos(turn), away = Mathf.Sin(turn), carved = Smooth(0f, 0.2f);
        Color leaf = Shade(color, -0.5f * away), edge = Shade(color, 0.6f), clear = Fade(edge, 0f);
        for (int s = -1; s <= 1; s += 2)
        {
            float hinge = s < 0 ? area.xMin : area.xMax, wide = area.width * 0.5f;
            Vector2 On(float u, float v)
            {
                // What is further away looks smaller: that alone turns a rectangle into a door.
                float depth = 1f / (1f + 0.55f * away * u);
                return new Vector2(hinge - s * wide * u * near * depth, area.center.y + (v - 0.5f) * area.height * depth);
            }
            void Panel(float u0, float v0, float u1, float v1, Color low, Color high) => Quad(mesh, On(u0, v0), On(u0, v1), On(u1, v1), On(u1, v0), low, high, high, low);
            Panel(0f, 0f, 1f, 1f, leaf, leaf);
            foreach (float low in new[] { 0.07f, 0.4f, 0.73f })
            {
                float high = low + (low > 0.7f ? 0.2f : 0.27f);
                Panel(0.14f, low, 0.86f, high, Shade(leaf, 0.12f * carved), Shade(leaf, -0.22f * carved));
                Panel(0.18f, low + 0.014f, 0.82f, high - 0.014f, Shade(leaf, -0.1f * carved), Shade(leaf, 0.05f * carved));
            }
            // The light that comes through the gap runs along the edge of each leaf.
            float shine = Mathf.Sin(Mathf.PI * Mathf.Clamp01(open * 1.15f));
            float reach = Smooth(0f, 0.16f) * 0.5f;
            Vector2 bottom = On(1f, 0.5f - reach), top = On(1f, 0.5f + reach), across = new Vector2(s * (14f + 40f * shine), 0f);
            Color line = Fade(edge, shine);
            Quad(mesh, bottom, top, top + across, bottom + across, line, line, clear, clear);
            Quad(mesh, bottom - across, top - across, top, bottom, clear, clear, line, line);
        }
    }

    /// <summary>A table of cards that turn from the middle outwards.</summary>
    private void DrawCards(VertexHelper mesh, Rect area)
    {
        float size = area.width / Columns;
        int rows = Mathf.Max(2, Mathf.RoundToInt(area.height / (size * 1.25f)));
        Vector2 cell = new Vector2(size, area.height / rows);
        float far = new Vector2((Columns - 1) * 0.5f, (rows - 1) * 0.5f).magnitude, parted = Smooth(0f, 0.2f);
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < Columns; x++)
        {
            float delay = new Vector2(x - (Columns - 1) * 0.5f, y - (rows - 1) * 0.5f).magnitude / far * 0.5f;
            float turn = Smooth(0.08f + delay, 0.5f + delay);
            if (turn >= 1f) continue;
            float angle = turn * Mathf.PI * 0.5f, wide = Mathf.Cos(angle), lean = Mathf.Sin(angle) * 0.09f;
            Vector2 at = new Vector2(area.xMin + (x + 0.5f) * cell.x, area.yMin + (y + 0.5f) * cell.y);
            // While nothing turns they touch, and nothing is seen between them.
            Vector2 half = cell * 0.5f;
            Color back = Shade(color, -0.35f * turn);
            Card(mesh, at, half, wide, lean, back, back);
            Card(mesh, at, half - Vector2.one * (cell.x * 0.07f), wide, lean, Shade(back, 0.1f * parted), Shade(back, 0.24f * parted));
            Card(mesh, at, half - Vector2.one * (cell.x * 0.1f), wide, lean, Shade(back, -0.06f * parted), Shade(back, 0.03f * parted));
        }
    }

    private static void Card(VertexHelper mesh, Vector2 at, Vector2 half, float wide, float lean, Color low, Color high)
    {
        float x = half.x * wide, near = half.y * (1f + lean), far = half.y * (1f - lean);
        Quad(mesh, at + new Vector2(-x, -near), at + new Vector2(-x, near), at + new Vector2(x, far), at + new Vector2(x, -far), low, high, high, low);
    }

    /// <summary>The four lanes of Piano: each one is a key that sinks out of sight, from left to right and back.</summary>
    private void DrawKeys(VertexHelper mesh, Rect area)
    {
        const int Lanes = 4;
        float wide = area.width / Lanes, parted = Smooth(0f, 0.16f);
        for (int i = 0; i < Lanes; i++)
        {
            // As a short melody: first, third, second and fourth.
            float delay = (i == 1 ? 2 : i == 2 ? 1 : i) * 0.15f, sunk = Smooth(0.08f + delay, 0.5f + delay);
            if (sunk >= 1f) continue;
            float left = area.xMin + wide * i, right = left + wide, high = Mathf.Lerp(area.yMax, area.yMin - 60f, sunk), gap = 5f * parted;
            Color low = Shade(color, -0.3f * parted), top = Shade(color, 0.1f * parted);
            Quad(mesh, new Vector2(left, area.yMin), new Vector2(left, high), new Vector2(right, high), new Vector2(right, area.yMin), low, top, top, low);
            Color shine = Fade(Color.white, 0.32f * parted), clear = Fade(Color.white, 0f), dark = Fade(Color.black, 0.34f * parted);
            Quad(mesh, new Vector2(left + gap, area.yMin), new Vector2(left + gap, high), new Vector2(left + gap + 12f, high), new Vector2(left + gap + 12f, area.yMin), clear, shine, clear, clear);
            Quad(mesh, new Vector2(right - gap, area.yMin), new Vector2(right - gap, high), new Vector2(right, high), new Vector2(right, area.yMin), dark, dark, dark, dark);
            // The light of the game comes in over the edge of the key.
            Quad(mesh, new Vector2(left, high - 26f), new Vector2(left, high), new Vector2(right, high), new Vector2(right, high - 26f), clear, Fade(Color.white, 0.6f * parted), Fade(Color.white, 0.6f * parted), clear);
        }
    }

    /// <summary>A ring of light that grows from a point and takes the dark with it.</summary>
    private void DrawLight(VertexHelper mesh, Rect area)
    {
        Vector2 from = new Vector2(Mathf.Lerp(area.xMin, area.xMax, middle.x), Mathf.Lerp(area.yMin, area.yMax, middle.y));
        float far = new Vector2(Mathf.Max(from.x - area.xMin, area.xMax - from.x), Mathf.Max(from.y - area.yMin, area.yMax - from.y)).magnitude + 8f;
        float soft = far * 0.34f, eased = open * open * (3f - 2f * open), inner = Mathf.Lerp(-soft, far, eased);
        // The rings, from the hole to the corners: nothing, a warm glow, and the dark.
        Color clear = Fade(color, 0f), glow = Fade(Shade(color, 0.16f), 0.55f);
        for (int i = 0; i < Spokes; i++)
        {
            Vector2 a = Round(i), b = Round(i + 1);
            Ring(mesh, from, a, b, inner, inner + soft * 0.5f, clear, glow);
            Ring(mesh, from, a, b, inner + soft * 0.5f, inner + soft, glow, color);
            if (inner + soft < far) Ring(mesh, from, a, b, inner + soft, far * 1.02f, color, color);
        }
    }

    private static Vector2 Round(int i)
    {
        float angle = i * Mathf.PI * 2f / Spokes;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    private static void Ring(VertexHelper mesh, Vector2 from, Vector2 a, Vector2 b, float near, float far, Color low, Color high)
    {
        if (far <= 0f) return;
        if (near < 0f)
        {
            low = Color.Lerp(low, high, -near / (far - near));
            near = 0f;
        }
        Quad(mesh, from + a * near, from + a * far, from + b * far, from + b * near, low, high, high, low);
    }

    private float Smooth(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, open));

    private static Color Fade(Color tone, float alpha) => new Color(tone.r, tone.g, tone.b, tone.a * alpha);

    /// <summary>Towards white above zero and towards black below it.</summary>
    private static Color Shade(Color tone, float amount)
    {
        Color end = amount > 0f ? Color.white : Color.black;
        end.a = tone.a;
        return Color.Lerp(tone, end, Mathf.Abs(amount));
    }

    private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        int first = mesh.currentVertCount;
        Corner(mesh, a, ca);
        Corner(mesh, b, cb);
        Corner(mesh, c, cc);
        Corner(mesh, d, cd);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }

    private static void Corner(VertexHelper mesh, Vector2 at, Color tone)
    {
        UIVertex corner = UIVertex.simpleVert;
        corner.position = at;
        corner.color = tone;
        mesh.AddVert(corner);
    }
}
