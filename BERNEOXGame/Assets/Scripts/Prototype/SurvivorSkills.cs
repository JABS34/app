using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>What is won by fighting well: the adrenaline, the streaks, and the instant after dodging at the last moment.</summary>
public sealed class SurvivorSkills : MonoBehaviour
{
    private const float PerfectScale = 0.32f, PerfectSlow = 0.5f, LastScale = 0.28f, LastSlow = 0.75f;
    private const float FuryProtection = 0.6f;
    private const float StepInterval = 0.14f;

    private SurvivalSession session;
    private float nextStep;

    public FuryMeter Fury { get; } = new FuryMeter();
    public KillStreak Streak { get; } = new KillStreak();
    /// <summary>Until when the next blow answers a dodge made at the last moment.</summary>
    public float CounterUntil { get; private set; }
    public bool HasCounter => Time.time < CounterUntil;

    public event Action FuryStarted;
    public event Action FuryEnded;
    /// <summary>The streak has reached a new word.</summary>
    public event Action<string> StreakGrew;
    public event Action PerfectlyDodged;

    private void Awake()
    {
        session = SurvivalSession.Current;
        session.Combat.HitConfirmed += OnHit;
        session.Movement.PerfectlyDodged += OnPerfectDodge;
        session.Player.Damaged += OnDamaged;
        session.Player.Defeated += OnDefeated;
        session.Horde.ZombieFell += OnZombieFell;
        session.Horde.HordeCleared += OnHordeCleared;
    }

    private void OnDestroy()
    {
        if (session == null) return;
        if (session.Combat != null) session.Combat.HitConfirmed -= OnHit;
        if (session.Movement != null) session.Movement.PerfectlyDodged -= OnPerfectDodge;
        if (session.Player != null)
        {
            session.Player.Damaged -= OnDamaged;
            session.Player.Defeated -= OnDefeated;
        }
        if (session.Horde == null) return;
        session.Horde.ZombieFell -= OnZombieFell;
        session.Horde.HordeCleared -= OnHordeCleared;
    }

    public void SpendCounter() => CounterUntil = 0f;

    /// <summary>Lets the adrenaline loose. False while it is not full.</summary>
    public bool TryFury()
    {
        if (Time.timeScale <= 0f || !session.Player.IsAlive || !Fury.TryStart(session.Boons.FurySeconds)) return false;
        Vector3 place = transform.position;
        session.Player.Protect(FuryProtection);
        session.Horde.Repel(place, FuryMeter.RepelRadius);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Dust(place + Vector3.down * 0.9f, 12, 2.2f);
        PrototypeFollowCamera.Shake(0.3f);
        BerneoxSound.Play(Sfx.Fury, 0.9f, 0f);
        SlowMotion.Play(0.45f, 0.3f);
        FuryStarted?.Invoke();
        return true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) TryFury();
        Streak.Tick(Time.deltaTime);
        bool ended = Fury.Tick(Time.deltaTime);
        if (ended) FuryEnded?.Invoke();
        SurvivalParticles air = SurvivalParticles.Current;
        if (air == null || !Fury.IsActive || Time.time < nextStep || session.Movement.MovementBlend < 0.5f) return;
        // Whoever runs like that kicks up the ground.
        nextStep = Time.time + StepInterval;
        air.Dust(transform.position + Vector3.down * 0.95f, 1, 0.9f);
    }

    private void OnHit(int hits) => Fury.Add((session.Combat.IsHeavyBlow ? FuryMeter.PerHeavyBlow : FuryMeter.PerBlow) * hits * session.Boons.FuryGain);
    private void OnDamaged() => Fury.Add(FuryMeter.PerWound * session.Boons.FuryGain);

    private void OnDefeated()
    {
        if (!Fury.IsActive) return;
        Fury.Stop();
        FuryEnded?.Invoke();
    }

    private void OnZombieFell(PrototypeZombieEnemy zombie)
    {
        if (!session.Player.IsAlive) return;
        Fury.Add(FuryMeter.PerFall * session.Boons.FuryGain);
        if (Streak.Add()) StreakGrew?.Invoke(Streak.Word);
    }

    private void OnPerfectDodge()
    {
        CounterUntil = Time.time + SpecialBlow.CounterSeconds;
        Fury.Add(FuryMeter.PerPerfectDodge * session.Boons.FuryGain);
        SlowMotion.Play(PerfectScale, PerfectSlow);
        BerneoxSound.Play(Sfx.Perfect, 0.8f, 0f);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Dust(transform.position + Vector3.down * 0.9f, 5, 1.2f);
        PerfectlyDodged?.Invoke();
    }

    /// <summary>The last one of a horde falls slowly.</summary>
    private void OnHordeCleared(int round) => SlowMotion.Play(LastScale, LastSlow);
}
