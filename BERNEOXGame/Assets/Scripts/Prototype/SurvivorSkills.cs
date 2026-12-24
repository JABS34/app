using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>What is won by fighting well: the fury, the streaks, and the instant after dodging at the last moment.</summary>
public sealed class SurvivorSkills : MonoBehaviour
{
    private const float PerfectScale = 0.32f, PerfectSlow = 0.5f, LastScale = 0.28f, LastSlow = 0.75f;
    private const float FuryProtection = 0.6f;
    private const float SparkInterval = 0.05f;

    private SurvivalSession session;
    private float nextSpark;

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

    /// <summary>Lets the fury loose. False while it is not full.</summary>
    public bool TryFury()
    {
        if (Time.timeScale <= 0f || !session.Player.IsAlive || !Fury.TryStart(session.Boons.FurySeconds)) return false;
        Vector3 place = transform.position;
        session.Player.Protect(FuryProtection);
        session.Horde.Repel(place, FuryMeter.RepelRadius);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Wave(place, FuryMeter.RepelRadius, BerneoxPalette.Flame);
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
        SurvivalParticles air = SurvivalParticles.Current;
        if (ended) FuryEnded?.Invoke();
        if (air == null || !Fury.IsActive && !HasCounter) return;
        Vector3 feet = transform.position + Vector3.down * 0.95f;
        if (HasCounter) air.Outline(feet, 1.05f, BerneoxPalette.Breath, 0.8f);
        if (!Fury.IsActive) return;
        float beat = BerneoxPreferences.ReducedMotion ? 1f : 0.85f + 0.15f * Mathf.Sin(Time.time * 14f);
        air.Glow(feet, 2.3f, BerneoxPalette.Flame, 0.55f * beat);
        air.Outline(feet, 1.25f * beat, BerneoxPalette.Lantern, 0.9f);
        if (Time.time < nextSpark || BerneoxPreferences.ReducedMotion) return;
        nextSpark = Time.time + SparkInterval;
        Vector2 around = UnityEngine.Random.insideUnitCircle * 0.6f;
        air.Lick(transform.position + new Vector3(around.x, UnityEngine.Random.Range(-0.9f, 0.4f), around.y));
    }

    private void OnHit(int hits) => Fury.Add((session.Combat.IsHeavyBlow ? FuryMeter.PerHeavyBlow : FuryMeter.PerBlow) * hits * session.Boons.FuryGain);
    private void OnDamaged() => Fury.Add(FuryMeter.PerWound * session.Boons.FuryGain);

    private void OnDefeated()
    {
        if (!Fury.IsActive) return;
        Fury.Stop();
        // Whoever gets up again must not go on glowing.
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
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Wave(transform.position, 2.2f, BerneoxPalette.Breath);
        PerfectlyDodged?.Invoke();
    }

    /// <summary>The last one of a horde falls slowly.</summary>
    private void OnHordeCleared(int round) => SlowMotion.Play(LastScale, LastSlow);
}
