using System.Collections.Generic;
using UnityEngine;

/// <summary>A fox that has decided to help. It stays near the survivor and bites whoever comes close.</summary>
public sealed class SurvivorFox : MonoBehaviour
{
    private const float WalkSpeed = 1.2f, WalkClip = 1f, RunSpeed = 7.4f, RunClip = 5f;
    private const float WatchRadius = 8.5f, LostDistance = 15f;
    private const float BiteReach = 0.75f, BiteInterval = 1.1f, LeapSeconds = 0.3f, LeapHeight = 0.45f;
    private const float RestDistance = 1.9f, FollowDistance = 3.2f;
    private const float LookInterval = 0.2f;

    private SurvivalSession session;
    private Transform body;
    private Animation player;
    private AnimationState motion;
    private string clip;
    private PrototypeZombieEnemy prey;
    private float nextLook, nextBite, leapt = -10f;
    private bool follows;

    private void Start()
    {
        session = SurvivalSession.Current;
        transform.position = Beside();
        if (!BerneoxModels.TrySpawnCharacter("Animal_Fox", transform, out body, out player))
        {
            enabled = false;
            return;
        }
        player.cullingType = AnimationCullingType.BasedOnRenderers;
        foreach (AnimationState state in player) state.wrapMode = WrapMode.Loop;
        body.localScale = Vector3.one * 1.25f;
        Appear();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        Vector3 place = transform.position, home = session.Player.transform.position;
        place.y = home.y = 0f;
        float away = (home - place).magnitude;
        if (away > LostDistance)
        {
            transform.position = Beside();
            Appear();
            return;
        }
        if (Time.time >= nextLook)
        {
            nextLook = Time.time + LookInterval;
            prey = session.Player.IsAlive ? FindPrey(home, place) : null;
        }
        float hop = Mathf.Clamp01((Time.time - leapt) / LeapSeconds);
        body.localPosition = Vector3.up * (Mathf.Sin(hop * Mathf.PI) * LeapHeight);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Outline(transform.position, 0.62f, BerneoxPalette.Lantern, 0.5f);

        if (prey != null && !prey.IsDefeated)
        {
            Vector3 offset = prey.transform.position - place;
            offset.y = 0f;
            float gap = offset.magnitude - prey.BodyRadius;
            if (gap > BiteReach) { Go(place, offset.normalized, RunSpeed); return; }
            Turn(offset);
            Show("Idle", 1f);
            if (Time.time >= nextBite) Bite(place);
            return;
        }
        // It lets the survivor go a little before it follows, as animals do.
        follows = away > (follows ? RestDistance : FollowDistance);
        if (follows) Go(place, (home - place).normalized, away > 5f ? RunSpeed : Mathf.Max(WalkSpeed, session.Movement.MovementBlend * 7f));
        else Show("Idle", 1f);
    }

    private PrototypeZombieEnemy FindPrey(Vector3 home, Vector3 place)
    {
        PrototypeZombieEnemy best = null;
        float nearest = float.MaxValue;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int i = 0; i < zombies.Count; i++)
        {
            // It does not wake whoever plays dead, nor goes near somebody who is about to burst.
            if (zombies[i].IsHidden || zombies[i].IsFlying || zombies[i].IsRising || zombies[i].Swelling > 0f) continue;
            Vector3 at = zombies[i].transform.position;
            at.y = 0f;
            if ((at - home).sqrMagnitude > WatchRadius * WatchRadius) continue;
            float distance = (at - place).sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            best = zombies[i];
        }
        return best;
    }

    private void Bite(Vector3 place)
    {
        nextBite = Time.time + BiteInterval;
        leapt = Time.time;
        BerneoxSound.PlayAt(Sfx.Bite, transform.position, 0.6f, 0.12f);
        prey.TakeDamage(session.Boons.FoxBite, place, 1.4f);
    }

    private void Go(Vector3 place, Vector3 wanted, float speed)
    {
        Vector3 way = ForestAnimals.FindOpenWay(place, wanted, 1f);
        if (way == Vector3.zero) { Show("Idle", 1f); return; }
        Turn(way);
        transform.position = ForestGround.Floor(place + way * (speed * Time.deltaTime));
        bool runs = speed > 2.6f;
        Show(runs ? "Run" : "Walk", speed / (runs ? RunClip : WalkClip));
    }

    private void Turn(Vector3 way)
    {
        // Right over whoever it bites there is no way to look at.
        if (way.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 12f * Time.deltaTime);
    }

    private Vector3 Beside()
    {
        Vector3 place = session.Player.transform.position - session.Player.transform.forward * 1.6f + session.Player.transform.right;
        return ForestGround.Floor(place);
    }

    private void Appear()
    {
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Sparkle(transform.position + Vector3.up * 0.4f, BerneoxPalette.Lantern);
    }

    private void Show(string next, float speed)
    {
        if (clip != next)
        {
            AnimationState state = player[next];
            if (state == null) return;
            clip = next;
            motion = state;
            player.CrossFade(next, 0.15f);
        }
        motion.speed = speed;
    }
}
