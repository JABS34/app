using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

public enum DriftKind { Light, Petal, Flake, Bubble }

/// <summary>
/// Smoke, embers, fireflies, falling leaves, chips and dust. All of them are squares of a single mesh,
/// which is one draw call however many there are. Only those that the camera sees are written, and only
/// what is written travels to the graphics card.
/// </summary>
[DefaultExecutionOrder(60)]
public sealed class SurvivalParticles : MonoBehaviour
{
    private const int Limit = 420;
    private const int MarkLimit = 160;
    private const int Quads = Limit + MarkLimit;
    private const int ScarLimit = 14;
    private const float ScarSeconds = 45f, ScarFade = 12f;
    /// <summary>Never more than two flashes in a second: more could harm whoever is sensitive to them.</summary>
    private const float FlashGap = 0.5f, FlashSeconds = 0.3f;
    private const float SmokeRange = 48f;
    private const float FireRange = 34f;
    private const float HintRange = 15f;
    private const float Soft = 0f, Leaf = 1f, Ring = 2f;
    /// <summary>From the middle of a square to its corner, and the same for a leaf, which is longer.</summary>
    private const float Diagonal = 1.42f, LeafDiagonal = 1.9f;
    private const MeshUpdateFlags Trusted = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

    private static readonly Color Soil = Linear(0x6B5238), Dirt = Linear(0xA48B68), Smoke = Linear(0xB9B4C4), Spore = Linear(0x9FC46A), Pollen = Linear(0xB9E04A);
    private static readonly Color Bark = Linear(0x9A6B3E), Splinter = Linear(0xD9B27C), Stone = Linear(0xAEB2BE), Blade = Linear(0x8FB350), Spark = Linear(0xFFB45C);
    private static readonly Color Ember = Linear(0xFF8A3C), Firefly = Linear(0xD8FF8A), White = Color.white, Burnt = Linear(0x1D1712);
    private static readonly Color PollenLight = BerneoxPalette.Hex(0xC9F05A);
    private static readonly Color[] Leaves = { Linear(0xD98A3A), Linear(0xC9A23C), Linear(0xA8582E), Linear(0x8FA23C) };

    private readonly Particle[] particles = new Particle[Limit];
    private readonly Mark[] marks = new Mark[MarkLimit];
    private readonly Corner[] corners = new Corner[Quads * 4];
    private int live;
    private int markCount;
    private Mesh mesh;
    private MeshRenderer view;
    private Transform eye;
    private float nextSmoke, nextEmber, nextFirefly, nextLeaf;
    private readonly Scar[] scars = new Scar[ScarLimit];
    private int nextScar;
    private Light flash;
    private float flashLevel, flashPower, nextFlash;

    public static SurvivalParticles Current { get; private set; }

    private void Awake()
    {
        Material paint = BerneoxModels.GetMaterial("Spark");
        if (paint == null)
        {
            // Without its shader the squares would be opaque; the run is complete without them.
            enabled = false;
            return;
        }
        Current = this;
        var triangles = new ushort[Quads * 6];
        for (int i = 0, t = 0; i < Quads; i++)
        {
            int a = i * 4;
            triangles[t++] = (ushort)a; triangles[t++] = (ushort)(a + 1); triangles[t++] = (ushort)(a + 2);
            triangles[t++] = (ushort)a; triangles[t++] = (ushort)(a + 2); triangles[t++] = (ushort)(a + 3);
        }
        mesh = new Mesh { name = "Particles" };
        mesh.MarkDynamic();
        mesh.SetVertexBufferParams(corners.Length, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3));
        mesh.SetIndexBufferParams(triangles.Length, IndexFormat.UInt16);
        mesh.SetIndexBufferData(triangles, 0, 0, triangles.Length);
        mesh.subMeshCount = 1;
        GameObject holder = new GameObject("Particles");
        holder.transform.SetParent(transform, false);
        holder.AddComponent<MeshFilter>().sharedMesh = mesh;
        view = holder.AddComponent<MeshRenderer>();
        view.sharedMaterial = paint;
        view.shadowCastingMode = ShadowCastingMode.Off;
        view.receiveShadows = false;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (mesh != null) Destroy(mesh);
    }

    // ---- What the game asks for -----------------------------------------------------------------

    /// <summary>A blow that lands: dry leaves and spores fly off, nothing else.</summary>
    public void Blow(Vector3 at, Vector3 away, bool heavy)
    {
        int count = heavy ? 12 : 7;
        for (int i = 0; i < count; i++)
            Add(at + Random.insideUnitSphere * 0.15f, away * Random.Range(1.2f, 3.4f) + Random.insideUnitSphere * 1.8f + Vector3.up * 1.4f,
                Random.Range(0.35f, 0.7f), 0.09f, 0.05f, i % 3 == 0 ? Spore : Leaves[Random.Range(0, Leaves.Length)], 1f, Leaf, 6.5f);
        for (int i = 0; i < 3; i++) Add(at, away * 0.6f + Random.insideUnitSphere * 0.7f, 0.4f, 0.16f, 0.5f, Spore * 0.8f, 0.5f, Soft, -0.4f);
        Add(at, Vector3.zero, heavy ? 0.2f : 0.13f, heavy ? 0.5f : 0.3f, heavy ? 1.1f : 0.6f, heavy ? Spark : White * 0.8f, 0f, heavy ? Ring : Soft, 0f);
    }

    /// <summary>What flies out where a limb comes off: old wood, leaves and spores.</summary>
    public void Sever(Vector3 at, Vector3 away, float size)
    {
        for (int i = 0; i < 9; i++)
            Add(at + Random.insideUnitSphere * 0.08f, away * Random.Range(0.6f, 2.2f) + Random.insideUnitSphere * 1.6f + Vector3.up * 2.1f,
                Random.Range(0.45f, 0.85f), 0.075f * size, 0.05f * size, i % 3 == 0 ? Splinter : Bark, 1f, Leaf, 8f);
        for (int i = 0; i < 8; i++)
            Add(at, away * 0.4f + Random.insideUnitSphere * 1.1f, Random.Range(0.5f, 1.1f), 0.08f, 0.05f, i % 2 == 0 ? Spore : Leaves[i % Leaves.Length], 1f, Leaf, 2.4f);
        for (int i = 0; i < 3; i++) Add(at, away * 0.5f + Random.insideUnitSphere * 0.5f, 0.6f, 0.18f * size, 0.6f * size, Spore * 0.7f, 0.5f, Soft, -0.5f);
    }

    /// <summary>A wall that is hit loses splinters, and one that gives way flies to pieces along its whole width.</summary>
    public void Planks(Vector3 at, Vector3 along, bool gone)
    {
        int count = gone ? 26 : 5;
        for (int i = 0; i < count; i++)
            Add(at + along * Random.Range(-1f, 1f) + Vector3.up * Random.Range(-0.7f, 0.9f), Random.insideUnitSphere * (gone ? 3.2f : 1.8f) + Vector3.up * (gone ? 2.6f : 1.2f),
                Random.Range(0.5f, gone ? 1.5f : 0.8f), gone ? Random.Range(0.08f, 0.2f) : 0.07f, 0.06f, i % 3 == 0 ? Splinter : Bark, 1f, Leaf, 8f);
        if (!gone) return;
        for (int i = 0; i < 5; i++) Add(at + along * (i * 0.4f - 0.8f) - Vector3.up * 0.7f, Random.insideUnitSphere * 0.6f + Vector3.up * 0.4f, Random.Range(0.7f, 1.2f), 0.4f, 1.3f, Dirt, 0.4f, Soft, -0.1f);
    }

    /// <summary>The light that a weapon leaves behind, from one side to the other or from above.</summary>
    /// <param name="side">1 from right to left, -1 the other way, 0 straight down and 2 all the way round.</param>
    public void Slash(Vector3 center, Vector3 forward, float reach, float side, Color color, float level)
    {
        Color tone = color.linear * level;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        bool falls = side == 0f, around = side > 1f;
        int pieces = around ? 16 : 9;
        float from = around ? 0f : falls ? 100f : 74f, sweep = around ? 360f : falls ? 118f : 148f;
        for (int i = 0; i < pieces; i++)
        {
            float share = i / (pieces - 1f), angle = (from - sweep * share) * Mathf.Deg2Rad * (side < 0f ? -1f : 1f);
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector3 out1 = falls ? forward * cos + Vector3.up * sin : forward * cos + right * sin;
            Vector3 along = falls ? forward * sin - Vector3.up * cos : forward * sin - right * cos;
            float thick = 0.05f + 0.13f * Mathf.Sin(share * Mathf.PI);
            Streak(center + out1 * reach, along * (reach * sweep / pieces * 0.0148f), out1 * thick, 0.13f + 0.07f * share, share * (around ? 0.16f : 0.07f), tone);
        }
    }

    /// <summary>A bolt between two points, with its light at the end.</summary>
    public void Bolt(Vector3 from, Vector3 to, Color color)
    {
        const int joints = 6;
        Color tone = color.linear;
        Vector3 way = to - from, last = from;
        float bend = Mathf.Min(0.55f, way.magnitude * 0.13f);
        for (int i = 1; i <= joints; i++)
        {
            Vector3 next = i == joints ? to : from + way * (i / (float)joints) + Random.insideUnitSphere * bend;
            Vector3 half = (next - last) * 0.5f, middle = last + half;
            Vector3 across = eye != null ? Vector3.Cross(half, eye.position - middle).normalized : Vector3.up;
            Streak(middle, half * 1.35f, across * 0.05f, 0.2f, 0f, White * 2.2f);
            Streak(middle, half * 1.5f, across * 0.17f, 0.3f, 0f, tone * 1.1f);
            last = next;
        }
        Add(to, Vector3.zero, 0.24f, 0.9f, 0.3f, tone * 1.4f, 0f, Soft, 0f);
        Flash(to, color, 9f, 5f);
        if (from.y - to.y > 3f) Burn(to, 0.8f);
        for (int i = 0; i < 5; i++) Add(to, Random.insideUnitSphere * 3.4f + Vector3.up * 1.2f, Random.Range(0.25f, 0.5f), 0.05f, 0.01f, tone * 1.8f, 0f, Soft, 5f);
    }

    /// <summary>A small burst of seeds: the same spores as a bloater, but on the side of the survivor.</summary>
    public void Seeds(Vector3 at, float radius)
    {
        at = ForestGround.Floor(at, 0.06f);
        Add(at, Vector3.zero, 0.36f, radius * 0.35f, radius * 1.05f, Firefly * 0.9f, 0f, Ring, 0f, true);
        Add(at + Vector3.up * 0.7f, Vector3.zero, 0.2f, radius * 0.35f, radius * 0.7f, Firefly * 0.7f, 0f, Soft, 0f);
        for (int i = 0; i < 9; i++)
            Add(at + Vector3.up * 0.7f, Quaternion.Euler(Random.Range(-50f, 0f), i * 40f + Random.Range(0f, 25f), 0f) * Vector3.forward * (radius * Random.Range(1.6f, 2.6f)), Random.Range(0.3f, 0.6f),
                0.08f, 0.03f, i % 2 == 0 ? Firefly : Blade, i % 2 == 0 ? 0f : 1f, i % 2 == 0 ? Soft : Leaf, 5f);
    }

    /// <summary>One lick of a small fire on the ground. Call it now and then while it burns.</summary>
    public void Lick(Vector3 at) =>
        Add(at + new Vector3(Random.Range(-0.35f, 0.35f), 0.08f, Random.Range(-0.35f, 0.35f)), new Vector3(0f, Random.Range(0.9f, 1.7f), 0f), Random.Range(0.28f, 0.5f), 0.2f, 0.04f, Ember * 0.9f, 0f, Soft, -0.6f);

    /// <summary>Bits of what is being worked.</summary>
    public void Chips(Vector3 at, ItemId item)
    {
        Color color = item == ItemId.Wood ? Bark : item == ItemId.Stone ? Stone : item == ItemId.Scrap ? Spark : Blade;
        for (int i = 0; i < 7; i++)
            Add(at + Random.insideUnitSphere * 0.2f, Random.insideUnitSphere * 1.7f + Vector3.up * 1.9f, Random.Range(0.35f, 0.65f), 0.07f, 0.04f,
                item == ItemId.Wood && i % 2 == 0 ? Splinter : color, item == ItemId.Scrap ? 0f : 1f, item == ItemId.Stone || item == ItemId.Scrap ? Soft : Leaf, 8f);
    }

    /// <summary>Leaves that fall when a tree comes down.</summary>
    public void Shed(Vector3 at)
    {
        for (int i = 0; i < 16; i++)
            Add(at + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(0.5f, 2.6f), Random.Range(-1.4f, 1.4f)), Random.insideUnitSphere * 1.2f, Random.Range(0.9f, 1.8f),
                0.1f, 0.08f, i % 2 == 0 ? Blade : Leaves[i % Leaves.Length], 1f, Leaf, 1.6f);
    }

    /// <summary>Earth thrown up by whoever climbs out of it.</summary>
    public void Dig(Vector3 at, float size)
    {
        for (int i = 0; i < 5; i++)
            Add(at + new Vector3(Random.Range(-0.4f, 0.4f), 0.05f, Random.Range(-0.4f, 0.4f)) * size, new Vector3(Random.Range(-1f, 1f), Random.Range(1.6f, 3.2f), Random.Range(-1f, 1f)),
                Random.Range(0.4f, 0.7f), 0.11f * size, 0.07f * size, Soil, 1f, Soft, 9f);
        Dust(at, 2, size);
    }

    public void Dust(Vector3 at, int count, float size)
    {
        for (int i = 0; i < count; i++)
            Add(at + new Vector3(Random.Range(-0.3f, 0.3f), 0.1f, Random.Range(-0.3f, 0.3f)) * size, new Vector3(Random.Range(-0.6f, 0.6f), 0.35f, Random.Range(-0.6f, 0.6f)) * size,
                Random.Range(0.45f, 0.8f), 0.14f * size, 0.55f * size, Dirt, 0.3f, Soft, -0.2f);
    }

    public void Sparkle(Vector3 at, Color color)
    {
        for (int i = 0; i < 9; i++)
            Add(at + Random.insideUnitSphere * 0.25f, Random.insideUnitSphere * 1.1f + Vector3.up * 1.2f, Random.Range(0.4f, 0.8f), 0.07f, 0.02f, color.linear, 0f, Soft, 1.4f);
    }

    /// <summary>The wave of a blow against the ground.</summary>
    public void Shock(Vector3 at, float radius)
    {
        at = ForestGround.Floor(at, 0.06f);
        Burn(at, radius * 0.75f);
        Add(at, Vector3.zero, 0.5f, radius * 0.4f, radius * 1.15f, Dirt, 0.6f, Ring, 0f, true);
        for (int i = 0; i < 14; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 360f / 14f, 0f) * Vector3.forward;
            Add(at + way * radius * 0.5f, way * 3.2f + Vector3.up * 1.4f, Random.Range(0.5f, 0.8f), 0.25f, 0.9f, Dirt, 0.55f, Soft, 1.2f);
        }
    }

    /// <summary>A bloater that bursts: a cloud of spores, and nothing else.</summary>
    public void Spores(Vector3 at, float radius)
    {
        at = ForestGround.Floor(at, 0.06f);
        Flash(at + Vector3.up * 1.2f, PollenLight, radius * 3.2f, 6f);
        Burn(at, radius * 0.8f);
        Add(at, Vector3.zero, 0.55f, radius * 0.3f, radius * 1.05f, Pollen, 0f, Ring, 0f, true);
        Add(at + Vector3.up, Vector3.zero, 0.22f, radius * 0.4f, radius * 0.9f, Pollen, 0f, Soft, 0f);
        for (int i = 0; i < 22; i++)
        {
            Vector3 way = Quaternion.Euler(Random.Range(-60f, 4f), i * 360f / 22f * 3f, 0f) * Vector3.forward;
            Add(at + Vector3.up * 0.8f + way * 0.4f, way * Random.Range(1.4f, radius), Random.Range(0.9f, 1.9f), 0.35f, Random.Range(0.8f, 1.5f), i % 3 == 0 ? Pollen * 0.8f : Spore * 0.75f, 0.42f, Soft, 0.25f);
        }
        for (int i = 0; i < 26; i++)
            Add(at + Vector3.up + Random.insideUnitSphere * 0.4f, Random.insideUnitSphere * 5.5f + Vector3.up * 2.4f, Random.Range(0.6f, 1.6f), 0.07f, 0.03f, Pollen, 0f, Soft, 4f);
    }

    /// <summary>What bursts lights up everything around it for a moment: the ground, the trees and whoever is near.</summary>
    public void Flash(Vector3 at, Color color, float reach, float power)
    {
        if (BerneoxPreferences.ReducedMotion || Time.time < nextFlash || !SceneryView.Sees(at, reach)) return;
        nextFlash = Time.time + FlashGap;
        if (flash == null)
        {
            flash = new GameObject("Flash").AddComponent<Light>();
            flash.transform.SetParent(transform, false);
            flash.type = LightType.Point;
            flash.shadows = LightShadows.None;
        }
        at.y = Mathf.Max(at.y, ForestGround.HeightAt(at.x, at.z) + 0.9f);
        flash.transform.position = at;
        flash.color = color;
        flash.range = reach;
        flashPower = power;
        flashLevel = 1f;
        flash.intensity = power;
        flash.enabled = true;
    }

    /// <summary>The ground remembers for a while where something burst or fell on it.</summary>
    public void Burn(Vector3 at, float radius)
    {
        at = ForestGround.Floor(at, 0.03f);
        scars[nextScar] = new Scar { Position = at, Radius = radius, Until = Time.time + ScarSeconds };
        nextScar = (nextScar + 1) % ScarLimit;
    }

    private void Remember()
    {
        float time = Time.time;
        for (int i = 0; i < ScarLimit; i++)
        {
            float left = scars[i].Until - time;
            if (left <= 0f) continue;
            float level = Mathf.Min(1f, left / ScarFade);
            AddMark(scars[i].Position, scars[i].Radius, Burnt, 0.72f * level, Soft);
            AddMark(scars[i].Position, scars[i].Radius * 0.5f, Burnt, 0.5f * level, Soft);
        }
        if (flashLevel <= 0f) return;
        flashLevel = Mathf.Max(0f, flashLevel - Time.deltaTime / FlashSeconds);
        flash.intensity = flashPower * flashLevel * flashLevel;
        if (flashLevel <= 0f) flash.enabled = false;
    }

    /// <summary>The wave of a scream, which runs along the ground.</summary>
    public void Wave(Vector3 at, float radius, Color color)
    {
        at = ForestGround.Floor(at, 0.06f);
        for (int i = 0; i < 3; i++) Add(at, Vector3.zero, 0.5f + i * 0.28f, 0.4f, radius * (0.45f + i * 0.27f), color.linear * 0.8f, 0f, Ring, 0f, true);
    }

    /// <summary>A ring on the ground for this frame only: call it while it has to be seen.</summary>
    public void Outline(Vector3 at, float radius, Color color, float level) => AddMark(at, radius, color.linear * level, 0f, Ring);

    /// <summary>One eye in the dark, for this frame only. It faces the camera.</summary>
    public void Eye(Vector3 at, float radius, Color color, float open)
    {
        if (open <= 0f) return;
        AddMark(at, radius, color.linear * 2.4f, 0f, Soft, open);
        AddMark(at, radius * 3.2f, color.linear * (0.16f * open), 0f, Soft, 1f);
    }

    /// <summary>A soft pool of light on the ground for this frame only.</summary>
    public void Glow(Vector3 at, float radius, Color color, float level) => AddMark(at, radius, color.linear * level, 0f, Soft);

    /// <summary>The soft light around a lamp, for this frame only. It faces the camera.</summary>
    public void Halo(Vector3 at, float radius, Color color, float level)
    {
        if (level > 0f) AddMark(at, radius, color.linear * level, 0f, Soft, 1f);
    }

    /// <summary>One spark that flies off.</summary>
    public void Fling(Vector3 at, Vector3 speed, Color color) => Add(at, speed, Random.Range(0.45f, 1.1f), 0.06f, 0.015f, color.linear * 1.6f, 0f, Soft, 0.6f);

    /// <summary>Sparks and smoke of a campfire. Call it every frame.</summary>
    public void Embers(Vector3 fire)
    {
        if (Time.time < nextEmber) return;
        nextEmber = Time.time + Random.Range(0.08f, 0.2f);
        Add(fire + Random.insideUnitSphere * 0.25f, new Vector3(Random.Range(-0.3f, 0.5f), Random.Range(1.1f, 2f), Random.Range(-0.3f, 0.5f)), Random.Range(0.9f, 1.7f),
            0.045f, 0.015f, Ember, 0f, Soft, -0.3f);
        if (Random.value < 0.4f) Add(fire + Vector3.up * 0.7f, new Vector3(0.25f, 0.9f, 0.2f), 2.6f, 0.3f, 1.3f, Smoke * 0.55f, 0.22f, Soft, -0.05f);
    }

    /// <summary>Something that floats in the air of a landscape: a light, a petal, a flake or a bubble.</summary>
    public void Drift(Vector3 at, Vector3 speed, float life, float size, Color color, DriftKind kind) =>
        Add(at, speed, life, size, size, color.linear * (kind == DriftKind.Light ? 1.5f : 1f), kind == DriftKind.Petal ? 1f : kind == DriftKind.Flake ? 0.9f : 0f, kind == DriftKind.Petal ? Leaf : kind == DriftKind.Bubble ? Ring : Soft, 0f);

    public void AddFirefly(Vector3 at) =>
        Add(at, new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.1f, 0.2f), Random.Range(-0.35f, 0.35f)), Random.Range(2.5f, 4.5f), 0.05f, 0.05f, Firefly, 0f, Soft, 0f);

    // ---- What happens by itself -----------------------------------------------------------------

    private void Update()
    {
        if (eye == null && Camera.main != null) eye = Camera.main.transform;
        SurvivalSession session = SurvivalSession.Current;
        // Without a run they only show what they are asked for: the start screen uses them too.
        if (session == null || SurvivalWorld.Current == null || Time.deltaTime <= 0f) return;
        Vector3 player = session.Player.transform.position;
        Remember();
        Fire(player);
        Hints(session, player);
        if (!BerneoxPreferences.ReducedMotion) Air(session, player);
    }

    private void Fire(Vector3 player)
    {
        float time = Time.time;
        Vector3 fire = new Vector3(ForestPlan.FireX, 0.5f, ForestPlan.FireZ);
        if ((fire - player).sqrMagnitude < FireRange * FireRange) Embers(fire);
        if (time < nextSmoke) return;
        nextSmoke = time + 0.32f;
        foreach (Vector3 chimney in SurvivalWorld.Current.Places.Chimneys)
            if ((chimney - player).sqrMagnitude < SmokeRange * SmokeRange)
                Add(chimney, new Vector3(0.35f + Random.Range(-0.1f, 0.1f), 0.85f, 0.25f), 4.2f, 0.35f, 1.9f, Smoke * Mathf.Lerp(0.95f, 0.4f, ForestSky.Night), 0.42f, Soft, -0.02f);
    }

    /// <summary>What can be picked up or searched glows softly when it is near. Nothing floats.</summary>
    private void Hints(SurvivalSession session, Vector3 player)
    {
        float beat = BerneoxPreferences.ReducedMotion ? 0.75f : 0.65f + 0.25f * Mathf.Sin(Time.time * 3.2f);
        IReadOnlyList<SurvivalInteractable> items = SurvivalInteractable.Glowing;
        for (int i = 0; i < items.Count; i++)
        {
            SurvivalInteractable item = items[i];
            Vector3 place = item.transform.position;
            if ((place - player).sqrMagnitude > HintRange * HintRange || !SceneryView.Sees(place, 1f)) continue;
            Color? glow = item.Glow;
            if (!glow.HasValue) continue;
            bool loot = item is PrototypeResourcePickup;
            place.y -= item.LiftOfGlow;
            Color color = glow.Value;
            bool chosen = session.Interactor.Target == item;
            Glow(place, loot ? 0.75f : 0.9f, color, beat * 0.5f);
            Outline(place, loot ? 0.62f : 0.8f, color, chosen ? 0.9f : beat * 0.45f);
        }
    }

    private void Air(SurvivalSession session, Vector3 player)
    {
        float time = Time.time, night = ForestSky.Night;
        if (night < 0.4f && time >= nextLeaf)
        {
            nextLeaf = time + Random.Range(0.12f, 0.4f);
            Vector3 at = player + new Vector3(Random.Range(-13f, 9f), Random.Range(3.5f, 6f), Random.Range(-13f, 9f));
            Add(at, new Vector3(Random.Range(0.4f, 1.1f), -0.75f, Random.Range(0.2f, 0.7f)), 6f, 0.075f, 0.075f, Leaves[Random.Range(0, Leaves.Length)], 1f, Leaf, 0f);
        }
        // Pollen in the light by day, fireflies when it goes away.
        if (time < nextFirefly) return;
        nextFirefly = time + (night > 0.2f ? 0.16f : 0.3f);
        Vector3 near = player + new Vector3(Random.Range(-12f, 12f), Random.Range(0.4f, 2.4f), Random.Range(-12f, 12f));
        Vector3 drift = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.1f, 0.2f), Random.Range(-0.35f, 0.35f));
        if (night > 0.2f) Add(near, drift, Random.Range(2.5f, 4.5f), 0.07f, 0.07f, Firefly * (session.Horde.HordeActive ? 0.5f : 1.1f), 0f, Soft, 0f);
        else Add(near, drift * 0.6f, 5f, 0.028f, 0.028f, White * 0.55f, 0f, Soft, 0f);
    }

    // ---- The mesh -------------------------------------------------------------------------------

    private void Add(Vector3 position, Vector3 velocity, float life, float from, float to, Color color, float cover, float shape, float weight, bool flat = false)
    {
        if (mesh == null || live >= Limit) return;
        particles[live++] = new Particle
        {
            Position = position, Velocity = velocity, Life = life, From = from, To = to, Color = color, Cover = cover, Shape = shape, Weight = weight, Flat = flat,
            Angle = shape == Leaf ? Random.value * 6.28f : 0f, Spin = shape == Leaf ? Random.Range(-5f, 5f) : 0f
        };
    }

    /// <summary>A stretched light that stays in its place and goes out.</summary>
    /// <param name="along">From its middle to its end, and the same for its width.</param>
    private void Streak(Vector3 middle, Vector3 along, Vector3 across, float life, float delay, Color color)
    {
        if (mesh == null || live >= Limit) return;
        particles[live++] = new Particle { Position = middle, Velocity = along, Across = across, Life = life, Age = -delay, Color = color, IsStreak = true };
    }

    /// <param name="open">Zero for what lies on the ground; otherwise it faces the camera, this open.</param>
    private void AddMark(Vector3 at, float radius, Color color, float cover, float shape, float open = 0f)
    {
        if (mesh == null || markCount >= MarkLimit) return;
        marks[markCount++] = new Mark { Position = at, Radius = radius, Color = color, Cover = cover, Shape = shape, Open = open };
    }

    private void LateUpdate()
    {
        if (eye == null) { markCount = 0; return; }
        float delta = Time.deltaTime;
        for (int i = live - 1; i >= 0; i--)
        {
            ref Particle p = ref particles[i];
            p.Age += delta;
            if (p.Age >= p.Life) { p = particles[--live]; continue; }
            if (p.IsStreak) continue;
            p.Velocity += Vector3.down * p.Weight * delta;
            p.Position += p.Velocity * delta;
            if (p.Weight > 0f && p.Velocity.y < 0f)
            {
                float floor = ForestGround.HeightAt(p.Position.x, p.Position.z) + 0.04f;
                if (p.Position.y < floor) { p.Position.y = floor; p.Velocity = Vector3.zero; p.Spin = 0f; }
            }
            p.Angle += p.Spin * delta;
        }

        int quad = 0;
        Vector3 right = eye.right, up = eye.up;
        for (int i = 0; i < markCount; i++)
        {
            Mark mark = marks[i];
            if (!SceneryView.Sees(mark.Position, mark.Radius * Diagonal)) continue;
            if (mark.Open > 0f)
            {
                Put(quad++, mark.Position, right * mark.Radius, up * (mark.Radius * mark.Open), mark.Color, mark.Cover, mark.Shape);
                continue;
            }
            // Slightly different heights keep rings that overlap from flickering.
            Vector3 center = mark.Position + Vector3.up * (0.02f + i * 0.0015f);
            // What lies on a slope leans with it.
            ForestGround.Lean(center, out Vector3 aside, out Vector3 ahead);
            Put(quad++, center, aside * mark.Radius, ahead * mark.Radius, mark.Color, mark.Cover, mark.Shape);
        }
        markCount = 0;
        for (int i = 0; i < live; i++)
        {
            ref Particle p = ref particles[i];
            if (p.IsStreak)
            {
                if (p.Age < 0f || !SceneryView.Sees(p.Position, 1f)) continue;
                float left = 1f - p.Age / p.Life;
                Put(quad++, p.Position, p.Velocity, p.Across * (0.35f + 0.65f * left), p.Color * (left * left), 0f, Soft);
                continue;
            }
            float t = p.Age / p.Life, size = Mathf.Lerp(p.From, p.To, t);
            if (!SceneryView.Sees(p.Position, size * LeafDiagonal)) continue;
            float level = Mathf.Min(1f, t * 8f) * Mathf.Min(1f, (1f - t) * 2.5f);
            Vector3 a = right, b = up;
            if (p.Flat) ForestGround.Lean(p.Position, out a, out b);
            if (p.Shape == Leaf)
            {
                float cos = Mathf.Cos(p.Angle), sin = Mathf.Sin(p.Angle);
                Vector3 turned = a * cos + b * sin;
                b = (b * cos - a * sin) * 1.6f;
                // Turning over shows the leaf thin and wide.
                a = turned * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(p.Angle * 1.7f + 1f)));
            }
            Put(quad++, p.Position, a * size, b * size, p.Color * level, p.Cover * level, p.Shape);
        }
        view.enabled = quad > 0;
        if (quad == 0) return;
        Bounds around = new Bounds(eye.position, Vector3.one * 160f);
        mesh.SetVertexBufferData(corners, 0, 0, quad * 4, 0, Trusted);
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, quad * 6) { bounds = around, vertexCount = quad * 4 }, Trusted);
        mesh.bounds = around;
    }

    private void Put(int quad, Vector3 center, Vector3 right, Vector3 up, Color color, float cover, float shape)
    {
        // Colour is already multiplied by how much it covers; without cover it only adds light.
        if (cover > 0f) { color.r *= cover; color.g *= cover; color.b *= cover; }
        color.a = cover;
        int i = quad * 4;
        corners[i] = new Corner { Position = center - right - up, Color = color, Shape = new Vector3(-1f, -1f, shape) };
        corners[i + 1] = new Corner { Position = center - right + up, Color = color, Shape = new Vector3(-1f, 1f, shape) };
        corners[i + 2] = new Corner { Position = center + right + up, Color = color, Shape = new Vector3(1f, 1f, shape) };
        corners[i + 3] = new Corner { Position = center + right - up, Color = color, Shape = new Vector3(1f, -1f, shape) };
    }

    private static Color Linear(int rgb) => BerneoxPalette.Hex(rgb).linear;

    /// <summary>A corner just as the graphics card reads it: the order of the fields is the one given to the mesh.</summary>
    private struct Corner
    {
        public Vector3 Position;
        public Color Color;
        public Vector3 Shape;
    }

    private struct Particle
    {
        /// <summary>A streak does not move: its velocity is the way it is stretched in.</summary>
        public Vector3 Position, Velocity, Across;
        public Color Color;
        public float Age, Life, From, To, Cover, Shape, Weight, Angle, Spin;
        public bool Flat, IsStreak;
    }

    private struct Scar
    {
        public Vector3 Position;
        public float Radius, Until;
    }

    private struct Mark
    {
        public Vector3 Position;
        public Color Color;
        public float Radius, Cover, Shape, Open;
    }
}
