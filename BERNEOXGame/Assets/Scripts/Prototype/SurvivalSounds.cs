using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// What is heard during a run apart from the player's own actions: steps, voices of the zombies,
/// blows received and the change between calm and horde.
/// </summary>
public sealed class SurvivalSounds : MonoBehaviour
{
    private const float StepLength = 1.7f;
    private const float QuietestVoice = 2.2f;
    private const float BusiestVoice = 5.5f;

    private SurvivalSession session;
    private Vector3 lastPosition;
    private float walked;
    // When the wheel of a cable begins to sing, or less than zero.
    private float wheelAt = -1f;
    private float nextVoice;
    private string calm;
    private bool hushed;
    // The forest falls silent before the horn: whoever listens knows that they come.
    private const float SilenceSeconds = 9f;

    private void Start()
    {
        session = SurvivalSession.Current;
        lastPosition = session.Player.transform.position;
        session.Combat.Attacked += OnAttacked;
        session.Combat.HitConfirmed += OnHit;
        session.Player.Damaged += OnDamaged;
        session.Player.Defeated += OnDefeated;
        session.Player.Revived += OnRevived;
        session.Horde.HordeStarted += OnHordeStarted;
        session.Horde.HordeCleared += OnHordeCleared;
        session.Horde.BossArrived += OnBossArrived;
        session.Movement.Dodged += OnDodged;
        session.Movement.Slid += OnSlid;
        session.Movement.Jumped += OnJumped;
        session.Movement.Vaulted += OnVaulted;
        session.Movement.Landed += OnLanded;
        session.Movement.RideStarted += OnRideStarted;
        SurvivalWorld.Current.Places.PlaceFound += OnPlaceFound;
        PlayCalm();
    }

    private void OnDestroy()
    {
        if (session == null) return;
        if (session.Combat != null)
        {
            session.Combat.Attacked -= OnAttacked;
            session.Combat.HitConfirmed -= OnHit;
        }
        if (session.Player != null)
        {
            session.Player.Damaged -= OnDamaged;
            session.Player.Defeated -= OnDefeated;
            session.Player.Revived -= OnRevived;
        }
        if (session.Movement != null)
        {
            session.Movement.Dodged -= OnDodged;
            session.Movement.Slid -= OnSlid;
            session.Movement.Jumped -= OnJumped;
            session.Movement.Vaulted -= OnVaulted;
            session.Movement.Landed -= OnLanded;
            session.Movement.RideStarted -= OnRideStarted;
        }
        if (session.Horde == null) return;
        session.Horde.HordeStarted -= OnHordeStarted;
        session.Horde.HordeCleared -= OnHordeCleared;
        session.Horde.BossArrived -= OnBossArrived;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !session.Player.IsAlive) return;
        Vector3 position = session.Player.transform.position;
        Vector3 move = position - lastPosition;
        move.y = 0f;
        lastPosition = position;
        // Boots that are in the air make no steps.
        PrototypePlayerController legs = session.Movement;
        if (!legs.IsAirborne && !legs.IsBusy) walked += move.magnitude;
        if (wheelAt >= 0f && Time.time >= wheelAt)
        {
            wheelAt = -1f;
            if (legs.IsRiding) BerneoxSound.Play(Sfx.Zip, 0.55f, 0.03f);
        }
        if (walked >= StepLength)
        {
            walked = 0f;
            BerneoxSound.Play(Sfx.Step, 0.22f, 0.12f);
        }

        HordeCycle cycle = session.Horde.Cycle;
        bool hush = cycle.Phase == HordePhase.Preparation && cycle.TimeToNextHorde <= SilenceSeconds;
        if (hush != hushed || !session.Horde.HordeActive && !hush && Calm() != calm) PlayCalm(hush);

        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        if (zombies.Count == 0 || Time.time < nextVoice) return;
        nextVoice = Time.time + Random.Range(QuietestVoice, BusiestVoice) / Mathf.Sqrt(Mathf.Min(zombies.Count, 6));
        // Heard from its place, a groan warns of the side a zombie comes from.
        PrototypeZombieEnemy speaker = zombies[Random.Range(0, zombies.Count)];
        if (speaker.IsHidden || speaker.IsScreaming || speaker.Swelling > 0f) return;
        BerneoxSound.PlayAt(VoiceOf(speaker), speaker.transform.position, speaker.Kind == ZombieKind.Brute || speaker.Kind == ZombieKind.Colossus ? 0.95f : 0.75f, 0.15f);
    }

    /// <summary>Each kind is known by its voice before it is seen.</summary>
    private static Sfx VoiceOf(PrototypeZombieEnemy zombie)
    {
        if (zombie.IsLow) return Sfx.CrawlerVoice;
        switch (zombie.Kind)
        {
            case ZombieKind.Runner: return Sfx.RunnerVoice;
            case ZombieKind.Bloater: return Sfx.BloaterVoice;
            case ZombieKind.Armed: return Sfx.ArmedVoice;
            case ZombieKind.Screamer: return Sfx.ScreamerVoice;
            case ZombieKind.Leaper: return Sfx.RunnerVoice;
            case ZombieKind.Spitter: return Sfx.BloaterVoice;
            case ZombieKind.Shielded: return Sfx.ArmedVoice;
            case ZombieKind.Burrower: return Sfx.CrawlerVoice;
            case ZombieKind.Shade: return Sfx.ShadeVoice;
            default: return Sfx.Zombie;
        }
    }

    /// <summary>The only birds sing when the sun rises; then, a hollow wind, and crickets with what is under them as soon as the evening falls.</summary>
    private static string Calm() => ForestSky.Night > 0.2f ? BerneoxSound.NightAmbience : ForestDay.PartOf(ForestSky.Clock) == DayPart.Dawn ? BerneoxSound.DawnAmbience : BerneoxSound.DayAmbience;

    private void PlayCalm(bool hush = false)
    {
        hushed = hush;
        if (hush)
        {
            BerneoxSound.SetLoops(null, 0f);
            return;
        }
        if (session.Horde.HordeActive && session.Player.IsAlive) return;
        calm = Calm();
        BerneoxSound.SetLoops(null, 0f, calm, 0.5f);
    }

    private static void OnDodged() => BerneoxSound.Play(Sfx.Dodge, 0.6f, 0.08f);
    private static void OnSlid() => BerneoxSound.Play(Sfx.Slide, 0.7f, 0.08f);
    private static void OnJumped() => BerneoxSound.Play(Sfx.Jump, 0.5f, 0.08f);

    private static void OnVaulted()
    {
        BerneoxSound.Play(Sfx.Jump, 0.4f, 0.08f);
        BerneoxSound.Play(Sfx.Land, 0.3f, 0.1f);
    }

    private static void OnLanded(float weight)
    {
        if (weight > 0f) BerneoxSound.Play(Sfx.Land, 0.35f + 0.45f * weight, 0.08f);
    }

    private void OnRideStarted()
    {
        BerneoxSound.Play(Sfx.Knock, 0.35f, 0.1f);
        wheelAt = Time.time + ZipRoute.ClimbSeconds;
    }
    private static void OnPlaceFound(Landmark place) => BerneoxSound.Play(Sfx.Discover, 0.7f, 0f);

    private static void OnBossArrived(PrototypeZombieEnemy boss)
    {
        BerneoxSound.Play(Sfx.Roar, 1f, 0f);
        PrototypeFollowCamera.Shake(0.3f);
    }

    private void OnAttacked()
    {
        if (session.Combat.Stats.IsRanged) return;
        bool special = session.Combat.Style != BlowStyle.Chain;
        BerneoxSound.Play(special ? Sfx.Leap : Sfx.Swing, special ? 0.6f : 0.45f, 0.1f);
    }

    private static void OnHit(int hits) => BerneoxSound.Play(Sfx.Hit, 0.85f, 0.08f);

    private void OnDamaged()
    {
        if (session.Player.IsAlive) BerneoxSound.Play(Sfx.Hurt, 0.9f);
    }

    private void OnDefeated()
    {
        BerneoxSound.Play(Sfx.Defeat, 0.8f, 0f);
        PlayCalm();
    }

    private static void OnHordeStarted(int round)
    {
        BerneoxSound.Play(Sfx.HordeStart, 0.9f, 0f);
        PlayHorde();
    }

    private void OnRevived()
    {
        if (session.Horde.HordeActive) PlayHorde();
    }

    private static void PlayHorde() => BerneoxSound.SetLoops(BerneoxSound.HordeMusic, 0.45f, BerneoxSound.NightAmbience, 0.25f);

    private void OnHordeCleared(int round)
    {
        BerneoxSound.Play(Sfx.HordeCleared, 0.7f, 0f);
        PlayCalm();
    }
}
