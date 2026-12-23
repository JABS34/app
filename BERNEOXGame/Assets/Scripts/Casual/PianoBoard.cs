using System;
using System.Collections.Generic;
using Berneox.Pass;
using Berneox.Piano;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The four lanes and the keys that come down them, in a single mesh that is drawn again in every frame.
/// It covers the whole screen and tells which lane each finger touches, at the moment of the touch.
/// </summary>
public sealed class PianoBoard : MaskableGraphic, IPointerDownHandler, IPointerUpHandler
{
    /// <summary>From the lower edge of a key to its mark, which is what has to meet the line.</summary>
    private const float Inset = 0.2f;
    private const float Feather = 2f;
    private const int CornerSteps = 4;
    private const float SinkSeconds = 0.3f, BeamSeconds = 0.34f;

    private struct Beam
    {
        public float At;
        public Color Tone;
    }

    private struct Paint
    {
        public Color Lane, Edge, Top, Bottom, Lip, Mark, Shine;

        /// <summary>The keys that were chosen in the pass. The lanes stay as they are, so that everything is seen as well as before.</summary>
        public void Wear(Look look)
        {
            Top = BerneoxPass.ColorOf(look, 0);
            Bottom = BerneoxPass.ColorOf(look, 1);
            Lip = BerneoxPass.ColorOf(look, 2);
            Mark = BerneoxPass.ColorOf(look, 3);
            Shine = Color.white.WithAlpha(0.5f);
        }
    }

    private readonly Beam[] beams = new Beam[PianoGame.Lanes];
    private readonly Dictionary<int, int> fingers = new Dictionary<int, int>();
    private readonly Dictionary<FallingKey, float> struck = new Dictionary<FallingKey, float>();
    private readonly Vector2[] outline = new Vector2[(CornerSteps + 1) * 4];
    private PianoGame game;
    private BerneoxTheme theme;
    private Paint paint;
    private float shade;
    /// <summary>What the drawing is still behind of the music, after a jump. It closes by itself.</summary>
    private float lag;
    private int wrongLane = -1;
    private float wrongHeight, wrongAt;

    /// <summary>A finger came down on a lane, at so many keys from the line.</summary>
    public event Action<int, float> Pressed;
    public event Action<int> Lifted;

    /// <param name="shade">Height of the strip at the top where the figures are read, and under which the keys appear.</param>
    public static PianoBoard Create(Transform parent, PianoGame game, BerneoxTheme theme, float shade)
    {
        // Out of the safe area on purpose: the lanes reach the edges of the glass.
        float unit = parent.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
        Rect safe = Screen.safeArea;
        RectTransform rect = BerneoxUi.CreateRect(parent, "Board").Fill(-safe.xMin / unit, -(Screen.height - safe.yMax) / unit, -(Screen.width - safe.xMax) / unit, -safe.yMin / unit).Apart(true);
        PianoBoard board = rect.gameObject.AddComponent<PianoBoard>();
        board.game = game;
        board.theme = theme;
        board.shade = shade + (Screen.height - safe.yMax) / unit;
        for (int i = 0; i < board.beams.Length; i++) board.beams[i].At = -9f;
        board.paint = BerneoxPreferences.DarkTheme
            // Ivory that comes out of the night, or black lacquer over ivory in daylight.
            ? new Paint { Lane = theme.Background.WithAlpha(0.62f), Edge = theme.Text.WithAlpha(0.13f), Top = BerneoxPalette.Hex(0xFFF9EC), Bottom = BerneoxPalette.Hex(0xE4D3B4), Lip = BerneoxPalette.Hex(0xA88D69), Mark = BerneoxPalette.Flame, Shine = Color.white.WithAlpha(0.55f) }
            : new Paint { Lane = BerneoxPalette.Hex(0xFFFBF2).WithAlpha(0.74f), Edge = theme.Text.WithAlpha(0.16f), Top = BerneoxPalette.Hex(0x4A3F55), Bottom = BerneoxPalette.Hex(0x1D1722), Lip = BerneoxPalette.Hex(0x0C090F), Mark = BerneoxPalette.Lantern, Shine = Color.white.WithAlpha(0.2f) };
        Look worn = BerneoxPass.Worn(LookKind.Keys);
        if (worn != null) board.paint.Wear(worn);
        return board;
    }

    private float Unit => rectTransform.rect.height / (float)(PianoGame.Above + PianoGame.Below);
    private float Line => rectTransform.rect.yMin + Unit * (float)PianoGame.Below;
    private float LaneWidth => rectTransform.rect.width / PianoGame.Lanes;

    /// <summary>Where the line crosses a lane, from the middle of the screen.</summary>
    public Vector2 Target(int lane) => new Vector2(rectTransform.rect.xMin + LaneWidth * (lane + 0.5f), Line);

    /// <summary>The music has jumped by that many keys and the drawing gets there little by little.</summary>
    public void Jump(double keys) => lag += (float)keys;

    public void Strike(FallingKey key, bool perfect)
    {
        struck[key] = Time.unscaledTime;
        beams[key.Lane] = new Beam { At = Time.unscaledTime, Tone = perfect ? BerneoxPalette.Lantern : theme.Text };
    }

    /// <summary>An empty place was touched.</summary>
    public void Wrong(int lane, float height)
    {
        wrongLane = lane;
        wrongHeight = height;
        wrongAt = Time.unscaledTime;
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position, data.pressEventCamera, out Vector2 at)) return;
        int lane = Mathf.Clamp(Mathf.FloorToInt((at.x - rectTransform.rect.xMin) / LaneWidth), 0, PianoGame.Lanes - 1);
        fingers[data.pointerId] = lane;
        Pressed?.Invoke(lane, (at.y - Line) / Unit + lag);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (!fingers.TryGetValue(data.pointerId, out int lane)) return;
        fingers.Remove(data.pointerId);
        // Another finger may still be on the same lane.
        if (!fingers.ContainsValue(lane)) Lifted?.Invoke(lane);
    }

    private void Update()
    {
        lag = Mathf.Abs(lag) < 0.002f ? 0f : lag * Mathf.Exp(-9f * Time.unscaledDeltaTime);
        SetVerticesDirty();
    }

    // ---- Drawing -------------------------------------------------------------------------

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (game == null) return;
        Rect area = rectTransform.rect;
        float unit = Unit, line = Line, wide = LaneWidth, now = Time.unscaledTime, place = (float)game.Place + lag;

        Quad(mesh, area.xMin, area.yMin, area.xMax, area.yMax, paint.Lane, paint.Lane);
        for (int lane = 0; lane < PianoGame.Lanes; lane++)
        {
            float left = area.xMin + wide * lane, beam = 1f - Mathf.Clamp01((now - beams[lane].At) / BeamSeconds);
            if (lane > 0) Quad(mesh, left - 1.5f, area.yMin, left + 1.5f, area.yMax, paint.Edge, paint.Edge.WithAlpha(0f));
            if (beam > 0f) Quad(mesh, left, line, left + wide, line + unit * 2.6f, beams[lane].Tone.WithAlpha(0.42f * beam * beam), beams[lane].Tone.WithAlpha(0f));
            if (beam > 0f) Quad(mesh, left, area.yMin, left + wide, line, beams[lane].Tone.WithAlpha(0.2f * beam * beam), beams[lane].Tone.WithAlpha(0.42f * beam * beam));
        }

        // The line: a glow, the stroke, and a ring in each lane where the mark of a key must land.
        Color light = theme.Highlight;
        Quad(mesh, area.xMin, line - unit * 0.1f, area.xMax, line, light.WithAlpha(0f), light.WithAlpha(0.24f));
        Quad(mesh, area.xMin, line, area.xMax, line + unit * 0.1f, light.WithAlpha(0.24f), light.WithAlpha(0f));
        Quad(mesh, area.xMin, line - 2.5f, area.xMax, line + 2.5f, light.WithAlpha(0.85f), light.WithAlpha(0.85f));

        foreach (FallingKey key in game.Falling) DrawKey(mesh, key, area, place, unit, line, wide, now);

        for (int lane = 0; lane < PianoGame.Lanes; lane++) Ring(mesh, Target(lane), wide * 0.13f, 5f, light.WithAlpha(0.9f));
        if (game.Phase == PianoPhase.Waiting) DrawCall(mesh, wide, now);
        if (wrongLane >= 0) DrawWrong(mesh, area, unit, line, wide, now);

        // What is still far comes out of the dark, and the figures are read over it.
        Color dark = theme.Background;
        Quad(mesh, area.xMin, area.yMax - shade, area.xMax, area.yMax, dark, dark);
        Quad(mesh, area.xMin, area.yMax - shade - 170f, area.xMax, area.yMax - shade, dark.WithAlpha(0f), dark);
    }

    private void DrawKey(VertexHelper mesh, FallingKey key, Rect area, float place, float unit, float line, float wide, float now)
    {
        float low = line + ((float)key.Start - place - Inset) * unit, high = line + ((float)key.End - place - Inset) * unit - 14f;
        if (low > area.yMax - shade || high < area.yMin) return;
        float left = area.xMin + wide * key.Lane + 9f, right = left + wide - 18f, sunk = 0f, cover = 1f;
        if (key.IsTouched && struck.TryGetValue(key, out float since))
        {
            sunk = Mathf.Clamp01((now - since) / SinkSeconds);
            // A long key stays while it is held; the others sink into the board and go out.
            cover = key.IsLong ? (key.IsHeld ? 1f : Mathf.Lerp(0.62f, 0.3f, sunk)) : 1f - sunk * sunk;
            if (cover <= 0.01f) return;
            float shrink = (key.IsLong ? 5f : 12f) * Mathf.Min(1f, sunk * 3f);
            left += shrink; right -= shrink; low += shrink; high -= shrink;
        }
        Color top = paint.Top, bottom = paint.Bottom, lip = paint.Lip;
        if (key.IsTouched && !key.IsLong) { top = Color.Lerp(top, BerneoxPalette.Lantern, 0.75f); bottom = Color.Lerp(bottom, BerneoxPalette.Flame, 0.6f); lip = bottom; }
        if (key.IsMissed && !key.IsTouched)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin(now * 9f);
            top = Color.Lerp(top, BerneoxPalette.Ember, 0.55f + 0.35f * beat); bottom = Color.Lerp(bottom, BerneoxPalette.Ember, 0.7f + 0.3f * beat);
        }
        float radius = 24f, edge = Mathf.Min(26f, (high - low) * 0.2f);
        Block(mesh, left + 5f, low - 12f, right + 5f, high - 12f, radius, Color.black.WithAlpha(0.3f * cover), Color.black.WithAlpha(0.18f * cover));
        Block(mesh, left, low, right, high, radius, lip.WithAlpha(cover), top.WithAlpha(cover));
        // The face of the key, a little shorter than its body: the strip that is left under it is its front.
        Block(mesh, left, low + edge, right, high, radius, bottom.WithAlpha(cover), top.WithAlpha(cover));
        if (key.IsLong && key.IsTouched) DrawHeld(mesh, key, left, right, low + edge, high, place, unit, line, radius, cover);
        Quad(mesh, left + 16f, low + edge + 24f, left + 24f, high - 22f, paint.Shine.WithAlpha(0f), paint.Shine.WithAlpha(paint.Shine.a * cover));
        if (key.IsTouched) return;

        Vector2 mark = new Vector2((left + right) * 0.5f, line + ((float)key.Start - place) * unit);
        Disc(mesh, mark, wide * 0.085f, paint.Mark.WithAlpha(cover));
        if (key.IsLong)
        {
            // A long key carries a thread up to where it can be let go.
            float end = high - 58f;
            Quad(mesh, mark.x - 5f, mark.y, mark.x + 5f, end, paint.Mark.WithAlpha(0.8f * cover), paint.Mark.WithAlpha(0.35f * cover));
            Ring(mesh, new Vector2(mark.x, end), wide * 0.055f, 5f, paint.Mark.WithAlpha(0.6f * cover));
        }
    }

    /// <summary>The light that climbs a long key under the finger.</summary>
    private void DrawHeld(VertexHelper mesh, FallingKey key, float left, float right, float low, float high, float place, float unit, float line, float radius, float cover)
    {
        float reached = Mathf.Min(high, line + ((float)key.HeldTo - place) * unit);
        if (reached < low + radius * 2f) return;
        Block(mesh, left, low, right, reached, radius, BerneoxPalette.Flame.WithAlpha(cover), BerneoxPalette.Lantern.WithAlpha(cover));
        if (key.IsHeld) Quad(mesh, left, reached - 10f, right, Mathf.Min(high, reached + unit * 0.14f), Color.white.WithAlpha(0.7f), Color.white.WithAlpha(0f));
    }

    /// <summary>The key that the music waits for calls the finger.</summary>
    private void DrawCall(VertexHelper mesh, float wide, float now)
    {
        FallingKey next = game.Next();
        if (next == null) return;
        float wave = BerneoxPreferences.ReducedMotion ? 0.4f : Mathf.Repeat(now * 0.9f, 1f);
        Ring(mesh, Target(next.Lane), wide * Mathf.Lerp(0.13f, 0.46f, wave), 8f, theme.Accent.WithAlpha(1f - wave));
    }

    /// <summary>A cross as well as the colour, for whoever does not tell red apart.</summary>
    private void DrawWrong(VertexHelper mesh, Rect area, float unit, float line, float wide, float now)
    {
        float fade = game.Phase == PianoPhase.Finished ? 1f : 1f - Mathf.Clamp01((now - wrongAt) / 0.9f);
        if (fade <= 0f) return;
        float left = area.xMin + wide * wrongLane + 9f, middle = line + (wrongHeight - lag) * unit, half = unit * 0.36f, beat = 0.75f + 0.25f * Mathf.Sin(now * 12f);
        Color red = BerneoxPalette.Ember.WithAlpha(0.88f * fade * beat), white = Color.white.WithAlpha(fade);
        Block(mesh, left, middle - half, left + wide - 18f, middle + half, 24f, red, red);
        Vector2 at = new Vector2(left + wide * 0.5f - 9f, middle);
        Stroke(mesh, at - new Vector2(34f, 34f), at + new Vector2(34f, 34f), 9f, white);
        Stroke(mesh, at - new Vector2(34f, -34f), at + new Vector2(34f, -34f), 9f, white);
    }

    // ---- Shapes --------------------------------------------------------------------------

    /// <summary>A rounded block with a colour below and another above, and a soft edge.</summary>
    private void Block(VertexHelper mesh, float left, float low, float right, float high, float radius, Color bottom, Color top)
    {
        if (high - low < 2f || right - left < 2f) return;
        radius = Mathf.Min(radius, Mathf.Min(right - left, high - low) * 0.5f);
        for (int corner = 0, n = 0; corner < 4; corner++)
        {
            Vector2 heart = new Vector2(corner == 0 || corner == 3 ? right - radius : left + radius, corner < 2 ? high - radius : low + radius);
            for (int i = 0; i <= CornerSteps; i++, n++)
            {
                float angle = (corner + i / (float)CornerSteps) * Mathf.PI * 0.5f;
                outline[n] = heart + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
        }
        Fan(mesh, new Vector2((left + right) * 0.5f, (low + high) * 0.5f), outline.Length, low, high, bottom, top);
    }

    private void Disc(VertexHelper mesh, Vector2 at, float radius, Color tone)
    {
        for (int i = 0; i < outline.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / outline.Length;
            outline[i] = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        Fan(mesh, at, outline.Length, at.y - radius, at.y + radius, tone, tone);
    }

    /// <summary>Fills the outline from a point inside it, with a fringe that vanishes.</summary>
    private void Fan(VertexHelper mesh, Vector2 heart, int count, float low, float high, Color bottom, Color top)
    {
        int first = mesh.currentVertCount;
        Corner(mesh, heart, Color.Lerp(bottom, top, Mathf.InverseLerp(low, high, heart.y)));
        for (int i = 0; i < count; i++)
        {
            Vector2 point = outline[i];
            Color tone = Color.Lerp(bottom, top, Mathf.InverseLerp(low, high, point.y));
            Corner(mesh, point, tone);
            Corner(mesh, point + (point - heart).normalized * Feather, tone.WithAlpha(0f));
        }
        for (int i = 0; i < count; i++)
        {
            int a = first + 1 + i * 2, b = first + 1 + (i + 1) % count * 2;
            mesh.AddTriangle(first, b, a);
            mesh.AddTriangle(a, b, b + 1);
            mesh.AddTriangle(a, b + 1, a + 1);
        }
    }

    private static void Ring(VertexHelper mesh, Vector2 at, float radius, float width, Color tone)
    {
        const int Steps = 28;
        int first = mesh.currentVertCount;
        for (int i = 0; i <= Steps; i++)
        {
            float angle = i * Mathf.PI * 2f / Steps;
            Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Corner(mesh, at + way * (radius - width * 0.5f - Feather), tone.WithAlpha(0f));
            Corner(mesh, at + way * (radius - width * 0.5f), tone);
            Corner(mesh, at + way * (radius + width * 0.5f), tone);
            Corner(mesh, at + way * (radius + width * 0.5f + Feather), tone.WithAlpha(0f));
            if (i == 0) continue;
            for (int k = 0; k < 3; k++)
            {
                int now = first + i * 4 + k;
                mesh.AddTriangle(now - 4, now - 3, now + 1);
                mesh.AddTriangle(now - 4, now + 1, now);
            }
        }
    }

    private static void Stroke(VertexHelper mesh, Vector2 from, Vector2 to, float half, Color tone)
    {
        Vector2 way = (to - from).normalized, side = new Vector2(-way.y, way.x) * half;
        int first = mesh.currentVertCount;
        Corner(mesh, from - side, tone);
        Corner(mesh, from + side, tone);
        Corner(mesh, to + side, tone);
        Corner(mesh, to - side, tone);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }

    private static void Quad(VertexHelper mesh, float left, float low, float right, float high, Color bottom, Color top)
    {
        if (high <= low) return;
        int first = mesh.currentVertCount;
        Corner(mesh, new Vector2(left, low), bottom);
        Corner(mesh, new Vector2(left, high), top);
        Corner(mesh, new Vector2(right, high), top);
        Corner(mesh, new Vector2(right, low), bottom);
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
