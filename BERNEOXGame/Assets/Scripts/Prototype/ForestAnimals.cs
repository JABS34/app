using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The little life of the forest. Deer, foxes and rabbits graze, wander and run away from whoever comes
/// close; birds wait on branches and roofs. All of them hide while a horde crosses the forest.
/// Those that nobody sees move less often, but just as far.
/// </summary>
public sealed class ForestAnimals : MonoBehaviour
{
    private const float DrawDistance = 46f;
    private const float ReturnDistance = 26f;
    private const float SightRadius = 3f;
    // They are among the last things that have to be there when the run begins.
    private const float Turn = 80f;

    private static readonly Kind Deer = new Kind { Model = "Animal_Deer", Count = 5, Walk = 1.1f, Run = 7.2f, Alarm = 9f, WalkClip = 1.1f, RunClip = 6f };
    private static readonly Kind Fox = new Kind { Model = "Animal_Fox", Count = 3, Walk = 1.2f, Run = 6.4f, Alarm = 7f, WalkClip = 1f, RunClip = 5f };
    private static readonly Kind Rabbit = new Kind { Model = "Animal_Rabbit", Count = 7, Walk = 0.9f, Run = 5.6f, Alarm = 5f, WalkClip = 0.9f, RunClip = 4.5f };
    private static readonly Kind Owl = new Kind { Model = "Animal_Owl", Count = 3, Run = 5.5f, Alarm = 4.5f, IsBird = true };
    private static readonly Kind Crow = new Kind { Model = "Animal_Crow", Count = 8, Run = 6.5f, Alarm = 7f, IsBird = true };

    private readonly List<Animal> animals = new List<Animal>();
    private readonly HashSet<int> takenPerches = new HashSet<int>();

    private void Start()
    {
        foreach (Kind kind in Zone.Current.IsPaved ? new[] { Crow } : new[] { Deer, Fox, Rabbit, Owl, Crow })
            for (int i = 0; i < kind.Count; i++)
            {
                bool first = i == 0;
                SurvivalWorld.Current.Later(Turn, () => Bring(kind, first));
            }
    }

    private void Bring(Kind kind, bool first)
    {
        if (!BerneoxModels.TrySpawnCharacter(kind.Model, transform, out Transform body, out Animation player)) return;
        player.cullingType = AnimationCullingType.BasedOnRenderers;
        foreach (AnimationState state in player) state.wrapMode = WrapMode.Loop;
        var animal = new Animal { Kind = kind, Body = body, Player = player, Perch = -1 };
        if (!TrySettle(animal, first && !kind.IsBird ? 17f : 0f)) { Destroy(body.gameObject); return; }
        body.localScale = Vector3.one * Random.Range(0.92f, 1.1f);
        animals.Add(animal);
    }

    private void Update()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || Time.deltaTime <= 0f) return;
        Vector3 player = session.Player.transform.position;
        // Running or fighting is heard from farther away.
        float noise = session.Movement.IsSprinting || session.Combat.IsStriking ? 1.5f : 1f;
        bool horde = session.Horde.HordeActive;
        for (int i = 0; i < animals.Count; i++)
        {
            Animal animal = animals[i];
            if (animal.IsAway) { WaitToReturn(animal, player, horde); continue; }
            animal.Step += Time.deltaTime;
            Vector3 place = animal.Body.position;
            if (!Attention.IsTurn(Time.frameCount, i, Attention.FramesApart(SceneryView.Sees(place, SightRadius), (place - player).magnitude))) continue;
            float step = animal.Step;
            animal.Step = 0f;
            if (animal.Kind.IsBird) UpdateBird(animal, player, noise, horde, step);
            else UpdateWalker(animal, player, noise, horde, step);
        }
    }

    // ---- On the ground --------------------------------------------------------------------------

    private void UpdateWalker(Animal animal, Vector3 player, float noise, bool horde, float step)
    {
        Vector3 position = animal.Body.position, offset = position - player;
        offset.y = 0f;
        float distance = offset.magnitude;
        bool near = distance < DrawDistance;
        if (animal.Body.gameObject.activeSelf != near) animal.Body.gameObject.SetActive(near);
        if (horde && !near) { SendAway(animal); return; }
        if (!near) return;

        bool scared = horde || distance < animal.Kind.Alarm * noise;
        if (scared && animal.State != Mood.Flee)
        {
            animal.State = Mood.Flee;
            animal.Until = Time.time + Random.Range(2.2f, 3.6f);
            animal.Heading = offset.normalized;
        }
        else if (Time.time >= animal.Until) Decide(animal, scared, offset.normalized);

        float pace = animal.State == Mood.Flee ? animal.Kind.Run : animal.State == Mood.Walk ? animal.Kind.Walk : 0f;
        if (pace > 0f)
        {
            Vector3 way = FindOpenWay(position, animal.Heading, animal.State == Mood.Flee ? 2.4f : 1.2f);
            if (way == Vector3.zero)
            {
                animal.Heading = -animal.Heading;
                if (animal.State == Mood.Walk) animal.Until = 0f;
            }
            else
            {
                animal.Body.rotation = Quaternion.Slerp(animal.Body.rotation, Quaternion.LookRotation(way), 9f * step);
                animal.Body.position = ForestGround.Floor(position + way * pace * step);
                animal.Heading = Vector3.Slerp(animal.Heading, way, 2f * step).normalized;
            }
        }
        Show(animal, animal.State == Mood.Flee ? "Run" : animal.State == Mood.Walk ? "Walk" : animal.State == Mood.Graze ? "Graze" : "Idle",
            animal.State == Mood.Flee ? animal.Kind.Run / animal.Kind.RunClip : animal.State == Mood.Walk ? animal.Kind.Walk / animal.Kind.WalkClip : 1f);
    }

    private static void Decide(Animal animal, bool scared, Vector3 away)
    {
        if (animal.State == Mood.Flee && scared)
        {
            animal.Until = Time.time + 1.2f;
            animal.Heading = away;
            return;
        }
        float chance = Random.value;
        animal.State = chance < 0.45f ? Mood.Graze : chance < 0.7f ? Mood.Rest : Mood.Walk;
        animal.Until = Time.time + Random.Range(2.5f, 6.5f);
        animal.Heading = Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * animal.Body.forward;
    }

    /// <summary>The wanted way, or the nearest one that is not blocked. Zero when all of them are.</summary>
    public static Vector3 FindOpenWay(Vector3 from, Vector3 wanted, float ahead)
    {
        WayMap ways = SurvivalWorld.Current.Ways;
        for (int i = 0; i < 9; i++)
        {
            float angle = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 32f;
            Vector3 way = Quaternion.Euler(0f, angle, 0f) * wanted;
            if (ways.IsFree(from.x + way.x * ahead, from.z + way.z * ahead) && ways.IsFree(from.x + way.x * ahead * 0.5f, from.z + way.z * ahead * 0.5f)) return way;
        }
        return Vector3.zero;
    }

    // ---- On the branches ------------------------------------------------------------------------

    private void UpdateBird(Animal animal, Vector3 player, float noise, bool horde, float step)
    {
        Vector3 offset = animal.Body.position - player;
        float height = offset.y;
        offset.y = 0f;
        float distance = offset.magnitude;
        if (animal.State != Mood.Flee)
        {
            bool near = distance < DrawDistance;
            if (animal.Body.gameObject.activeSelf != near) animal.Body.gameObject.SetActive(near);
            if (!near) return;
            if (distance > animal.Kind.Alarm * noise && !horde)
            {
                Show(animal, "Idle", 1f);
                return;
            }
            takenPerches.Remove(animal.Perch);
            animal.State = Mood.Flee;
            animal.Until = Time.time + 4.5f;
            animal.Heading = (offset.normalized + Vector3.up * 0.45f + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f))).normalized;
            BerneoxSound.PlayAt(Sfx.Rustle, animal.Body.position, 0.45f, 0.25f);
            if (animal.Kind == Crow) BerneoxSound.PlayAt(Sfx.Caw, animal.Body.position, 0.6f, 0.12f);
        }
        if (Time.time >= animal.Until || height > 26f) { SendAway(animal); return; }
        Show(animal, "Run", 1f);
        animal.Body.position += animal.Heading * animal.Kind.Run * step;
        animal.Body.rotation = Quaternion.Slerp(animal.Body.rotation, Quaternion.LookRotation(animal.Heading), 8f * step);
    }

    // ---- Leaving and coming back ----------------------------------------------------------------

    private static void SendAway(Animal animal)
    {
        animal.IsAway = true;
        animal.Body.gameObject.SetActive(false);
        animal.Until = Time.time + Random.Range(14f, 34f);
    }

    private void WaitToReturn(Animal animal, Vector3 player, bool horde)
    {
        if (horde || Time.time < animal.Until) return;
        animal.Until = Time.time + 4f;
        if (TrySettle(animal, 0f)) animal.IsAway = false;
    }

    /// <summary>Finds a place out of sight of the survivor, or at an exact distance for the first animals of a run.</summary>
    private bool TrySettle(Animal animal, float distance)
    {
        Vector3 player = SurvivalSession.Current != null ? SurvivalSession.Current.Player.transform.position : Vector3.zero;
        player.y = 0f;
        animal.State = Mood.Rest;
        animal.Until = Time.time + Random.Range(0.5f, 4f);
        animal.Clip = null;
        if (animal.Kind.IsBird) return TryPerch(animal, player);
        for (int attempt = 0; attempt < 24; attempt++)
        {
            Vector3 place = distance > 0f
                ? player + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * distance
                : new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * (ForestPlan.Border - 6f);
            if (!SurvivalWorld.IsInside(place) || !SurvivalWorld.Current.Ways.IsFree(place.x, place.z)) continue;
            if (distance <= 0f && (place - player).sqrMagnitude < ReturnDistance * ReturnDistance) continue;
            if (ForestPlan.PlaceAt(place.x, place.z) != null) continue;
            animal.Body.SetPositionAndRotation(ForestGround.Floor(place), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            animal.Heading = animal.Body.forward;
            return true;
        }
        return false;
    }

    private bool TryPerch(Animal animal, Vector3 player)
    {
        IReadOnlyList<Vector3> perches = SurvivalWorld.Current.Places.Perches;
        if (perches.Count == 0) return false;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            int index = Random.Range(0, perches.Count);
            Vector3 offset = perches[index] - player;
            offset.y = 0f;
            if (takenPerches.Contains(index) || offset.sqrMagnitude < 14f * 14f) continue;
            takenPerches.Add(index);
            animal.Perch = index;
            animal.Body.SetPositionAndRotation(perches[index], Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            return true;
        }
        return false;
    }

    private static void Show(Animal animal, string clip, float speed)
    {
        if (animal.Clip != clip)
        {
            AnimationState next = animal.Player[clip];
            if (next == null) return;
            animal.Clip = clip;
            animal.Motion = next;
            animal.Player.CrossFade(clip, 0.2f);
        }
        animal.Motion.speed = speed;
    }

    private enum Mood { Rest, Graze, Walk, Flee }

    private sealed class Kind
    {
        public string Model;
        public int Count;
        public float Walk, Run, Alarm, WalkClip, RunClip;
        public bool IsBird;
    }

    private sealed class Animal
    {
        public Kind Kind;
        public Transform Body;
        public Animation Player;
        public Mood State;
        public Vector3 Heading;
        public float Until;
        public string Clip;
        public AnimationState Motion;
        /// <summary>Seconds since its last turn.</summary>
        public float Step;
        public int Perch;
        public bool IsAway;
    }
}
