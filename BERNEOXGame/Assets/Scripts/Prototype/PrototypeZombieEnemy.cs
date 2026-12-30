using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Climbs out of the ground or comes from the trees and walks towards the player, around houses and around the
/// shelter. It only breaks the shelter when the player is closed in it. The heavy ones announce their strongest blow on the ground.
/// Near the survivor it lives in every frame; far away, and more so where nobody looks, it thinks
/// less often and walks the same way in longer steps.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed partial class PrototypeZombieEnemy : MonoBehaviour
{
    private const float StrikeDelay = 0.38f;
    // A tool is heavier than a hand: its blow takes longer and is easier to see.
    private const float ToolStrikeDelay = 0.58f;
    private const float AxeChance = 0.2f;
    private const float FallSeconds = 2.2f;
    private const float WhiskerLength = 1.5f;
    private const float SenseInterval = 0.12f;
    private const float StuckSeconds = 9f;
    private const float SightRadius = 4f;
    private const float StaggerSeconds = 0.45f;
    // A body that weighs moves a third of what the others do.
    private const float RepelSpeed = 9f, RepelSeconds = 1.6f;
    private const float RoarSeconds = 1.8f;
    private const float SlamInterval = 5.5f;
    private const float SlamGap = 1.5f;
    // Share of a slam that a shelter piece receives: it reaches several at once.
    private const float SlamOnShelter = 0.6f;
    private const float LungeNearest = 1.6f, LungeFarthest = 4.2f, LungeInterval = 5f, LungeSeconds = 0.42f, LungeSpeed = 6.4f, LungeWarning = 0.35f;

    private static readonly float[] DetourAngles = { 0f, 35f, 70f, 105f };
    private static readonly RaycastHit[] Hits = new RaycastHit[8];
    private static readonly Collider[] Near = new Collider[24];

    private CharacterController controller;
    private PrototypeHordeDirector director;
    private PrototypePlayerHealth target;
    private CharacterController targetBody;
    private PrototypePlayerController legs;
    private PrototypeShelterPiece obstacle;
    // A wall stands between its hands and the survivor.
    private bool behindWall;
    private ZombieStats stats;
    private RoundStrength strength;
    private float nextAttackTime;
    private float strikeAt = -1f;
    private float slamAt = -1f;
    private float nextSlam;
    private float nextLunge;
    private float lungeFrom = -1f;
    private float busyUntil;
    private float nextSense;
    private float verticalSpeed;
    private float detourSide = 1f;
    private Vector3 steering;
    private Vector3 hitImpulse;
    private Vector3 progressPoint;
    private float progressTime;
    private float recycleAt;
    private float standingHeight;
    private static int nextTurn;
    private int turn;
    private float waited;

    public ZombieKind Kind { get; private set; }
    public bool IsDefeated { get; private set; } = true;
    public float Health { get; private set; }
    public float MaximumHealth { get; private set; }
    /// <summary>True while it climbs out of the ground.</summary>
    public bool IsRising { get; private set; }
    /// <summary>True from the moment the red circle appears until the blow lands.</summary>
    public bool IsSlamming => slamAt >= 0f;
    public bool LastBlowHeavy { get; private set; }
    /// <summary>Direction, along the ground, in which the last blow pushed it.</summary>
    public Vector3 LastBlowWay { get; private set; }
    /// <summary>From the ground to the origin of the body, which is a metre over its feet or more in the largest.</summary>
    private float Middle => transform.localScale.y;
    public float BodyRadius => controller.radius * transform.localScale.x;
    /// <summary>Metres per second that it really moved along the ground in its last turn.</summary>
    public float Pace { get; private set; }
    /// <summary>True while the frost keeps it slow.</summary>
    public bool IsChilled => Time.time < chillUntil;
    /// <summary>Until when a firefly does not sting it again.</summary>
    public float StungUntil { get; set; }
    private float chillUntil, chillPace = 1f;
    /// <summary>True when some of it, or of its shadow, may be on the screen.</summary>
    public bool IsInSight => SceneryView.Sees(transform.position, SightRadius);

    public event System.Action AttackStarted;
    public event System.Action SlamStarted;
    public event System.Action Roared;
    public event System.Action Hurt;
    public event System.Action Fell;
    /// <summary>Raised when the zombie enters play, new or reused.</summary>
    public event System.Action Activated;
    /// <summary>Raised when it leaves play and waits to be used again.</summary>
    public event System.Action Retired;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        standingHeight = controller.height;
        turn = nextTurn++;
    }

    /// <param name="rises">It climbs out of the ground.</param>
    /// <param name="lies">It plays dead until somebody comes near.</param>
    public void Activate(PrototypeHordeDirector owner, PrototypePlayerHealth player, ZombieKind kind,
        RoundStrength round, Vector3 position, bool rises, bool lies = false)
    {
        director = owner;
        chillUntil = StungUntil = 0f;
        target = player;
        targetBody = player.GetComponent<CharacterController>();
        legs = player.GetComponent<PrototypePlayerController>();
        Kind = kind;
        stats = ZombieStats.For(kind);
        Health = MaximumHealth = stats.Health * round.Health;
        strength = round;
        IsDefeated = false;
        IsRising = rises;
        obstacle = null;
        behindWall = false;
        strikeAt = slamAt = lungeFrom = -1f;
        verticalSpeed = Pace = waited = 0f;
        hitImpulse = Vector3.zero;
        steering = Vector3.zero;
        nextSense = Time.time + Random.value * SenseInterval;
        busyUntil = rises ? Time.time + ZombieStats.RiseSeconds : 0f;
        nextAttackTime = Time.time + 0.5f;
        nextSlam = Time.time + 2f;
        nextLunge = Time.time + Random.Range(1f, 3f);
        detourSide = Random.value < 0.5f ? -1f : 1f;
        transform.localScale = Vector3.one * SizeOf(kind);
        IsCalm = false;
        ResetTricks(lies);
        MoveTo(position);
        ResetNewcomers(rises);
        Vector3 facing = player.transform.position - position;
        facing.y = 0f;
        if (facing.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(facing);
        enabled = true;
        name = "Zombie_" + kind;
        Activated?.Invoke();
        if (kind == ZombieKind.Colossus)
        {
            busyUntil = Time.time + RoarSeconds;
            Roared?.Invoke();
        }
    }

    public void Retire()
    {
        Retired?.Invoke();
        gameObject.SetActive(false);
    }

    public static float SizeOf(ZombieKind kind)
    {
        switch (kind)
        {
            case ZombieKind.Colossus: return 1.62f;
            case ZombieKind.Brute: return 1.28f;
            case ZombieKind.Runner: return 0.94f;
            case ZombieKind.Bloater: return 1.08f;
            default: return 1f;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || target == null) return;
        if (burstAt >= 0f) UpdateFuse();
        FadeShade();
        if (IsDefeated)
        {
            if (director != null && burstAt < 0f && Time.time >= recycleAt) director.Recycle(this);
            return;
        }

        Vector3 towardPlayer = target.transform.position - transform.position;
        towardPlayer.y = 0f;
        waited += Time.deltaTime;
        // A blow, given or taken, is always seen through to its end.
        bool acts = strikeAt >= 0f || slamAt >= 0f || pounceAt >= 0f || comesOutAt >= 0f || hitImpulse != Vector3.zero;
        if (!acts && !Attention.IsTurn(Time.frameCount, turn, Attention.FramesApart(IsInSight, towardPlayer.magnitude))) return;
        float step = waited;
        waited = 0f;
        if (IsLying)
        {
            UpdateLying(towardPlayer.magnitude);
            return;
        }
        if (IsCalm)
        {
            UpdateCalm(step, towardPlayer);
            return;
        }
        float gap = towardPlayer.magnitude - BodyRadius - targetBody.radius;
        Vector3 direction = towardPlayer.normalized;
        bool shut = GoesForWalls;
        if (!shut) obstacle = null;
        bool canReachPlayer = gap <= Reach && target.IsAlive && !behindWall;
        bool busy = Time.time < busyUntil;
        if (IsRising && !busy) IsRising = false;
        if (UpdateNewcomers(step, gap, direction, busy))
        {
            progressPoint = transform.position;
            progressTime = Time.time;
            return;
        }

        if (Time.time >= nextSense)
        {
            nextSense = Time.time + SenseInterval;
            PrototypeShelterPiece piece = FindPieceAhead(direction, gap <= Reach ? towardPlayer.magnitude : BodyRadius + 0.7f);
            // With the survivor outside nobody wastes a blow on a wall: they go around it.
            obstacle = shut ? piece : null;
            behindWall = piece != null && gap <= Reach;
            canReachPlayer &= !behindWall;
            steering = ChooseDirection(FindWay(direction, towardPlayer.magnitude));
        }

        if (Kind == ZombieKind.Bloater && !busy && target.IsAlive && (gap <= Burst.Trigger || obstacle != null)) LightFuse(Burst.Warning);
        // Whoever is about to burst or is screaming does nothing else.
        busy |= burstAt >= 0f || !busy && UpdateScream(gap);
        bool lunging = UpdateLunge(gap, busy);
        bool attacking = !busy && !lunging && target.IsAlive && stats.Damage > 0f && (canReachPlayer || obstacle != null);
        bool striking = strikeAt >= 0f || slamAt >= 0f;
        bool moving = !busy && target.IsAlive && !attacking && !striking;
        Vector3 heading = attacking || lunging || steering.sqrMagnitude < 0.01f ? direction : steering;
        if (moving && KeepsAway)
        {
            Vector3 retreat = KeepAway(steering.sqrMagnitude < 0.01f ? direction : steering, gap);
            moving = retreat != Vector3.zero;
            heading = moving ? retreat : direction;
        }
        // Once the fists go up the blow does not follow the player any more.
        if (heading.sqrMagnitude > 0.001f && !busy && slamAt < 0f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading, Vector3.up), 8f * step);

        float pace = lunging ? LungeSpeed : moving && lungeFrom < 0f ? stats.SpeedAt(strength.Pace, IsFurious) * (IsChilled ? chillPace : 1f) * ShadePace : 0f;
        verticalSpeed = controller.isGrounded && verticalSpeed < 0f ? ForestGround.Hold(pace + hitImpulse.magnitude) : verticalSpeed + Physics.gravity.y * step;
        Vector3 velocity = heading * pace + hitImpulse + Vector3.up * verticalSpeed;
        Vector3 before = transform.position;
        controller.Move(velocity * step);
        Vector3 moved = transform.position - before;
        moved.y = 0f;
        Pace = step > 0f ? moved.magnitude / step : 0f;
        hitImpulse = Vector3.MoveTowards(hitImpulse, Vector3.zero, 9f * step);

        if (!busy) UpdateAttack(attacking, gap);
        CheckProgress(moving && !lunging);
    }

    // ---- Blows ----------------------------------------------------------------------------------

    private void UpdateAttack(bool attacking, float gap)
    {
        if (slamAt >= 0f)
        {
            ShowSlamRing();
            if (Time.time >= slamAt) LandSlam();
            return;
        }
        if (strikeAt >= 0f)
        {
            if (Time.time < strikeAt) return;
            strikeAt = -1f;
            // The blow lands a moment after the gesture, so stepping back in time avoids it.
            if (obstacle != null) obstacle.TakeDamage(stats.Damage * stats.StructureDamageMultiplier * Strength);
            // Hands on the ground find nothing under whoever is in the air.
            else if (gap <= Reach + 0.25f && !behindWall && !(IsLow && legs.IsOverLow))
            {
                // The bark of the survivor may bring it down, or take its leg, with this same blow.
                bool grabs = IsLow;
                target.TakeDamage(stats.Damage * Strength, transform.position);
                if (grabs && !IsDefeated && target.IsAlive) GrabAnkle();
            }
            return;
        }
        if (stats.SlamRadius > 0f && Time.time >= nextSlam && target.IsAlive && (gap <= SlamGap || obstacle != null))
        {
            nextSlam = Time.time + SlamInterval;
            slamAt = Time.time + ZombieStats.SlamWarning;
            SlamStarted?.Invoke();
            return;
        }
        if (!attacking || Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + ZombieStats.AttackInterval;
        strikeAt = Time.time + (Kind == ZombieKind.Armed ? ToolStrikeDelay : StrikeDelay);
        AttackStarted?.Invoke();
    }

    private Vector3 SlamPoint => transform.position + transform.forward * (BodyRadius + stats.SlamRadius * 0.45f);

    private void ShowSlamRing()
    {
        if (SurvivalParticles.Current == null) return;
        float progress = 1f - Mathf.Clamp01((slamAt - Time.time) / ZombieStats.SlamWarning);
        Vector3 point = ForestGround.Floor(SlamPoint, 0.04f);
        SurvivalParticles.Current.Outline(point, stats.SlamRadius, BerneoxPalette.Ember, 0.9f);
        SurvivalParticles.Current.Outline(point, stats.SlamRadius * progress, BerneoxPalette.Ember, 0.6f);
        SurvivalParticles.Current.Glow(point, stats.SlamRadius * 1.1f, BerneoxPalette.Ember, 0.35f * progress);
    }

    private void LandSlam()
    {
        slamAt = -1f;
        nextAttackTime = Time.time + ZombieStats.AttackInterval;
        busyUntil = Time.time + 0.55f;
        Vector3 point = SlamPoint;
        Vector3 offset = target.transform.position - point;
        offset.y = 0f;
        if (offset.magnitude <= stats.SlamRadius + targetBody.radius * 0.5f && obstacle == null && !legs.IsOverLow) target.TakeDamage(stats.SlamDamage * Strength, transform.position);
        DamageShelter(point, stats.SlamRadius, stats.SlamDamage * stats.StructureDamageMultiplier * SlamOnShelter * Strength);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Shock(point, stats.SlamRadius);
        BerneoxSound.PlayAt(Sfx.Slam, point, Kind == ZombieKind.Colossus ? 1f : 0.75f);
        float distance = (target.transform.position - point).magnitude;
        PrototypeFollowCamera.Shake(Mathf.Clamp01(1.2f - distance / 16f) * (Kind == ZombieKind.Colossus ? 0.4f : 0.22f));
    }

    /// <summary>What happens beside the shelter does not wear it out: only with the survivor closed in it is a target.</summary>
    private void DamageShelter(Vector3 point, float radius, float damage)
    {
        if (!GoesForWalls) return;
        int count = Physics.OverlapSphereNonAlloc(point, radius, Near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        PrototypeShelterPiece last = null;
        for (int i = 0; i < count; i++)
        {
            PrototypeShelterPiece piece = Near[i].GetComponentInParent<PrototypeShelterPiece>();
            // The colliders of one piece come together, so this is enough not to hit it twice.
            if (piece == null || piece == last) continue;
            last = piece;
            piece.TakeDamage(damage);
        }
    }

    /// <summary>Runners crouch for a moment and jump forward when the player is just out of reach.</summary>
    private bool UpdateLunge(float gap, bool busy)
    {
        if (Kind != ZombieKind.Runner || busy) return false;
        if (lungeFrom >= 0f)
        {
            float passed = Time.time - lungeFrom;
            if (passed < LungeWarning) return false;
            if (passed < LungeWarning + LungeSeconds && gap > 0.1f) return true;
            lungeFrom = -1f;
            return false;
        }
        if (Time.time < nextLunge || gap < LungeNearest || gap > LungeFarthest || obstacle != null || strikeAt >= 0f || !target.IsAlive) return false;
        if (!IsWayOpen()) return false;
        nextLunge = Time.time + LungeInterval;
        lungeFrom = Time.time;
        Lunged?.Invoke();
        return false;
    }

    // ---- Finding the way ------------------------------------------------------------------------

    /// <summary>With the survivor closed in, everybody. The largest do not fit through a door, so for them a roof is enough.</summary>
    private bool GoesForWalls
    {
        get
        {
            PrototypeShelterBuilder shelter = SurvivalSession.Current.Shelter;
            return shelter.ClosesIn || (Kind == ZombieKind.Brute || Kind == ZombieKind.Colossus) && shelter.IsUnderRoof(target.transform.position);
        }
    }

    private bool IsWayOpen()
    {
        SurvivalWorld world = SurvivalWorld.Current;
        Vector3 from = transform.position, to = target.transform.position;
        return world == null || world.Ways.IsOpen(from.x, from.z, to.x, to.z);
    }

    /// <summary>Straight on when nothing stands between them, and otherwise the way around the houses.</summary>
    private Vector3 FindWay(Vector3 direction, float distance)
    {
        if (distance < 2f && !behindWall || IsWayOpen()) return direction;
        Vector3 from = transform.position;
        return SurvivalWorld.Current.Ways.TryDirection(from.x, from.z, out float x, out float z) ? new Vector3(x, 0f, z) : direction;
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

    /// <summary>The wanted way when it is clear, otherwise the smallest detour that is.</summary>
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
        bool shut = GoesForWalls;
        int count = Physics.SphereCastNonAlloc(transform.position + Vector3.down * 0.2f, BodyRadius * 0.8f, direction, Hits,
            WhiskerLength, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Hits[i].collider;
            // Other bodies move out of the way, and the shelter of whoever is closed in is meant to be attacked.
            if (hit is CharacterController || shut && hit.GetComponentInParent<PrototypeShelterPiece>() != null) continue;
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

    // ---- Being hit ------------------------------------------------------------------------------

    public void TakeDamage(float damage, Vector3 hitOrigin, float push, bool heavy = false)
    {
        if (IsDefeated || damage <= 0f || under) return;
        damage = PassTheDoor(damage, hitOrigin, heavy) * (IsDizzy ? Dizzy.DamageTaken : 1f);
        markedUntil = Time.time + Shade.MarkedSeconds;
        if (IsCalm)
        {
            // Nobody defends themselves from what they have not seen.
            if (!IsLying) damage *= Calm.Surprise;
            Rouse();
            director.Tell(this);
        }
        // Whoever strikes first at a body on the ground does not get surprised.
        if (IsLying) Wake();
        Health -= damage;
        LastBlowHeavy = heavy;
        Vector3 knockback = transform.position - hitOrigin;
        knockback.y = 0f;
        knockback.Normalize();
        LastBlowWay = knockback;
        bool isHeavyBody = Kind == ZombieKind.Brute || Kind == ZombieKind.Colossus;
        // A touch of fire does not stop a body that a strong blow has thrown.
        if (!isHeavyBody && push * push >= hitImpulse.sqrMagnitude) hitImpulse = knockback * push;
        if (SurvivalParticles.Current != null)
            SurvivalParticles.Current.Blow(transform.position - knockback * BodyRadius * 0.6f + Vector3.up * (IsLow ? -0.6f : 0.25f * transform.localScale.y), knockback, heavy);
        director.ReportHit(this, damage, heavy);
        InterruptScream();
        if (Health > 0f)
        {
            if (heavy && !isHeavyBody && !IsRising && !HasDoor)
            {
                // A heavy blow interrupts whatever it was about to do.
                busyUntil = Mathf.Max(IsDizzy ? dizzyUntil : 0f, Time.time + StaggerSeconds);
                strikeAt = lungeFrom = -1f;
                StopNewcomers();
            }
            Hurt?.Invoke();
            if (heavy) TryLoseArm();
            return;
        }

        if (TryLoseLeg()) return;
        Collapse();
        Fell?.Invoke();
        LoseLimb(LostLimb.OnFall(Kind, heavy, MissingArm, IsLow, Random.value, Random.value));
        BerneoxSound.PlayAt(Sfx.ZombieFall, transform.position, 0.8f);
        if (Kind == ZombieKind.Bloater) LightFuse(Burst.WarningAfterFall);
        director.ReportDefeated(this);
    }

    /// <summary>Walks slower for a while.</summary>
    /// <param name="pace">Share of its speed that it keeps.</param>
    public void Chill(float pace, float seconds)
    {
        chillPace = pace;
        chillUntil = Time.time + seconds;
    }

    /// <summary>True when a blow, a slam, a leap or a burst of this one would reach the survivor within that time.</summary>
    public bool IsAboutToHit(float seconds)
    {
        if (target == null) return false;
        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        float gap = offset.magnitude - BodyRadius - targetBody.radius;
        if (burstAt >= 0f) return burstAt - Time.time <= seconds && offset.magnitude <= Burst.Radius;
        if (IsDefeated) return false;
        if (flies) return pounceAt + Pounce.Warning + Pounce.Flight - Time.time <= seconds && Reaches(pounceTo, Pounce.Radius);
        if (under) return comesOutAt >= 0f && comesOutAt - Time.time <= seconds && Reaches(transform.position, Burrow.Radius);
        if (strikeAt >= 0f) return obstacle == null && strikeAt - Time.time <= seconds && gap <= Reach + 0.25f;
        if (slamAt < 0f) return lungeFrom >= 0f && gap <= LungeNearest && Time.time - lungeFrom >= LungeWarning * 0.5f;
        Vector3 fromSlam = target.transform.position - SlamPoint;
        fromSlam.y = 0f;
        return slamAt - Time.time <= seconds && fromSlam.magnitude <= stats.SlamRadius + targetBody.radius * 0.5f;
    }

    private bool Reaches(Vector3 point, float radius)
    {
        Vector3 offset = target.transform.position - point;
        offset.y = 0f;
        return offset.magnitude <= radius + targetBody.radius * 0.5f;
    }

    /// <summary>Goes back without being hurt and forgets the blow that it was preparing.</summary>
    public void Repel(Vector3 point)
    {
        if (IsDefeated || IsHidden || IsRising) return;
        StopNewcomers();
        Vector3 away = transform.position - point;
        away.y = 0f;
        strikeAt = slamAt = lungeFrom = -1f;
        busyUntil = Mathf.Max(busyUntil, Time.time + RepelSeconds);
        hitImpulse = away.normalized * (Kind == ZombieKind.Brute || Kind == ZombieKind.Colossus ? RepelSpeed / 3f : RepelSpeed);
        InterruptScream();
        Hurt?.Invoke();
    }

    private void Collapse()
    {
        StopNewcomers();
        IsDefeated = true;
        IsRising = false;
        controller.enabled = false;
        recycleAt = Time.time + FallSeconds;
        LeaveLoot();
    }

    private void LeaveLoot()
    {
        Vector3 ground = ForestGround.Floor(transform.position);
        if (Kind == ZombieKind.Colossus)
        {
            PrototypeResourcePickup.SpawnLoot(ground + new Vector3(0.9f, 0f, 0.4f), ItemId.Food, 3);
            PrototypeResourcePickup.SpawnLoot(ground + new Vector3(-0.8f, 0f, 0.5f), ItemId.Scrap, 8);
            PrototypeResourcePickup.SpawnLoot(ground + new Vector3(0f, 0f, -0.9f), ItemId.Wood, 8);
            return;
        }
        if (Kind == ZombieKind.Armed && Random.value < AxeChance)
        {
            PrototypeResourcePickup.SpawnLoot(ground, ItemId.Axe, 1);
            return;
        }
        ItemId drop = Random.value < 0.5f ? ItemId.Scrap : Random.value < 0.6f ? ItemId.Wood : ItemId.Food;
        PrototypeResourcePickup.SpawnLoot(ground, drop, drop == ItemId.Food ? 1 : Random.Range(1, 4));
    }
}
