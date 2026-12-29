using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The forest plays with whoever walks through it: eyes between the trees that go out when somebody
/// comes near, steps that stop a moment after yours, scarecrows that have turned when you look again,
/// lanterns that fail and a heart that is heard.
/// None of it hurts, and nothing blinks for whoever asked for less motion.
/// </summary>
public sealed class ForestDread : MonoBehaviour
{
    private const int Pairs = 5;
    private const float NearestEyes = 15f, FarthestEyes = 34f, ShyDistance = 12f;
    private const float AloneDistance = 9f, HouseDistance = 9f;
    private const float FailSeconds = 1.5f;
    private const float WeakHealth = 0.3f;
    private const float StrideBehind = 1.9f, StopSeconds = 0.45f, BehindDistance = 3.2f;
    private const float ScarecrowInterval = 0.3f, ScarecrowReach = 40f;

    private static readonly Color[] EyeColors = { BerneoxPalette.Hex(0xFFB03A), BerneoxPalette.Hex(0xFF7A2E), BerneoxPalette.Hex(0xE8F07A) };

    private readonly List<Vector3> hides = new List<Vector3>();
    private readonly Eyes[] eyes = new Eyes[Pairs];
    private Transform view;
    private float nextEyes, nextNoise = 12f, nextFail, failedAt = -10f, nextBeat, nextTurn;
    private ForestPlaces places;
    private Vector3 before, heading;
    private float strode, still;
    private int stepsBehind;

    /// <summary>What is left of the light of the lanterns: 1 most of the time.</summary>
    public static float LampPower { get; private set; } = 1f;
    /// <summary>From 0 to 1, once per beat, while the heart is heard.</summary>
    public static float Pulse { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        LampPower = 1f;
        Pulse = 0f;
    }

    public void Build(IReadOnlyList<Spot> trees, ForestPlaces built)
    {
        places = built;
        nextNoise = Time.time + 12f;
        foreach (Spot tree in trees) hides.Add(ForestGround.At(tree.X, tree.Z));
    }

    private void OnDestroy() => ResetState();

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || Time.deltaTime <= 0f) return;
        if (view == null && Camera.main != null) view = Camera.main.transform;
        if (view == null) return;
        Vector3 player = session.Player.transform.position;
        float night = ForestSky.Night;
        UpdateEyes(player, night);
        UpdateLamps(night);
        UpdateHeart(session);
        TurnScarecrows(player);
        if (session.Player.IsAlive)
        {
            Follow(player);
            UpdateNoises(session, player, night);
        }
    }

    /// <summary>The lanterns fail now, unless they have just done it.</summary>
    public void FailLamps()
    {
        if (Time.time < failedAt + FailSeconds * 3f) return;
        nextFail = Time.time;
    }

    // ---- Scarecrows -----------------------------------------------------------------------------

    /// <summary>They only move while nobody is looking.</summary>
    private void TurnScarecrows(Vector3 player)
    {
        if (Time.time < nextTurn) return;
        nextTurn = Time.time + ScarecrowInterval;
        foreach (Transform figure in places.Scarecrows)
        {
            Vector3 way = player - figure.position;
            way.y = 0f;
            float distance = way.sqrMagnitude;
            if (distance < 1f || distance > ScarecrowReach * ScarecrowReach || SceneryView.Sees(figure.position + Vector3.up, 2.2f)) continue;
            figure.rotation = Quaternion.LookRotation(way);
        }
    }

    // ---- Eyes -----------------------------------------------------------------------------------

    private void UpdateEyes(Vector3 player, float night)
    {
        if (night > 0.35f && Time.time >= nextEyes && hides.Count > 0)
        {
            nextEyes = Time.time + Random.Range(0.7f, 2.2f) / Mathf.Max(0.5f, night);
            TryOpen(player);
        }
        if (SurvivalParticles.Current == null) return;
        for (int i = 0; i < eyes.Length; i++)
        {
            Eyes pair = eyes[i];
            if (Time.time >= pair.Until) continue;
            Vector3 way = player - pair.Position;
            way.y = 0f;
            // They close as soon as they feel seen.
            if (way.magnitude < ShyDistance || night < 0.25f) pair.Until = Mathf.Min(pair.Until, Time.time + 0.12f);
            float age = Time.time - pair.Born, open = Mathf.Clamp01(age * 4f) * Mathf.Clamp01((pair.Until - Time.time) * 8f);
            float lid = Mathf.Abs(age - pair.BlinkAt);
            if (lid < 0.09f) open *= lid / 0.09f;
            eyes[i] = pair;
            Vector3 side = Vector3.Cross(Vector3.up, way.normalized) * pair.Gap;
            SurvivalParticles.Current.Eye(pair.Position - side, pair.Size, pair.Color, open);
            SurvivalParticles.Current.Eye(pair.Position + side, pair.Size, pair.Color, open);
        }
    }

    private void TryOpen(Vector3 player)
    {
        int free = System.Array.FindIndex(eyes, e => Time.time >= e.Until);
        if (free < 0) return;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector3 tree = hides[Random.Range(0, hides.Count)], way = tree - player;
            way.y = 0f;
            float distance = way.magnitude;
            if (distance < NearestEyes || distance > FarthestEyes || Vector3.Dot(view.forward, way / distance) < 0.45f) continue;
            // Beside the trunk, as if somebody peeped out.
            Vector3 side = Vector3.Cross(Vector3.up, way / distance) * (Random.value < 0.5f ? -0.55f : 0.55f);
            float size = Random.Range(0.75f, 1.25f), life = Random.Range(2.6f, 6.5f);
            eyes[free] = new Eyes
            {
                Position = tree + side + Vector3.up * Random.Range(0.8f, 1.9f), Gap = 0.075f * size, Size = 0.062f * size, Born = Time.time, Until = Time.time + life,
                BlinkAt = Random.Range(0.8f, life), Color = EyeColors[Random.Range(0, EyeColors.Length)]
            };
            return;
        }
    }

    // ---- Lanterns -------------------------------------------------------------------------------

    private void UpdateLamps(float night)
    {
        if (BerneoxPreferences.ReducedMotion || night < 0.4f)
        {
            LampPower = 1f;
            nextFail = Mathf.Max(nextFail, Time.time + 1.5f);
            return;
        }
        if (Time.time >= nextFail)
        {
            failedAt = Time.time;
            nextFail = Time.time + Random.Range(9f, 22f);
        }
        float t = (Time.time - failedAt) / FailSeconds;
        // Two dips in a second and a half: under the three flashes a second that are safe for everybody.
        LampPower = t >= 1f ? 1f : 1f - 0.85f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)), 0.6f);
    }

    // ---- What is heard --------------------------------------------------------------------------

    private void UpdateHeart(SurvivalSession session)
    {
        Pulse = Mathf.MoveTowards(Pulse, 0f, Time.deltaTime * 2.2f);
        float health = session.Player.CurrentHealth / session.Player.MaximumHealth;
        if (!session.Player.IsAlive || health >= WeakHealth || Time.time < nextBeat) return;
        nextBeat = Time.time + Mathf.Lerp(0.68f, 0.98f, health / WeakHealth);
        Pulse = 1f;
        BerneoxSound.Play(Sfx.Heartbeat, 0.8f, 0.02f);
    }

    /// <summary>Steps behind the survivor that sound with theirs, and one more when they stop.</summary>
    private void Follow(Vector3 player)
    {
        Vector3 move = player - before;
        move.y = 0f;
        before = player;
        if (stepsBehind == 0) return;
        float length = move.magnitude;
        if (length > 0.01f)
        {
            heading = move / length;
            strode += length;
            still = 0f;
        }
        else still += Time.deltaTime;
        bool stopped = still > StopSeconds;
        if (!stopped && strode < StrideBehind) return;
        strode = 0f;
        still = 0f;
        stepsBehind = stopped ? 0 : stepsBehind - 1;
        BerneoxSound.PlayAt(Sfx.Step, player - heading * BehindDistance, stopped ? 0.8f : 0.5f, 0.15f);
    }

    private void UpdateNoises(SurvivalSession session, Vector3 player, float night)
    {
        if (Time.time < nextNoise) return;
        bool dark = night >= 0.3f;
        nextNoise = Time.time + (dark ? Random.Range(8f, 18f) : Random.Range(13f, 28f));
        // With somebody close there is enough to listen to.
        foreach (PrototypeZombieEnemy zombie in session.Horde.ActiveZombies)
            if ((zombie.transform.position - player).sqrMagnitude < AloneDistance * AloneDistance) return;
        float roll = Random.value;
        // Behind the doors of the places there is still somebody.
        Landmark near = ForestPlan.PlaceAt(player.x, player.z, HouseDistance);
        if (near != null && roll < 0.5f)
        {
            BerneoxSound.PlayAt(roll < 0.25f ? Sfx.MusicBox : Sfx.Knock, ForestGround.At(near.Spot.X, near.Spot.Z, 1.5f), 0.75f, 0.04f);
            return;
        }
        if (roll < 0.25f)
        {
            stepsBehind = Random.Range(4, 9);
            strode = still = 0f;
            heading = Flat(view.forward);
            return;
        }
        Vector3 way = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * -Flat(view.forward);
        if (roll < (dark ? 0.45f : 0.62f)) BerneoxSound.PlayAt(roll < 0.36f || dark ? Sfx.Howl : Sfx.Limb, player + way * Random.Range(17f, 24f), 1f, 0.1f);
        else BerneoxSound.PlayAt(roll < 0.78f ? Sfx.Twig : roll < 0.92f || !dark ? Sfx.Whisper : Sfx.CrawlerVoice, player + way * Random.Range(4f, 8f), dark ? 0.7f : 0.5f, 0.12f);
    }

    private static Vector3 Flat(Vector3 way)
    {
        way.y = 0f;
        return way.normalized;
    }

    private struct Eyes
    {
        public Vector3 Position;
        public Color Color;
        public float Gap, Size, Born, Until, BlinkAt;
    }
}
