using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>What takes the survivor off the ground, or along it: jumps, slides, low things, falling blows and cables.</summary>
public sealed partial class PrototypePlayerController
{
    private static readonly RaycastHit[] Ahead = new RaycastHit[12];
    private static readonly Collider[] Around = new Collider[16];
    // Metres between two looks along the way to the other side of something.
    private const float SideStep = 0.15f;
    private const float RunIntoSeconds = 0.07f;
    private const float ProbeRadius = 0.3f, HipsHeight = 0.55f, HeadHeight = 1.45f;

    private readonly List<PrototypeZombieEnemy> tripped = new List<PrototypeZombieEnemy>();
    private bool sliding;
    private bool airborne;
    private bool jumped;
    private bool dropping;
    private float groundedAt, jumpAskedAt = -10f, landedAt = -10f, landWeight, perchedSince = -1f;
    private float vaultStarted = -100f, vaultSeconds, vaultEdge, blockedSince = -1f;
    private Vector3 vaultFrom, vaultTo;
    private ZipRoute route;
    private float rideStarted;

    private float Feet => transform.position.y - controller.height * 0.5f * transform.localScale.y + controller.center.y;
    /// <summary>Feet over the ground that is under them, in metres.</summary>
    public float FeetHeight => Feet - ForestGround.HeightAt(transform.position.x, transform.position.z);
    public bool IsAirborne => airborne;
    public bool IsSliding => sliding && IsDodging;
    public bool IsVaulting => Time.time - vaultStarted < vaultSeconds;
    /// <summary>On the ladder of a cable or hanging from it.</summary>
    public bool IsRiding => route != null;
    public bool IsClimbing => route != null && Time.time - rideStarted < ZipRoute.ClimbSeconds;
    public ZipRoute Route => route;
    /// <summary>Share of the cable that is already behind.</summary>
    public float RideShare => route == null ? 0f : route.ShareAt(Time.time - rideStarted - ZipRoute.ClimbSeconds);
    /// <summary>The body belongs to a movement that has to end before another begins.</summary>
    public bool IsBusy => IsDodging || IsVaulting || IsRiding || dropping;
    /// <summary>What moves along the ground passes under the boots.</summary>
    public bool IsOverLow => IsRiding || IsVaulting || airborne && FeetHeight > Leaps.OverLow;
    /// <summary>Standing on a car, a bale or anything else that is not the ground.</summary>
    public bool IsPerched => !airborne && !IsRiding && !IsVaulting && FeetHeight > Leaps.OverLow;
    public bool CanJump => stamina >= JumpStamina && controller.enabled && !IsBusy && !IsCharging && !IsGrabbed && !combat.IsStriking;
    public float JumpStamina => Leaps.JumpCost * Effort;
    /// <summary>High enough, and with strength, to fall on somebody.</summary>
    public bool CanDrop => airborne && !IsBusy && FeetHeight >= Leaps.DropFrom && stamina >= Leaps.DropCost * Effort;
    /// <summary>How much the last landing is still noticed, from 0 to 1.</summary>
    public float LandDip => landWeight * FirstPerson.Dip((Time.time - landedAt) / Leaps.LandSeconds);

    public event Action Jumped;
    /// <summary>The feet touch the ground again, with how strong it was from 0 to 1.</summary>
    public event Action<float> Landed;
    public event Action Slid;
    public event Action Vaulted;
    /// <summary>It starts up the ladder of a cable, and lets go of it.</summary>
    public event Action RideStarted;
    public event Action RideEnded;

    /// <summary>Over whatever low thing is ahead, or simply up.</summary>
    public bool TryJump()
    {
        if (Time.timeScale <= 0f || !enabled) return false;
        jumpAskedAt = Time.time;
        return Jump();
    }

    private bool Jump()
    {
        bool stands = controller.enabled && (!airborne || !jumped && Time.time - groundedAt < Leaps.LateSeconds);
        if (!stands || !CanJump) return false;
        jumpAskedAt = -10f;
        Vector3 move = CameraRelativeMove(ReadMovementInput());
        Vector3 way = move.sqrMagnitude > 0.04f ? move.normalized : transform.forward;
        lastSprintTime = Time.time;
        if (TryVault(way)) return true;
        stamina -= JumpStamina;
        verticalSpeed = Leaps.JumpSpeed;
        airborne = jumped = true;
        airWay = move.sqrMagnitude > 0.001f ? move.normalized : transform.forward;
        Jumped?.Invoke();
        return true;
    }

    /// <summary>Straight down with the whole weight on the weapon.</summary>
    public void Drop()
    {
        dropping = true;
        lastSprintTime = Time.time;
        stamina = Mathf.Max(0f, stamina - Leaps.DropCost * Effort);
        verticalSpeed = -Leaps.DropSpeed * 0.35f;
    }

    // ---- In the air -------------------------------------------------------------------------------

    private Vector3 airWay;

    /// <summary>Whether the ground is under the boots, once a frame and after having moved.</summary>
    private void FeelGround()
    {
        if (controller.isGrounded && verticalSpeed <= 0f)
        {
            if (airborne) Land();
            airborne = jumped = dropping = false;
            groundedAt = Time.time;
            SlipOff();
            return;
        }
        // A step down is not a fall.
        if (airborne || Time.time - groundedAt < Leaps.LateSeconds) return;
        airborne = true;
        // What kept it against the ground does not throw it down when the ground ends.
        verticalSpeed = Mathf.Max(verticalSpeed, -2f);
        airWay = transform.forward;
    }

    private void Land()
    {
        landWeight = Leaps.Weight(-verticalSpeed);
        landedAt = Time.time;
        Landed?.Invoke(landWeight);
    }

    /// <summary>Nobody waits for the dawn on top of a roof: whatever is higher than a cart is too steep to stand on.</summary>
    private void SlipOff()
    {
        if (FeetHeight <= Leaps.HighestPerch)
        {
            perchedSince = -1f;
            return;
        }
        if (perchedSince < 0f) perchedSince = Time.time;
        if (Time.time - perchedSince < Leaps.PerchSeconds) return;
        Vector3 feet = transform.position + Vector3.down * (controller.height * 0.5f);
        int count = Physics.OverlapSphereNonAlloc(feet, 0.5f, Around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Vector3 away = transform.forward;
        for (int i = 0; i < count; i++)
        {
            if (Around[i] is CharacterController) continue;
            away = transform.position - Around[i].bounds.center;
            break;
        }
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = transform.forward;
        controller.Move(away.normalized * Leaps.SlipSpeed * Time.deltaTime);
    }

    // ---- Along the ground ---------------------------------------------------------------------------

    private void Slide(float passed)
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || passed > 0.85f) return;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            PrototypeZombieEnemy zombie = zombies[i];
            Vector3 offset = zombie.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > controller.radius + zombie.BodyRadius + Leaps.TripMargin || Vector3.Dot(offset, dodgeWay) < -0.2f || tripped.Contains(zombie)) continue;
            tripped.Add(zombie);
            // Aside, out of the way, instead of ahead where they would stop the slide.
            Vector3 side = Vector3.Cross(Vector3.up, dodgeWay);
            if (Vector3.Dot(offset, side) < 0f) side = -side;
            if (zombie.IsHidden || zombie.IsFlying) continue;
            zombie.Trip();
            zombie.TakeDamage(Leaps.TripDamage * session.Boons.Power, zombie.transform.position - side - dodgeWay * 0.4f, Leaps.TripPush, true);
        }
    }

    // ---- Over low things ----------------------------------------------------------------------------

    /// <summary>There is something low ahead with room on the other side, or on top.</summary>
    public bool IsByLow => controller.enabled && !airborne && !IsBusy && FindVault(transform.forward, out _, out _);

    private bool TryVault(Vector3 way)
    {
        if (!FindVault(way, out Vector3 to, out float edge)) return false;
        stamina = Mathf.Max(0f, stamina - Leaps.VaultCost * Effort);
        vaultFrom = transform.position;
        vaultTo = to;
        vaultEdge = edge;
        vaultStarted = Time.time;
        // Longer things take a little longer.
        vaultSeconds = to.y > vaultFrom.y + 0.1f ? Leaps.ClimbSeconds : Leaps.VaultSeconds * Mathf.Lerp(0.85f, 1.25f, (to - vaultFrom).magnitude / Leaps.FarthestSide);
        controller.enabled = false;
        if (!PrototypeFollowCamera.IsFirstPerson) transform.rotation = Quaternion.LookRotation(way, Vector3.up);
        Vaulted?.Invoke();
        return true;
    }

    /// <summary>Whoever runs against a fence goes over it without being asked.</summary>
    private void VaultRunning(Vector3 way)
    {
        Vector3 speed = controller.velocity;
        speed.y = 0f;
        bool blocked = IsSprinting && way.sqrMagnitude > 0.5f && currentPlanarSpeed > moveSpeed && speed.magnitude < currentPlanarSpeed * 0.35f;
        if (!blocked) blockedSince = -1f;
        else if (blockedSince < 0f) blockedSince = Time.time;
        else if (Time.time - blockedSince >= RunIntoSeconds)
        {
            blockedSince = Time.time;
            TryVault(way.normalized);
        }
    }

    /// <param name="to">Place of the body on the other side.</param>
    /// <param name="edge">Height of the thing over the ground of the forest.</param>
    private bool FindVault(Vector3 way, out Vector3 to, out float edge)
    {
        to = Vector3.zero;
        edge = 0f;
        float feet = Feet, half = transform.position.y - feet;
        Vector3 origin = transform.position;
        origin.y = feet + 0.45f;
        int count = Physics.SphereCastNonAlloc(origin, 0.12f, way, Ahead, controller.radius + Leaps.VaultReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Collider thing = null;
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (Ahead[i].collider is CharacterController || ForestGround.IsFloor(Ahead[i].collider) || Ahead[i].distance >= nearest) continue;
            nearest = Ahead[i].distance;
            thing = Ahead[i].collider;
        }
        if (thing == null) return false;
        edge = thing.bounds.max.y;
        if (!Leaps.IsLow(edge - Mathf.Max(ForestGround.HeightAt(origin.x, origin.z), feet - Leaps.HighestPerch)) || edge < feet + 0.2f) return false;
        for (float along = nearest + SideStep; along <= Leaps.FarthestSide; along += SideStep)
        {
            Vector3 place = origin + way * along;
            // Nothing over the thing may stop the body on its way, such as the wall behind a bench.
            if (!IsFree(place, edge, true)) return false;
            if (!SurvivalWorld.IsInside(place) || ForestPlan.IsWater(place.x, place.z, 0.6f)) return false;
            float ground = ForestGround.HeightAt(place.x, place.z);
            // Over the edge of a slope there may be nowhere to land but far below.
            if (ground > edge + 0.4f) return false;
            if (!IsFree(place, ground, false)) continue;
            to = new Vector3(place.x, ground + half + 0.02f, place.z);
            return true;
        }
        // Too wide to go over: up onto it.
        Vector3 top = origin + way * (nearest + 0.55f);
        if (!IsFree(top, edge, true)) return false;
        to = new Vector3(top.x, edge + half + 0.02f, top.z);
        return true;
    }

    /// <summary>A body fits there with its boots at that height. Whoever is alive moves aside.</summary>
    private static bool IsFree(Vector3 place, float feet, bool passing)
    {
        // On the way over, the legs go to one side of the body and only need a little.
        float low = feet + (passing ? HipsHeight : ProbeRadius + 0.08f);
        return IsFree(new Vector3(place.x, low, place.z)) && IsFree(new Vector3(place.x, feet + (passing ? HeadHeight * 0.75f : HeadHeight), place.z));
    }

    private static bool IsFree(Vector3 point)
    {
        int count = Physics.OverlapSphereNonAlloc(point, ProbeRadius, Around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!(Around[i] is CharacterController) && !ForestGround.IsFloor(Around[i])) return false;
        return true;
    }

    private void Vault()
    {
        IsSprinting = false;
        float passed = Mathf.Clamp01((Time.time - vaultStarted) / vaultSeconds), half = controller.height * 0.5f;
        Vector3 place = Vector3.Lerp(vaultFrom, vaultTo, Leaps.VaultShare(passed));
        place.y = Leaps.VaultHeight(vaultFrom.y - half, vaultEdge, vaultTo.y - half, passed) + half;
        transform.position = place;
        currentPlanarSpeed = moveSpeed;
        if (passed >= 1f) EndVault();
        ReportStamina();
    }

    private void EndVault()
    {
        vaultStarted = -100f;
        transform.position = vaultTo;
        controller.enabled = true;
        verticalSpeed = -2f;
        groundedAt = Time.time;
        airborne = jumped = false;
    }

    // ---- Under a cable ------------------------------------------------------------------------------

    public bool TryRide(ZipRoute along)
    {
        if (!enabled || !controller.enabled || IsBusy || IsGrabbed || airborne) return false;
        route = along;
        rideStarted = Time.time;
        grabbedUntil = 0f;
        controller.enabled = false;
        // Out of reach of everybody until the boots are back on the ground.
        health.Protect(ZipRoute.ClimbSeconds + along.RideSeconds + 0.3f);
        RideStarted?.Invoke();
        return true;
    }

    private void Ride()
    {
        IsSprinting = false;
        currentPlanarSpeed = 0f;
        float passed = Time.time - rideStarted, half = controller.height * 0.5f;
        Quaternion heading = Quaternion.Euler(0f, route.Turn, 0f);
        if (!PrototypeFollowCamera.IsFirstPerson) transform.rotation = Quaternion.Slerp(transform.rotation, heading, turnSpeed * Time.deltaTime);
        Vector3 foot = ForestGround.At(route.FootX, route.FootZ, half);
        Vector3 top = new Vector3(route.FromX, route.HeightAt(0f) - ZipRoute.Hang + half, route.FromZ);
        if (passed < ZipRoute.ClimbSeconds)
        {
            float share = passed / ZipRoute.ClimbSeconds;
            Vector3 up = foot;
            up.y = Mathf.Lerp(foot.y, top.y, Mathf.Clamp01((share - 0.12f) / 0.72f));
            // At the top it goes round the mast to the bar.
            Vector3 place = Vector3.Lerp(up, top, Mathf.Clamp01((share - 0.84f) / 0.16f));
            transform.position = Vector3.MoveTowards(transform.position, place, 9f * Time.deltaTime);
        }
        else
        {
            float share = RideShare;
            transform.position = new Vector3(Mathf.Lerp(route.FromX, route.ToX, share), route.HeightAt(share) - ZipRoute.Hang + half, Mathf.Lerp(route.FromZ, route.ToZ, share));
            if (passed >= ZipRoute.ClimbSeconds + route.RideSeconds) LetGo();
        }
        stamina = Mathf.Min(maximumStamina, stamina + staminaRecoveryPerSecond * Time.deltaTime);
        ReportStamina();
    }

    private void LetGo()
    {
        airWay = Quaternion.Euler(0f, route.Turn, 0f) * Vector3.forward;
        route = null;
        controller.enabled = true;
        verticalSpeed = 0f;
        currentPlanarSpeed = moveSpeed * 0.4f;
        airborne = true;
        jumped = true;
        RideEnded?.Invoke();
    }

    /// <summary>Whatever it was doing in the air is over, and the body is wherever somebody has put it.</summary>
    private void Forget()
    {
        bool rode = route != null;
        route = null;
        vaultStarted = -100f;
        sliding = airborne = jumped = dropping = false;
        groundedAt = Time.time;
        perchedSince = -1f;
        controller.enabled = true;
        if (rode) RideEnded?.Invoke();
    }

    /// <summary>Somebody who is defeated in the air still falls to the ground.</summary>
    public void Settle()
    {
        if (!controller.enabled || controller.isGrounded && !airborne) return;
        verticalSpeed -= Leaps.Gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalSpeed * Time.deltaTime);
        if (!controller.isGrounded) return;
        airborne = jumped = dropping = false;
        verticalSpeed = 0f;
        groundedAt = Time.time;
    }
}
