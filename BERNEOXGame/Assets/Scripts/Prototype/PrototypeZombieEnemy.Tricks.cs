using Berneox.Survival;
using UnityEngine;

/// <summary>
/// What only some of them do: burst, call the others, play dead, or keep coming along the ground
/// without a leg. Every trick is announced, so it can always be answered.
/// </summary>
public sealed partial class PrototypeZombieEnemy
{
    private const float LowHeight = 0.78f;
    private const float LegLostSeconds = 1.3f;
    private const float ScreamTail = 1.1f;
    private const float FleeProbe = 2.4f;

    private float burstAt = -1f;
    private float burstWarning;
    private bool hasBurst;
    private float screamAt = -1f;
    private float nextScream;
    private int screams;
    private float furyUntil;
    private float lyingUntil;

    /// <summary>True for whoever moves along the ground.</summary>
    public bool IsLow { get; private set; }
    /// <summary>True while it plays dead. Nothing in the interface gives it away.</summary>
    public bool IsLying { get; private set; }
    /// <summary>From 0 to 1 while it is about to burst.</summary>
    public float Swelling => burstAt < 0f ? 0f : 1f - Mathf.Clamp01((burstAt - Time.time) / burstWarning);
    public bool IsScreaming => screamAt >= 0f;
    public bool IsFurious => Time.time < furyUntil;
    /// <summary>Where a shot should go: the chest, or the back of whoever crawls.</summary>
    public Vector3 AimPoint => transform.position + Vector3.up * (IsLow || IsLying ? -0.68f : 0.2f);
    /// <summary>Height of the head over the origin, for whatever is written above it.</summary>
    public float HeadHeight => IsLow || IsLying ? -0.1f : 1.15f * transform.localScale.y;

    public event System.Action SwellStarted;
    public event System.Action Exploded;
    public event System.Action ScreamStopped;
    public event System.Action Woke;
    /// <summary>The arm it has lost while it was still standing.</summary>
    public Limb MissingArm { get; private set; }
    /// <summary>Something has come off. The leg of whoever goes on fighting also makes it fall forwards.</summary>
    public event System.Action<Limb> LimbLost;
    public event System.Action Lunged;

    private void ResetTricks(bool lies)
    {
        burstAt = screamAt = -1f;
        hasBurst = false;
        screams = 0;
        furyUntil = 0f;
        nextScream = Time.time + 2.5f;
        MissingArm = Limb.None;
        IsLying = lies;
        lyingUntil = Time.time + Ambush.Patience;
        SetLow(Kind == ZombieKind.Crawler);
    }

    private void SetLow(bool low)
    {
        IsLow = low;
        bool lying = low || IsLying;
        controller.height = lying ? LowHeight : standingHeight;
        controller.center = lying ? Vector3.down * (standingHeight - LowHeight) * 0.5f : Vector3.zero;
    }

    // ---- Playing dead ---------------------------------------------------------------------------

    /// <summary>Those that wait by the houses have all the time in the world.</summary>
    public void WaitForever() => lyingUntil = float.MaxValue;

    private void UpdateLying(float distance)
    {
        progressTime = Time.time;
        if (distance > Ambush.WakeDistance && Time.time < lyingUntil || !target.IsAlive) return;
        Wake();
    }

    private void Wake()
    {
        IsLying = IsCalm = false;
        SetLow(IsLow);
        busyUntil = Time.time + Ambush.WakeSeconds;
        nextAttackTime = busyUntil;
        BerneoxSound.PlayAt(Sfx.Wake, transform.position, 1f);
        Woke?.Invoke();
    }

    // ---- The one that bursts --------------------------------------------------------------------

    private void LightFuse(float warning)
    {
        if (burstAt >= 0f || hasBurst) return;
        burstWarning = warning;
        burstAt = Time.time + warning;
        BerneoxSound.PlayAt(Sfx.Swell, transform.position, 1f, 0.03f);
        SwellStarted?.Invoke();
    }

    private void UpdateFuse()
    {
        Vector3 point = ForestGround.Floor(transform.position, 0.04f);
        if (SurvivalParticles.Current != null)
        {
            float progress = Swelling;
            SurvivalParticles.Current.Outline(point, Burst.Radius, SporeColor, 0.95f);
            SurvivalParticles.Current.Outline(point, Burst.Radius * progress, SporeColor, 0.6f);
            SurvivalParticles.Current.Glow(point, Burst.Radius * 1.1f, SporeColor, 0.5f * progress);
        }
        if (Time.time >= burstAt) Explode(point);
    }

    private static readonly Color SporeColor = BerneoxPalette.Hex(0xB9E04A);

    private void Explode(Vector3 point)
    {
        burstAt = -1f;
        hasBurst = true;
        bool stood = !IsDefeated;
        if (stood) Collapse();
        recycleAt = Time.time + 0.6f;
        Exploded?.Invoke();
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Spores(point, Burst.Radius);
        BerneoxSound.PlayAt(Sfx.Burst, point, 1f);
        Vector3 offset = target.transform.position - point;
        offset.y = 0f;
        PrototypeFollowCamera.Shake(Mathf.Clamp01(1.2f - offset.magnitude / 14f) * 0.3f);
        if (offset.magnitude <= Burst.Radius + targetBody.radius * 0.5f) target.TakeDamage(Burst.DamageToPlayer, point);
        DamageShelter(point, Burst.Radius, Burst.DamageToShelter);
        director.Blast(this, point);
        if (stood) director.ReportDefeated(this);
    }

    // ---- The one that calls ---------------------------------------------------------------------

    /// <summary>The one that calls and the one that spits keep their distance. Zero means that it stays where it is.</summary>
    private Vector3 KeepAway(Vector3 direction, float gap)
    {
        if (gap >= (Kind == ZombieKind.Spitter ? Spit.Farthest : Scream.Farthest)) return direction;
        if (gap > (Kind == ZombieKind.Spitter ? Spit.Nearest : Scream.Nearest)) return Vector3.zero;
        Vector3 away = -direction;
        Vector3 ahead = transform.position + away * FleeProbe;
        // Against a wall or the edge of the forest it turns to one side.
        return SurvivalWorld.IsInside(ahead) && IsClear(away) ? away : Quaternion.Euler(0f, 90f * detourSide, 0f) * direction;
    }

    private bool KeepsAway => Kind == ZombieKind.Screamer && screams < Scream.Limit || Kind == ZombieKind.Spitter;

    /// <summary>True while it does nothing else.</summary>
    private bool UpdateScream(float gap)
    {
        if (Kind != ZombieKind.Screamer) return false;
        if (screamAt >= 0f)
        {
            if (Time.time < screamAt) return true;
            screamAt = -1f;
            screams++;
            busyUntil = Time.time + ScreamTail;
            nextScream = Time.time + Scream.Interval;
            BerneoxSound.PlayAt(Sfx.Scream, transform.position, 1f, 0.03f);
            if (SurvivalParticles.Current != null) SurvivalParticles.Current.Wave(transform.position, Scream.Radius * 0.6f, BerneoxPalette.Ember);
            director.AnswerScream(transform.position);
            return true;
        }
        if (screams >= Scream.Limit || Time.time < nextScream || gap > Scream.Farthest + 4f || !target.IsAlive) return false;
        screamAt = Time.time + Scream.Warning;
        Roared?.Invoke();
        return true;
    }

    private void InterruptScream()
    {
        if (screamAt < 0f) return;
        screamAt = -1f;
        nextScream = Time.time + Scream.Interval * 0.5f;
        ScreamStopped?.Invoke();
    }

    public void Enrage(float seconds)
    {
        if (IsDefeated || IsHidden) return;
        furyUntil = Time.time + seconds;
    }

    // ---- Coming apart ---------------------------------------------------------------------------

    private float Strength => LostLimb.DamageWithout(MissingArm) * strength.Damage;
    // Whoever stands on a car or a bale is no safer there: they lean on it and stretch their arms.
    private float Reach => (MissingArm == Limb.RightArm ? ZombieStats.For(ZombieKind.Walker).Reach : stats.Reach) + (legs.IsPerched ? Leaps.PerchReach : 0f);

    /// <summary>With one arm it goes on, but hits less. The one with the tool loses it too.</summary>
    private void TryLoseArm()
    {
        if (MissingArm != Limb.None || IsLow || IsRising) return;
        Limb arm = LostLimb.OnHeavyBlow(Kind, Health / MaximumHealth, Random.value);
        if (arm == Limb.None) return;
        MissingArm = arm;
        LoseLimb(arm);
        SurvivalSession session = SurvivalSession.Current;
        if (arm == Limb.RightArm && session != null) session.ShowMessage("¡Lo desarmaste! Ya no alcanza tan lejos");
    }

    private void LoseLimb(Limb limb)
    {
        if (limb == Limb.None) return;
        BerneoxSound.PlayAt(Sfx.Limb, transform.position, 1f, 0.08f);
        LimbLost?.Invoke(limb);
    }


    /// <summary>Instead of falling for good it goes on along the ground.</summary>
    private bool TryLoseLeg()
    {
        if (IsLow || IsRising || !LostLeg.Happens(Kind, director.Round, Random.value)) return false;
        Health = MaximumHealth * LostLeg.HealthLeft;
        SetLow(true);
        busyUntil = Time.time + LegLostSeconds;
        strikeAt = -1f;
        hitImpulse = Vector3.zero;
        BerneoxSound.PlayAt(Sfx.LegLost, transform.position, 1f);
        LimbLost?.Invoke(Limb.Leg);
        return true;
    }

    private void GrabAnkle()
    {
        if (!legs.TryGrab(Grab.Seconds)) return;
        BerneoxSound.PlayAt(Sfx.Grab, target.transform.position, 0.9f);
        SurvivalSession session = SurvivalSession.Current;
        if (session != null) session.ShowMessage("Te agarra el tobillo: esquiva para soltarte");
    }
}
