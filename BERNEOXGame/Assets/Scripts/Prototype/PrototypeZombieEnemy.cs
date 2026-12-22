using Berneox.Survival;
using UnityEngine;

/// <summary>Chases the player, walks around obstacles and breaks the shelter pieces in its way.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed class PrototypeZombieEnemy : MonoBehaviour
{
    private const float AttackGap = 0.55f;
    private const float StrikeDelay = 0.38f;
    private const float FallSeconds = 2.2f;
    private const float WhiskerLength = 1.9f;
    private const float SenseInterval = 0.12f;
    private const float StuckSeconds = 9f;

    private static readonly float[] DetourAngles = { 0f, 35f, 70f, 105f };
    private static readonly RaycastHit[] Hits = new RaycastHit[8];

    private CharacterController controller;
    private PrototypeHordeDirector director;
    private PrototypePlayerHealth target;
    private CharacterController targetBody;
    private PrototypeShelterPiece obstacle;
    private ZombieStats stats;
    private float health;
    private float nextAttackTime;
    private float strikeAt = -1f;
    private float nextSense;
    private float verticalSpeed;
    private float detourSide = 1f;
    private Vector3 steering;
    private Vector3 hitImpulse;
    private Vector3 progressPoint;
    private float progressTime;
    private float recycleAt;

    public ZombieKind Kind { get; private set; }
    public bool IsDefeated { get; private set; } = true;
    public float BodyRadius => controller.radius * transform.localScale.x;

    public event System.Action AttackStarted;
    public event System.Action Hurt;
    public event System.Action Fell;
    /// <summary>Raised when the zombie enters play, new or reused.</summary>
    public event System.Action Activated;

    private void Awake() => controller = GetComponent<CharacterController>();

    public void Activate(PrototypeHordeDirector owner, PrototypePlayerHealth player, ZombieKind kind,
        float healthMultiplier, Vector3 position)
    {
        director = owner;
        target = player;
        targetBody = player.GetComponent<CharacterController>();
        Kind = kind;
        stats = ZombieStats.For(kind);
        health = stats.Health * healthMultiplier;
        IsDefeated = false;
        obstacle = null;
        strikeAt = -1f;
        verticalSpeed = 0f;
        hitImpulse = Vector3.zero;
        steering = Vector3.zero;
        nextSense = Time.time + Random.value * SenseInterval;
        nextAttackTime = Time.time + 0.5f;
        detourSide = Random.value < 0.5f ? -1f : 1f;
        float size = kind == ZombieKind.Brute ? 1.28f : kind == ZombieKind.Runner ? 0.94f : 1f;
        transform.localScale = Vector3.one * size;
        MoveTo(position);
        enabled = true;
        name = "Zombie_" + kind;
        Activated?.Invoke();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || target == null) return;
        if (IsDefeated)
        {
            if (director != null && Time.time >= recycleAt) director.Recycle(this);
            return;
        }

        Vector3 towardPlayer = target.transform.position - transform.position;
        towardPlayer.y = 0f;
        float gap = towardPlayer.magnitude - BodyRadius - targetBody.radius;
        Vector3 direction = towardPlayer.normalized;
        bool canReachPlayer = gap <= AttackGap && target.IsAlive;

        if (Time.time >= nextSense)
        {
            nextSense = Time.time + SenseInterval;
            obstacle = canReachPlayer ? FindPieceAhead(direction, towardPlayer.magnitude) : FindPieceAhead(direction, BodyRadius + 0.7f);
            steering = ChooseDirection(direction);
        }

        bool attacking = target.IsAlive && (canReachPlayer || obstacle != null);
        bool moving = target.IsAlive && !attacking && strikeAt < 0f;
        Vector3 heading = attacking || steering.sqrMagnitude < 0.01f ? direction : steering;
        if (heading.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading, Vector3.up), 8f * Time.deltaTime);

        verticalSpeed = controller.isGrounded && verticalSpeed < 0f ? -2f : verticalSpeed + Physics.gravity.y * Time.deltaTime;
        Vector3 velocity = (moving ? heading * stats.Speed : Vector3.zero) + hitImpulse + Vector3.up * verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
        hitImpulse = Vector3.MoveTowards(hitImpulse, Vector3.zero, 9f * Time.deltaTime);

        UpdateAttack(attacking, gap);
        CheckProgress(moving);
    }

    private void UpdateAttack(bool attacking, float gap)
    {
        if (strikeAt >= 0f)
        {
            if (Time.time < strikeAt) return;
            strikeAt = -1f;
            // The blow lands a moment after the gesture, so stepping back in time avoids it.
            if (obstacle != null) obstacle.TakeDamage(stats.Damage * stats.StructureDamageMultiplier);
            else if (gap <= AttackGap + 0.25f) target.TakeDamage(stats.Damage);
            return;
        }
        if (!attacking || Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + ZombieStats.AttackInterval;
        strikeAt = Time.time + StrikeDelay;
        AttackStarted?.Invoke();
    }

    private PrototypeShelterPiece FindPieceAhead(Vector3 direction, float distance)
    {
        Vector3 origin = transform.position + Vector3.down * 0.35f;
        int count = Physics.RaycastNonAlloc(origin, direction, Hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        PrototypeShelterPiece nearest = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (Hits[i].distance >= nearestDistance || Hits[i].collider is CharacterController) continue;
            PrototypeShelterPiece piece = Hits[i].collider.GetComponentInParent<PrototypeShelterPiece>();
            if (piece == null) continue;
            nearest = piece;
            nearestDistance = Hits[i].distance;
        }
        return nearest;
    }

    /// <summary>Straight to the player when the way is clear, otherwise the smallest detour that is.</summary>
    private Vector3 ChooseDirection(Vector3 direction)
    {
        for (int i = 0; i < DetourAngles.Length; i++)
        {
            Vector3 preferred = Quaternion.Euler(0f, DetourAngles[i] * detourSide, 0f) * direction;
            if (IsClear(preferred)) return preferred;
            if (i == 0) continue;
            Vector3 other = Quaternion.Euler(0f, -DetourAngles[i] * detourSide, 0f) * direction;
            if (!IsClear(other)) continue;
            detourSide = -detourSide;
            return other;
        }
        return direction;
    }

    private bool IsClear(Vector3 direction)
    {
        int count = Physics.SphereCastNonAlloc(transform.position + Vector3.down * 0.2f, BodyRadius * 0.8f, direction, Hits,
            WhiskerLength, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Hits[i].collider;
            // Shelter pieces are meant to be attacked, and other bodies move out of the way.
            if (hit is CharacterController || hit.GetComponentInParent<PrototypeShelterPiece>() != null) continue;
            if (Hits[i].normal.y > 0.6f) continue;
            return false;
        }
        return true;
    }

    private void CheckProgress(bool moving)
    {
        Vector3 travelled = transform.position - progressPoint;
        travelled.y = 0f;
        bool outside = transform.position.y < -4f || !SurvivalWorld.IsInside(transform.position);
        if (!outside && (!moving || travelled.sqrMagnitude > 2.25f))
        {
            progressPoint = transform.position;
            progressTime = Time.time;
            return;
        }
        float stuckFor = Time.time - progressTime;
        if (!outside && stuckFor < StuckSeconds) return;
        detourSide = -detourSide;
        MoveTo(director.PickSpawnPoint(transform.position.y < -4f ? target.transform.position.y : transform.position.y));
    }

    private void MoveTo(Vector3 position)
    {
        // A CharacterController overrides transform changes unless it is off while they happen.
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        progressPoint = position;
        progressTime = Time.time;
    }

    public void TakeDamage(float damage, Vector3 hitOrigin, float push)
    {
        if (IsDefeated || damage <= 0f) return;
        health -= damage;
        Vector3 knockback = transform.position - hitOrigin;
        knockback.y = 0f;
        if (knockback.sqrMagnitude > 0.001f && Kind != ZombieKind.Brute) hitImpulse = knockback.normalized * push;
        if (health > 0f)
        {
            Hurt?.Invoke();
            return;
        }

        IsDefeated = true;
        controller.enabled = false;
        recycleAt = Time.time + FallSeconds;
        Fell?.Invoke();
        BerneoxSound.PlayAt(Sfx.ZombieFall, transform.position, 0.8f);
        ItemId drop = Random.value < 0.5f ? ItemId.Scrap : Random.value < 0.6f ? ItemId.Wood : ItemId.Food;
        Vector3 ground = transform.position;
        ground.y = 0f;
        PrototypeResourcePickup.SpawnLoot(ground, drop, drop == ItemId.Food ? 1 : Random.Range(1, 4));
        director.ReportDefeated(this);
    }
}
