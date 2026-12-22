using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>Puts the round clock on the map: spawns, recycles and counts the zombies.</summary>
public sealed class PrototypeHordeDirector : MonoBehaviour
{
    private const float NearestSpawn = 20f;
    private const float FarthestSpawn = 28f;
    // Some climb out of the ground, closer but never on top of the player or inside the shelter.
    private const float RisingShare = 0.45f;
    private const float NearestRise = 11f;
    private const float FarthestRise = 17f;
    private const float YardMargin = 2.5f;
    private const int SpawnAttempts = 14;

    [SerializeField, Min(0f)] private float firstHordeDelay = 120f;
    [SerializeField, Min(1f)] private float preparationInterval = 180f;
    [SerializeField] private PrototypePlayerHealth player;
    [SerializeField] private GameObject zombieTemplate;

    private readonly List<PrototypeZombieEnemy> active = new List<PrototypeZombieEnemy>();
    private readonly Stack<PrototypeZombieEnemy> pool = new Stack<PrototypeZombieEnemy>();
    private readonly List<float> approachAngles = new List<float>();
    private HordeCycle cycle;

    public HordeCycle Cycle => cycle ?? (cycle = new HordeCycle(firstHordeDelay, preparationInterval));
    public IReadOnlyList<PrototypeZombieEnemy> ActiveZombies => active;
    public int Round => Cycle.Round;
    public bool HordeActive => Cycle.Phase == HordePhase.Horde;
    public int ZombiesDefeated => Cycle.Defeated;
    /// <summary>The guardian while it stands, or null.</summary>
    public PrototypeZombieEnemy Boss { get; private set; }

    public event Action<int> HordeStarted;
    public event Action<int> HordeCleared;
    public event Action<PrototypeZombieEnemy> BossArrived;
    /// <summary>A zombie was hit: how much, and whether it was a heavy blow.</summary>
    public event Action<PrototypeZombieEnemy, float, bool> ZombieHit;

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

    private void OnDestroy()
    {
        Cycle.HordeStarted -= OnHordeStarted;
        Cycle.HordeCleared -= OnHordeCleared;
    }

    private void Update()
    {
        if (player == null || !player.IsAlive || zombieTemplate == null) return;
        Cycle.Tick(Time.deltaTime);
        if (Cycle.TryReleaseZombie(out ZombieKind kind)) Release(kind);
    }

    public bool StartNow() => Cycle.SkipPreparation();

    /// <summary>Called by a zombie once its fall has been shown and it can be reused.</summary>
    public void Recycle(PrototypeZombieEnemy zombie)
    {
        zombie.gameObject.SetActive(false);
        pool.Push(zombie);
    }

    public void ReportDefeated(PrototypeZombieEnemy zombie)
    {
        active.Remove(zombie);
        if (Boss == zombie) Boss = null;
        Cycle.ReportDefeated();
    }

    public void ReportHit(PrototypeZombieEnemy zombie, float damage, bool heavy) => ZombieHit?.Invoke(zombie, damage, heavy);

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
            point.y = height;
            if (!SurvivalWorld.IsInside(point) || SurvivalWorld.Current != null && !SurvivalWorld.Current.Ways.IsFree(point.x, point.z)) continue;
            Vector3 fromYard = point - SurvivalWorld.YardCenter;
            fromYard.y = 0f;
            if (fromYard.magnitude < SurvivalWorld.YardRadius + YardMargin) continue;
            fallback = point;
            if (!Physics.CheckSphere(point + Vector3.up * 0.3f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return point;
        }
        return SurvivalWorld.Clamp(fallback);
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

    private void OnHordeCleared(int round) => HordeCleared?.Invoke(round);

    private void Release(ZombieKind kind)
    {
        PrototypeZombieEnemy zombie = null;
        while (zombie == null && pool.Count > 0) zombie = pool.Pop();
        if (zombie == null) zombie = Instantiate(zombieTemplate).GetComponent<PrototypeZombieEnemy>();

        bool isBoss = kind == ZombieKind.Colossus;
        bool rises = !isBoss && UnityEngine.Random.value < RisingShare;
        // The origin of a body is a metre above its feet, and larger bodies are taller.
        float height = zombieTemplate.transform.position.y + (PrototypeZombieEnemy.SizeOf(kind) - 1f);
        Vector3 position = rises ? PickPoint(height, NearestRise, FarthestRise) : PickSpawnPoint(height);
        zombie.gameObject.SetActive(true);
        zombie.Activate(this, player, kind, Cycle.HealthMultiplier, position, rises);
        active.Add(zombie);
        if (rises) BerneoxSound.PlayAt(Sfx.Emerge, position, 0.7f);
        if (!isBoss) return;
        Boss = zombie;
        BossArrived?.Invoke(zombie);
    }
}
