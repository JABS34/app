using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The five that arrive from the seventh round on: one jumps from far away, one spits, one covers itself with
/// the door of a car, one comes under the ground and one is only a pair of eyes. All of them can be read in time.
/// </summary>
public sealed partial class PrototypeZombieEnemy
{
    private const float DirtInterval = 0.11f, LightInterval = 0.2f;
    private const float FacingAssist = 9f;

    private float pounceAt = -1f, nextPounce, dizzyUntil;
    private bool flies;
    private Vector3 pounceFrom, pounceTo;
    private float spitAt = -1f, nextSpit;
    private DoorShield door;
    private float openUntil;
    private bool under;
    private float dugAt, comesOutAt = -1f, surfacedAt, diveEnds = -1f, nextDirt;
    private int dives;
    private float markedUntil, nextLight;
    private bool lit;

    /// <summary>In the air, between the place where it was and the ring.</summary>
    public bool IsFlying => flies;
    /// <summary>It has just missed or lost its door: every blow does more.</summary>
    public bool IsDizzy => Time.time < dizzyUntil;
    /// <summary>Under the ground, where nothing reaches it.</summary>
    public bool IsUnder => under;
    /// <summary>Nobody could know that it is there.</summary>
    public bool IsHidden => IsLying || under;
    /// <summary>From 0 to 1, how near it is to coming out of the ground.</summary>
    public float Rise => comesOutAt < 0f ? 0f : 1f - Mathf.Clamp01((comesOutAt - Time.time) / Burrow.Warning);
    public bool HasDoor => door != null && door.Holds;
    /// <summary>From 0 to 1, how much of it the darkness covers.</summary>
    public float Darkness { get; private set; }

    public event System.Action Crouched;
    public event System.Action SpitStarted;
    public event System.Action DoorBroken;
    public event System.Action Dived;
    public event System.Action Emerged;

    private void ResetNewcomers(bool rises)
    {
        pounceAt = spitAt = comesOutAt = diveEnds = -1f;
        flies = lit = under = false;
        dizzyUntil = openUntil = markedUntil = 0f;
        nextPounce = Time.time + Random.Range(0.4f, 1.6f);
        nextSpit = Time.time + Random.Range(0.8f, 2f);
        door = Kind == ZombieKind.Shielded ? new DoorShield(strength.Health) : null;
        dives = 0;
        Darkness = Kind == ZombieKind.Shade ? 1f : 0f;
        if (Kind == ZombieKind.Burrower && !rises) GoUnder();
    }

    /// <summary>Forgets whatever it was about to do. In the air it falls where it is.</summary>
    private void StopNewcomers()
    {
        if (flies) Land(transform.position, false);
        pounceAt = spitAt = -1f;
    }

    /// <summary>True when one of these movements takes the whole body for now.</summary>
    private bool UpdateNewcomers(float step, float gap, Vector3 direction, bool busy)
    {
        switch (Kind)
        {
            case ZombieKind.Leaper: return UpdatePounce(gap, direction, busy, step);
            case ZombieKind.Spitter: return UpdateSpit(gap, direction, busy, step);
            case ZombieKind.Burrower: return UpdateBurrow(step, gap, direction, busy);
            case ZombieKind.Shade: UpdateShade(); return false;
            default: return false;
        }
    }

    private bool IsBetweenBlows => strikeAt < 0f && slamAt < 0f && target.IsAlive;

    private void TurnTo(Vector3 direction, float step)
    {
        if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction, Vector3.up), FacingAssist * step);
    }

    // ---- The one that jumps ---------------------------------------------------------------------

    private bool UpdatePounce(float gap, Vector3 direction, bool busy, float step)
    {
        if (pounceAt < 0f)
        {
            if (busy || !IsBetweenBlows || Time.time < nextPounce || gap < Pounce.Nearest || gap > Pounce.Farthest) return false;
            pounceAt = Time.time;
            nextPounce = Time.time + Pounce.Interval;
            pounceFrom = transform.position;
            pounceTo = PlaceToLand(target.transform.position);
            Crouched?.Invoke();
            BerneoxSound.PlayAt(Sfx.Creak, transform.position, 0.7f, 0.1f);
            return true;
        }
        float passed = Time.time - pounceAt;
        if (passed < Pounce.Follows) pounceTo = PlaceToLand(target.transform.position);
        Vector3 ring = ForestGround.Floor(pounceTo, 0.04f);
        if (SurvivalParticles.Current != null)
        {
            float progress = Mathf.Clamp01(passed / (Pounce.Warning + Pounce.Flight));
            SurvivalParticles.Current.Outline(ring, Pounce.Radius, BerneoxPalette.Ember, 0.9f);
            SurvivalParticles.Current.Outline(ring, Pounce.Radius * progress, BerneoxPalette.Ember, 0.6f);
        }
        if (passed < Pounce.Warning)
        {
            TurnTo((pounceTo - transform.position).normalized, step);
            Pace = 0f;
            return true;
        }
        if (!flies)
        {
            flies = true;
            pounceFrom = transform.position;
            // Over walls and heads: nothing touches it until it comes down.
            controller.enabled = false;
            BerneoxSound.PlayAt(Sfx.Leap, transform.position, 0.8f, 0.08f);
            if (SurvivalParticles.Current != null) SurvivalParticles.Current.Dust(ForestGround.Floor(pounceFrom, 0.05f), 5, 1f);
        }
        float share = Mathf.Clamp01((passed - Pounce.Warning) / Pounce.Flight);
        transform.position = Vector3.Lerp(pounceFrom, pounceTo, share) + Vector3.up * Pounce.HeightAt(share);
        Pace = 0f;
        if (share >= 1f) Land(pounceTo, true);
        return true;
    }

    private void Land(Vector3 place, bool strikes)
    {
        flies = false;
        pounceAt = -1f;
        place = ForestGround.Floor(place, Middle);
        MoveTo(place);
        verticalSpeed = 0f;
        nextAttackTime = Time.time + 0.6f;
        if (!strikes) return;
        Vector3 ground = ForestGround.Floor(place, 0.04f);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Shock(ground, Pounce.Radius);
        BerneoxSound.PlayAt(Sfx.Slam, ground, 0.6f, 0.1f);
        Vector3 offset = target.transform.position - place;
        offset.y = 0f;
        PrototypeFollowCamera.Shake(Mathf.Clamp01(1f - offset.magnitude / 9f) * 0.16f);
        if (offset.magnitude <= Pounce.Radius + targetBody.radius * 0.5f && !legs.IsOverLow)
        {
            target.TakeDamage(Pounce.Damage * Strength, place);
            busyUntil = Time.time + 0.5f;
            return;
        }
        DamageShelter(ground, Pounce.Radius, Pounce.Damage * Strength);
        BeDizzy(Pounce.DizzySeconds);
    }

    /// <summary>The place itself, or the nearest one on the way where a body fits.</summary>
    private Vector3 PlaceToLand(Vector3 wanted)
    {
        Vector3 from = transform.position, place = wanted;
        for (float share = 1f; share > 0.2f; share -= 0.1f)
        {
            Vector3 candidate = ForestGround.Floor(Vector3.Lerp(from, place, share), Middle);
            if (HasRoom(candidate)) return candidate;
        }
        return from;
    }

    private bool HasRoom(Vector3 place)
    {
        if (!SurvivalWorld.IsInside(place) || ForestPlan.IsWater(place.x, place.z) || SurvivalWorld.Current != null && !SurvivalWorld.Current.Ways.IsFree(place.x, place.z)) return false;
        int count = Physics.OverlapSphereNonAlloc(place, BodyRadius * 0.9f, Near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!(Near[i] is CharacterController) && !ForestGround.IsFloor(Near[i])) return false;
        return true;
    }

    private void BeDizzy(float seconds)
    {
        dizzyUntil = busyUntil = Time.time + seconds;
        strikeAt = -1f;
    }

    // ---- The one that spits ---------------------------------------------------------------------

    private bool UpdateSpit(float gap, Vector3 direction, bool busy, float step)
    {
        if (spitAt < 0f)
        {
            if (busy || !IsBetweenBlows || Time.time < nextSpit || gap > Spit.Farthest + 1.5f || gap < 1.2f) return false;
            spitAt = Time.time + Spit.Warning;
            nextSpit = Time.time + Spit.Interval;
            SpitStarted?.Invoke();
            BerneoxSound.PlayAt(Sfx.Swell, transform.position, 0.6f, 0.12f);
            return true;
        }
        TurnTo(direction, step);
        Pace = 0f;
        if (Time.time < spitAt) return true;
        spitAt = -1f;
        busyUntil = Time.time + 0.5f;
        Vector3 mouth = transform.position + transform.forward * 0.45f + Vector3.up * 0.5f;
        if (MudBalls.Current != null) MudBalls.Current.Throw(this, mouth, target.transform.position, Strength);
        return true;
    }

    // ---- The one with a door --------------------------------------------------------------------

    /// <summary>What reaches the body of a blow that comes from there.</summary>
    private float PassTheDoor(float damage, Vector3 from, bool heavy)
    {
        if (!HasDoor || Time.time < openUntil || IsRising) return damage;
        Vector3 way = from - transform.position;
        way.y = 0f;
        if (way.sqrMagnitude < 0.0001f || !DoorShield.Covers(Vector3.Dot(transform.forward, way.normalized))) return damage;
        float passes = door.Take(damage, heavy);
        Vector3 at = transform.position + transform.forward * (BodyRadius + 0.2f) + Vector3.up * 0.1f;
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Sparkle(at, BerneoxPalette.Lantern);
        BerneoxSound.PlayAt(Sfx.Clang, at, heavy ? 1f : 0.7f, 0.1f);
        if (door.Holds) return passes;
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Planks(at, transform.right, true);
        BerneoxSound.PlayAt(Sfx.Metal, at, 1f, 0.05f);
        DoorBroken?.Invoke();
        BeDizzy(DoorShield.DizzySeconds);
        SurvivalSession session = SurvivalSession.Current;
        if (session != null) session.ShowMessage("¡Rompiste la puerta! Ya nada lo cubre");
        return passes;
    }

    /// <summary>Somebody has slid between its legs: the door goes up and leaves it open.</summary>
    public void Trip()
    {
        if (HasDoor) openUntil = Time.time + DoorShield.OpenSeconds;
    }

    // ---- The one that digs ----------------------------------------------------------------------

    private void GoUnder()
    {
        under = true;
        controller.enabled = false;
        dugAt = Time.time;
        comesOutAt = diveEnds = -1f;
    }

    private bool UpdateBurrow(float step, float gap, Vector3 direction, bool busy)
    {
        if (diveEnds >= 0f)
        {
            Pace = 0f;
            if (Time.time >= diveEnds) GoUnder();
            return true;
        }
        if (!under)
        {
            if (busy || !IsBetweenBlows || dives >= Burrow.Dives || Time.time - surfacedAt < Burrow.SurfaceSeconds || gap < Burrow.DiveGap) return false;
            dives++;
            diveEnds = Time.time + Burrow.DiveSeconds;
            Dived?.Invoke();
            BerneoxSound.PlayAt(Sfx.Emerge, transform.position, 0.6f, 0.1f);
            return true;
        }
        Vector3 place = transform.position, ground = ForestGround.Floor(place, 0.04f);
        if (comesOutAt < 0f)
        {
            Pace = Burrow.Speed;
            if (gap > 0.05f) place += direction * Mathf.Min(gap, stats.SpeedAt(strength.Pace, IsFurious) * Burrow.Speed / stats.Speed * step);
            transform.position = ForestGround.Floor(SurvivalWorld.Clamp(place), Middle);
            TurnTo(direction, step);
            if (Time.time >= nextDirt && SurvivalParticles.Current != null && !ForestPlan.IsWater(place.x, place.z))
            {
                nextDirt = Time.time + DirtInterval;
                SurvivalParticles.Current.Dig(ground, 1.1f);
            }
            if (gap > Burrow.Near && Time.time - dugAt < Burrow.Patience || !target.IsAlive || !HasRoom(place)) return true;
            comesOutAt = Time.time + Burrow.Warning;
            BerneoxSound.PlayAt(Sfx.Emerge, place, 0.9f, 0.05f);
            return true;
        }
        Pace = 0f;
        float progress = Rise;
        if (SurvivalParticles.Current != null)
        {
            SurvivalParticles.Current.Outline(ground, Burrow.Radius, BerneoxPalette.Ember, 0.9f);
            SurvivalParticles.Current.Outline(ground, Burrow.Radius * progress, BerneoxPalette.Ember, 0.6f);
            if (Time.time >= nextDirt)
            {
                nextDirt = Time.time + DirtInterval;
                SurvivalParticles.Current.Dig(ground, 0.6f + progress * 0.6f);
            }
        }
        if (Time.time >= comesOutAt) ComeOut(ground);
        return true;
    }

    private void ComeOut(Vector3 ground)
    {
        under = false;
        comesOutAt = -1f;
        surfacedAt = Time.time;
        MoveTo(transform.position);
        verticalSpeed = 0f;
        busyUntil = Time.time + Burrow.EmergeSeconds;
        nextAttackTime = busyUntil + 0.2f;
        Emerged?.Invoke();
        if (SurvivalParticles.Current != null)
        {
            SurvivalParticles.Current.Shock(ground, Burrow.Radius);
            SurvivalParticles.Current.Dig(ground, 1.5f);
        }
        BerneoxSound.PlayAt(Sfx.Slam, ground, 0.7f, 0.1f);
        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        PrototypeFollowCamera.Shake(Mathf.Clamp01(1f - offset.magnitude / 9f) * 0.18f);
        if (offset.magnitude <= Burrow.Radius + targetBody.radius * 0.5f && !legs.IsOverLow) target.TakeDamage(Burrow.Damage * Strength, ground);
        DamageShelter(ground, Burrow.Radius, Burrow.Damage * stats.StructureDamageMultiplier * Strength);
    }

    // ---- The one that is not seen ---------------------------------------------------------------

    private void UpdateShade()
    {
        if (Time.time >= nextLight)
        {
            nextLight = Time.time + LightInterval;
            Vector3 place = transform.position, lamp = target.transform.position;
            float x = place.x - ForestPlan.FireX, z = place.z - ForestPlan.FireZ;
            lamp.y = place.y;
            lit = Time.time < markedUntil || (place - lamp).sqrMagnitude < Shade.LanternReach * Shade.LanternReach || x * x + z * z < Shade.FireReach * Shade.FireReach;
        }
    }

    /// <summary>Every frame, because it is seen: the darkness opens and closes little by little.</summary>
    private void FadeShade()
    {
        if (Kind != ZombieKind.Shade) return;
        float wanted = lit || IsDefeated ? 0f : Shade.DarknessAt(ForestSky.Night);
        Darkness = Mathf.MoveTowards(Darkness, wanted, Time.deltaTime / Shade.FadeSeconds);
    }

    private float ShadePace => Kind == ZombieKind.Shade && lit ? Shade.LitPace : 1f;
}
