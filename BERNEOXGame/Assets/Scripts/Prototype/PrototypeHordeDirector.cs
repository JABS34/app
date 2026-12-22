using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>Puts the round clock on the map: spawns, recycles and counts the zombies.</summary>
public sealed class PrototypeHordeDirector : MonoBehaviour
{
    private const float NearestSpawn = 20f;
    private const float FarthestSpawn = 28f;
    private const int SpawnAttempts = 14;

    [SerializeField, Min(0f)] private float firstHordeDelay = 120f;
    [SerializeField, Min(1f)] private float preparationInterval = 180f;
    [SerializeField] private PrototypePlayerHealth player;
    [SerializeField] private GameObject zombieTemplate;
    [SerializeField] private PrototypeZombieEnemy[] dormantZombies;

    private readonly List<PrototypeZombieEnemy> active = new List<PrototypeZombieEnemy>();
    private readonly Stack<PrototypeZombieEnemy> pool = new Stack<PrototypeZombieEnemy>();
    private readonly List<float> approachAngles = new List<float>();
    private HordeCycle cycle;
    private int nextDormant;

    public HordeCycle Cycle => cycle ?? (cycle = new HordeCycle(firstHordeDelay, preparationInterval));
    public IReadOnlyList<PrototypeZombieEnemy> ActiveZombies => active;
    public int Round => Cycle.Round;
    public bool HordeActive => Cycle.Phase == HordePhase.Horde;
    public int ZombiesDefeated => Cycle.Defeated;

    public event Action<int> HordeStarted;
    public event Action<int> HordeCleared;

    public void Initialize(PrototypePlayerHealth playerHealth, GameObject template)
    {
        player = playerHealth;
        zombieTemplate = template;
    }

    public void SetDormantZombies(PrototypeZombieEnemy[] zombies) => dormantZombies = zombies;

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
        Cycle.ReportDefeated();
    }

    /// <summary>Gives a trapped zombie another way in, so a round can always be finished.</summary>
    public Vector3 PickSpawnPoint(float height)
    {
        Vector3 center = player.transform.position;
        Vector3 fallback = center + Vector3.forward * NearestSpawn;
        for (int attempt = 0; attempt < SpawnAttempts; attempt++)
        {
            float angle = approachAngles.Count > 0 && attempt < SpawnAttempts / 2
                ? approachAngles[UnityEngine.Random.Range(0, approachAngles.Count)] + UnityEngine.Random.Range(-14f, 14f)
                : UnityEngine.Random.Range(0f, 360f);
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 point = center + direction * UnityEngine.Random.Range(NearestSpawn, FarthestSpawn);
            point.y = height;
            if (!SurvivalWorld.IsInside(point)) continue;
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
        while (zombie == null && dormantZombies != null && nextDormant < dormantZombies.Length)
            zombie = dormantZombies[nextDormant++];
        // The sleepers already standing in the forest wake up where the player can see them.
        bool wakesInPlace = zombie != null;
        while (zombie == null && pool.Count > 0) zombie = pool.Pop();
        if (zombie == null) zombie = Instantiate(zombieTemplate).GetComponent<PrototypeZombieEnemy>();

        Vector3 position = wakesInPlace ? zombie.transform.position : PickSpawnPoint(zombieTemplate.transform.position.y);
        zombie.gameObject.SetActive(true);
        zombie.Activate(this, player, kind, Cycle.HealthMultiplier, position);
        active.Add(zombie);
    }
}
