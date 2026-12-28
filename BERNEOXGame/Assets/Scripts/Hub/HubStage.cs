using System.Collections.Generic;
using Berneox.Pass;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The clearing where every game lives, around the same campfire. The camera sits by the fire and
/// turns towards the corner of the selected game. In the dark theme it is night; in the light one, dawn.
/// </summary>
public sealed class HubStage : MonoBehaviour
{
    private const float CornerDistance = 8.4f;
    private const float FloorSize = 90f;
    private const int MapPixels = 128;
    private const float MapSize = 44f;
    /// <summary>Roughly the seconds that the view takes to get to another corner. It starts and ends slowly.</summary>
    private const float TravelSeconds = 0.34f;
    /// <summary>Tangent of half of the widest view, from which things start to look bent.</summary>
    private const float WidestView = 0.74f;
    private const float FirePower = 5.2f;
    private static readonly Color EmberLight = BerneoxPalette.Hex(0xFF9448);

    private static readonly ForestMood NightMood = new ForestMood
    {
        Sun = Rgb(0x8FA6DA), SunPower = 0.75f, SunPitch = 32f, SunYaw = -148f,
        AmbientSky = Rgb(0x333A56), AmbientSide = Rgb(0x2E2A34), AmbientGround = Rgb(0x1E1711),
        Top = Rgb(0x05060D), Middle = Rgb(0x141A2C), Horizon = Rgb(0x3B3A4A), Cloud = Rgb(0x252A3C), Clouds = 0.6f, Halo = 0.5f, SunSize = 0.04f, Stars = 0.9f,
        Fog = Rgb(0x1E1D27), FogStart = 8f, FogLength = 32f, FogMost = 0.97f, SunFog = Rgb(0x55608A), SunFogAmount = 0.6f,
        FarHills = Rgb(0x262838), NearHills = Rgb(0x1A1A24), Night = 1f, Wind = 0.8f
    };
    private static readonly ForestMood DawnMood = new ForestMood
    {
        Sun = Rgb(0xFFD2A0), SunPower = 1.15f, SunPitch = 24f, SunYaw = -52f,
        AmbientSky = Rgb(0xA9AEC4), AmbientSide = Rgb(0xB59E8C), AmbientGround = Rgb(0x6A5A44),
        Top = Rgb(0x8FA9CE), Middle = Rgb(0xDCCBC6), Horizon = Rgb(0xF6DDBA), Cloud = Rgb(0xFFF1DE), Clouds = 0.6f, Halo = 0.8f, SunSize = 0.03f,
        Fog = Rgb(0xE4D5BD), FogStart = 8f, FogLength = 34f, FogMost = 0.95f, SunFog = Rgb(0xFBE0B4), SunFogAmount = 0.9f,
        FarHills = Rgb(0xCDBFB4), NearHills = Rgb(0xA79C92), Night = 0.12f, Wind = 0.6f
    };

    private readonly Dictionary<string, Corner> corners = new Dictionary<string, Corner>();
    private Camera view;
    private Light sun;
    private Light fire;
    private CampfireFlames flames;
    private Transform survivor;
    private Material sky;
    private SurvivalParticles sparks;
    private ForestMood mood;
    private Corner current;
    private Vector3 eye;
    private Vector3 aim;
    private Vector3 eyeSpeed;
    private float yawSpeed, reachSpeed, heightSpeed;
    /// <summary>When the camera set off towards the chosen corner.</summary>
    private float shownAt;
    /// <summary>Degrees that the way into a game adds to the view.</summary>
    private float Widen { get; set; }
    private float Gust { get; set; }
    private float wind;
    private float nextFirefly;

    /// <summary>From 0, all dark, to 1. The opening lights the fire with it.</summary>
    public float FireLevel { get; set; } = 1f;
    /// <summary>How far a finger pulls the view towards another corner, from -1 to 1.</summary>
    public float Pull { get; set; }
    /// <summary>Edges of the part of the screen that the interface leaves clear: 1 is the top of the screen and -1 the bottom.</summary>
    public float ClearTop { get; set; } = 0.7f;
    public float ClearBottom { get; set; } = -0.3f;
    /// <summary>Behind a page that covers it all there is nothing to draw, and the battery notices.</summary>
    public bool IsHidden
    {
        get => view.cullingMask == 0;
        set
        {
            if (value == IsHidden) return;
            view.cullingMask = value ? 0 : ~0;
            view.clearFlags = sky != null && !value ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        }
    }
    /// <summary>From 0 to 1, how far the way into the chosen game has gone. Null while nobody is entering.</summary>
    public float? Entry { get; set; }
    /// <summary>How the chosen corner takes the player into its game.</summary>
    public float EntrySeconds => current.EntrySeconds;
    public Color EntryColor => current.EntryColor;
    public SceneCurtain.Opening EntryOpening => current.EntryOpening;
    public float EntryCover => current.Cover(Entry ?? 0f);
    public void BeginEntry() => current.Begin(this);
    /// <summary>Where the fire is on the screen, from 0 to 1: the light of the opening comes from there.</summary>
    public Vector2 FireOnScreen => view.WorldToViewportPoint(new Vector3(0f, 0.6f, 0f));

    /// <param name="work">Receives the pieces of the clearing, in order, so that it can be built while something else is seen.</param>
    public void Build(StepQueue work)
    {
        view = Camera.main;
        if (view == null)
        {
            GameObject lens = new GameObject("BERNEOX Hub Camera", typeof(Camera), typeof(AudioListener));
            lens.tag = "MainCamera";
            view = lens.GetComponent<Camera>();
        }
        view.orthographic = false;
        view.nearClipPlane = 0.1f;
        view.farClipPlane = 90f;

        sun = new GameObject("Hub Moon", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = PictureLook.Shadows;
        sun.shadowStrength = 0.8f;
        Material paint = BerneoxModels.GetMaterial("Sky");
        if (paint != null)
        {
            sky = new Material(paint);
            RenderSettings.skybox = sky;
        }
        view.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        sparks = gameObject.AddComponent<SurvivalParticles>();

        work.Add(0f, BuildFloor);
        work.Add(0f, BuildFire);
        BuildForest(work);
        // In the order of the catalog, all around the fire.
        work.Add(0f, () =>
        {
            ForestCorner forest = new ForestCorner();
            AddCorner(forest, "zombie", 0f);
            survivor = forest.Survivor;
        });
        work.Add(0f, () => AddCorner(new PianoCorner(), "piano", 72f));
        work.Add(0f, () => AddCorner(new StoneCorner(), "memory", 144f));
        work.Add(0f, () => AddCorner(new OwlCorner(), "trivia", 216f));
        work.Add(0f, () => AddCorner(new DoorCorner(), "choices", 288f));
        work.Add(0f, Dress);
    }

    public void ApplyTheme(bool dark)
    {
        mood = dark ? NightMood : DawnMood;
        view.backgroundColor = mood.Fog;
        Refresh();
    }

    /// <param name="atOnce">Without the journey: when the screen opens, or for whoever wants less motion.</param>
    public void Show(string game, bool atOnce)
    {
        if (!corners.TryGetValue(game, out Corner next)) return;
        if (current != null && current != next)
        {
            current.Leave();
            current.SetLit(false);
        }
        if (current != next) shownAt = Time.time;
        current = next;
        current.SetLit(true);
        if (!atOnce && !BerneoxPreferences.ReducedMotion) return;
        eye = current.Eye;
        aim = current.Aim;
        eyeSpeed = Vector3.zero;
        yawSpeed = reachSpeed = heightSpeed = 0f;
        Frame();
    }

    private void Update()
    {
        if (current == null || IsHidden) return;
        bool still = BerneoxPreferences.ReducedMotion;
        float time = Time.time;
        if (still)
        {
            eye = current.Eye;
            aim = current.Aim;
        }
        else Travel(Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.05f));
        Frame();

        float lick = still ? 0.5f : 0.5f * Mathf.PerlinNoise(time * 5f, 0.3f) + 0.5f * Mathf.PerlinNoise(0.7f, time * 11f);
        flames.Level = FireLevel;
        flames.Gust = Gust;
        fire.intensity = FirePower * FireLevel * (0.82f + 0.36f * lick) * Mathf.Lerp(0.45f, 1f, mood.Night);
        // The shadows and the light tremble together, because the light moves with the tongues.
        if (!still) fire.transform.localPosition = new Vector3(0.12f * (Mathf.PerlinNoise(time * 2.3f, 4f) - 0.5f), 1.05f + 0.2f * lick, 0.12f * (Mathf.PerlinNoise(4f, time * 2.1f) - 0.5f));
        if (!still && FireLevel > 0.5f)
        {
            sparks.Embers(new Vector3(0f, 0.5f, 0f));
            if (mood.Night > 0.5f && time >= nextFirefly)
            {
                nextFirefly = time + 0.22f;
                Vector3 way = (current.Aim - current.Eye).normalized;
                sparks.AddFirefly(current.Eye + Quaternion.Euler(0f, Random.Range(-22f, 22f), 0f) * way * Random.Range(4f, 13f) + Vector3.up * Random.Range(-1f, 1.4f));
            }
        }
        if (Entry == null) current.Live(sparks, time, still ? 99f : time - shownAt, still, mood.Night * FireLevel);
        Refresh();
    }

    /// <summary>Around the fire to the next corner. The look turns with the way instead of crossing the flames.</summary>
    private void Travel(float delta)
    {
        eye = Vector3.SmoothDamp(eye, current.Eye, ref eyeSpeed, TravelSeconds, Mathf.Infinity, delta);
        Vector3 to = current.Aim;
        float yaw = Mathf.SmoothDampAngle(Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, ref yawSpeed, TravelSeconds, Mathf.Infinity, delta);
        float reach = Mathf.SmoothDamp(new Vector2(aim.x, aim.z).magnitude, new Vector2(to.x, to.z).magnitude, ref reachSpeed, TravelSeconds, Mathf.Infinity, delta);
        aim = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * reach + Vector3.up * Mathf.SmoothDamp(aim.y, to.y, ref heightSpeed, TravelSeconds, Mathf.Infinity, delta);
    }

    private void Refresh()
    {
        // While the fire is out there is only the moon.
        float level = Mathf.Lerp(0.25f, 1f, FireLevel);
        mood.Light(sun, mood.SunPower * level, mood.Sun, Quaternion.Euler(mood.SunPitch, mood.SunYaw, 0f), Vector3.up * 50f);
        wind = mood.Blow(wind);
        if (sky != null) mood.Paint(sky, mood.SunPower, mood.Sun);
    }

    /// <summary>Points the camera so that the corner fits in the part of the screen without interface, whatever its shape.</summary>
    private void Frame()
    {
        float aspect = Mathf.Max(0.3f, (float)Screen.width / Screen.height), clear = Mathf.Max(0.2f, (ClearTop - ClearBottom) * 0.5f);
        float half = Mathf.Min(WidestView, Mathf.Max(current.HalfWidth / aspect, current.HalfHeight / clear));
        float open = 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
        float down = Mathf.Atan((ClearTop + ClearBottom) * 0.5f * half) * Mathf.Rad2Deg;
        Vector3 way = aim - eye;
        // It leans a little into the turn, like a head that looks at something new.
        Quaternion look = Quaternion.LookRotation(way) * Quaternion.Euler(down, Pull * -16f, Mathf.Clamp(yawSpeed * -0.022f, -4f, 4f));
        if (!BerneoxPreferences.ReducedMotion)
        {
            // Whoever sits by a fire is never completely still.
            float time = Time.unscaledTime * 0.22f;
            look *= Quaternion.Euler((Mathf.PerlinNoise(time, 0.4f) - 0.5f) * 1.6f, (Mathf.PerlinNoise(0.8f, time) - 0.5f) * 2.4f, 0f);
        }
        Vector3 position = eye;
        if (Entry != null)
        {
            Widen = 0f;
            current.Enter(Entry.Value, this, ref position, ref look);
            // A wider view while it rushes makes everything around run faster.
            open = Mathf.Min(100f, open + Widen);
        }
        view.fieldOfView = open;
        view.transform.SetPositionAndRotation(position, look);
    }

    private void OnDestroy()
    {
        ForestMood.Clear();
        RenderSettings.fog = false;
        if (sky != null) Destroy(sky);
    }

    // ---- The clearing ----------------------------------------------------------------------------

    private void BuildFloor()
    {
        Material paint = BerneoxModels.GetMaterial("Ground");
        if (paint != null && paint.HasProperty("_MapTex"))
        {
            paint = new Material(paint);
            paint.SetTexture("_MapTex", PaintMap());
            paint.SetFloat("_MapSize", MapSize);
        }
        float half = FloorSize * 0.5f;
        var points = new[] { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
        Mesh mesh = new Mesh
        {
            name = "Hub Floor", vertices = points, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
            uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
        mesh.RecalculateBounds();
        GameObject floor = new GameObject("Hub Floor", typeof(MeshFilter), typeof(MeshRenderer));
        floor.transform.SetParent(transform, false);
        floor.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = paint;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Trodden earth around the fire and towards each corner; grass and fallen leaves beyond.</summary>
    private static Texture2D PaintMap()
    {
        var pixels = new Color32[MapPixels * MapPixels];
        for (int y = 0; y < MapPixels; y++)
        for (int x = 0; x < MapPixels; x++)
        {
            Vector2 at = new Vector2((x + 0.5f) / MapPixels - 0.5f, (y + 0.5f) / MapPixels - 0.5f) * MapSize;
            float away = at.magnitude, angle = Mathf.Repeat(Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg, 72f);
            float beside = Mathf.Min(angle, 72f - angle) * Mathf.Deg2Rad * away;
            float path = Mathf.InverseLerp(1.5f, 0.5f, beside) * Mathf.InverseLerp(11f, 8f, away);
            float earth = Mathf.Clamp01(Mathf.Max(path * 0.8f, Mathf.InverseLerp(4.4f, 2.6f, away)));
            float litter = Mathf.PerlinNoise(at.x * 0.31f + 40f, at.y * 0.31f + 40f) * Mathf.InverseLerp(4f, 9f, away);
            float shade = Mathf.InverseLerp(8f, 14f, away) * 0.6f;
            pixels[y * MapPixels + x] = new Color(earth, litter, shade, 1f - litter * 0.6f);
        }
        Texture2D map = new Texture2D(MapPixels, MapPixels, TextureFormat.RGBA32, false, true) { name = "Hub Map", wrapMode = TextureWrapMode.Clamp };
        map.SetPixels32(pixels);
        map.Apply(false, true);
        return map;
    }

    private void BuildFire()
    {
        Place(transform, "Hub_Campfire", Vector3.zero, 20f);
        flames = CampfireFlames.Create(transform, Vector3.up * 0.08f);
        Place(transform, "Prop_Seat", new Vector3(-1.9f, 0f, -0.6f), 74f);
        Place(transform, "Prop_Seat", new Vector3(1.75f, 0f, 0.9f), 118f);
        fire = AddLight(transform, new Vector3(0f, 1.15f, 0f), EmberLight, 15f, FirePower);
    }

    /// <summary>The fire and the jacket that have been chosen in the pass.</summary>
    public void Dress()
    {
        Look look = BerneoxPass.Worn(LookKind.Fire);
        flames.Dress(look == null ? (Color?)null : BerneoxPass.ColorOf(look));
        fire.color = look == null ? EmberLight : BerneoxPass.ColorOf(look, 1);
        if (survivor != null) BerneoxPass.DressSurvivor(survivor);
    }

    private void BuildForest(StepQueue work)
    {
        // A fixed seed: the clearing is always the same place. The places are thought at once and in order; only the models wait their turn.
        var random = new System.Random(21);
        float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);
        string[] trees = { "Tree_Pine_A", "Tree_Pine_B", "Tree_Pine_C", "Tree_Bare_A", "Tree_Pine_B", "Tree_Maple", "Tree_Pine_A", "Tree_Birch_A" };
        for (int i = 0; i < 34; i++)
        {
            float angle = i * 360f / 34f + Between(-4f, 4f), away = i % 2 == 0 ? Between(11.5f, 14f) : Between(15f, 20f);
            // Room to breathe right behind each corner.
            if (Mathf.Abs(Mathf.DeltaAngle(angle * 5f, 0f)) < 75f) away = Mathf.Max(away, 14.5f);
            string model = trees[i % trees.Length];
            float yaw = Between(0f, 360f), scale = Between(0.95f, 1.35f);
            work.Add(0f, () => Place(transform, model, Around(angle, away), yaw, scale));
        }
        string[] small = { "Plant_Grass_A", "Plant_Fern", "Plant_Grass_B", "Plant_Mushroom_Glow", "Plant_Grass_A", "Bush_Dry_A", "Plant_Mushroom_Red", "Rock_B" };
        for (int i = 0; i < 40; i++)
        {
            float angle = i * 9f + Between(-3f, 3f);
            // Nothing in front of the corners.
            bool open = Mathf.Abs(Mathf.DeltaAngle(angle % 72f, 0f)) < 15f;
            string model = small[i % small.Length];
            // A stone near the fire would cover half of the next corner.
            float near = model == "Rock_B" ? 9.5f : open ? 9.6f : 4.6f;
            float away = Between(near, 11f), yaw = Between(0f, 360f), scale = Between(0.8f, 1.2f);
            work.Add(0f, () => Place(transform, model, Around(angle, away), yaw, scale));
        }
    }

    private void AddCorner(Corner corner, string game, float angle)
    {
        Transform root = new GameObject("Corner " + game).transform;
        root.SetParent(transform, false);
        root.localPosition = Around(angle, CornerDistance);
        // Models look along their forward axis: towards the fire.
        root.localRotation = Quaternion.Euler(0f, angle + 180f, 0f);
        corner.Build(root);
        corners[game] = corner;
    }

    private static Vector3 Around(float angle, float away) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward * away;
    private static Color Rgb(int value) => BerneoxPalette.Hex(value);

    private static Transform Place(Transform parent, string model, Vector3 position, float yaw, float scale = 1f)
    {
        if (!BerneoxModels.TrySpawn(model, parent, out GameObject item)) return null;
        item.transform.localPosition = position;
        item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        item.transform.localScale = Vector3.one * scale;
        return item.transform;
    }

    /// <summary>A character that breathes in its place.</summary>
    private static Transform Stand(Transform parent, string model, Vector3 position, float yaw, float scale, float phase)
    {
        if (!BerneoxModels.TrySpawnCharacter(model, parent, out Transform pivot, out Animation player)) return null;
        pivot.localPosition = position;
        pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        pivot.localScale = Vector3.one * scale;
        AnimationState idle = player["Idle"];
        if (idle == null) return pivot;
        idle.wrapMode = WrapMode.Loop;
        if (BerneoxPreferences.ReducedMotion) idle.speed = 0f;
        player.Play("Idle");
        idle.time = phase;
        return pivot;
    }

    private static Light AddLight(Transform parent, Vector3 position, Color color, float range, float power)
    {
        Light light = new GameObject("Glow", typeof(Light)).GetComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.shadows = LightShadows.None;
        light.color = color;
        light.range = range;
        light.intensity = power;
        return light;
    }

    // ---- The corners -----------------------------------------------------------------------------

    /// <summary>A place of the clearing with something that already plays its game.</summary>
    private abstract class Corner
    {
        protected Transform Root;
        private readonly List<Light> lights = new List<Light>();

        public Vector3 Eye { get; private set; }
        public Vector3 Aim { get; private set; }
        /// <summary>Tangent of half of the view across: how much of the corner fits in the width of the screen.</summary>
        public virtual float HalfWidth => 0.25f;
        /// <summary>Tangent of half of its height as seen from the seat, with a little air.</summary>
        public virtual float HalfHeight => 0.225f;
        /// <summary>From where it is seen and where it is looked at. Z goes from the corner to the fire.</summary>
        protected virtual Vector3 Seat => new Vector3(0f, 1.6f, 7f);
        protected virtual Vector3 Middle => new Vector3(0f, 1.42f, 0f);

        public void Build(Transform root)
        {
            Root = root;
            Eye = root.TransformPoint(Seat);
            Aim = root.TransformPoint(Middle);
            Furnish();
        }

        protected abstract void Furnish();
        /// <summary>Its lights only count while it is the chosen one: a phone draws few at a time.</summary>
        public void SetLit(bool lit)
        {
            foreach (Light light in lights) light.enabled = lit;
        }

        protected Light Glow(Vector3 position, Color color, float range)
        {
            Light light = AddLight(Root, position, color, range, 0f);
            light.enabled = false;
            lights.Add(light);
            return light;
        }

        /// <summary>Called every frame while it is the chosen one.</summary>
        /// <param name="since">Seconds since the camera set off towards it: things greet whoever arrives.</param>
        public virtual void Live(SurvivalParticles sparks, float time, float since, bool still, float night) { }
        public virtual void Leave() { }

        // ---- The way into its game

        public virtual float EntrySeconds => 1.2f;
        /// <summary>The colour in which the clearing ends and the game begins.</summary>
        public virtual Color EntryColor => BerneoxPalette.Night;
        public virtual SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Fade;
        /// <summary>How much of that colour covers the screen at a moment of the way.</summary>
        public virtual float Cover(float t) => Mathf.InverseLerp(0.84f, 0.97f, t);
        public virtual void Begin(HubStage stage) { }
        /// <summary>Moves the camera, which starts from its seat, and whatever comes to meet it.</summary>
        public abstract void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look);

        /// <summary>From one moment of the way to another, slow at both ends.</summary>
        protected static float Part(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
        /// <summary>A push that dies away as it swings: 1 at the start, and nothing after a couple of seconds.</summary>
        protected static float Swing(float since, float speed) => since < 0f ? 0f : Mathf.Exp(-since * 1.5f) * Mathf.Sin(since * speed);
        /// <summary>Halfway along a curve that a hand could have drawn.</summary>
        protected static Vector3 Curve(Vector3 a, Vector3 bend, Vector3 b, float t) => Vector3.Lerp(Vector3.Lerp(a, bend, t), Vector3.Lerp(bend, b, t), t);
    }

    /// <summary>Zombie Survival: somebody keeps watch by the fire, and the forest looks back.</summary>
    private sealed class ForestCorner : Corner
    {
        private readonly Vector3[] watchers = new Vector3[5];

        public override float HalfWidth => 0.27f;
        public override float HalfHeight => 0.24f;
        // From behind the fire, to have everything in sight.
        protected override Vector3 Seat => new Vector3(0.35f, 1.75f, 13.4f);
        protected override Vector3 Middle => new Vector3(0.1f, 0.42f, 3f);

        public Transform Survivor { get; private set; }
        private Transform hunter;
        private bool screamed;

        protected override void Furnish()
        {
            Survivor = Stand(Root, "Survivor", new Vector3(1.05f, 0f, 7.5f), 176f, 1f, 0f);
            hunter = Stand(Root, "Zombie_Walker", new Vector3(-1.15f, 0f, 3.4f), 6f, 1f, 0.4f);
            Stand(Root, "Zombie_Bloater", new Vector3(0.95f, 0f, 1.6f), -8f, 1f, 1.1f);
            Stand(Root, "Zombie_Screamer", new Vector3(-2.5f, 0f, 0.8f), 16f, 1f, 0.7f);
            Stand(Root, "Zombie_Colossus", new Vector3(-0.35f, 0f, -2.4f), 0f, 1.15f, 0f);
            for (int i = 0; i < watchers.Length; i++)
                watchers[i] = Root.TransformPoint(new Vector3(-3.4f + i * 1.75f, 1.2f + (i * 37 % 10) * 0.13f, -3.4f - i * 13 % 3));
        }

        public override void Live(SurvivalParticles sparks, float time, float since, bool still, float night)
        {
            if (night < 0.4f) return;
            Vector3 side = Root.right * 0.085f;
            for (int i = 0; i < watchers.Length; i++)
            {
                // Each pair closes for a moment, out of step with the others.
                float beat = Mathf.Repeat(time * 0.21f + i * 0.37f, 1f), open = still ? 1f : Mathf.Clamp01(Mathf.Abs(beat - 0.5f) * 40f);
                sparks.Eye(watchers[i] - side, 0.07f, BerneoxPalette.Hex(0xFFA23A), open);
                sparks.Eye(watchers[i] + side, 0.07f, BerneoxPalette.Hex(0xFFA23A), open);
            }
        }

        public override float EntrySeconds => 1.5f;
        // Whoever falls into the forest opens their eyes there.
        public override SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Eyes;
        public override float Cover(float t) => t >= 0.95f ? 1f : 0f;

        public override void Begin(HubStage stage)
        {
            BerneoxSound.Play(Sfx.Whoosh, 0.7f);
            BerneoxSound.Play(Sfx.Heartbeat, 0.8f, 0f);
            screamed = false;
        }

        /// <summary>A gust lays the fire down and puts it out; in the dark they open their eyes, and one was much closer than it seemed.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            float gust = Part(t, 0f, 0.12f) * (1f - Part(t, 0.4f, 0.5f)), dark = Part(t, 0.1f, 0.34f);
            stage.Gust = gust;
            stage.flames.GustWay = Root.right;
            stage.FireLevel = 1f - dark + 0.55f * Part(t, 0.55f, 0.62f);
            Live(stage.sparks, Time.time, 9f, false, 1f);
            // The embers fly past us with the wind.
            if (t < 0.36f && Random.value < 0.7f) stage.sparks.Fling(new Vector3(0f, 0.55f, 0f), Root.right * Random.Range(1.5f, 4.5f) + Root.forward * Random.Range(0.5f, 3.5f) + Vector3.up * Random.Range(0.4f, 1.8f), BerneoxPalette.Hex(0xFF8A3A));
            // First it draws back, holding its breath; then it comes a little closer.
            position += Root.TransformDirection(new Vector3(0f, 0.05f * dark, 0.45f * Part(t, 0f, 0.3f) - 0.75f * Part(t, 0.3f, 0.56f)));
            float before = Part(t, 0.32f, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                // More eyes than there were, one pair after another.
                float open = Mathf.Clamp01((before * 6f - i) * 1.6f) * (1f - Part(t, 0.56f, 0.6f));
                if (open <= 0f) continue;
                Vector3 at = Root.TransformPoint(new Vector3(-2.6f + i * 1.05f, 1.25f + (i * 29 % 7) * 0.09f, 1.6f + i * 5 % 4 * 0.8f));
                stage.sparks.Eye(at - Root.right * 0.075f, 0.062f, BerneoxPalette.Hex(0xFFA23A), open);
                stage.sparks.Eye(at + Root.right * 0.075f, 0.062f, BerneoxPalette.Hex(0xFFA23A), open);
            }
            if (hunter == null) return;
            if (t >= 0.5f && !screamed)
            {
                screamed = true;
                BerneoxSound.Play(Sfx.RunnerVoice, 1f);
                Animation player = hunter.GetComponentInChildren<Animation>();
                if (player != null && player["Attack2"] != null) player.CrossFade("Attack2", 0.08f);
            }
            // While it is dark it changes its place; then it is upon us.
            float rush = Mathf.InverseLerp(0.56f, 0.95f, t), fast = rush * rush * (2f - rush);
            Vector3 lens = Root.InverseTransformPoint(position);
            hunter.gameObject.SetActive(t < 0.32f || t > 0.5f);
            if (t <= 0.5f) return;
            hunter.localPosition = Curve(new Vector3(lens.x - 0.9f, 0f, lens.z - 5.4f), new Vector3(lens.x + 0.35f, 0f, lens.z - 2.6f), new Vector3(lens.x, 0.1f, lens.z - 0.62f), fast);
            hunter.localRotation = Quaternion.LookRotation(new Vector3(lens.x, 0f, lens.z) - new Vector3(hunter.localPosition.x, 0f, hunter.localPosition.z)) * Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(rush * 9f) * (1f - rush));
            Vector3 face = Root.TransformPoint(hunter.localPosition + Vector3.up * 1.56f);
            // From behind, the fire only draws its outline; its eyes do the rest.
            foreach (float side in new[] { -0.045f, 0.045f }) stage.sparks.Eye(face + Root.right * side + Root.forward * 0.16f, 0.05f, BerneoxPalette.Hex(0xFFA23A), 1f);
            stage.Widen = 9f * fast;
            Quaternion fright = Quaternion.LookRotation(face - position);
            look = Quaternion.Slerp(look, fright, Part(t, 0.5f, 0.7f)) * Quaternion.Euler(1.2f * Mathf.Sin(t * 71f) * fast, 0f, Mathf.Sin(t * 53f) * 2.2f * fast);
        }
    }

    /// <summary>Piano: an old one, left in the forest, that plays on its own.</summary>
    private sealed class PianoCorner : Corner
    {
        /// <summary>From the middle of one white key to the next, and how many there are. They are the ones of the model.</summary>
        private const float Key = 0.128f, Beat = 0.42f, Sink = 5.5f;
        private const int Whites = 15;
        private static readonly Vector3 Bed = new Vector3(0f, 0.86f, 0.2f);
        // What it plays, by white keys from the left: the start of the Ode to Joy, with its rests.
        private static readonly int[] Tune = { 6, 6, 7, 8, 8, 7, 6, 5, 4, 4, 5, 6, 6, -1, 5, 5, -1, -1, 6, 6, 7, 8, 8, 7, 6, 5, 4, 4, 5, 6, 5, -1, 4, 4, -1, -1 };
        private readonly Transform[] whites = new Transform[Whites], blacks = new Transform[Whites - 1];
        private readonly Transform[] flames = new Transform[2];
        /// <summary>When each one went down for the last time.</summary>
        private readonly float[] pressed = new float[Whites];
        private Light candles;
        private PianoVoices strings;
        private int step = -1, swept;
        private float start = -1f;

        public override float HalfWidth => 0.215f;
        protected override Vector3 Seat => new Vector3(0.5f, 1.95f, 6.8f);
        protected override Vector3 Middle => new Vector3(0f, 1.12f, 0f);

        protected override void Furnish()
        {
            Place(Root, "Hub_Piano", Vector3.zero, 0f, Size);
            for (int i = 0; i < Whites; i++)
            {
                pressed[i] = -9f;
                // Whoever stands before it sees the low notes on the left.
                whites[i] = Place(Root, "Hub_Key_White", At(i), 0f, Size);
                if (i < blacks.Length && i % 7 != 2 && i % 7 != 6) blacks[i] = Place(Root, "Hub_Key_Black", At(i + 0.5f), 0f, Size);
            }
            for (int i = 0; i < flames.Length; i++)
            {
                flames[i] = Place(Root, "Hub_Flame_C", Wick(i), 0f, 0.36f);
                if (flames[i] == null) continue;
                foreach (Renderer view in flames[i].GetComponentsInChildren<Renderer>())
                {
                    view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    view.receiveShadows = false;
                }
            }
            candles = Glow(new Vector3(0f, 1.6f, 1.1f), BerneoxPalette.Hex(0xFFB45A), 5f);
        }

        private const float Size = 1.12f;
        private static Vector3 At(float key) => (Bed + Vector3.right * ((Whites - 1) * 0.5f - key) * Key) * Size;
        private static Vector3 Wick(int side) => new Vector3(side == 0 ? 0.6825f : -0.6825f, 1.244f, 0.36f) * Size;

        /// <summary>A key goes down at once and comes back slowly.</summary>
        private void Move(float time)
        {
            for (int i = 0; i < Whites; i++)
            {
                if (whites[i] == null) continue;
                float since = time - pressed[i];
                whites[i].localRotation = Quaternion.Euler(Sink * Mathf.Clamp01(since / 0.05f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.42f, since))), 0f, 0f);
            }
        }

        private void Burn(SurvivalParticles sparks, float time, bool still, float night)
        {
            for (int i = 0; i < flames.Length; i++)
            {
                float lick = still ? 0.5f : Mathf.PerlinNoise(time * 4.5f, i * 7.3f);
                if (flames[i] != null && !still) flames[i].localScale = new Vector3(0.36f, 0.3f + 0.13f * lick, 0.36f);
                sparks.Halo(Root.TransformPoint(Wick(i) + Vector3.up * 0.06f), 0.42f + 0.06f * lick, BerneoxPalette.Lantern, 0.3f * Mathf.Max(0.35f, night));
            }
            candles.intensity = (1.7f + (still ? 0f : 0.5f * Mathf.PerlinNoise(time * 5f, 2f))) * Mathf.Lerp(0.3f, 1f, night);
        }

        public override void Live(SurvivalParticles sparks, float time, float since, bool still, float night)
        {
            Burn(sparks, time, still, night);
            if (still) return;
            if (start < 0f) start = time + 0.5f;
            int now = Mathf.FloorToInt((time - start) / Beat);
            if (now != step && now >= 0)
            {
                step = now;
                int key = Tune[now % Tune.Length];
                if (key >= 0)
                {
                    pressed[key] = time;
                    // The note comes out of its key and goes up, because it can be heard by nobody.
                    Vector3 from = Root.TransformPoint(At(key) + new Vector3(0f, 0.05f, 0.3f));
                    for (int i = 0; i < 3; i++) sparks.Fling(from, Root.TransformDirection(new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.7f, 1.3f), 0.15f)), BerneoxPalette.Lantern);
                }
            }
            Move(time);
        }

        public override void Leave() => start = -1f;

        public override float EntrySeconds => 1.5f;
        public override Color EntryColor => BerneoxPalette.Hex(0x120D18);
        public override SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Keys;
        public override float Cover(float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 0.97f, t));

        public override void Begin(HubStage stage)
        {
            swept = -1;
            strings = PianoVoices.Create();
        }

        /// <summary>A hand that nobody sees runs along all the keys, and we follow it and fall between two of them.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            float time = Time.time, run = Mathf.InverseLerp(0.04f, 0.62f, t), hand = run * run * (3f - 2f * run) * (Whites - 1);
            Burn(stage.sparks, time, false, 1f);
            for (; run > 0f && swept < Mathf.FloorToInt(hand); )
            {
                pressed[++swept] = time;
                // The white keys of two octaves, from the C in the middle.
                strings.Play(60 + swept / 7 * 12 + new[] { 0, 2, 4, 5, 7, 9, 11 }[swept % 7], 0.55f, true);
                Vector3 from = Root.TransformPoint(At(swept) + new Vector3(0f, 0.05f, 0.32f));
                for (int i = 0; i < 5; i++) stage.sparks.Fling(from, Root.TransformDirection(new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 2f), Random.Range(0f, 0.5f))), i % 2 == 0 ? BerneoxPalette.Lantern : BerneoxPalette.Hex(0xFFF3D0));
            }
            Move(time);
            // Down to the keyboard along the way of the hand, over the keys, and into the dark between two of them.
            float near = Part(t, 0f, 0.62f), fall = Mathf.InverseLerp(0.6f, 1f, t);
            fall *= fall;
            Vector3 lens = Root.InverseTransformPoint(position), played = At(hand) + new Vector3(0f, 0f, 0.3f);
            Vector3 over = played + new Vector3(0.12f, 0.62f, 0.95f), hole = At(Whites - 3.5f) + new Vector3(0f, 0.04f, 0.36f);
            Vector3 at = Vector3.Lerp(Curve(lens, new Vector3(1.1f, 1.7f, 2.9f), over, near), hole, fall);
            position = Root.TransformPoint(at);
            Vector3 goal = Vector3.Lerp(played, hole + new Vector3(0f, -0.5f, -0.1f), Part(t, 0.55f, 0.85f));
            look = Quaternion.Slerp(look, Quaternion.LookRotation(Root.TransformPoint(goal) - position), Part(t, 0f, 0.4f)) * Quaternion.Euler(0f, 0f, 6f * Mathf.Sin(near * Mathf.PI));
            stage.Widen = 14f * near * (1f - fall) + 20f * fall;
        }
    }

    /// <summary>Memory: stones that show their sign two at a time.</summary>
    private sealed class StoneCorner : Corner
    {
        /// <summary>Seconds of each step, and the part of one that a stone needs to turn.</summary>
        private const float Step = 1.3f, TurnShare = 0.42f;
        private static readonly Color Leafy = BerneoxPalette.Hex(0x7CF0D8);
        // Pairs in the order in which they turn: places counted by rows from the top.
        private static readonly int[] Order = { 0, 4, 2, 3, 1, 5 };
        private static readonly string[] Signs = { "Moon", "Star", "Leaf" };
        private readonly Transform[] stones = new Transform[6];
        private readonly Vector3[] places = new Vector3[6];
        private float start = -1f;

        protected override void Furnish()
        {
            Place(Root, "Hub_Rack", Vector3.zero, 0f, 0.98f);
            for (int i = 0; i < Order.Length; i++)
            {
                int spot = Order[i];
                places[i] = new Vector3((spot % 3 - 1) * 0.82f, spot < 3 ? 2.02f : 0.98f, 0.02f);
                stones[i] = Place(Root, "Hub_Stone_" + Signs[i / 2], places[i], i < 4 ? 0f : 180f, 0.98f);
            }
        }

        public override void Live(SurvivalParticles sparks, float time, float since, bool still, float night)
        {
            if (still) return;
            if (start < 0f) start = time;
            // Three steps to open, two to look, one to close.
            float step = (time - start) / Step % 6f;
            for (int i = 0; i < stones.Length; i++)
            {
                if (stones[i] == null) continue;
                // Each one starts a little after the one before it, and lifts off its shelf to be able to turn.
                float late = i * 0.05f, opening = Part(step, i / 2 + late, i / 2 + late + TurnShare), closing = Part(step, 5f + late, 5f + late + TurnShare);
                float turned = opening - closing;
                stones[i].localRotation = Quaternion.Euler(0f, 180f * (1f - opening) - 180f * closing, 0f);
                float air = Mathf.Sin(turned * Mathf.PI), greeting = Mathf.Max(0f, Swing(since - 0.35f - i * 0.05f, 6f));
                stones[i].localPosition = places[i] + new Vector3(0f, 0.09f * air + 0.12f * greeting, 0.16f * air);
                if (opening >= 0.5f && closing < 0.5f) sparks.Halo(Root.TransformPoint(places[i] + Vector3.forward * 0.18f), 0.5f, i / 2 == 2 ? Leafy : BerneoxPalette.Lantern, 0.2f * night);
            }
        }

        public override void Leave() => start = -1f;

        private const int Flying = 4;
        private readonly float[] facing = new float[6];
        private Vector3 seat;
        private bool loose;

        public override float EntrySeconds => 1.5f;
        public override Color EntryColor => BerneoxPalette.Hex(0x2E3140);
        public override SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Card;
        public override float Cover(float t) => Mathf.InverseLerp(0.9f, 0.98f, t);

        public override void Begin(HubStage stage)
        {
            loose = false;
            if (stones[Flying] != null) seat = stones[Flying].localPosition;
            for (int i = 0; i < stones.Length; i++) if (stones[i] != null) facing[i] = stones[i].localRotation.eulerAngles.y;
            BerneoxSound.Play(Sfx.CardFlip, 0.7f);
        }

        /// <summary>Every stone rises and turns in a wave, and the one in the middle comes off in a curve, with a trail of light, until it covers everything.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            for (int i = 0; i < stones.Length; i++)
            {
                if (stones[i] == null || i == Flying) continue;
                float from = 0.02f + Order[i] % 3 * 0.08f + Order[i] / 3 * 0.05f, wave = Part(t, from, from + 0.34f), air = Mathf.Sin(wave * Mathf.PI);
                // They end showing their signs, to say goodbye.
                stones[i].localRotation = Quaternion.Euler(0f, Mathf.Lerp(facing[i], facing[i] > 90f ? 360f : 720f, wave), 0f);
                stones[i].localPosition = Vector3.Lerp(stones[i].localPosition, places[i], 0.2f) + new Vector3(0f, 0.03f, 0.05f) * air;
                stage.sparks.Halo(Root.TransformPoint(places[i] + Vector3.forward * 0.2f), 0.6f, i / 2 == 2 ? Leafy : BerneoxPalette.Lantern, 0.4f * Part(t, from + 0.2f, from + 0.4f));
            }
            Transform chosen = stones[Flying];
            if (chosen == null) return;
            float ready = Part(t, 0.1f, 0.34f), fly = Mathf.InverseLerp(0.34f, 0.96f, t), close = fly * fly * (0.6f + 0.4f * fly);
            if (fly > 0f && !loose)
            {
                loose = true;
                BerneoxSound.Play(Sfx.Whoosh, 0.8f);
                stage.sparks.Sparkle(chosen.position, BerneoxPalette.Lantern);
            }
            // It shakes loose, comes out and flies around before it reaches the lens.
            Vector3 lens = Root.InverseTransformPoint(position), end = lens - new Vector3(0f, 0.02f, 0.3f), taken = seat + new Vector3(0f, 0.12f * ready, 0.34f * ready);
            Vector3 bend = Vector3.Lerp(taken, end, 0.45f) + new Vector3(-1.3f, 0.75f, 0f);
            chosen.localPosition = Curve(taken, bend, end, close) + Vector3.right * (0.012f * Mathf.Sin(t * 160f) * ready * (1f - Mathf.Clamp01(fly * 6f)));
            // It always arrives showing its back, like a card before the game.
            chosen.localRotation = Quaternion.Euler(-14f * Mathf.Sin(fly * Mathf.PI), 180f + 720f * Mathf.SmoothStep(0f, 1f, fly), 16f * Mathf.Sin(fly * Mathf.PI));
            if (fly > 0.02f && fly < 0.85f)
                for (int i = 0; i < 2; i++) stage.sparks.Fling(chosen.position + Random.insideUnitSphere * 0.2f, Random.insideUnitSphere * 0.5f, i == 0 ? BerneoxPalette.Lantern : Leafy);
            stage.Widen = 7f * close;
            look = Quaternion.Slerp(look, Quaternion.LookRotation(chosen.position - position), 0.85f * Part(t, 0.36f, 0.8f));
        }
    }

    /// <summary>Trivia: an owl that has read all of its books.</summary>
    private sealed class OwlCorner : Corner
    {
        private readonly Transform[] pages = new Transform[9];
        private Transform owl;
        private Light candle;

        public override float HalfWidth => 0.24f;
        public override float HalfHeight => 0.24f;
        protected override Vector3 Seat => new Vector3(0f, 1.7f, 6.1f);
        protected override Vector3 Middle => new Vector3(0f, 1.36f, 0f);

        protected override void Furnish()
        {
            Place(Root, "Tree_Stump", Vector3.zero, 30f, 1.7f);
            Place(Root, "Hub_Books", new Vector3(0f, 0.55f, 0f), 0f, 0.92f);
            owl = Stand(Root, "Animal_Owl_Wise", new Vector3(0f, Perch, 0f), 0f, Size, 0f);
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i] = Place(Root, "Hub_Page", Vector3.zero, i * 40f);
                if (pages[i] != null) pages[i].gameObject.SetActive(false);
            }
            Place(Root, "Prop_Signpost", new Vector3(-1.5f, 0f, -1.4f), 200f, 0.95f);
            candle = Glow(new Vector3(-0.75f, 1.2f, 0.6f), BerneoxPalette.Lantern, 5f);
        }

        public override void Live(SurvivalParticles sparks, float time, float since, bool still, float night)
        {
            candle.intensity = (1.7f + (still ? 0f : 0.5f * Mathf.PerlinNoise(time * 4f, 0.2f))) * Mathf.Lerp(0.2f, 1f, night);
            // It looks at one side and the other, as if waiting for an answer.
            if (owl == null || still) return;
            float turn = Mathf.Sin(time * 0.8f), hop = Mathf.Max(0f, Swing(since - 0.4f, 7f));
            owl.localRotation = Quaternion.Euler(0f, 16f * Mathf.SmoothStep(-1f, 1f, 0.5f + 1.5f * turn) * Mathf.Clamp01(since - 1f), 0f);
            // It ruffles its feathers for whoever arrives, and then it only breathes.
            float breath = 0.012f * Mathf.Sin(time * 2.1f);
            owl.localScale = new Vector3(1f + breath + 0.05f * hop, 1f - breath + 0.04f * hop, 1f + breath + 0.05f * hop) * Size;
            owl.localPosition = new Vector3(0f, Perch + 0.1f * hop, 0f);
        }

        private const float Perch = 1.31f, Size = 2.1f;
        private int act;

        public override float EntrySeconds => 1.75f;
        public override Color EntryColor => Color.black;
        public override SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Eyes;
        public override float Cover(float t) => t >= 0.94f ? 1f : 0f;

        public override void Begin(HubStage stage)
        {
            act = 0;
            BerneoxSound.Play(Sfx.Owl, 0.9f);
        }

        /// <summary>It looks at us over its glasses, opens its wings among flying pages and comes straight to peck the screen.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            // The camera leans in, curious, and draws back when it sees what is coming.
            position += Root.TransformDirection(new Vector3(0.25f * Part(t, 0f, 0.4f) * (1f - Part(t, 0.45f, 0.8f)), 0f, -1.1f * Part(t, 0f, 0.38f) + 0.8f * Part(t, 0.44f, 0.75f)));
            Whirl(t, stage);
            if (owl == null) return;
            Animation player = owl.GetComponentInChildren<Animation>();
            Vector3 lens = Root.InverseTransformPoint(position), perch = new Vector3(0f, Perch, 0f);
            if (act == 0 && t >= 0.42f)
            {
                act = 1;
                BerneoxSound.Play(Sfx.Wings, 1f);
                stage.sparks.Dust(owl.position, 6, 1.1f);
                if (player != null && player["Dive"] != null)
                {
                    player["Dive"].wrapMode = WrapMode.ClampForever;
                    player.CrossFade("Dive", 0.1f);
                }
            }
            if (act == 1 && t >= 0.94f)
            {
                act = 2;
                BerneoxSound.Play(Sfx.WoodHit, 1f, 0f);
            }
            float crouch = Part(t, 0.28f, 0.4f) * (1f - Part(t, 0.4f, 0.47f)), fly = Mathf.InverseLerp(0.44f, 0.95f, t), near = fly * fly * (0.35f + 0.65f * fly);
            // First it stops moving its head: it has seen us. In the air it tilts into the curve.
            Quaternion facing = Quaternion.LookRotation(new Vector3(lens.x, 0f, lens.z)) * Quaternion.Euler(0f, 0f, 22f * Mathf.Sin(fly * Mathf.PI * 2f) * (1f - fly));
            owl.localRotation = Quaternion.Slerp(owl.localRotation, facing, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            owl.localScale = new Vector3(1f + 0.12f * crouch, 1f - 0.2f * crouch, 1f + 0.12f * crouch) * Size;
            // The beak is what arrives: a little under the lens and in front of it.
            Vector3 end = lens + new Vector3(0f, -0.86f, -0.52f), bend = Vector3.Lerp(perch, end, 0.42f) + new Vector3(-0.8f, 0.95f, 0f);
            owl.localPosition = Curve(perch, bend, end, near);
            Vector3 head = Root.TransformPoint(owl.localPosition + Vector3.up * 0.95f);
            if (t < 0.44f)
                foreach (float side in new[] { -0.115f, 0.115f }) stage.sparks.Halo(owl.TransformPoint(new Vector3(side, 1f, 0.44f) / Size), 0.17f, BerneoxPalette.Lantern, 0.8f * Part(t, 0.1f, 0.3f));
            stage.Widen = 14f * near;
            look = Quaternion.Slerp(look, Quaternion.LookRotation(head - position), Part(t, 0.1f, 0.6f)) * Quaternion.Euler(-3f * near, 0f, Mathf.Sin(t * 60f) * 1.5f * near);
        }

        /// <summary>The wind of its wings lifts loose pages, which go up around it, turning.</summary>
        private void Whirl(float t, HubStage stage)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] == null) continue;
                float p = Mathf.InverseLerp(0.36f + i * 0.012f, 0.98f, t);
                pages[i].gameObject.SetActive(p > 0f);
                if (p <= 0f) continue;
                float eased = 1f - (1f - p) * (1f - p), angle = i * 137f + 260f * eased, away = 0.45f + (0.9f + i % 3 * 0.45f) * eased;
                pages[i].localPosition = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * away, 0.95f + (0.9f + i % 4 * 0.4f) * eased, Mathf.Cos(angle * Mathf.Deg2Rad) * away);
                pages[i].localRotation = Quaternion.Euler(300f * p + i * 50f, angle, 200f * p + i * 80f);
                pages[i].localScale = Vector3.one * Mathf.Min(1f, p * 6f);
            }
        }
    }

    /// <summary>¿Qué prefieres?: two doors, and light behind both.</summary>
    private sealed class DoorCorner : Corner
    {
        private const float Ajar = 46f;
        private Light warm, cold;
        private Transform warmLeaf, coldLeaf;

        public override float HalfWidth => 0.27f;

        protected override void Furnish()
        {
            warmLeaf = Hang(Place(Root, "Hub_Door_Warm", new Vector3(0.88f, 0f, 0f), -10f, 0.86f), "Hub_Leaf_Warm", 0.54f);
            coldLeaf = Hang(Place(Root, "Hub_Door_Cold", new Vector3(-0.88f, 0f, 0f), 10f, 0.86f), "Hub_Leaf_Cold", -0.54f);
            Turn(Ajar, Ajar);
            warm = Glow(new Vector3(0.8f, 1.3f, 1.1f), BerneoxPalette.Lantern, 5f);
            cold = Glow(new Vector3(-0.8f, 1.3f, 1.1f), Ice, 5f);
        }

        private static readonly Color Ice = BerneoxPalette.Hex(0x7CF0D8);

        /// <summary>The leaf turns on its hinge, so it is a piece of its own.</summary>
        private static Transform Hang(Transform door, string model, float hinge) => door == null ? null : Place(door, model, new Vector3(hinge, 0.2f, 0.2f), 0f);

        /// <summary>How far each one is open, in degrees.</summary>
        private void Turn(float warmTurn, float coldTurn)
        {
            if (warmLeaf != null) warmLeaf.localRotation = Quaternion.Euler(0f, warmTurn, 0f);
            if (coldLeaf != null) coldLeaf.localRotation = Quaternion.Euler(0f, -coldTurn, 0f);
        }

        public override void Live(SurvivalParticles sparks, float time, float since, bool still, float night)
        {
            // The two call in turns: one opens a little and shines while the other almost closes.
            float sway = still ? 0f : Mathf.Sin(time * 1.1f), level = Mathf.Lerp(0.3f, 1f, night), welcome = 16f * Swing(since - 0.3f, 4f);
            Turn(Ajar + 17f * sway + welcome, Ajar - 17f * sway + welcome);
            warm.intensity = (2.4f + sway) * level;
            cold.intensity = (2.4f - sway) * level;
            if (still || Random.value > 0.05f) return;
            bool left = Random.value < 0.5f;
            sparks.Fling(Root.TransformPoint(new Vector3((left ? -0.85f : 0.85f) + Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 2f), 0.3f)), Root.TransformDirection(new Vector3(0f, 0.25f, 0.5f)), left ? Ice : BerneoxPalette.Lantern);
        }

        private bool warmDoor;

        public override float EntrySeconds => 1.6f;
        public override Color EntryColor => warmDoor ? BerneoxPalette.Hex(0xFFD08A) : BerneoxPalette.Hex(0xA6F7E2);
        public override SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Doors;
        public override float Cover(float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.96f, t));

        /// <summary>Nobody asks which one: the first choice of the game is not made by the player.</summary>
        public override void Begin(HubStage stage)
        {
            warmDoor = Random.value < 0.5f;
            BerneoxSound.Play(Sfx.Creak, 0.8f);
        }

        /// <summary>One closes, the other opens wide and spills its light, and the camera walks up its steps and through it.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            float side = warmDoor ? 1f : -1f, pull = Part(t, 0.05f, 0.5f), through = Mathf.InverseLerp(0.4f, 1f, t);
            float opening = Mathf.Lerp(Ajar, 112f, Part(t, 0.02f, 0.4f)) + 9f * Swing(t * 1.6f - 0.6f, 9f), closing = Mathf.Lerp(Ajar, 3f, Mathf.Pow(Mathf.InverseLerp(0.02f, 0.26f, t), 2f));
            Turn(warmDoor ? opening : closing, warmDoor ? closing : opening);
            warm.intensity = warmDoor ? 2.4f + 6f * pull : 2.4f * (1f - pull);
            cold.intensity = warmDoor ? 2.4f * (1f - pull) : 2.4f + 6f * pull;
            Vector3 way = Quaternion.Euler(0f, -10f * side, 0f) * Vector3.forward, door = new Vector3(0.88f * side, 1.35f, 0f);
            Vector3 start = Root.InverseTransformPoint(position), front = door + way * 2.4f;
            // A bend first, to stand in front of the opening, and then straight in.
            Vector3 at = Vector3.Lerp(Curve(start, new Vector3(start.x, start.y, front.z + 1.2f), front, pull), door + way * 0.12f, through * through);
            position = Root.TransformPoint(at + Vector3.up * (Mathf.Sin(t * 22f) * 0.03f * (1f - through)));
            Vector3 goal = Root.TransformPoint(door - way * 0.4f);
            look = Quaternion.Slerp(look, Quaternion.LookRotation(goal - position), Part(t, 0f, 0.45f)) * Quaternion.Euler(0f, 0f, side * 3f * Mathf.Sin(pull * Mathf.PI));
            Color light = warmDoor ? BerneoxPalette.Lantern : Ice;
            stage.sparks.Halo(Root.TransformPoint(door + way * 0.25f), 1.3f + 1.2f * through, light, 0.45f * pull);
            stage.Widen = 12f * through * through;
            for (int i = 0; i < 2; i++)
                stage.sparks.Fling(Root.TransformPoint(door + way * 0.3f + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.9f, 0.8f), 0f)), Root.TransformDirection(way * Random.Range(1f, 3f) + Vector3.up * 0.3f), light);
        }
    }
}
