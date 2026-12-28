using System.Collections.Generic;
using Berneox.Piano;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The one map that the road of the piano crosses, from the city to the stars and round again. The camera runs along it at
/// the pace of the music; the pieces of each side are taken from a store, laid ahead and given back once they are behind,
/// and the ground, the light, the haze and what is seen at the end of the road change little by little over long stretches.
/// Where everything stands depends only on the place of the music (see PianoLand), so a slip or a pause cannot leave the
/// road and the keys out of step.
/// </summary>
[DefaultExecutionOrder(40)]
public sealed class PianoWorld : MonoBehaviour
{
    private const float KeyMetres = (float)PianoLens.KeyMetres;
    /// <summary>Metres of a piece, how far ahead of the line the pieces and the ground are laid, and how far behind they are given back.</summary>
    private const float Long = (float)PianoLand.Long, Ahead = 88f, GroundAhead = 124f, Behind = 9f;
    /// <summary>A piece comes up in these metres.</summary>
    private const float Rising = 20f;
    /// <summary>What closes the view comes from the horizon to here, and then sinks these metres behind it.</summary>
    private const float FarFirst = 152f, FarAway = 82f, FarDepth = 34f;
    private const float IntroSeconds = 1.5f, FadeSeconds = 1.3f;
    private const float Glow = 2.2f;
    /// <summary>The street and the sea under the bridge, that give back what is over them.</summary>
    private const float StreetLevel = -0.06f, SeaLevel = -5f;
    private const int WarmFrames = 4;

    /// <summary>How a landscape is lit, what it lends to the road and what floats in its air.</summary>
    private struct Scene
    {
        public ForestMood Mood;
        public Color Road, Light, Air;
        public float Aurora, Motes;
        public DriftKind Drift;
    }

    private sealed class Piece
    {
        public Transform Body;
        public string Model;
        public Vector3 Place, Size;
        public float End, Bob, Phase;
        /// <summary>It moves with the beat. What only lies there, as the sea, does not.</summary>
        public bool Dances;
    }

    private static readonly string[][] Sides = new string[PianoRoute.Places][];
    private static readonly string[] Overs = new string[PianoRoute.Places], Fars = new string[PianoRoute.Places];
    /// <summary>The piece between each landscape and the next one.</summary>
    private static readonly string[] Betweens = new string[PianoRoute.Places];
    /// <summary>
    /// How much of the landscape before it sees each one already on the horizon. The reef and the stars are not announced:
    /// nobody sees the bottom of the sea from a canyon.
    /// </summary>
    private static readonly float[] Announced = { 0.45f, 0.7f, 0.75f, 0.8f, 0.7f, 0.75f, 0f, 0.1f };
    private static readonly Scene[] Scenes =
    {
        // The city, at night: neon over violet.
        new Scene
        {
            Road = Rgb(0x2A2350), Light = Rgb(0x4DE8FF), Air = Rgb(0xFFC46B), Drift = DriftKind.Light, Motes = 9f,
            Mood = new ForestMood
            {
                Sun = Rgb(0x9FAEFF), SunPower = 0.75f, SunPitch = 42f, SunYaw = 28f, AmbientSky = Rgb(0x565AA0), AmbientSide = Rgb(0x5A4684), AmbientGround = Rgb(0x34284E),
                Top = Rgb(0x0A0A26), Middle = Rgb(0x2C1F5C), Horizon = Rgb(0x9A4585), Cloud = Rgb(0x4A2F70), Clouds = 0.5f, Stars = 0.8f, SunSize = 0.02f,
                Fog = Rgb(0x46306C), FogStart = 24f, FogLength = 92f, FogMost = 0.86f, SunFog = Rgb(0x46306C), FarHills = Rgb(0x5A3478), NearHills = Rgb(0x46306C), Night = 1f, Wind = 0.4f
            }
        },
        // The forest, when the day comes up.
        new Scene
        {
            Road = Rgb(0x1E3A2E), Light = Rgb(0xC6F27A), Air = Rgb(0xE9FF9A), Drift = DriftKind.Light, Motes = 13f,
            Mood = new ForestMood
            {
                Sun = Rgb(0xFFE3A6), SunPower = 1.25f, SunPitch = 34f, SunYaw = 38f, AmbientSky = Rgb(0x8FB6A8), AmbientSide = Rgb(0x7F9A72), AmbientGround = Rgb(0x4C5836),
                Top = Rgb(0x3F86A6), Middle = Rgb(0x9FD0B8), Horizon = Rgb(0xFBE7A8), Cloud = Rgb(0xFFF3D2), Clouds = 0.6f, Halo = 0.6f, SunSize = 0.02f,
                Fog = Rgb(0xBFDDA8), FogStart = 18f, FogLength = 96f, FogMost = 0.88f, SunFog = Rgb(0xFBE7A8), SunFogAmount = 0.5f, FarHills = Rgb(0x9CC7A2), NearHills = Rgb(0xBFDDA8), Night = 0.35f, Wind = 0.8f
            }
        },
        // The bridge, with the sun going down into the sea straight ahead.
        new Scene
        {
            Road = Rgb(0x4A2A3E), Light = Rgb(0xFFC76B), Air = Rgb(0xFFE6C0), Drift = DriftKind.Light, Motes = 6f,
            Mood = new ForestMood
            {
                Sun = Rgb(0xFFB066), SunPower = 1.2f, SunPitch = 7f, SunYaw = 176f, AmbientSky = Rgb(0xA088B8), AmbientSide = Rgb(0xC08478), AmbientGround = Rgb(0x6E4A4C),
                Top = Rgb(0x3A4C96), Middle = Rgb(0xE0799A), Horizon = Rgb(0xFFB45E), Cloud = Rgb(0xF59A8C), Clouds = 0.75f, Halo = 1f, SunSize = 0.055f,
                Fog = Rgb(0xE8935F), FogStart = 26f, FogLength = 110f, FogMost = 0.86f, SunFog = Rgb(0xFFC070), SunFogAmount = 0.9f, FarHills = Rgb(0xF0A060), NearHills = Rgb(0xE8935F), Night = 0.5f, Wind = 0.7f
            }
        },
        // The mountains, under the lights of the north.
        new Scene
        {
            Road = Rgb(0x1E3656), Light = Rgb(0x8FF2FF), Air = Color.white, Drift = DriftKind.Flake, Motes = 30f, Aurora = 1f,
            Mood = new ForestMood
            {
                Sun = Rgb(0xBFD4FF), SunPower = 0.95f, SunPitch = 38f, SunYaw = -32f, AmbientSky = Rgb(0x5D7CB4), AmbientSide = Rgb(0x4E6C9C), AmbientGround = Rgb(0x3C5478),
                Top = Rgb(0x050C24), Middle = Rgb(0x0F2A52), Horizon = Rgb(0x3E7F9E), Cloud = Rgb(0x1E3E66), Clouds = 0.2f, Stars = 1f, SunSize = 0.02f,
                Fog = Rgb(0x3A6E94), FogStart = 24f, FogLength = 104f, FogMost = 0.86f, SunFog = Rgb(0x3A6E94), FarHills = Rgb(0x3E7F9E), NearHills = Rgb(0x3A6E94), Night = 1f, Wind = 0.7f
            }
        },
        // The guayacanes, at noon: a few days in the year in which a whole dry forest turns yellow.
        new Scene
        {
            Road = Rgb(0x5A4A28), Light = Rgb(0xFFE14D), Air = Rgb(0xFFD63C), Drift = DriftKind.Petal, Motes = 24f,
            Mood = new ForestMood
            {
                Sun = Rgb(0xFFF2D0), SunPower = 1.45f, SunPitch = 46f, SunYaw = 32f, AmbientSky = Rgb(0xA6C0DE), AmbientSide = Rgb(0xC8B88C), AmbientGround = Rgb(0x8A7442),
                Top = Rgb(0x2F7FD6), Middle = Rgb(0x8CC6F0), Horizon = Rgb(0xE8F0E4), Cloud = Color.white, Clouds = 0.9f, Halo = 0.3f, SunSize = 0.02f,
                Fog = Rgb(0xDCE6D2), FogStart = 30f, FogLength = 120f, FogMost = 0.8f, SunFog = Rgb(0xFFF0C8), SunFogAmount = 0.3f, FarHills = Rgb(0xBCD6D8), NearHills = Rgb(0xDCE6D2), Night = 0.1f, Wind = 1f
            }
        },
        // The canyon, when the rocks keep the last light.
        new Scene
        {
            Road = Rgb(0x5A2438), Light = Rgb(0xFF9A5A), Air = Rgb(0xFFB878), Drift = DriftKind.Light, Motes = 10f,
            Mood = new ForestMood
            {
                Sun = Rgb(0xFF9A58), SunPower = 1.5f, SunPitch = 22f, SunYaw = 48f, AmbientSky = Rgb(0x9A78B0), AmbientSide = Rgb(0xB0685C), AmbientGround = Rgb(0x7A4038),
                Top = Rgb(0x2A2A6E), Middle = Rgb(0xA8508C), Horizon = Rgb(0xFF8E5E), Cloud = Rgb(0xE86E7C), Clouds = 0.8f, Halo = 0.6f, Stars = 0.35f, SunSize = 0.03f,
                Fog = Rgb(0xD87A62), FogStart = 26f, FogLength = 112f, FogMost = 0.84f, SunFog = Rgb(0xFFA868), SunFogAmount = 0.4f, FarHills = Rgb(0xC0607A), NearHills = Rgb(0xD87A62), Night = 0.5f, Wind = 0.6f
            }
        },
        // Under the sea.
        new Scene
        {
            Road = Rgb(0x0E4458), Light = Rgb(0x6BFFE4), Air = Rgb(0xBFF8FF), Drift = DriftKind.Bubble, Motes = 18f,
            Mood = new ForestMood
            {
                Sun = Rgb(0xBFFFF2), SunPower = 1.05f, SunPitch = 66f, SunYaw = 20f, AmbientSky = Rgb(0x5FB6C8), AmbientSide = Rgb(0x3E8CA8), AmbientGround = Rgb(0x2A5E78),
                Top = Rgb(0x9CF4E8), Middle = Rgb(0x3EC0C8), Horizon = Rgb(0x1C88A8), Cloud = Rgb(0xD8FFF6), Clouds = 0.5f, Halo = 0.7f, SunSize = 0.001f,
                Fog = Rgb(0x1C88A8), FogStart = 14f, FogLength = 88f, FogMost = 0.9f, SunFog = Rgb(0x4CC8D0), SunFogAmount = 0.4f, FarHills = Rgb(0x1C88A8), NearHills = Rgb(0x1C88A8), Night = 0.9f, Wind = 1.4f
            }
        },
        // Among the stars.
        new Scene
        {
            Road = Rgb(0x2C1E66), Light = Rgb(0xFFD86B), Air = Rgb(0xFFE9A8), Drift = DriftKind.Light, Motes = 26f, Aurora = 0.45f,
            Mood = new ForestMood
            {
                Sun = Rgb(0xE8D0FF), SunPower = 1.05f, SunPitch = 36f, SunYaw = -36f, AmbientSky = Rgb(0x6E5CB8), AmbientSide = Rgb(0x84509C), AmbientGround = Rgb(0x4A3478),
                Top = Rgb(0x07041C), Middle = Rgb(0x2A1266), Horizon = Rgb(0xB0509E), Cloud = Rgb(0x6A3A9A), Clouds = 0.55f, Stars = 1f, SunSize = 0.02f,
                Fog = Rgb(0x6A3C98), FogStart = 26f, FogLength = 110f, FogMost = 0.84f, SunFog = Rgb(0x6A3C98), FarHills = Rgb(0xB0509E), NearHills = Rgb(0x6A3C98), Night = 1f, Wind = 0.5f
            }
        }
    };

    private static readonly int GlowId = Shader.PropertyToID("_GlowStrength"), AuroraId = Shader.PropertyToID("_Aurora");
    private static readonly int DeepId = Shader.PropertyToID("_Deep"), ShallowId = Shader.PropertyToID("_Shallow"), MirrorId = Shader.PropertyToID("_Mirror");

    private readonly Dictionary<string, Stack<Transform>> store = new Dictionary<string, Stack<Transform>>();
    private readonly List<Piece> laid = new List<Piece>(48);
    private readonly Stack<Piece> spare = new Stack<Piece>(48);
    private readonly Queue<string> wanted = new Queue<string>();
    private readonly Transform[] silhouettes = new Transform[PianoRoute.Places];
    private Camera view;
    private Transform root;
    private Light sun;
    private Material sky, paint, water;
    private SurvivalParticles air;
    private BerneoxTheme theme;
    private PianoGame game;
    private PianoBoard board;
    private PianoLens lens;
    private PianoLand land;
    private PianoGround ground;
    private PlanarMirror mirror;
    private float reflects;
    /// <summary>The next stretch of road that gets its pieces, and the next one that gets its ground.</summary>
    private int stretch, strip;
    /// <summary>Metres to the best mark of the song, or less than nothing.</summary>
    private float record;
    /// <summary>With reduced motion, the landscape in which the camera stands and how far the haze has gone that hides the change.</summary>
    private int stood;
    private float passing = 1f;
    private float place, wind, flash, intro, nextMote;
    private bool still;
    private float beat = 2f;

    static PianoWorld()
    {
        for (int i = 0; i < PianoRoute.Places; i++)
        {
            string name = "Road_" + (PianoPlace)i;
            Sides[i] = (PianoPlace)i == PianoPlace.Bridge ? new[] { name + "_A", name + "_B" } : new[] { name + "_A", name + "_B", name + "_C" };
            Overs[i] = name + "_Over";
            Fars[i] = name + "_Far";
            Betweens[i] = name + (PianoPlace)((i + 1) % PianoRoute.Places);
        }
    }

    /// <summary>It is built hidden, and brings the first landscape little by little while something else is seen.</summary>
    public static PianoWorld Create(Camera view, BerneoxTheme theme)
    {
        PianoWorld world = new GameObject("Piano World").AddComponent<PianoWorld>();
        world.view = view;
        world.theme = theme;
        world.Prepare();
        return world;
    }

    private void Prepare()
    {
        still = BerneoxPreferences.ReducedMotion;
        lens = new PianoLens((double)Screen.width / Screen.height);
        root = new GameObject("Landscape").transform;
        root.SetParent(transform, false);
        sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        sun.transform.SetParent(root, false);
        sun.type = LightType.Directional;
        sun.shadows = PictureLook.Shadows;
        sun.shadowStrength = 0.6f;
        air = root.gameObject.AddComponent<SurvivalParticles>();
        Material painted = BerneoxModels.GetMaterial("Road"), dome = BerneoxModels.GetMaterial("Sky"), sea = BerneoxModels.GetMaterial("Water");
        // Copies, because their light and their colours change while the game goes on.
        if (painted != null) paint = new Material(painted);
        if (dome != null) sky = new Material(dome);
        if (sea != null)
        {
            water = new Material(sea);
            if (water.HasProperty(DeepId))
            {
                water.SetColor(DeepId, Rgb(0x2A4C7A));
                water.SetColor(ShallowId, Rgb(0x6C5C96));
                water.SetFloat(MirrorId, 0.8f);
            }
        }
        ground = new PianoGround(root, BerneoxModels.GetMaterial("Land"), water, (float)lens.HalfRoad);
        mirror = PlanarMirror.Create(root, StreetLevel, () => reflects);
        view.fieldOfView = (float)PianoLens.Angle;
        view.nearClipPlane = 0.5f;
        view.farClipPlane = 190f;
        view.transform.rotation = Quaternion.Euler((float)PianoLens.Pitch, 0f, 0f);
        Warm(0);
        root.gameObject.SetActive(false);
    }

    /// <summary>Asks for the pieces of a landscape before it is reached, one every few frames, so that none of them is noticed.</summary>
    private void Warm(int number)
    {
        int at = (int)PianoRoute.PlaceOf(number);
        wanted.Enqueue(Fars[at]);
        wanted.Enqueue(Betweens[at]);
        for (int copy = 0; copy < 12 / Sides[at].Length; copy++)
        {
            foreach (string side in Sides[at]) wanted.Enqueue(side);
            if (copy < 3) wanted.Enqueue(Overs[at]);
            if (copy < 2) wanted.Enqueue(Betweens[at]);
        }
    }

    /// <param name="best">Metres of the best mark of the song, where a line of pennants hangs, or 0.</param>
    public void Begin(PianoGame played, PianoBoard keys, int best)
    {
        game = played;
        board = keys;
        land = new PianoLand(game.Route);
        record = best > 0 ? best : -1f;
        beat = game.Song.Bar % 2 == 0 ? game.Song.Bar * 0.5f : game.Song.Bar;
        while (beat > 4f) beat *= 0.5f;
        for (int i = laid.Count - 1; i >= 0; i--) GiveBack(i);
        ground.Begin(land);
        stood = 0;
        // The city is also at the back of whoever has not started yet.
        stretch = strip = -3;
        passing = 1f;
        intro = still ? 1f : 0f;
        flash = 0f;
        place = board.Place;
        root.gameObject.SetActive(true);
        view.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        if (sky != null) RenderSettings.skybox = sky;
        Show();
    }

    /// <summary>The pages without a game have their own background.</summary>
    public void Hide()
    {
        if (!root.gameObject.activeSelf) return;
        root.gameObject.SetActive(false);
        game = null;
        board = null;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = theme.Background;
        RenderSettings.fog = false;
        ForestMood.Clear();
        PictureLook.ShowWaves(0f);
        PictureLook.ShowMirror(0f);
    }

    /// <summary>A key well touched: the windows and the lanterns shine a little more.</summary>
    public void Pulse(float strength) => flash = Mathf.Max(flash, still ? 0f : strength);

    public void Arrive(int number) => Warm(number + 1);

    private void Update()
    {
        if (wanted.Count == 0 || Time.frameCount % WarmFrames != 0) return;
        string model = wanted.Dequeue();
        if (Shelf(model).Count < 4) Shelf(model).Push(Bring(model));
    }

    private void LateUpdate()
    {
        if (game == null) return;
        if (board != null) place = board.Place;
        float delta = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        intro = Mathf.MoveTowards(intro, 1f, delta / IntroSeconds);
        flash = Mathf.MoveTowards(flash, 0f, delta * 2.4f);
        if (still) Stand(delta);
        Show();
        if (!still && Time.time >= nextMote) Float();
    }

    /// <summary>With reduced motion the camera does not travel: it waits in the middle of each landscape, and a haze hides the change.</summary>
    private void Stand(float delta)
    {
        int now = game.Landscape;
        if (passing >= 1f && now != stood) passing = 0f;
        if (passing >= 1f) return;
        float before = passing;
        passing = Mathf.MoveTowards(passing, 1f, delta / FadeSeconds);
        if (before >= 0.5f || passing < 0.5f) return;
        for (int i = laid.Count - 1; i >= 0; i--) GiveBack(i);
        ground.Clear();
        stood = now;
        stretch = strip = Mathf.FloorToInt((Standing() - Behind) / Long);
    }

    /// <summary>Where the camera stands with reduced motion: once everything of the landscape before is over.</summary>
    private float Standing() => stood == 0 ? Behind + 2f : (float)(land.StartOf(stood) + land.EdgeOf(stood)) + Behind;

    private void Show()
    {
        float line = still ? Standing() : place * KeyMetres;
        view.transform.position = new Vector3(0f, (float)PianoLens.Height, line - (float)PianoLens.Back);
        while (stretch * Long < line + Ahead) LayNext();
        // One a frame is enough at any speed, but for the first ones.
        for (bool first = true; strip * Long < line + GroundAhead && (first || strip * Long < line + Ahead); first = false) ground.Lay(strip++);
        for (int i = laid.Count - 1; i >= 0; i--)
            if (laid[i].End < line - Behind) GiveBack(i);
        ground.Leave(line - Behind);
        Move(line);
        PianoSpot spot = land.At(line);
        Paint(spot, line, still && passing < 1f ? 1f - Mathf.Abs(passing * 2f - 1f) : 0f);
        PlaceFars(spot.From, line);
        Reflect(spot);
    }

    // ---- The pieces ------------------------------------------------------------------------------

    private void LayNext()
    {
        float near = stretch * Long, middle = near + Long * 0.5f, end = near + Long, half = (float)lens.HalfRoad;
        PianoSpot spot = land.At(middle);
        float level = (float)PianoLand.GroundAt(spot);
        int turn = Mathf.Abs(stretch);
        PianoPiece left = default;
        for (int side = 0; side < 2; side++)
        {
            PianoPiece piece = land.PieceAt(stretch, side);
            if (side == 0) left = piece;
            string model = piece.IsBetween ? Betweens[(int)piece.Place] : Sides[(int)piece.Place][piece.Kind];
            // What has roots goes down with the ground. A bridge, the clouds and the roofs over them stay by the road.
            bool stands = piece.Place != PianoPlace.Stars && (piece.Place != PianoPlace.Bridge || piece.IsBetween);
            Lay(model, new Vector3((side == 0 ? -1f : 1f) * (half + 0.3f), stands ? level : 0f, middle), side == 0 ? 90f : -90f, new Vector3(piece.IsFlipped ? -1f : 1f, (float)piece.Height, 1f), end, true);
        }
        PianoPlace where = left.Place;
        bool whole = !left.IsBetween && (!spot.IsBetween || where == PianoPlace.Bridge || Mathf.Abs((float)spot.Share - 0.5f) > 0.36f);
        if (whole && (where == PianoPlace.City ? turn % 2 == 1 : where == PianoPlace.Bridge ? turn % 2 == 0 : turn % 3 == 1)) Lay(Overs[(int)where], new Vector3(0f, 0f, middle), -90f, new Vector3(1f, 1f, half / 3f), end, true);
        if (record >= near && record < end) Lay("Road_Record", new Vector3(0f, 0f, record), -90f, new Vector3(1f, 1f, half / 3f), end, true);
        Wander(where, turn, middle, end, half, (float)PianoLand.SeaAt(spot), level);
        stretch++;
    }

    /// <summary>What sails, flies or swims by the road.</summary>
    private void Wander(PianoPlace where, int turn, float middle, float end, float half, float sea, float level)
    {
        float side = turn % 2 == 0 ? 1f : -1f, away = turn * 7 % 5;
        string model = null;
        Vector3 at = Vector3.zero;
        float bob = 0.5f, size = 1f;
        if (where == PianoPlace.Bridge && level < sea - 2f) { model = "Road_Boat"; at = new Vector3(side * (half + 9f + away * 3f), sea, middle); bob = 0.2f; size = 1.3f; }
        else if ((where == PianoPlace.Desert || where == PianoPlace.Bloom) && turn % 2 == 1) { model = "Road_Balloon"; at = new Vector3((turn % 4 == 1 ? 1f : -1f) * (half + 5f + away * 1.6f), 6f + away, middle); bob = 0.9f; }
        else if (sea > 9.5f) { model = turn % 3 == 2 ? "Road_Jelly" : "Road_Fish"; at = new Vector3(side * (half + 2f + away * 0.8f), 3.4f + away * 0.9f, middle); size = 1.3f; }
        if (model == null) return;
        Piece piece = Lay(model, at, side * -90f, Vector3.one * size, end, false);
        piece.Bob = bob;
        piece.Phase = turn * 1.7f;
    }

    private Piece Lay(string model, Vector3 at, float yaw, Vector3 size, float end, bool dances)
    {
        Stack<Transform> shelf = Shelf(model);
        Transform body = shelf.Count > 0 ? shelf.Pop() : Bring(model);
        Piece piece = spare.Count > 0 ? spare.Pop() : new Piece();
        piece.Body = body;
        piece.Model = model;
        piece.Place = at;
        piece.Size = size;
        piece.End = end;
        piece.Bob = piece.Phase = 0f;
        piece.Dances = dances;
        body.gameObject.SetActive(true);
        body.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        laid.Add(piece);
        return piece;
    }

    private void GiveBack(int index)
    {
        Piece piece = laid[index];
        piece.Body.gameObject.SetActive(false);
        Shelf(piece.Model).Push(piece.Body);
        piece.Body = null;
        spare.Push(piece);
        laid[index] = laid[laid.Count - 1];
        laid.RemoveAt(laid.Count - 1);
    }

    private Stack<Transform> Shelf(string model)
    {
        if (!store.TryGetValue(model, out Stack<Transform> shelf)) store[model] = shelf = new Stack<Transform>();
        return shelf;
    }

    private Transform Bring(string model)
    {
        if (BerneoxModels.TrySpawn(model, root, out GameObject body))
        {
            // Only what stands near the road is worth a shadow.
            bool flat = model.EndsWith("_Far", System.StringComparison.Ordinal);
            foreach (Renderer part in body.GetComponentsInChildren<Renderer>(true))
            {
                if (paint != null) part.sharedMaterial = paint;
                if (flat) part.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        // Without its model the road is complete all the same.
        else body = new GameObject(model);
        body.transform.SetParent(root, false);
        body.SetActive(false);
        return body.transform;
    }

    /// <summary>The pieces come up out of the ground as those of a book that opens, and then dance a little with the music.</summary>
    private void Move(float line)
    {
        float reach = Mathf.Lerp(0f, Ahead + Rising, intro * intro * (3f - 2f * intro)), time = Time.time;
        float step = Mathf.Repeat(place, beat) / beat, strong = still ? 0f : (1f - step) * (1f - step) * (board != null ? 0.022f + 0.04f * board.Heat : 0f);
        for (int i = 0; i < laid.Count; i++)
        {
            Piece piece = laid[i];
            float up = still ? 1f : Mathf.Clamp01((reach - (piece.Place.z - line)) / Rising);
            Vector3 size = piece.Size;
            if (piece.Dances) size.y *= Mathf.Max(0.001f, Spring(up) + strong);
            piece.Body.localScale = size;
            if (piece.Bob <= 0f) continue;
            float drift = still ? 0f : time;
            piece.Body.localPosition = piece.Place + new Vector3(Mathf.Sin(drift * 0.5f + piece.Phase) * piece.Bob * 1.5f, Mathf.Sin(drift * 1.1f + piece.Phase) * piece.Bob - (1f - up) * 9f, 0f);
        }
    }

    /// <summary>Gets a little past its height and comes back.</summary>
    private static float Spring(float t)
    {
        t -= 1f;
        return 1f + t * t * (2.4f * t + 1.4f);
    }

    /// <summary>
    /// What closes the view. The next silhouette is small and pale on the horizon long before its landscape begins, and comes
    /// nearer as the road goes on; the one that is over sinks while the other one grows in front of it.
    /// </summary>
    private void PlaceFars(int here, float line)
    {
        for (int i = 0; i < silhouettes.Length; i++)
        {
            int number = here - 1;
            while ((int)PianoRoute.PlaceOf(number) != i || number < 0) number++;
            float near = 0f, sunk = 1f;
            if (number <= here + 1)
            {
                float start = (float)land.StartOf(number), edge = number > 0 ? (float)land.EdgeOf(number) : 1f, end = (float)land.StartOf(number + 1), last = (float)land.EdgeOf(number + 1);
                float from = number == 0 ? -1000f : start + edge * 0.4f - Mathf.Max(edge * 0.9f, Announced[i] * (start - (float)land.StartOf(number - 1)));
                near = Mathf.InverseLerp(from, number == 0 ? -900f : start + edge, line);
                sunk = Mathf.InverseLerp(end - last - 0.35f * (end - start), end + last * 0.35f, line);
            }
            bool seen = near > 0f && sunk < 1f;
            if (!seen)
            {
                if (silhouettes[i] != null && silhouettes[i].gameObject.activeSelf) silhouettes[i].gameObject.SetActive(false);
                continue;
            }
            if (silhouettes[i] == null)
            {
                Stack<Transform> shelf = Shelf(Fars[i]);
                silhouettes[i] = shelf.Count > 0 ? shelf.Pop() : Bring(Fars[i]);
            }
            Transform far = silhouettes[i];
            if (!far.gameObject.activeSelf) far.gameObject.SetActive(true);
            // It comes out from behind the line of the horizon, never out of nothing.
            float rise = Mathf.Max(1f - intro, 1f - Mathf.SmoothStep(0f, 1f, near * 2.6f)), down = Mathf.SmoothStep(0f, 1f, sunk);
            far.SetPositionAndRotation(new Vector3(0f, -FarDepth * Mathf.Max(rise * rise, down) - 0.5f, line + Mathf.Lerp(FarFirst, FarAway, Mathf.SmoothStep(0f, 1f, near))), Quaternion.Euler(0f, 180f, 0f));
        }
    }

    /// <summary>The wet street and the sea under the bridge give back the lights. They are never near each other, so one mirror is enough.</summary>
    private void Reflect(in PianoSpot spot)
    {
        float city = WeightOf(spot, PianoPlace.City), sea = Mathf.InverseLerp(-1f, SeaLevel - 1.5f, (float)PianoLand.GroundAt(spot)) * WeightOf(spot, PianoPlace.Bridge);
        float wants = Mathf.Max(city, sea), level = city >= sea ? StreetLevel : SeaLevel;
        if (mirror.IsHidden) mirror.Height = level;
        reflects = Mathf.Abs(mirror.Height - level) < 0.01f ? Mathf.Clamp01(wants * 2f) : 0f;
        PictureLook.ShowWaves(Mathf.Clamp01(((float)PianoLand.SeaAt(spot) + 1f) / 10f));
    }

    private static float WeightOf(in PianoSpot spot, PianoPlace place) => (spot.Left == place ? 1f - (float)spot.Share : 0f) + (spot.IsBetween && spot.Right == place ? (float)spot.Share : 0f);

    // ---- The light -------------------------------------------------------------------------------

    /// <param name="veil">How much of everything the haze hides.</param>
    private void Paint(in PianoSpot spot, float line, float veil)
    {
        ref readonly Scene a = ref Scenes[(int)spot.Left];
        ref readonly Scene b = ref Scenes[(int)spot.Right];
        float share = Mathf.SmoothStep(0f, 1f, (float)spot.Share);
        ForestMood mood = ForestMood.Blend(a.Mood, b.Mood, share);
        float heat = board != null ? board.Heat : 0f;
        if (heat > 0f)
        {
            // On fire the sky warms up too, whatever its colour was.
            Color warm = BerneoxPalette.Ember;
            mood.Horizon = Color.Lerp(mood.Horizon, BerneoxPalette.Lantern, 0.4f * heat);
            mood.Middle = Color.Lerp(mood.Middle, warm, 0.34f * heat);
            mood.Fog = Color.Lerp(mood.Fog, warm, 0.24f * heat);
            mood.NearHills = Color.Lerp(mood.NearHills, warm, 0.24f * heat);
            mood.SunPower *= 1f + 0.2f * heat;
        }
        if (veil > 0f)
        {
            mood.FogStart = Mathf.Lerp(mood.FogStart, 0f, veil);
            mood.FogLength = Mathf.Lerp(mood.FogLength, 3f, veil);
            mood.FogMost = Mathf.Lerp(mood.FogMost, 1f, veil);
        }
        Quaternion angles = Quaternion.Euler(mood.SunPitch, mood.SunYaw, 0f);
        mood.Light(sun, mood.SunPower, mood.Sun, angles, Vector3.up * 50f);
        wind = mood.Blow(wind);
        if (sky != null)
        {
            mood.Paint(sky, mood.SunPower, mood.Sun);
            if (sky.HasProperty(AuroraId)) sky.SetFloat(AuroraId, Mathf.Lerp(a.Aurora, b.Aurora, share));
        }
        else view.backgroundColor = mood.Horizon;
        if (paint != null && paint.HasProperty(GlowId)) paint.SetFloat(GlowId, Glow * (1f + 0.35f * flash + 0.5f * heat));
        if (board == null) return;

        // The haze is warmer towards the sun, for the road as for the rest.
        float towards = Mathf.Max(0f, Vector3.Dot(view.transform.forward, angles * Vector3.back));
        // The road is of the colour of each metre: what comes is already seen ahead.
        int next = spot.IsBetween ? spot.To : spot.From + 1;
        ref readonly Scene here = ref Scenes[(int)PianoRoute.PlaceOf(next - 1)];
        ref readonly Scene then = ref Scenes[(int)PianoRoute.PlaceOf(next)];
        float joint = (float)land.StartOf(next) - line, edge = (float)land.EdgeOf(next);
        // The theme has the last word: the keys were chosen to be read over it.
        float strong = BerneoxPreferences.DarkTheme ? 0.62f : 0.16f;
        board.Land = new PianoBoard.Ground
        {
            Road = Color.Lerp(theme.Background, here.Road, strong), NextRoad = Color.Lerp(theme.Background, then.Road, strong), Light = here.Light, NextLight = then.Light,
            NextFrom = (joint - edge) / KeyMetres, NextTo = (joint + edge) / KeyMetres,
            Haze = Color.Lerp(mood.Fog, mood.SunFog, towards * towards * towards * mood.SunFogAmount), HazeStart = mood.FogStart, HazeLength = mood.FogLength, HazeMost = mood.FogMost
        };
    }

    /// <summary>Snow, petals, bubbles or sparks, in the part of the air that the camera is about to cross.</summary>
    private void Float()
    {
        PianoSpot spot = land.At(place * KeyMetres);
        // Between two landscapes the air has something of both.
        ref readonly Scene scene = ref Scenes[(int)(Random.value < spot.Share ? spot.Right : spot.Left)];
        nextMote = Time.time + 1f / (scene.Motes * (1f + (board != null ? board.Heat : 0f)));
        float along = Random.Range(12f, 44f), up = Random.Range(0.6f, 9.5f);
        Vector3 at = view.transform.position + new Vector3(Random.Range(-1f, 1f) * (3f + along * 0.3f), 0f, along);
        at.y = up;
        Vector3 speed = scene.Drift == DriftKind.Flake || scene.Drift == DriftKind.Petal ? new Vector3(Random.Range(0.2f, 1.1f), Random.Range(-1.6f, -0.8f), Random.Range(-0.5f, 0.3f))
            : scene.Drift == DriftKind.Bubble ? new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.9f, 1.8f), 0f) : new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.1f, 0.6f), Random.Range(-0.4f, 0.4f));
        air.Drift(at, speed, 3.4f, scene.Drift == DriftKind.Bubble ? Random.Range(0.09f, 0.24f) : scene.Drift == DriftKind.Petal ? 0.12f : 0.07f, scene.Air, scene.Drift);
    }

    private void OnDestroy()
    {
        ForestMood.Clear();
        RenderSettings.fog = false;
        if (sky != null) Destroy(sky);
        if (paint != null) Destroy(paint);
        if (water != null) Destroy(water);
        ground?.Destroy();
        PictureLook.ShowWaves(0f);
    }

    private static Color Rgb(int value) => BerneoxPalette.Hex(value);
}
