using System;
using System.Collections.Generic;
using Berneox.Pass;
using Berneox.Piano;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// The road with its four lanes and the keys that come along it, in a single mesh that is drawn again in every frame.
/// Everything is thought flat, as if the road were seen from above, and laid down at the end with the same lens as the
/// camera of the landscape. It covers the whole screen and tells which lane each finger touches, at the moment of the touch.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PianoBoard : MaskableGraphic, IPointerDownHandler, IPointerUpHandler
{
    /// <summary>From the lower edge of a key to its mark, which is what has to meet the line.</summary>
    private const float Inset = 0.2f;
    /// <summary>Metres that a key stands over the road, and what is left of them when a finger has sunk it.</summary>
    private const float Thick = 0.42f, Sunk = 0.05f;
    /// <summary>Keys away at which one begins to come out of the haze, and at which it is seen whole.</summary>
    private const float Dawn = 9.2f, Day = 7.4f;
    /// <summary>The road below the line, until it has left the screen.</summary>
    private const float Near = 1.3f;
    private const int CornerSteps = 4;
    private const float SinkSeconds = 0.3f, BeamSeconds = 0.34f;
    /// <summary>What the fire takes to climb the board, to go back to the line by itself, and to go out with a slip.</summary>
    private const float ClimbSeconds = 0.55f, SettleSeconds = 0.8f, BreakSeconds = 0.28f;
    private const float WaveSeconds = 0.7f;
    private const int Embers = 72, Tongues = 11;

    private struct Beam
    {
        public float At;
        public Color Tone;
    }

    /// <summary>A ring of light that opens from a key.</summary>
    private struct Wave
    {
        public Vector2 From;
        public float At, Reach;
        public Color Tone;
    }

    /// <summary>A spark that rises, unlike those of the other screens, that fall.</summary>
    private struct Ember
    {
        public Vector2 At;
        public float Climb, Sway, Age, Life, Size;
        public Color Tone;
    }

    /// <summary>What the landscape lends to the road: its colours and its haze.</summary>
    public struct Ground
    {
        /// <summary>The road, the lights of its edges and the haze that it goes into.</summary>
        public Color Road, Light, Haze;
        /// <summary>Those of the landscape that comes, and the keys from the line between which one turns into the other.</summary>
        public Color NextRoad, NextLight;
        public float NextFrom, NextTo;

        public float Share(float keys) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(NextFrom, NextTo, keys));
        public float HazeStart, HazeLength, HazeMost;
    }

    private struct Paint
    {
        public Color Edge, Top, Bottom, Lip, Mark, Shine;
        /// <summary>The board on fire, below and above, and the light with which the line fills.</summary>
        public Color HotLow, HotHigh, Charge;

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
    /// <summary>Rows of the road, in keys from the line: closer where it is near, because that is where it bends the most on the screen.</summary>
    private static readonly float[] Rows = { -Near, -0.6f, 0f, 0.7f, 1.5f, 2.4f, 3.4f, 4.7f, 6.4f, 9f, 13f, 20f, 36f, 90f };
    private PianoGame game;
    private PianoLens lens;
    /// <summary>What is being drawn lies on the road, this high over it, or stands straight on the glass.</summary>
    private bool laid;
    private float lift, feather = 2f;
    private BerneoxTheme theme;
    private Paint paint;
    private float shade;
    /// <summary>What the drawing is still behind of the music, after a jump. It closes by itself.</summary>
    private float lag;
    /// <summary>How far the fire has spread from the line, from 0 to 1, and how full the line is seen.</summary>
    private float heat, level;
    private float coolSeconds = SettleSeconds, nextEmber;
    private readonly Wave[] waves = new Wave[4];
    private int nextWave;
    private readonly Ember[] embers = new Ember[Embers];
    private int live;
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
        board.lens = new PianoLens((double)Screen.width / Screen.height);
        for (int i = 0; i < board.beams.Length; i++) board.beams[i].At = -9f;
        for (int i = 0; i < board.waves.Length; i++) board.waves[i].At = -9f;
        board.paint = BerneoxPreferences.DarkTheme
            // Ivory that comes out of the night, or black lacquer over ivory in daylight.
            ? new Paint { Edge = theme.Text.WithAlpha(0.13f), Top = BerneoxPalette.Hex(0xFFF9EC), Bottom = BerneoxPalette.Hex(0xE4D3B4), Lip = BerneoxPalette.Hex(0xA88D69), Mark = BerneoxPalette.Flame, Shine = Color.white.WithAlpha(0.55f), HotLow = BerneoxPalette.Hex(0xA8321C), HotHigh = BerneoxPalette.Hex(0x3B1460), Charge = BerneoxPalette.Lantern }
            : new Paint { Edge = theme.Text.WithAlpha(0.16f), Top = BerneoxPalette.Hex(0x4A3F55), Bottom = BerneoxPalette.Hex(0x1D1722), Lip = BerneoxPalette.Hex(0x0C090F), Mark = BerneoxPalette.Lantern, Shine = Color.white.WithAlpha(0.2f), HotLow = BerneoxPalette.Hex(0xFFB24A), HotHigh = BerneoxPalette.Hex(0xF07FA6), Charge = BerneoxPalette.Flame };
        Look worn = BerneoxPass.Worn(LookKind.Keys);
        if (worn != null) board.paint.Wear(worn);
        return board;
    }

    /// <summary>Of the landscape that is being crossed now.</summary>
    public Ground Land { get; set; }

    /// <summary>From 0 to 1, how fast the road runs. The lights of its edges leave a longer trail.</summary>
    public float Rush { get; set; }

    /// <summary>The place of the music that is drawn on the line: that of the game, but for what a jump has still to catch up.</summary>
    public float Place => (float)game.Place + lag;
    /// <summary>How much of the road is on fire.</summary>
    public float Heat => heat;

    // The road seen from above, where it is drawn. A key is as tall there as it was before there was a landscape.
    private float Unit => rectTransform.rect.height / (float)(PianoGame.Above + PianoGame.Below);
    private float Line => rectTransform.rect.yMin + Unit * (float)PianoGame.Below;
    private float LaneWidth => rectTransform.rect.width / PianoGame.Lanes;

    /// <summary>Where the line crosses a lane, from the middle of the screen.</summary>
    public Vector2 Target(int lane) => Lay(Flat(lane));
    private Vector2 Flat(int lane) => new Vector2(rectTransform.rect.xMin + LaneWidth * (lane + 0.5f), Line);

    /// <summary>From the road seen from above to where the camera sees that point.</summary>
    private Vector2 Lay(Vector2 at, float up = 0f)
    {
        Rect area = rectTransform.rect;
        lens.Project((at.x - area.center.x) / area.width * 2.0 * lens.HalfRoad, (at.y - Line) / Unit * PianoLens.KeyMetres, up, out double x, out double y);
        return new Vector2(area.xMin + (float)x * area.width, area.yMin + (float)y * area.height);
    }

    /// <summary>How small things are seen there, compared with those that are on the line.</summary>
    private static float SizeAt(float keys) => (float)(PianoLens.DepthOf(0, 0) / PianoLens.DepthOf(keys * PianoLens.KeyMetres, 0));

    /// <summary>The music has jumped by that many keys and the drawing gets there little by little.</summary>
    public void Jump(double keys) => lag += (float)keys;

    public void Strike(FallingKey key, bool perfect)
    {
        struck[key] = Time.unscaledTime;
        beams[key.Lane] = new Beam { At = Time.unscaledTime, Tone = perfect ? BerneoxPalette.Lantern : theme.Text };
    }

    /// <summary>The board catches fire from the key that has just been touched.</summary>
    public void Ignite(int lane)
    {
        Spread(lane, 1.5f, Color.white);
        Rise(lane, 26);
    }

    /// <summary>The fire goes back to the line, or goes out at once if a slip has put it out.</summary>
    public void Cool(bool whole)
    {
        coolSeconds = whole ? SettleSeconds : BreakSeconds;
        for (int lane = 0; whole && lane < PianoGame.Lanes; lane++) Rise(lane, 8);
    }

    /// <summary>A golden key has given its gold.</summary>
    public void Shine(int lane)
    {
        Spread(lane, 0.42f, GoldFace);
        Rise(lane, 9);
    }

    /// <summary>Sparks that go up from the line.</summary>
    public void Rise(int lane, int count)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        Vector2 from = Target(lane);
        for (int i = 0; i < count; i++) Light(from + new Vector2(Random.Range(-0.4f, 0.4f) * LaneWidth, Random.Range(-10f, 40f)), Random.Range(420f, 1150f), Random.Range(0.5f, 1.1f), Random.Range(7f, 17f));
    }

    private void Light(Vector2 at, float climb, float life, float size)
    {
        if (live < Embers) embers[live++] = new Ember { At = at, Climb = climb, Sway = Random.Range(-60f, 60f), Life = life, Size = size, Tone = Color.Lerp(BerneoxPalette.Lantern, Color.white, Random.value * 0.7f) };
    }

    private void Spread(int lane, float reach, Color tone)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        waves[nextWave] = new Wave { From = Flat(lane), At = Time.unscaledTime, Reach = reach, Tone = tone };
        nextWave = (nextWave + 1) % waves.Length;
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
        Rect area = rectTransform.rect;
        // The landscape is not a key: a finger on it is neither a touch nor a mistake.
        if (!lens.Touch((at.x - area.xMin) / area.width, (at.y - area.yMin) / area.height, out double across, out double along) || along > PianoGame.Above * PianoLens.KeyMetres) return;
        int lane = lens.LaneAt(across);
        fingers[data.pointerId] = lane;
        Pressed?.Invoke(lane, (float)(along / PianoLens.KeyMetres) + lag);
    }

    /// <summary>The phone may never say that a finger went up if the game is left with it down.</summary>
    private void OnApplicationPause(bool paused) { if (paused) LiftAll(); }

    private void OnApplicationFocus(bool focused) { if (!focused) LiftAll(); }

    private void LiftAll()
    {
        if (fingers.Count == 0) return;
        fingers.Clear();
        for (int lane = 0; lane < PianoGame.Lanes; lane++) Lifted?.Invoke(lane);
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
        float step = Time.unscaledDeltaTime;
        lag = Mathf.Abs(lag) < 0.002f ? 0f : lag * Mathf.Exp(-9f * step);
        bool hot = game.Fever.IsOn;
        heat = Mathf.MoveTowards(heat, hot ? 1f : 0f, step / (hot ? ClimbSeconds : coolSeconds));
        // The light runs to its place instead of jumping, and quicker the further it is.
        float wanted = (float)game.Fever.Level(game.Place);
        level = Mathf.Abs(wanted - level) < 0.002f ? wanted : Mathf.Lerp(level, wanted, 1f - Mathf.Exp(-10f * step));
        MoveEmbers(step);
        SetVerticesDirty();
    }

    private void MoveEmbers(float step)
    {
        if (heat > 0.5f && Time.unscaledTime >= nextEmber && !BerneoxPreferences.ReducedMotion)
        {
            nextEmber = Time.unscaledTime + 0.09f;
            Rect area = rectTransform.rect;
            Light(new Vector2(Random.Range(area.xMin, area.xMax), area.yMin + Random.Range(0f, 90f)), Random.Range(260f, 620f), Random.Range(1.2f, 2.4f), Random.Range(5f, 12f));
        }
        for (int i = live - 1; i >= 0; i--)
        {
            ref Ember ember = ref embers[i];
            ember.Age += step;
            if (ember.Age >= ember.Life) { ember = embers[--live]; continue; }
            ember.At += new Vector2(Mathf.Sin(ember.Age * 4f + ember.Size) * ember.Sway, ember.Climb) * step;
        }
    }

    // ---- The fever -----------------------------------------------------------------------

    /// <summary>Whether the fire has got to a part of the road, in keys from the line. With reduced motion all of it changes at once.</summary>
    private float HeatAt(float keys)
    {
        if (heat <= 0f || heat >= 1f || BerneoxPreferences.ReducedMotion) return heat;
        // Measured as it is seen, so that it does not take longer where the road goes away.
        float far = keys >= 0f ? 1f - SizeAt(keys) : -keys / Near;
        return Mathf.Clamp01((heat * 1.2f - far) / 0.2f);
    }

    private Color Hot(float keys) => Color.Lerp(paint.HotLow, paint.HotHigh, keys <= 0f ? 0f : 1f - SizeAt(keys));

    /// <summary>The colour of the road there, with its haze and its fire.</summary>
    private Color RoadAt(float keys)
    {
        float gone = Mathf.Min(Mathf.Clamp01(((float)PianoLens.DepthOf(keys * PianoLens.KeyMetres, 0) - Land.HazeStart) / Mathf.Max(1f, Land.HazeLength)), Land.HazeMost);
        return Color.Lerp(Color.Lerp(Color.Lerp(Land.Road, Land.NextRoad, Land.Share(keys)), Hot(keys), 0.92f * HeatAt(keys)), Land.Haze, gone * gone * (3f - 2f * gone));
    }

    /// <summary>The road from under the hands to the horizon, with a mark in each key, a stronger one in each bar, and lights along its edges.</summary>
    private void DrawRoad(VertexHelper mesh, Rect area, float unit, float line, float wide, float place)
    {
        for (int i = 1; i < Rows.Length; i++) Quad(mesh, area.xMin, line + Rows[i - 1] * unit, area.xMax, line + Rows[i] * unit, RoadAt(Rows[i - 1]), RoadAt(Rows[i]));
        PianoSong song = game.Song;
        for (int key = Mathf.CeilToInt(place - Near); key < place + Dawn + 3f; key++)
        {
            float at = key - place, seen = Mathf.InverseLerp(Dawn + 3f, 4f, at);
            double inside = (key - song.Pickup) % song.Bar;
            bool bar = key >= song.Pickup && (inside < 0.01 || inside > song.Bar - 0.01);
            Color mark = paint.Edge.WithAlpha(paint.Edge.a * (bar ? 2.2f : 0.8f) * seen);
            Quad(mesh, area.xMin, line + at * unit - (bar ? 6f : 3f), area.xMax, line + at * unit + (bar ? 6f : 3f), mark, mark);
            // They run with the music, and say how fast it goes without anybody having to look at them.
            Color light = Color.Lerp(Color.Lerp(Land.Light, Land.NextLight, Land.Share(at)), BerneoxPalette.Lantern, HeatAt(at)).WithAlpha(0.95f * seen);
            // The faster it goes the longer they are, as lights seen from a car.
            float trail = BerneoxPreferences.ReducedMotion ? 0f : 0.5f * Mathf.Clamp01(Rush);
            for (int side = 0; side < 2; side++)
            {
                float edge = side == 0 ? area.xMin : area.xMax - 13f;
                Quad(mesh, edge, line + (at + 0.12f) * unit, edge + 13f, line + (at + 0.62f) * unit, light, light);
                if (trail > 0f) Quad(mesh, edge, line + (at + 0.62f) * unit, edge + 13f, line + (at + 0.62f + trail) * unit, light, light.WithAlpha(0f));
            }
        }
        for (int lane = 0; lane <= PianoGame.Lanes; lane++)
        {
            float x = area.xMin + wide * lane, half = lane % PianoGame.Lanes == 0 ? 3f : 2f;
            Quad(mesh, x - half, line - Near * unit, x + half, line + Dawn * unit, paint.Edge.WithAlpha(paint.Edge.a * 1.5f), paint.Edge.WithAlpha(0f));
        }
    }

    /// <summary>The fire runs from the line to both ends of the road, with a bright edge, and goes back the same way.</summary>
    private void DrawFire(VertexHelper mesh, Rect area, float unit, float line, float wide, float now)
    {
        if (heat <= 0f) return;
        bool still = BerneoxPreferences.ReducedMotion;
        float spread = still ? 1f : Mathf.Min(1f, heat * 1.1f), alpha = still ? heat : 1f, front = line + unit * Dawn * spread * spread;
        // Lights of a stage that sway slowly: never a flicker, that some eyes cannot stand.
        for (int lane = 0; lane < PianoGame.Lanes; lane++)
        {
            float glow = (still ? 0.1f : 0.1f + 0.07f * Mathf.Sin(now * 1.7f + lane * 1.9f)) * alpha, left = area.xMin + wide * lane;
            Quad(mesh, left, line - Near * unit * spread, left + wide, Mathf.Lerp(line, front, 0.8f), Color.white.WithAlpha(glow), Color.white.WithAlpha(0f));
        }
        if (spread >= 1f) return;
        Color edge = Color.Lerp(BerneoxPalette.Lantern, Color.white, 0.5f);
        Quad(mesh, area.xMin, front - unit * 0.3f, area.xMax, front, edge.WithAlpha(0f), edge.WithAlpha(0.85f));
        Quad(mesh, area.xMin, front, area.xMax, front + unit * 0.1f, edge.WithAlpha(0.85f), edge.WithAlpha(0f));
    }

    /// <summary>A row of flames on the lower edge of the screen, under the hands.</summary>
    private void Tongue(VertexHelper mesh, Rect area, float tall, float turn, float now, Color tone)
    {
        float gap = area.width / (Tongues - 1), room = (Target(0).y - area.yMin) * tall * heat;
        for (int i = 0; i < Tongues; i++)
        {
            float phase = i * 2.4f + turn * 5f;
            Flame(mesh, area.xMin + gap * (i + turn), area.yMin - 8f, gap * 0.95f, room * (0.6f + 0.22f * Mathf.Sin(now * 2.9f + phase) + 0.18f * Mathf.Sin(now * 5.1f + phase * 1.7f)), gap * 0.3f * Mathf.Sin(now * 2.1f + phase), tone);
        }
    }

    /// <summary>One flame: wide below, thin and leaning above, and gone at its tip.</summary>
    private void Flame(VertexHelper mesh, float x, float low, float half, float tall, float lean, Color tone)
    {
        const int Steps = 5;
        int first = mesh.currentVertCount;
        for (int i = 0; i <= Steps; i++)
        {
            float t = i / (float)Steps, wide = half * (1f - t) * (1f + 0.9f * t), at = x + lean * t * t, y = low + tall * t;
            Color inner = tone.WithAlpha(tone.a * (1f - t * t));
            Corner(mesh, new Vector2(at - wide, y), inner.WithAlpha(0f));
            Corner(mesh, new Vector2(at, y), inner);
            Corner(mesh, new Vector2(at + wide, y), inner.WithAlpha(0f));
            if (i == 0) continue;
            for (int k = 0; k < 2; k++)
            {
                int now = first + i * 3 + k;
                mesh.AddTriangle(now - 3, now, now + 1);
                mesh.AddTriangle(now - 3, now + 1, now - 2);
            }
        }
    }

    /// <summary>The line is the meter: the light grows on it from the middle, where the eyes already are, up to two small flames.</summary>
    private void DrawLevel(VertexHelper mesh, Rect area, float unit, float line, float now)
    {
        bool full = game.Fever.IsFull;
        float half = area.width * 0.5f * level, middle = area.center.x, thick = Mathf.Lerp(7f, 11f, heat);
        // Slower than a heartbeat.
        float beat = full && !BerneoxPreferences.ReducedMotion ? 0.8f + 0.2f * Mathf.Sin(now * 5f) : 1f;
        Color core = Color.Lerp(paint.Charge, Color.white, full ? 0.55f : 0.45f * heat + 0.12f), glow = Color.Lerp(paint.Charge, BerneoxPalette.Lantern, heat);
        if (half > 1f)
        {
            float around = unit * (full ? 0.17f : 0.11f);
            Quad(mesh, middle - half, line - around, middle + half, line, glow.WithAlpha(0f), glow.WithAlpha(0.6f * beat));
            Quad(mesh, middle - half, line, middle + half, line + around, glow.WithAlpha(0.6f * beat), glow.WithAlpha(0f));
            Quad(mesh, middle - half, line - thick, middle + half, line + thick, core.WithAlpha(beat), core.WithAlpha(beat));
            for (int side = -1; side <= 1; side += 2) if (level < 0.995f) Disc(mesh, new Vector2(middle + half * side, line), thick * 1.7f, Color.Lerp(core, Color.white, 0.6f));
        }
        bool lit = full || heat > 0f;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 at = new Vector2(middle + (area.width * 0.5f - 24f) * side, line + 6f);
            Drop(mesh, at, 27f, theme.Background.WithAlpha(0.85f));
            Drop(mesh, at, 21f, lit ? BerneoxPalette.Lantern : Color.Lerp(theme.Background, paint.Charge, 0.38f));
        }
    }

    private void DrawWaves(VertexHelper mesh, Rect area, float now)
    {
        for (int i = 0; i < waves.Length; i++)
        {
            float t = (now - waves[i].At) / WaveSeconds;
            if (t >= 1f) continue;
            float open = 1f - (1f - t) * (1f - t);
            Ring(mesh, waves[i].From, area.width * waves[i].Reach * open + 20f, Mathf.Lerp(46f, 6f, t), waves[i].Tone.WithAlpha(0.75f * (1f - t)));
        }
    }

    private void DrawEmbers(VertexHelper mesh)
    {
        for (int i = 0; i < live; i++)
        {
            float t = embers[i].Age / embers[i].Life;
            Glow(mesh, embers[i].At, embers[i].Size * (1.15f - 0.6f * t), embers[i].Tone.WithAlpha(Mathf.Min(1f, t * 8f) * (1f - t * t)));
        }
    }

    // ---- Drawing -------------------------------------------------------------------------

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (game == null) return;
        Rect area = rectTransform.rect;
        float unit = Unit, line = Line, wide = LaneWidth, now = Time.unscaledTime, place = Place;

        laid = true;
        lift = 0f;
        DrawRoad(mesh, area, unit, line, wide, place);
        DrawFire(mesh, area, unit, line, wide, now);
        for (int lane = 0; lane < PianoGame.Lanes; lane++)
        {
            float left = area.xMin + wide * lane, beam = 1f - Mathf.Clamp01((now - beams[lane].At) / BeamSeconds);
            if (beam <= 0f) continue;
            Color tone = beams[lane].Tone;
            Quad(mesh, left, line, left + wide, line + unit * 4f, tone.WithAlpha(0.5f * beam * beam), tone.WithAlpha(0f));
            Quad(mesh, left, line - Near * unit, left + wide, line, tone.WithAlpha(0.2f * beam * beam), tone.WithAlpha(0.5f * beam * beam));
        }

        // The line: a glow, the stroke, and a ring in each lane where the mark of a key must land.
        Color light = theme.Gold;
        Quad(mesh, area.xMin, line - unit * 0.1f, area.xMax, line, light.WithAlpha(0f), light.WithAlpha(0.24f));
        Quad(mesh, area.xMin, line, area.xMax, line + unit * 0.1f, light.WithAlpha(0.24f), light.WithAlpha(0f));
        Quad(mesh, area.xMin, line - 3.5f, area.xMax, line + 3.5f, light.WithAlpha(0.85f), light.WithAlpha(0.85f));
        DrawLevel(mesh, area, unit, line, now);

        // From far to near, because each one hides a little of what is behind it. By number: walking a list through its
        // interface would leave something for the collector in every frame.
        IReadOnlyList<FallingKey> keys = game.Falling;
        for (int i = keys.Count - 1; i >= 0; i--)
        {
            // Of two that come together, the one that is nearer to the middle goes on top.
            bool paired = i > 0 && keys[i - 1].Start == keys[i].Start, swapped = paired && FromMiddle(keys[i - 1]) > FromMiddle(keys[i]);
            DrawKey(mesh, keys[swapped ? i - 1 : i], area, place, unit, line, wide, now);
            if (!paired) continue;
            DrawKey(mesh, keys[swapped ? i : i - 1], area, place, unit, line, wide, now);
            i--;
        }

        lift = 0f;
        for (int lane = 0; lane < PianoGame.Lanes; lane++) Ring(mesh, Flat(lane), wide * 0.13f, 7f, light.WithAlpha(0.9f));
        DrawWaves(mesh, area, now);
        if (game.Phase == PianoPhase.Waiting) DrawCall(mesh, wide, now);
        if (wrongLane >= 0) DrawWrong(mesh, area, unit, line, wide, now);

        laid = false;
        if (heat > 0f && !BerneoxPreferences.ReducedMotion)
        {
            Tongue(mesh, area, 0.95f, 0f, now, BerneoxPalette.Ember.WithAlpha(0.6f));
            Tongue(mesh, area, 0.62f, 0.5f, now * 1.25f + 7f, BerneoxPalette.Lantern.WithAlpha(0.72f));
        }
        DrawEmbers(mesh);
        // The figures are read over the sky of any landscape, that is still guessed behind them.
        Color dark = theme.Background;
        Quad(mesh, area.xMin, area.yMax - shade, area.xMax, area.yMax, dark.WithAlpha(0.62f), dark.WithAlpha(0.86f));
        Quad(mesh, area.xMin, area.yMax - shade - 150f, area.xMax, area.yMax - shade, dark.WithAlpha(0f), dark.WithAlpha(0.62f));
    }

    private static float FromMiddle(FallingKey key) => Mathf.Abs(key.Lane - (PianoGame.Lanes - 1) * 0.5f);

    private void DrawKey(VertexHelper mesh, FallingKey key, Rect area, float place, float unit, float line, float wide, float now)
    {
        float away = (float)key.Start - place;
        float low = line + (away - Inset) * unit, high = line + ((float)key.End - place - Inset) * unit - 14f;
        if (away > Dawn || high < line - Near * unit) return;
        float left = area.xMin + wide * key.Lane + 11f, right = left + wide - 22f, sunk = 0f, cover = Mathf.InverseLerp(Dawn, Day, away), stand = Thick;
        feather = 2f / SizeAt(Mathf.Max(0f, away));
        if (key.IsTouched && struck.TryGetValue(key, out float since))
        {
            sunk = Mathf.Clamp01((now - since) / SinkSeconds);
            // A long key stays while it is held; the others sink into the road, as those of a piano, and go out.
            cover = key.IsLong ? (key.IsHeld ? 1f : Mathf.Lerp(0.62f, 0.3f, sunk)) : 1f - sunk * sunk;
            if (cover <= 0.01f) return;
            stand = Mathf.Lerp(Thick, Sunk, Mathf.Min(1f, sunk * 4f));
        }
        Color top = paint.Top, bottom = paint.Bottom, lip = paint.Lip;
        bool gold = key.IsGolden && (!key.IsTouched || key.IsCaught), spark = key.IsSpark && !key.IsTouched;
        if (gold) { top = GoldTop; bottom = GoldFace; lip = GoldLip; }
        if (spark) { top = BerneoxPalette.Lantern; bottom = BerneoxPalette.Flame; lip = SparkLip; }
        float hot = key.IsTouched && !key.IsHeld ? 0f : HeatAt(away + (float)key.Length * 0.5f);
        if (key.IsTouched && !key.IsLong) { top = Color.Lerp(top, BerneoxPalette.Lantern, 0.75f); bottom = Color.Lerp(bottom, BerneoxPalette.Flame, 0.6f); lip = bottom; }
        if (key.IsMissed && !key.IsTouched)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin(now * 9f);
            top = Color.Lerp(top, BerneoxPalette.Ember, 0.55f + 0.35f * beat); bottom = Color.Lerp(bottom, BerneoxPalette.Ember, 0.7f + 0.3f * beat);
        }
        const float radius = 26f;
        lift = 0f;
        Block(mesh, left - 6f, low - 26f, right + 14f, high - 4f, radius, Color.black.WithAlpha(0.42f * cover), Color.black.WithAlpha(0.24f * cover));
        // On fire every key has a rim of light on the ground. The one that will bring it has one of its own, and flames over it.
        if (hot > 0f || spark || gold)
        {
            Color rim = gold ? GoldTop : BerneoxPalette.Lantern;
            float strong = cover * (spark || gold ? 0.8f : 0.8f * hot);
            Block(mesh, left - 9f, low - 14f, right + 9f, high + 10f, radius + 9f, rim.WithAlpha(strong), rim.WithAlpha(strong));
        }
        Outline(left, low, right, high, radius);
        Skirt(mesh, stand, lip.WithAlpha(cover));
        lift = stand;
        Block(mesh, left, low, right, high, radius, bottom.WithAlpha(cover), top.WithAlpha(cover));
        // The light catches the edge that looks at the player.
        Color shine = paint.Shine.WithAlpha(paint.Shine.a * cover);
        Quad(mesh, left + radius * 0.8f, low + 3f, right - radius * 0.8f, low + 13f, shine, shine.WithAlpha(0f));
        if (key.IsLong && key.IsTouched) DrawHeld(mesh, key, left, right, low, high, place, unit, line, radius, cover);
        Quad(mesh, left + 18f, low + 34f, left + 27f, high - 24f, shine.WithAlpha(0f), shine);
        if (key.IsTouched) return;

        Vector2 mark = new Vector2((left + right) * 0.5f, line + away * unit);
        if (gold && !BerneoxPreferences.ReducedMotion) DrawGlint(mesh, left, right, low, high, now + (float)key.Start * 0.37f);
        // A star and a flame as well as the colours, for whoever does not tell these apart.
        if (gold) Star(mesh, mark, wide * 0.19f, GoldMark.WithAlpha(cover));
        else if (spark) Drop(mesh, mark, wide * 0.17f, Color.white.WithAlpha(cover));
        else Disc(mesh, mark, wide * 0.085f, paint.Mark.WithAlpha(cover));
        if (key.IsLong)
        {
            // A long key carries a thread up to where it can be let go.
            float end = high - 58f;
            Color thread = gold ? GoldMark : spark ? Color.white : paint.Mark;
            Quad(mesh, mark.x - 6f, mark.y, mark.x + 6f, end, thread.WithAlpha(0.8f * cover), thread.WithAlpha(0.35f * cover));
            Ring(mesh, new Vector2(mark.x, end), wide * 0.055f, 6f, thread.WithAlpha(0.6f * cover));
        }
        if (spark) DrawSpark(mesh, left, right, high, (high - line) / unit, unit, now, cover);
    }

    /// <summary>The front and the sides of a key, between the road and its face: only those that the camera sees.</summary>
    private void Skirt(VertexHelper mesh, float stand, Color tone)
    {
        // The camera, in the measures of the flat road.
        Vector2 eye = new Vector2(rectTransform.rect.center.x, Line - (float)(PianoLens.Back / PianoLens.KeyMetres) * Unit);
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Length], way = b - a, face = new Vector2(way.y, -way.x);
            if (Vector2.Dot(face, eye - a) <= 0f) continue;
            // Darker towards the sides, and towards the ground.
            Color lit = Color.Lerp(tone, Color.black.WithAlpha(tone.a), 0.35f * Mathf.Abs(face.x) / Mathf.Max(0.01f, face.magnitude)), low = Color.Lerp(lit, Color.black.WithAlpha(tone.a), 0.35f);
            int first = mesh.currentVertCount;
            lift = 0f;
            Corner(mesh, a, low);
            Corner(mesh, b, low);
            lift = stand;
            Corner(mesh, b, lit);
            Corner(mesh, a, lit);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }

    /// <summary>The golden keys look the same with every theme and every style of the pass.</summary>
    public static readonly Color GoldTop = BerneoxPalette.Hex(0xFFF0A6), GoldFace = BerneoxPalette.Hex(0xF2AC1E), GoldLip = BerneoxPalette.Hex(0x8F5A08), GoldMark = BerneoxPalette.Hex(0x7A4300);
    private static readonly Color SparkLip = BerneoxPalette.Hex(0x7A2414);

    /// <summary>Three flames that stand on the key that will set the road on fire.</summary>
    private void DrawSpark(VertexHelper mesh, float left, float right, float high, float keys, float unit, float now, float cover)
    {
        bool still = BerneoxPreferences.ReducedMotion;
        float size = SizeAt(keys), half = (right - left) * 0.24f;
        for (int i = 0; i < 3; i++)
        {
            float wave = still ? 0f : Mathf.Sin(now * 6f + i * 2.1f);
            Vector2 foot = Lay(new Vector2(Mathf.Lerp(left + half, right - half, i * 0.5f), high - 40f), lift);
            laid = false;
            Flame(mesh, foot.x, foot.y, half * 1.25f * size, unit * (i == 1 ? 0.6f : 0.42f) * (1f + 0.16f * wave) * size, half * 0.4f * wave * size, BerneoxPalette.Lantern.WithAlpha(0.95f * cover));
            laid = true;
        }
    }

    /// <summary>A light that runs over the gold now and then.</summary>
    private void DrawGlint(VertexHelper mesh, float left, float right, float low, float high, float now)
    {
        float middle = Mathf.LerpUnclamped(low, high, Mathf.Repeat(now * 0.7f, 1.7f) - 0.2f), half = 60f;
        Quad(mesh, left + 10f, Mathf.Clamp(middle - half, low + 14f, high - 14f), right - 10f, Mathf.Clamp(middle, low + 14f, high - 14f), Color.white.WithAlpha(0f), Color.white.WithAlpha(0.6f));
        Quad(mesh, left + 10f, Mathf.Clamp(middle, low + 14f, high - 14f), right - 10f, Mathf.Clamp(middle + half, low + 14f, high - 14f), Color.white.WithAlpha(0.6f), Color.white.WithAlpha(0f));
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
        Ring(mesh, Flat(next.Lane), wide * Mathf.Lerp(0.13f, 0.46f, wave), 8f, theme.Accent.WithAlpha(1f - wave));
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
        Outline(left, low, right, high, radius);
        Fan(mesh, new Vector2((left + right) * 0.5f, (low + high) * 0.5f), outline.Length, low, high, bottom, top);
    }

    /// <summary>The edge of a rounded block, against the clock from its right side.</summary>
    private void Outline(float left, float low, float right, float high, float radius)
    {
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

    private void Star(VertexHelper mesh, Vector2 at, float radius, Color tone)
    {
        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI * (0.5f + i * 0.2f);
            outline[i] = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? radius : radius * 0.5f);
        }
        Fan(mesh, at, 10, at.y - radius, at.y + radius, tone, tone);
    }

    /// <summary>A flame as a mark: round below and with a point above.</summary>
    private void Drop(VertexHelper mesh, Vector2 at, float radius, Color tone)
    {
        for (int i = 0; i < outline.Length; i++)
        {
            float turn = i * Mathf.PI * 2f / outline.Length, slim = Mathf.Sin(turn * 0.5f);
            outline[i] = at + new Vector2(-Mathf.Sin(turn) * slim * Mathf.Sqrt(slim) * 0.95f, Mathf.Cos(turn)) * radius;
        }
        Fan(mesh, at - new Vector2(0f, radius * 0.35f), outline.Length, at.y - radius, at.y + radius, tone, tone);
    }

    /// <summary>A point of light that dies towards its four corners.</summary>
    private void Glow(VertexHelper mesh, Vector2 at, float radius, Color tone)
    {
        int first = mesh.currentVertCount;
        Corner(mesh, at, tone);
        Corner(mesh, at + new Vector2(0f, radius * 1.7f), tone.WithAlpha(0f));
        Corner(mesh, at + new Vector2(radius, 0f), tone.WithAlpha(0f));
        Corner(mesh, at - new Vector2(0f, radius * 1.7f), tone.WithAlpha(0f));
        Corner(mesh, at - new Vector2(radius, 0f), tone.WithAlpha(0f));
        for (int i = 1; i <= 4; i++) mesh.AddTriangle(first, first + i, first + i % 4 + 1);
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
            Corner(mesh, point + (point - heart).normalized * feather, tone.WithAlpha(0f));
        }
        for (int i = 0; i < count; i++)
        {
            int a = first + 1 + i * 2, b = first + 1 + (i + 1) % count * 2;
            mesh.AddTriangle(first, b, a);
            mesh.AddTriangle(a, b, b + 1);
            mesh.AddTriangle(a, b + 1, a + 1);
        }
    }

    private void Ring(VertexHelper mesh, Vector2 at, float radius, float width, Color tone)
    {
        const int Steps = 28;
        int first = mesh.currentVertCount;
        for (int i = 0; i <= Steps; i++)
        {
            float angle = i * Mathf.PI * 2f / Steps;
            Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Corner(mesh, at + way * (radius - width * 0.5f - feather), tone.WithAlpha(0f));
            Corner(mesh, at + way * (radius - width * 0.5f), tone);
            Corner(mesh, at + way * (radius + width * 0.5f), tone);
            Corner(mesh, at + way * (radius + width * 0.5f + feather), tone.WithAlpha(0f));
            if (i == 0) continue;
            for (int k = 0; k < 3; k++)
            {
                int now = first + i * 4 + k;
                mesh.AddTriangle(now - 4, now - 3, now + 1);
                mesh.AddTriangle(now - 4, now + 1, now);
            }
        }
    }

    private void Stroke(VertexHelper mesh, Vector2 from, Vector2 to, float half, Color tone)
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

    private void Quad(VertexHelper mesh, float left, float low, float right, float high, Color bottom, Color top)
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

    private void Corner(VertexHelper mesh, Vector2 at, Color tone)
    {
        UIVertex corner = UIVertex.simpleVert;
        corner.position = laid ? Lay(at, lift) : at;
        corner.color = tone;
        mesh.AddVert(corner);
    }
}
