using System.Collections.Generic;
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
    private const float TravelSpeed = 3.4f;
    /// <summary>Tangent of half of the widest view, from which things start to look bent.</summary>
    private const float WidestView = 0.74f;
    private const float FirePower = 5.2f;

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
    private Transform flame;
    private Material sky;
    private SurvivalParticles sparks;
    private ForestMood mood;
    private Corner current;
    private Vector3 eye;
    private Vector3 aim;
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
    public bool IsHidden { set => view.cullingMask = value ? 0 : ~0; }
    /// <summary>From 0 to 1, how far the way into the chosen game has gone. Null while nobody is entering.</summary>
    public float? Entry { get; set; }
    /// <summary>How the chosen corner takes the player into its game.</summary>
    public float EntrySeconds => current.EntrySeconds;
    public Color EntryColor => current.EntryColor;
    public SceneCurtain.Opening EntryOpening => current.EntryOpening;
    public float EntryCover => current.Cover(Entry ?? 0f);
    public void BeginEntry() => current.Begin(this);

    public void Build()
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
        sun.shadows = LightShadows.Hard;
        sun.shadowStrength = 0.8f;
        Material paint = BerneoxModels.GetMaterial("Sky");
        if (paint != null)
        {
            sky = new Material(paint);
            RenderSettings.skybox = sky;
        }
        view.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        sparks = gameObject.AddComponent<SurvivalParticles>();

        BuildFloor();
        BuildFire();
        BuildForest();
        // In the order of the catalog, all around the fire.
        AddCorner(new ForestCorner(), "zombie", 0f);
        AddCorner(new LanternCorner(), "reflex", 72f);
        AddCorner(new StoneCorner(), "memory", 144f);
        AddCorner(new OwlCorner(), "trivia", 216f);
        AddCorner(new DoorCorner(), "choices", 288f);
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
        current = next;
        current.SetLit(true);
        if (!atOnce && !BerneoxPreferences.ReducedMotion) return;
        eye = current.Eye;
        aim = current.Aim;
        Frame();
    }

    private void Update()
    {
        if (current == null) return;
        bool still = BerneoxPreferences.ReducedMotion;
        float time = Time.time, delta = Time.unscaledDeltaTime, blend = still ? 1f : 1f - Mathf.Exp(-TravelSpeed * delta);
        eye = Vector3.Lerp(eye, current.Eye, blend);
        // The look turns around the fire instead of crossing it.
        Vector3 from = aim, to = current.Aim;
        float yaw = Mathf.LerpAngle(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, blend);
        float reach = Mathf.Lerp(new Vector2(from.x, from.z).magnitude, new Vector2(to.x, to.z).magnitude, blend);
        aim = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * reach + Vector3.up * Mathf.Lerp(from.y, to.y, blend);
        Frame();

        float lick = still ? 0.5f : Mathf.PerlinNoise(time * 5f, 0.3f);
        if (flame != null)
        {
            flame.localScale = new Vector3(1.2f + lick * 0.2f, 1.15f + lick * 0.5f, 1.2f + lick * 0.2f) * Mathf.Max(0.001f, FireLevel);
            if (!still) flame.localRotation = Quaternion.Euler(0f, time * 40f % 360f, 0f);
        }
        fire.intensity = FirePower * FireLevel * (0.82f + 0.36f * lick) * Mathf.Lerp(0.45f, 1f, mood.Night);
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
        if (Entry == null) current.Live(sparks, time, still, mood.Night * FireLevel);
        Refresh();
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
        view.fieldOfView = 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
        float down = Mathf.Atan((ClearTop + ClearBottom) * 0.5f * half) * Mathf.Rad2Deg;
        Vector3 way = aim - eye;
        Quaternion look = Quaternion.LookRotation(way) * Quaternion.Euler(down, Pull * -16f, 0f);
        if (!BerneoxPreferences.ReducedMotion)
        {
            // Whoever sits by a fire is never completely still.
            float time = Time.unscaledTime * 0.22f;
            look *= Quaternion.Euler((Mathf.PerlinNoise(time, 0.4f) - 0.5f) * 1.6f, (Mathf.PerlinNoise(0.8f, time) - 0.5f) * 2.4f, 0f);
        }
        Vector3 position = eye;
        if (Entry != null) current.Enter(Entry.Value, this, ref position, ref look);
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
        flame = Place(transform, "Prop_Flame", Vector3.up * 0.08f, 0f);
        Place(transform, "Prop_Seat", new Vector3(-1.9f, 0f, -0.6f), 74f);
        Place(transform, "Prop_Seat", new Vector3(1.75f, 0f, 0.9f), 118f);
        fire = AddLight(transform, new Vector3(0f, 1.15f, 0f), BerneoxPalette.Hex(0xFF9448), 15f, FirePower);
    }

    private void BuildForest()
    {
        // A fixed seed: the clearing is always the same place.
        var random = new System.Random(21);
        float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);
        string[] trees = { "Tree_Pine_A", "Tree_Pine_B", "Tree_Pine_C", "Tree_Bare_A", "Tree_Pine_B", "Tree_Maple", "Tree_Pine_A", "Tree_Birch_A" };
        for (int i = 0; i < 34; i++)
        {
            float angle = i * 360f / 34f + Between(-4f, 4f), away = i % 2 == 0 ? Between(11.5f, 14f) : Between(15f, 20f);
            // Room to breathe right behind each corner.
            if (Mathf.Abs(Mathf.DeltaAngle(angle * 5f, 0f)) < 75f) away = Mathf.Max(away, 14.5f);
            Transform tree = Place(transform, trees[i % trees.Length], Around(angle, away), Between(0f, 360f));
            if (tree != null) tree.localScale = Vector3.one * Between(0.95f, 1.35f);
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
            Transform plant = Place(transform, model, Around(angle, Between(near, 11f)), Between(0f, 360f));
            if (plant != null) plant.localScale = Vector3.one * Between(0.8f, 1.2f);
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
        public virtual void Live(SurvivalParticles sparks, float time, bool still, float night) { }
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

        private Transform hunter;
        private bool screamed;

        protected override void Furnish()
        {
            Stand(Root, "Survivor", new Vector3(1.05f, 0f, 7.5f), 176f, 1f, 0f);
            hunter = Stand(Root, "Zombie_Walker", new Vector3(-1.15f, 0f, 3.4f), 6f, 1f, 0.4f);
            Stand(Root, "Zombie_Bloater", new Vector3(0.95f, 0f, 1.6f), -8f, 1f, 1.1f);
            Stand(Root, "Zombie_Screamer", new Vector3(-2.5f, 0f, 0.8f), 16f, 1f, 0.7f);
            Stand(Root, "Zombie_Colossus", new Vector3(-0.35f, 0f, -2.4f), 0f, 1.15f, 0f);
            for (int i = 0; i < watchers.Length; i++)
                watchers[i] = Root.TransformPoint(new Vector3(-3.4f + i * 1.75f, 1.2f + (i * 37 % 10) * 0.13f, -3.4f - i * 13 % 3));
        }

        public override void Live(SurvivalParticles sparks, float time, bool still, float night)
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

        /// <summary>A gust puts the fire out, and one of them was much closer than it seemed.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            stage.FireLevel = 1f - Part(t, 0.02f, 0.3f) + 0.5f * Part(t, 0.55f, 0.62f);
            Live(stage.sparks, Time.time, false, 1f);
            position += Root.TransformDirection(new Vector3(0f, 0f, 0.5f * Part(t, 0f, 0.6f)));
            if (hunter == null) return;
            if (t >= 0.5f && !screamed)
            {
                screamed = true;
                BerneoxSound.Play(Sfx.RunnerVoice, 1f);
                Animation player = hunter.GetComponentInChildren<Animation>();
                if (player != null && player["Attack2"] != null) player.CrossFade("Attack2", 0.08f);
            }
            // While it is dark it changes its place; then it is upon us.
            float rush = Mathf.InverseLerp(0.56f, 0.95f, t);
            Vector3 lens = Root.InverseTransformPoint(position);
            hunter.gameObject.SetActive(t < 0.32f || t > 0.5f);
            if (t <= 0.5f) return;
            hunter.localPosition = Vector3.Lerp(new Vector3(lens.x - 0.5f, 0f, lens.z - 5.2f), new Vector3(lens.x, 0.1f, lens.z - 0.62f), Mathf.Pow(rush, 1.5f));
            hunter.localRotation = Quaternion.LookRotation(new Vector3(lens.x, 0f, lens.z) - new Vector3(hunter.localPosition.x, 0f, hunter.localPosition.z));
            Vector3 face = Root.TransformPoint(hunter.localPosition + Vector3.up * 1.56f);
            // From behind, the fire only draws its outline; its eyes do the rest.
            foreach (float side in new[] { -0.045f, 0.045f }) stage.sparks.Eye(face + Root.right * side + Root.forward * 0.16f, 0.05f, BerneoxPalette.Hex(0xFFA23A), 1f);
            Quaternion fright = Quaternion.LookRotation(face - position);
            look = Quaternion.Slerp(look, fright, Part(t, 0.5f, 0.7f)) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 90f) * 2.5f * rush);
        }
    }

    /// <summary>Reflex: one lantern lights up, and then another where nobody expected it.</summary>
    private sealed class LanternCorner : Corner
    {
        private const float Turn = 1.05f;
        private readonly GameObject[] lit = new GameObject[5], dark = new GameObject[5];
        private Light glow;
        private int chosen = -1;
        private float nextTurn;

        protected override void Furnish()
        {
            Place(Root, "Hub_Frame", Vector3.zero, 0f, 0.92f);
            for (int i = 0; i < lit.Length; i++)
            {
                Transform holder = new GameObject("Lantern " + i).transform;
                holder.SetParent(Root, false);
                holder.localPosition = new Vector3((i - 2) * 0.62f, 2.46f, 0f);
                // Two of them hang lower, so that they do not make a row.
                float size = i % 2 == 1 ? 1.55f : 1.15f;
                lit[i] = Place(holder, "Hub_Lantern_On", Vector3.zero, i * 40f, size)?.gameObject;
                dark[i] = Place(holder, "Hub_Lantern_Off", Vector3.zero, i * 40f, size)?.gameObject;
                if (lit[i] != null) lit[i].SetActive(false);
            }
            glow = Glow(Vector3.up * 1.6f, BerneoxPalette.Lantern, 7f);
            Choose(2);
        }

        private void Choose(int next)
        {
            for (int i = 0; i < lit.Length; i++)
            {
                if (lit[i] != null) lit[i].SetActive(i == next);
                if (dark[i] != null) dark[i].SetActive(i != next);
            }
            chosen = next;
            glow.transform.localPosition = Spot(next) + Vector3.forward * 0.5f;
        }

        private static Vector3 Spot(int i) => new Vector3((i - 2) * 0.62f, i % 2 == 1 ? 1.2f : 1.52f, 0f);

        public override void Live(SurvivalParticles sparks, float time, bool still, float night)
        {
            glow.intensity = 2.6f * Mathf.Lerp(0.3f, 1f, night);
            if (!still && time >= nextTurn)
            {
                nextTurn = time + Turn;
                Choose((chosen + Random.Range(1, lit.Length)) % lit.Length);
            }
            sparks.Eye(Root.TransformPoint(Spot(chosen)), 0.16f, BerneoxPalette.Lantern, Mathf.Max(0.3f, night));
        }

        private const int Blinks = 9;
        private int blink;

        public override float EntrySeconds => 1.25f;
        public override Color EntryColor => BerneoxPalette.Hex(0xFFE2A8);
        public override float Cover(float t) => Mathf.Pow(Mathf.InverseLerp(0.72f, 0.97f, t), 1.6f);
        public override void Begin(HubStage stage) => blink = -1;

        /// <summary>The lanterns blink faster and faster, all light up at once, and the last one is a flash.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            // Each blink is shorter than the one before.
            int now = Mathf.FloorToInt(Blinks * Mathf.Pow(Mathf.InverseLerp(0f, 0.6f, t), 1.5f));
            if (now != blink)
            {
                blink = now;
                if (now < Blinks) Choose(now * 2 % lit.Length);
                else for (int i = 0; i < lit.Length; i++) if (lit[i] != null) { lit[i].SetActive(true); if (dark[i] != null) dark[i].SetActive(false); }
                BerneoxSound.Play(now < Blinks ? Sfx.Tick : Sfx.Whoosh, 0.7f, 0f);
            }
            float rush = Mathf.InverseLerp(0.5f, 1f, t);
            glow.intensity = 3f + 14f * rush;
            if (blink >= Blinks) for (int i = 0; i < lit.Length; i++) stage.sparks.Eye(Root.TransformPoint(Spot(i)), 0.2f + 0.7f * rush, BerneoxPalette.Lantern, 1f);
            else stage.sparks.Eye(Root.TransformPoint(Spot(chosen)), 0.2f, BerneoxPalette.Lantern, 1f);
            Vector3 middle = Root.TransformPoint(Spot(2));
            position = Vector3.Lerp(position, Vector3.Lerp(position, middle, 0.94f), rush * rush * rush);
            look = Quaternion.Slerp(look, Quaternion.LookRotation(middle - position), Part(t, 0.4f, 0.8f));
        }
    }

    /// <summary>Memory: stones that show their sign two at a time.</summary>
    private sealed class StoneCorner : Corner
    {
        private const float Step = 1.3f, TurnSpeed = 420f;
        // Pairs in the order in which they turn: places counted by rows from the top.
        private static readonly int[] Order = { 0, 4, 2, 3, 1, 5 };
        private static readonly string[] Signs = { "Moon", "Star", "Leaf" };
        private readonly Transform[] stones = new Transform[6];
        private float start = -1f;

        protected override void Furnish()
        {
            Place(Root, "Hub_Rack", Vector3.zero, 0f, 0.98f);
            for (int i = 0; i < Order.Length; i++)
            {
                int spot = Order[i];
                stones[i] = Place(Root, "Hub_Stone_" + Signs[i / 2], new Vector3((spot % 3 - 1) * 0.82f, spot < 3 ? 2.02f : 0.98f, 0.02f), i < 4 ? 0f : 180f, 0.98f);
            }
        }

        public override void Live(SurvivalParticles sparks, float time, bool still, float night)
        {
            if (still) return;
            if (start < 0f) start = time;
            // Three steps to open, two to look, one to close.
            float step = (time - start) / Step % 6f;
            for (int i = 0; i < stones.Length; i++)
            {
                if (stones[i] == null) continue;
                bool open = step >= i / 2 && step < 5f;
                stones[i].localRotation = Quaternion.RotateTowards(stones[i].localRotation, Quaternion.Euler(0f, open ? 0f : 179f, 0f), TurnSpeed * Time.deltaTime);
            }
        }

        public override void Leave() => start = -1f;

        private const int Flying = 4;
        private Vector3 seat;
        private bool loose;

        public override float EntrySeconds => 1.35f;
        public override Color EntryColor => BerneoxPalette.Hex(0x2E3140);
        public override SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Card;
        public override float Cover(float t) => Mathf.InverseLerp(0.9f, 0.98f, t);

        public override void Begin(HubStage stage)
        {
            loose = false;
            if (stones[Flying] != null) seat = stones[Flying].localPosition;
            BerneoxSound.Play(Sfx.CardFlip, 0.7f);
        }

        /// <summary>Every stone turns in a wave, and the one in the middle comes off, turning, until it covers everything.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            for (int i = 0; i < stones.Length; i++)
            {
                if (stones[i] == null || i == Flying) continue;
                float wave = Part(t, 0.04f + Order[i] % 3 * 0.09f + Order[i] / 3 * 0.05f, 0.34f + Order[i] % 3 * 0.09f + Order[i] / 3 * 0.05f);
                stones[i].localRotation = Quaternion.Euler(0f, 540f * wave, 0f);
            }
            Transform chosen = stones[Flying];
            if (chosen == null) return;
            float fly = Mathf.InverseLerp(0.36f, 0.96f, t), close = fly * fly;
            if (fly > 0f && !loose)
            {
                loose = true;
                BerneoxSound.Play(Sfx.Whoosh, 0.8f);
            }
            Vector3 lens = Root.InverseTransformPoint(position);
            chosen.localPosition = Vector3.Lerp(seat, lens - new Vector3(0f, 0.02f, 0.3f), close) + Vector3.up * (0.5f * Mathf.Sin(fly * Mathf.PI) * (1f - close));
            // It always arrives showing its back, like a card before the game.
            chosen.localRotation = Quaternion.Euler(0f, 180f + 720f * Mathf.SmoothStep(0f, 1f, fly), 10f * Mathf.Sin(fly * Mathf.PI));
            look = Quaternion.Slerp(look, Quaternion.LookRotation(chosen.position - position), Part(t, 0.4f, 0.8f));
        }
    }

    /// <summary>Trivia: an owl that has read all of its books.</summary>
    private sealed class OwlCorner : Corner
    {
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
            owl = Stand(Root, "Animal_Owl", new Vector3(0f, Perch, 0f), 0f, Size, 0f);
            Place(Root, "Prop_Signpost", new Vector3(-1.5f, 0f, -1.4f), 200f, 0.95f);
            candle = Glow(new Vector3(-0.75f, 1.2f, 0.6f), BerneoxPalette.Lantern, 5f);
        }

        public override void Live(SurvivalParticles sparks, float time, bool still, float night)
        {
            candle.intensity = (1.7f + (still ? 0f : 0.5f * Mathf.PerlinNoise(time * 4f, 0.2f))) * Mathf.Lerp(0.2f, 1f, night);
            // It looks at one side and the other, as if waiting for an answer.
            if (owl != null && !still) owl.localRotation = Quaternion.Euler(0f, 16f * Mathf.Clamp(Mathf.Sin(time * 0.8f) * 3f, -1f, 1f), 0f);
        }

        private const float Perch = 1.32f, Size = 2.1f;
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

        /// <summary>It looks at us, opens its wings and comes straight to peck the screen.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            position += Root.TransformDirection(new Vector3(0f, 0f, -0.9f * Part(t, 0f, 0.4f)));
            if (owl == null) return;
            Animation player = owl.GetComponentInChildren<Animation>();
            Vector3 lens = Root.InverseTransformPoint(position), perch = new Vector3(0f, Perch, 0f);
            if (act == 0 && t >= 0.42f)
            {
                act = 1;
                BerneoxSound.Play(Sfx.Wings, 1f);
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
            // First it stops moving its head: it has seen us.
            Quaternion facing = Quaternion.LookRotation(new Vector3(lens.x, 0f, lens.z));
            owl.localRotation = Quaternion.Slerp(owl.localRotation, facing, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            float crouch = Part(t, 0.3f, 0.4f) * (1f - Part(t, 0.4f, 0.46f)), fly = Mathf.InverseLerp(0.44f, 0.95f, t), near = fly * fly;
            owl.localScale = new Vector3(1f + 0.12f * crouch, 1f - 0.2f * crouch, 1f + 0.12f * crouch) * Size;
            // The beak is what arrives: a little under the lens and in front of it.
            Vector3 end = lens + new Vector3(0f, -0.74f, -0.42f);
            owl.localPosition = Vector3.Lerp(perch, end, near) + Vector3.up * (0.75f * Mathf.Sin(fly * Mathf.PI) * (1f - near));
            Vector3 head = Root.TransformPoint(owl.localPosition + Vector3.up * 0.7f);
            if (t < 0.46f)
                foreach (float side in new[] { -0.1f, 0.1f }) stage.sparks.Eye(Root.TransformPoint(owl.localPosition + new Vector3(side, 0.7f, 0.24f)), 0.1f, BerneoxPalette.Lantern, Part(t, 0.12f, 0.3f));
            look = Quaternion.Slerp(look, Quaternion.LookRotation(head - position), Part(t, 0.1f, 0.6f)) * Quaternion.Euler(-4f * near, 0f, Mathf.Sin(t * 60f) * 1.5f * near);
        }
    }

    /// <summary>¿Qué prefieres?: two doors, and light behind both.</summary>
    private sealed class DoorCorner : Corner
    {
        private Light warm, cold;

        public override float HalfWidth => 0.27f;

        protected override void Furnish()
        {
            Place(Root, "Hub_Door_Warm", new Vector3(0.88f, 0f, 0f), -10f, 0.86f);
            Place(Root, "Hub_Door_Cold", new Vector3(-0.88f, 0f, 0f), 10f, 0.86f);
            warm = Glow(new Vector3(0.8f, 1.3f, 1.1f), BerneoxPalette.Lantern, 5f);
            cold = Glow(new Vector3(-0.8f, 1.3f, 1.1f), BerneoxPalette.Hex(0x7CF0D8), 5f);
        }

        public override void Live(SurvivalParticles sparks, float time, bool still, float night)
        {
            // The two call in turns.
            float sway = still ? 0f : Mathf.Sin(time * 1.1f), level = Mathf.Lerp(0.3f, 1f, night);
            warm.intensity = (2.4f + sway) * level;
            cold.intensity = (2.4f - sway) * level;
        }

        private bool warmDoor;

        public override float EntrySeconds => 1.45f;
        public override Color EntryColor => warmDoor ? BerneoxPalette.Hex(0xFFD08A) : BerneoxPalette.Hex(0xA6F7E2);
        public override SceneCurtain.Opening EntryOpening => SceneCurtain.Opening.Doors;
        public override float Cover(float t) => Mathf.InverseLerp(0.74f, 0.96f, t);

        /// <summary>Nobody asks which one: the first choice of the game is not made by the player.</summary>
        public override void Begin(HubStage stage)
        {
            warmDoor = Random.value < 0.5f;
            BerneoxSound.Play(Sfx.Creak, 0.8f);
        }

        /// <summary>One of the doors shines, and the camera walks up its steps and through it.</summary>
        public override void Enter(float t, HubStage stage, ref Vector3 position, ref Quaternion look)
        {
            float side = warmDoor ? 1f : -1f, pull = Part(t, 0.05f, 0.5f), through = Mathf.InverseLerp(0.4f, 1f, t);
            warm.intensity = warmDoor ? 2.4f + 5f * pull : 2.4f * (1f - pull);
            cold.intensity = warmDoor ? 2.4f * (1f - pull) : 2.4f + 5f * pull;
            Vector3 way = Quaternion.Euler(0f, -10f * side, 0f) * Vector3.forward, door = new Vector3(0.88f * side, 1.35f, 0f);
            Vector3 start = Root.InverseTransformPoint(position), front = door + way * 2.4f;
            // A bend first, to stand in front of the opening, and then straight in.
            Vector3 at = Vector3.Lerp(Vector3.Lerp(start, front, pull), door + way * 0.12f, through * through);
            position = Root.TransformPoint(at + Vector3.up * (Mathf.Sin(t * 22f) * 0.03f * (1f - through)));
            Vector3 goal = Root.TransformPoint(door - way * 0.4f);
            look = Quaternion.Slerp(look, Quaternion.LookRotation(goal - position), Part(t, 0f, 0.45f));
            for (int i = 0; i < 2; i++)
                stage.sparks.AddFirefly(Root.TransformPoint(door + way * 0.3f + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.9f, 0.8f), 0f)));
        }
    }
}
