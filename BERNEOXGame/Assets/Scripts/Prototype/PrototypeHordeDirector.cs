using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>Puts the round clock on the map: spawns, recycles and counts the zombies.</summary>
public sealed partial class PrototypeHordeDirector : MonoBehaviour
{
    private const float NearestSpawn = 20f;
    private const float FarthestSpawn = 28f;
    // Some climb out of the ground, closer but never on top of the player or inside the shelter.
    private const float RisingShare = 0.45f;
    private const float NearestRise = 11f;
    private const float FarthestRise = 17f;
    private const float YardMargin = 2.5f;
    private const int SpawnAttempts = 14;
    private const float ReadyInterval = 0.15f;
    private const float LurkerDistance = 22f;
    private const float LurkerNearest = 2.6f, LurkerFarthest = 4.6f;

    [SerializeField] private PrototypePlayerHealth player;
    [SerializeField] private GameObject zombieTemplate;

    private readonly List<PrototypeZombieEnemy> active = new List<PrototypeZombieEnemy>();
    private readonly Stack<PrototypeZombieEnemy> pool = new Stack<PrototypeZombieEnemy>();
    // They have fallen and nobody fights them any more, but they are still going to burst.
    private readonly List<PrototypeZombieEnemy> swollen = new List<PrototypeZombieEnemy>();
    // Those that wait by the houses. They do not belong to any horde.
    private readonly HashSet<PrototypeZombieEnemy> lurkers = new HashSet<PrototypeZombieEnemy>();
    private readonly List<float> approachAngles = new List<float>();
    private HordeCycle cycle;
    private int lurkersDefeated;
    private int zombiesWanted;
    private float nextReady = float.MaxValue;

    public HordeCycle Cycle => cycle ?? (cycle = Begin());

    /// <summary>The clock of a run without end, or that of a chapter, which waits until the story lets it go.</summary>
    private static HordeCycle Begin()
    {
        StoryDirector story = SurvivalSession.Current != null ? SurvivalSession.Current.Story : null;
        if (story == null) return new HordeCycle();
        var held = new HordeCycle(HordeRest.First, HordeRest.After, story.Run.RoundsBefore);
        held.Hold();
        return held;
    }

    public IReadOnlyList<PrototypeZombieEnemy> ActiveZombies => active;
    public int Round => Cycle.Round;
    public bool HordeActive => Cycle.Phase == HordePhase.Horde;
    public int ZombiesDefeated => Cycle.Defeated + lurkersDefeated;
    /// <summary>The guardian while it stands, or null.</summary>
    public PrototypeZombieEnemy Boss { get; private set; }

    public event Action<int> HordeStarted;
    public event Action<int> HordeCleared;
    public event Action<PrototypeZombieEnemy> BossArrived;
    /// <summary>A zombie was hit: how much, and whether it was a heavy blow.</summary>
    public event Action<PrototypeZombieEnemy, float, bool> ZombieHit;
    /// <summary>A zombie has just fallen, before the round counts it.</summary>
    public event Action<PrototypeZombieEnemy> ZombieFell;

    public void Initialize(PrototypePlayerHealth playerHealth, GameObject template)
    {
        player = playerHealth;
        zombieTemplate = template;
    }

    private void Awake()
    {
        Cycle.HordeStarted += OnHordeStarted;
        Cycle.HordeCleared += OnHordeCleared;
    }

    private void Start() => OrderNextHorde();

    private void OnDestroy()
    {
        Cycle.HordeStarted -= OnHordeStarted;
        Cycle.HordeCleared -= OnHordeCleared;
    }

    private void Update()
    {
        if (player == null || !player.IsAlive || zombieTemplate == null) return;
        // No horde begins while somebody still has something to say.
        if (HordeActive || !SomebodySpeaks) Cycle.Tick(Time.deltaTime);
        if (Cycle.TryReleaseZombie(out ZombieKind kind)) Release(kind);
        else if (!HordeActive && Time.time >= nextReady) GetOneReady();
    }

    /// <summary>What the next horde will need, a little at a time while there is nothing to fight.</summary>
    private void OrderNextHorde()
    {
        HordePlan next = HordePlan.ForRound(Round + 1);
        zombiesWanted = Mathf.Min(next.Total, HordeCycle.MaximumActive);
        ZombieBodies.Order(CharacterModelView.LooksOf(next, HordeCycle.MaximumActive));
        nextReady = Time.time + ReadyInterval;
    }

    private void GetOneReady()
    {
        nextReady = Time.time + ReadyInterval;
        if (pool.Count + active.Count < zombiesWanted)
        {
            PrototypeZombieEnemy zombie = Make();
            zombie.gameObject.SetActive(true);
            zombie.enabled = false;
            Recycle(zombie);
        }
        else if (!ZombieBodies.MakeOne()) nextReady = float.MaxValue;
    }

    public bool StartNow() => !SomebodySpeaks && Cycle.SkipPreparation();
    private static bool SomebodySpeaks => SurvivalSession.Current != null && SurvivalSession.Current.Words.Count > 0;

    /// <summary>One that comes out of the ground before its horde. Like those who wait beside the houses, it does not belong to any.</summary>
    public void SendOneAhead() => lurkers.Add(Spawn(ZombieKind.Walker, true));

    /// <summary>Called by a zombie once its fall has been shown and it can be reused.</summary>
    public void Recycle(PrototypeZombieEnemy zombie)
    {
        zombie.Retire();
        swollen.Remove(zombie);
        pool.Push(zombie);
    }

    public void ReportDefeated(PrototypeZombieEnemy zombie)
    {
        active.Remove(zombie);
        if (zombie.Kind == ZombieKind.Bloater) swollen.Add(zombie);
        if (Boss == zombie) Boss = null;
        ZombieFell?.Invoke(zombie);
        wanderers.Remove(zombie);
        if (lurkers.Remove(zombie)) lurkersDefeated++;
        else Cycle.ReportDefeated();
    }

    /// <summary>True when a blow would reach the survivor within that time: whoever moves away now does it at the last moment.</summary>
    public bool IsBlowNear(float seconds)
    {
        foreach (PrototypeZombieEnemy zombie in active)
            if (zombie.IsAboutToHit(seconds)) return true;
        foreach (PrototypeZombieEnemy zombie in swollen)
            if (zombie.IsAboutToHit(seconds)) return true;
        return false;
    }

    public void ReportHit(PrototypeZombieEnemy zombie, float damage, bool heavy) => ZombieHit?.Invoke(zombie, damage, heavy);

    /// <summary>Everybody near a burst suffers it, and another bloater among them bursts in its turn.</summary>
    public void Blast(PrototypeZombieEnemy source, Vector3 point)
    {
        // Backwards: a defeated zombie leaves the list while we walk it.
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (i >= active.Count) continue;
            PrototypeZombieEnemy zombie = active[i];
            Vector3 offset = zombie.transform.position - point;
            offset.y = 0f;
            if (zombie == source || offset.magnitude > Burst.Radius + zombie.BodyRadius) continue;
            zombie.TakeDamage(Burst.DamageToZombies, point, 3.4f, true);
        }
    }

    /// <summary>Makes room around somebody who has just got up.</summary>
    public void Repel(Vector3 point, float radius)
    {
        foreach (PrototypeZombieEnemy zombie in active)
            if ((zombie.transform.position - point).magnitude <= radius) zombie.Repel(point);
    }

    /// <summary>A scream makes the others furious and brings more out of the ground.</summary>
    public void AnswerScream(Vector3 point)
    {
        foreach (PrototypeZombieEnemy zombie in active)
            if ((zombie.transform.position - point).magnitude <= Scream.Radius) zombie.Enrage(Scream.FurySeconds);
        for (int i = 0; i < Scream.Called; i++)
            if (Cycle.TryReinforce()) Spawn(ZombieKind.Walker, true);
    }

    /// <summary>Gives a trapped zombie another way in, so a round can always be finished.</summary>
    public Vector3 PickSpawnPoint(float height) => PickPoint(height, NearestSpawn, FarthestSpawn);

    private Vector3 PickPoint(float height, float nearest, float farthest)
    {
        Vector3 center = player.transform.position;
        Vector3 fallback = center + Vector3.forward * nearest;
        for (int attempt = 0; attempt < SpawnAttempts; attempt++)
        {
            float angle = approachAngles.Count > 0 && attempt < SpawnAttempts / 2
                ? approachAngles[UnityEngine.Random.Range(0, approachAngles.Count)] + UnityEngine.Random.Range(-14f, 14f)
                : UnityEngine.Random.Range(0f, 360f);
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 point = center + direction * UnityEngine.Random.Range(nearest, farthest);
            point = ForestGround.Floor(point, height);
            if (!SurvivalWorld.IsInside(point) || SurvivalWorld.Current != null && !SurvivalWorld.Current.Ways.IsFree(point.x, point.z)) continue;
            if (IsInCamp(point)) continue;
            fallback = point;
            if (!Physics.CheckSphere(point + Vector3.up * 0.3f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return point;
        }
        return ForestGround.Floor(SurvivalWorld.Clamp(fallback), height);
    }

    private void OnHordeStarted(int round)
    {
        // Two to four directions per round: enough to matter, few enough to defend.
        approachAngles.Clear();
        int directions = Mathf.Clamp(1 + round, 2, 4);
        float first = UnityEngine.Random.Range(0f, 360f);
        for (int i = 0; i < directions; i++) approachAngles.Add(first + i * 360f / directions);
        HordeStarted?.Invoke(round);
    }

    private void OnHordeCleared(int round)
    {
        HordeCleared?.Invoke(round);
        if (SurvivalSession.Current.Story == null) PlaceLurkers(Ambush.LurkersAfter(round));
        OrderNextHorde();
    }

    /// <summary>Between hordes some lie beside the houses that are worth searching.</summary>
    private void PlaceLurkers(int wanted)
    {
        if (SurvivalWorld.Current == null) return;
        IReadOnlyList<SearchSpot> spots = SurvivalWorld.Current.Places.Searches;
        for (int attempt = 0; attempt < SpawnAttempts * 2 && lurkers.Count < wanted && spots.Count > 0; attempt++)
        {
            Vector3 door = spots[UnityEngine.Random.Range(0, spots.Count)].transform.position;
            Vector3 point = door + Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * UnityEngine.Random.Range(LurkerNearest, LurkerFarthest);
            point = ForestGround.Floor(point, 1f);
            if ((point - player.transform.position).magnitude < LurkerDistance || !SurvivalWorld.IsInside(point) || !SurvivalWorld.Current.Ways.IsFree(point.x, point.z)) continue;
            bool crowded = false;
            foreach (PrototypeZombieEnemy other in lurkers) crowded |= (other.transform.position - point).magnitude < LurkerDistance;
            if (crowded || Physics.CheckSphere(point + Vector3.up * 0.3f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            PrototypeZombieEnemy zombie = Take();
            zombie.Activate(this, player, ZombieKind.Fallen, Cycle.Strength, point, false, true);
            zombie.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            zombie.WaitForever();
            active.Add(zombie);
            lurkers.Add(zombie);
        }
    }

    private void Release(ZombieKind kind)
    {
        // Who has no legs to climb with, or pretends to be dead, was already there.
        bool canRise = kind != ZombieKind.Colossus && kind != ZombieKind.Crawler && kind != ZombieKind.Fallen && kind != ZombieKind.Burrower && kind != ZombieKind.Shade;
        PrototypeZombieEnemy zombie = Spawn(kind, canRise && UnityEngine.Random.value < RisingShare);
        if (kind != ZombieKind.Colossus) return;
        Boss = zombie;
        BossArrived?.Invoke(zombie);
    }

    private PrototypeZombieEnemy Spawn(ZombieKind kind, bool rises)
    {
        PrototypeZombieEnemy zombie = Take();
        // The origin of a body is a metre above its feet, and larger bodies are taller.
        float height = PrototypeZombieEnemy.SizeOf(kind);
        Vector3 position = rises ? PickPoint(height, NearestRise, FarthestRise) : PickSpawnPoint(height);
        zombie.Activate(this, player, kind, Cycle.Strength, position, rises, kind == ZombieKind.Fallen);
        active.Add(zombie);
        if (rises) BerneoxSound.PlayAt(Sfx.Emerge, position, 0.7f);
        return zombie;
    }

    private PrototypeZombieEnemy Take()
    {
        PrototypeZombieEnemy zombie = null;
        while (zombie == null && pool.Count > 0) zombie = pool.Pop();
        if (zombie == null) zombie = Make();
        zombie.gameObject.SetActive(true);
        return zombie;
    }

    private PrototypeZombieEnemy Make() => Instantiate(zombieTemplate).GetComponent<PrototypeZombieEnemy>();
}
