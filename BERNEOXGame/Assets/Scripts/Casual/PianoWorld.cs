using System.Collections.Generic;
using Berneox.Piano;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The landscapes that the road of the piano crosses. The camera runs along the road at the pace of the music, and the
/// pieces of each side are taken from a store, laid ahead and given back once they are behind. Where everything stands
/// depends only on the place of the music, so a slip or a pause cannot leave the road and the keys out of step.
/// </summary>
[DefaultExecutionOrder(40)]
public sealed class PianoWorld : MonoBehaviour
{
    private const float KeyMetres = (float)PianoLens.KeyMetres;
    /// <summary>Metres of a piece, how far ahead of the line they are laid and how far behind they are given back.</summary>
    private const float Long = 18f, Ahead = 88f, Behind = 9f;
    /// <summary>A piece comes up in these metres, and the silhouette at the end of the view is always this far.</summary>
    private const float Rising = 20f, FarAway = 82f, FarDepth = 34f;
    /// <summary>Metres before and after a gate in which one landscape turns into the next.</summary>
    private const float Before = 8f, After = 18f;
    private const float SeaLevel = -5f, FloorLevel = -0.5f;
    private const float IntroSeconds = 1.5f, FadeSeconds = 1.3f;
    private const float Glow = 2.2f;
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
    private static readonly string[] Overs = new string[PianoRoute.Places], Fars = new string[PianoRoute.Places], Floors = new string[PianoRoute.Places];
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
    /// <summary>The next piece to be laid: its landscape and its number in it.</summary>
    private int landscape, part;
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
            Floors[i] = name + "_Floor";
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
        view.fieldOfView = (float)PianoLens.Angle;
        view.nearClipPlane = 0.5f;
        view.farClipPlane = 160f;
        view.transform.rotation = Quaternion.Euler((float)PianoLens.Pitch, 0f, 0f);
        Warm(0);
        root.gameObject.SetActive(false);
    }

    /// <summary>Asks for the pieces of a landscape before it is reached, one every few frames, so that none of them is noticed.</summary>
    private void Warm(int number)
    {
        int at = (int)PianoRoute.PlaceOf(number);
        wanted.Enqueue(Fars[at]);
        wanted.Enqueue(Floors[at]);
        for (int copy = 0; copy < 12 / Sides[at].Length; copy++)
        {
            foreach (string side in Sides[at]) wanted.Enqueue(side);
            if (copy < 3) wanted.Enqueue(Overs[at]);
        }
    }

    public void Begin(PianoGame played, PianoBoard keys)
    {
        game = played;
        board = keys;
        beat = game.Song.Bar % 2 == 0 ? game.Song.Bar * 0.5f : game.Song.Bar;
        while (beat > 4f) beat *= 0.5f;
        for (int i = laid.Count - 1; i >= 0; i--) GiveBack(i);
        landscape = stood = 0;
        // The city is also at the back of whoever has not started yet.
        part = -3;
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

    private float StartOf(int number) => (float)game.Route.StartOf(number) * KeyMetres;

    /// <summary>With reduced motion the camera does not travel: it waits inside each landscape, and a haze hides the change.</summary>
    private void Stand(float delta)
    {
        int now = game.Landscape;
        if (passing >= 1f && now != stood) passing = 0f;
        if (passing >= 1f) return;
        float before = passing;
        passing = Mathf.MoveTowards(passing, 1f, delta / FadeSeconds);
        if (before >= 0.5f || passing < 0.5f) return;
        for (int i = laid.Count - 1; i >= 0; i--) GiveBack(i);
        stood = landscape = now;
        part = 0;
    }

    private void Show()
    {
        float line = still ? StartOf(stood) + Behind + 2f : place * KeyMetres;
        view.transform.position = new Vector3(0f, (float)PianoLens.Height, line - (float)PianoLens.Back);
        while (Next() < line + Ahead) LayNext();
        for (int i = laid.Count - 1; i >= 0; i--)
            if (laid[i].End < line - Behind) GiveBack(i);
        Move(line);

        int here = still ? stood : game.Route.IndexAt(place), from = here, to = here;
        float start = StartOf(here), end = StartOf(here + 1), share = 0f;
        if (still)
        {
            // Half of the way before the change, and the other half after it.
            if (passing < 1f) { from = passing < 0.5f ? here : Mathf.Max(0, here - 1); to = passing < 0.5f ? game.Landscape : here; share = passing; }
        }
        else if (here > 0 && line < start + After) { from = here - 1; share = (line - start + Before) / (Before + After); }
        else if (line > end - Before) { to = here + 1; share = (line - end + Before) / (Before + After); }
        share = Mathf.SmoothStep(0f, 1f, share);
        Paint(from, to, share, still && passing < 1f ? 1f - Mathf.Abs(passing * 2f - 1f) : 0f);
        PlaceFar(from, to, share, line);
    }

    // ---- The pieces ------------------------------------------------------------------------------

    /// <summary>Whole pieces in each landscape, a little longer or shorter than they were made, so that the next one begins with its bar.</summary>
    private float Step(int number, out float from)
    {
        from = StartOf(number);
        float all = StartOf(number + 1) - from;
        return all / Mathf.Max(1, Mathf.RoundToInt(all / Long));
    }

    private float Next()
    {
        float step = Step(landscape, out float from);
        return from + step * part;
    }

    private void LayNext()
    {
        float step = Step(landscape, out float from), near = from + step * part, middle = near + step * 0.5f, half = (float)lens.HalfRoad, longer = step / Long;
        PianoPlace where = PianoRoute.PlaceOf(landscape);
        int at = (int)where, turn = Mathf.Abs(part);
        bool bridge = where == PianoPlace.Bridge;
        for (int side = 0; side < 2; side++)
        {
            // Turned round every now and then: three pieces look like six.
            int kind = bridge ? turn % 2 : (turn + side * 2 + landscape) % Sides[at].Length;
            bool flipped = !bridge && (turn * 5 + side * 3 + landscape) % 4 > 1;
            Lay(Sides[at][kind], new Vector3((side == 0 ? -1f : 1f) * (half + 0.3f), 0f, middle), side == 0 ? 90f : -90f, new Vector3(flipped ? -longer : longer, 1f, 1f), near + step, true);
        }
        if (where == PianoPlace.City ? turn % 2 == 1 : bridge ? turn % 2 == 0 : turn % 3 == 1) Lay(Overs[at], new Vector3(0f, 0f, middle), -90f, new Vector3(1f, 1f, half / 3f), near + step, true);
        if (part == 0 && landscape > 0) Lay("Road_Gate", new Vector3(0f, 0f, near), -90f, new Vector3(1f, 1f, half / 3f), near + 1f, true);
        if (bridge) Lay("Sea", new Vector3(0f, SeaLevel, middle), 0f, new Vector3(1f, 1f, step), near + step, false);
        else if (where != PianoPlace.Stars) Lay(Floors[at], new Vector3(0f, FloorLevel, middle), 0f, new Vector3(360f, 1f, step), near + step, false);
        Wander(where, turn, middle, near + step, half);

        part++;
        if (Next() < StartOf(landscape + 1) - 0.5f) return;
        landscape++;
        part = 0;
    }

    /// <summary>What sails, flies or swims by the road.</summary>
    private void Wander(PianoPlace where, int turn, float middle, float end, float half)
    {
        float side = turn % 2 == 0 ? 1f : -1f, away = turn * 7 % 5;
        string model = null;
        Vector3 at = Vector3.zero;
        float bob = 0.5f, size = 1f;
        if (where == PianoPlace.Bridge) { model = "Road_Boat"; at = new Vector3(side * (half + 9f + away * 3f), SeaLevel, middle); bob = 0.2f; size = 1.3f; }
        else if ((where == PianoPlace.Desert || where == PianoPlace.Bloom) && turn % 2 == 1) { model = "Road_Balloon"; at = new Vector3((turn % 4 == 1 ? 1f : -1f) * (half + 5f + away * 1.6f), 6f + away, middle); bob = 0.9f; }
        else if (where == PianoPlace.Reef) { model = turn % 3 == 2 ? "Road_Jelly" : "Road_Fish"; at = new Vector3(side * (half + 2f + away * 0.8f), 3.4f + away * 1.2f, middle); size = 1.3f; }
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
        GameObject body;
        if (model == "Sea") body = MakeSea();
        else if (BerneoxModels.TrySpawn(model, root, out body))
        {
            // Only what stands near the road is worth a shadow.
            bool flat = model.EndsWith("_Floor", System.StringComparison.Ordinal) || model.EndsWith("_Far", System.StringComparison.Ordinal);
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

    private GameObject MakeSea()
    {
        const float half = 180f;
        // Lighter beside the bridge, and deep farther out.
        var points = new[] { new Vector3(-half, 0f, -0.5f), new Vector3(-half, 0f, 0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, -0.5f), new Vector3(half, 0f, 0.5f), new Vector3(half, 0f, -0.5f) };
        Color deep = new Color(0f, 0f, 0f, 1f), near = new Color(0.55f, 0.55f, 0.55f, 1f);
        Mesh mesh = new Mesh
        {
            name = "Sea", vertices = points, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up },
            colors = new[] { deep, deep, near, near, deep, deep }, triangles = new[] { 0, 1, 2, 0, 2, 3, 3, 2, 4, 3, 4, 5 }
        };
        mesh.RecalculateBounds();
        GameObject sea = new GameObject("Sea", typeof(MeshFilter), typeof(MeshRenderer));
        sea.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer surface = sea.GetComponent<MeshRenderer>();
        surface.sharedMaterial = water;
        surface.shadowCastingMode = ShadowCastingMode.Off;
        return sea;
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

    /// <summary>One silhouette sinks behind the horizon and the next one comes up in its place.</summary>
    private void PlaceFar(int from, int to, float share, float line)
    {
        int old = (int)PianoRoute.PlaceOf(from), young = (int)PianoRoute.PlaceOf(to), seen = share < 0.5f ? old : young;
        for (int i = 0; i < silhouettes.Length; i++)
            if (i != seen && silhouettes[i] != null && silhouettes[i].gameObject.activeSelf) silhouettes[i].gameObject.SetActive(false);
        if (silhouettes[seen] == null)
        {
            Stack<Transform> shelf = Shelf(Fars[seen]);
            silhouettes[seen] = shelf.Count > 0 ? shelf.Pop() : Bring(Fars[seen]);
        }
        Transform far = silhouettes[seen];
        if (!far.gameObject.activeSelf) far.gameObject.SetActive(true);
        float down = still || old == young ? 0f : 1f - Mathf.Abs(share * 2f - 1f), rise = Mathf.Max(down, 1f - intro);
        far.SetPositionAndRotation(new Vector3(0f, -FarDepth * rise * rise - 0.5f, line + FarAway), Quaternion.Euler(0f, 180f, 0f));
    }

    // ---- The light -------------------------------------------------------------------------------

    /// <param name="veil">How much of everything the haze hides.</param>
    private void Paint(int from, int to, float share, float veil)
    {
        ref readonly Scene a = ref Scenes[(int)PianoRoute.PlaceOf(from)];
        ref readonly Scene b = ref Scenes[(int)PianoRoute.PlaceOf(to)];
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
        Color road = Color.Lerp(a.Road, b.Road, share);
        board.Land = new PianoBoard.Ground
        {
            // The theme has the last word: the keys were chosen to be read over it.
            Road = Color.Lerp(theme.Background, road, BerneoxPreferences.DarkTheme ? 0.62f : 0.16f), Light = Color.Lerp(a.Light, b.Light, share),
            Haze = Color.Lerp(mood.Fog, mood.SunFog, towards * towards * towards * mood.SunFogAmount), HazeStart = mood.FogStart, HazeLength = mood.FogLength, HazeMost = mood.FogMost
        };
    }

    /// <summary>Snow, petals, bubbles or sparks, in the part of the air that the camera is about to cross.</summary>
    private void Float()
    {
        ref readonly Scene scene = ref Scenes[(int)PianoRoute.PlaceOf(game.Route.IndexAt(place))];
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
    }

    private static Color Rgb(int value) => BerneoxPalette.Hex(value);
}
