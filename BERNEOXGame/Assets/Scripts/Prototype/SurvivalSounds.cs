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
    private float nextVoice;
    private bool evening;

    private void Start()
    {
        session = SurvivalSession.Current;
        lastPosition = session.Player.transform.position;
        session.Combat.Attacked += OnAttacked;
        session.Combat.HitConfirmed += OnHit;
        session.Player.Damaged += OnDamaged;
        session.Player.Defeated += OnDefeated;
        session.Horde.HordeStarted += OnHordeStarted;
        session.Horde.HordeCleared += OnHordeCleared;
        session.Horde.BossArrived += OnBossArrived;
        session.Movement.Dodged += OnDodged;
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
        }
        if (session.Movement != null) session.Movement.Dodged -= OnDodged;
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
        walked += move.magnitude;
        if (walked >= StepLength)
        {
            walked = 0f;
            BerneoxSound.Play(Sfx.Step, 0.22f, 0.12f);
        }

        if (!session.Horde.HordeActive && ForestSky.Night > 0.2f != evening) PlayCalm();

        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        if (zombies.Count == 0 || Time.time < nextVoice) return;
        nextVoice = Time.time + Random.Range(QuietestVoice, BusiestVoice) / Mathf.Sqrt(Mathf.Min(zombies.Count, 6));
        // Heard from its place, a groan warns of the side a zombie comes from.
        PrototypeZombieEnemy speaker = zombies[Random.Range(0, zombies.Count)];
        BerneoxSound.PlayAt(Sfx.Zombie, speaker.transform.position, speaker.Kind == ZombieKind.Brute || speaker.Kind == ZombieKind.Colossus ? 0.95f : 0.7f, 0.15f);
    }

    /// <summary>Birds by day; crickets as soon as the evening falls.</summary>
    private void PlayCalm()
    {
        evening = ForestSky.Night > 0.2f && !session.Horde.HordeActive;
        BerneoxSound.SetLoops(null, 0f, evening ? BerneoxSound.NightAmbience : BerneoxSound.DayAmbience, 0.5f);
    }

    private static void OnDodged() => BerneoxSound.Play(Sfx.Dodge, 0.6f, 0.08f);
    private static void OnPlaceFound(Landmark place) => BerneoxSound.Play(Sfx.Discover, 0.7f, 0f);

    private static void OnBossArrived(PrototypeZombieEnemy boss)
    {
        BerneoxSound.Play(Sfx.Roar, 1f, 0f);
        PrototypeFollowCamera.Shake(0.3f);
    }

    private void OnAttacked()
    {
        if (!session.Combat.Stats.IsRanged) BerneoxSound.Play(Sfx.Swing, 0.45f, 0.1f);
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
        BerneoxSound.SetLoops(BerneoxSound.HordeMusic, 0.45f, BerneoxSound.NightAmbience, 0.25f);
    }

    private void OnHordeCleared(int round)
    {
        BerneoxSound.Play(Sfx.HordeCleared, 0.7f, 0f);
        PlayCalm();
    }
}
