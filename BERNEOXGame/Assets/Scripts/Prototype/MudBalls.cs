using Berneox.Survival;
using UnityEngine;

/// <summary>
/// What the spitters throw: it flies in an arc to a ring on the ground and leaves a puddle that slows whoever
/// walks through it. A blow in time sends it back. The same few are used again and again.
/// </summary>
public sealed class MudBalls : MonoBehaviour
{
    private const int MostBalls = 6, MostPuddles = 6;
    private const float DripInterval = 0.05f, SlowSeconds = 0.15f;
    private static readonly Color Mud = BerneoxPalette.Hex(0x9CC23A);

    private sealed class Ball
    {
        public Transform Body;
        public PrototypeZombieEnemy Thrower;
        public Vector3 From, To;
        public float Since, Seconds, Strength, NextDrip;
        public bool Flies, Returns;
    }

    private sealed class Puddle
    {
        public Transform Body;
        public float Since;
        public bool Lies;
    }

    private readonly Ball[] balls = new Ball[MostBalls];
    private readonly Puddle[] puddles = new Puddle[MostPuddles];
    private int nextBall, nextPuddle;
    private bool told;

    public static MudBalls Current { get; private set; }

    private void Awake()
    {
        Current = this;
        for (int i = 0; i < balls.Length; i++) balls[i] = new Ball { Body = Make("Mud_Ball") };
        for (int i = 0; i < puddles.Length; i++) puddles[i] = new Puddle { Body = Make("Mud_Puddle") };
    }

    private Transform Make(string model)
    {
        if (!BerneoxModels.TrySpawn(model, transform, out GameObject made)) made = new GameObject(model);
        foreach (Renderer part in made.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        made.SetActive(false);
        return made.transform;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    public void Throw(PrototypeZombieEnemy thrower, Vector3 mouth, Vector3 at, float strength)
    {
        Ball ball = balls[nextBall];
        nextBall = (nextBall + 1) % balls.Length;
        at = ForestGround.Floor(at);
        ball.Thrower = thrower;
        ball.From = mouth;
        ball.To = at;
        ball.Since = Time.time;
        ball.Seconds = Spit.FlightSeconds;
        ball.Strength = strength;
        ball.Flies = true;
        ball.Returns = false;
        ball.Body.position = mouth;
        ball.Body.gameObject.SetActive(true);
        BerneoxSound.PlayAt(Sfx.Spit, mouth, 0.9f, 0.08f);
    }

    /// <summary>A blow finds the balls that are coming, and sends them back to whoever threw them.</summary>
    /// <returns>True when there was one.</returns>
    public bool TryReturn(Vector3 from, Vector3 forward)
    {
        bool found = false;
        foreach (Ball ball in balls)
        {
            if (!ball.Flies || ball.Returns) continue;
            Vector3 offset = ball.Body.position - from;
            offset.y = 0f;
            if (offset.magnitude > Spit.ReturnReach || offset.sqrMagnitude > 0.2f && Vector3.Dot(offset.normalized, forward) < 0.1f || ball.Thrower == null) continue;
            found = true;
            ball.Returns = true;
            ball.From = ball.Body.position;
            Vector3 home = ball.Thrower.IsDefeated ? ball.From + forward * 7f : ball.Thrower.transform.position;
            home = ForestGround.Floor(home);
            ball.To = home;
            ball.Since = Time.time;
            ball.Seconds = Spit.ReturnSeconds;
        }
        if (!found) return false;
        BerneoxSound.Play(Sfx.Perfect, 0.7f);
        PrototypeFollowCamera.Shake(0.1f);
        if (told) return true;
        told = true;
        SurvivalSession.Current.ShowMessage("¡Devuelto! Su propio barro le hace más daño");
        return true;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        foreach (Ball ball in balls) if (ball.Flies) Fly(ball);
        foreach (Puddle puddle in puddles) if (puddle.Lies) Lie(puddle);
    }

    private void Fly(Ball ball)
    {
        float share = Mathf.Clamp01((Time.time - ball.Since) / ball.Seconds);
        Vector3 place = Vector3.Lerp(ball.From, ball.To, share);
        place.y = ball.Returns ? Mathf.Lerp(ball.From.y, ball.To.y + 0.9f, share) : ball.To.y + Spit.HeightAt(share, ball.From.y - ball.To.y);
        ball.Body.SetPositionAndRotation(place, Quaternion.Euler(Time.time * 420f, Time.time * 260f, 0f));
        SurvivalParticles particles = SurvivalParticles.Current;
        if (particles != null)
        {
            Vector3 ring = ball.To + Vector3.up * 0.04f;
            if (!ball.Returns)
            {
                particles.Outline(ring, Spit.Radius, Mud, 0.8f);
                particles.Outline(ring, Spit.Radius * share, Mud, 0.5f);
            }
            if (Time.time >= ball.NextDrip)
            {
                ball.NextDrip = Time.time + DripInterval;
                particles.Fling(place, Vector3.down * 0.6f, Mud);
            }
        }
        if (share >= 1f) Splash(ball);
    }

    private void Splash(Ball ball)
    {
        ball.Flies = false;
        ball.Body.gameObject.SetActive(false);
        Vector3 ground = ball.To + Vector3.up * 0.03f;
        SurvivalSession session = SurvivalSession.Current;
        if (SurvivalParticles.Current != null)
        {
            SurvivalParticles.Current.Shock(ground, Spit.Radius);
            for (int i = 0; i < 8; i++) SurvivalParticles.Current.Fling(ground + Vector3.up * 0.2f, new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 3f), Random.Range(-2f, 2f)), Mud);
        }
        BerneoxSound.PlayAt(Sfx.Splat, ground, 0.9f, 0.1f);
        if (ball.Returns)
        {
            System.Collections.Generic.IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
            for (int i = zombies.Count - 1; i >= 0; i--)
            {
                Vector3 gap = zombies[i].transform.position - ground;
                gap.y = 0f;
                // From above, so that no door covers it.
                if (gap.magnitude <= Spit.ReturnedRadius + zombies[i].BodyRadius) zombies[i].TakeDamage(Spit.ReturnedDamage * session.Boons.Power, zombies[i].transform.position, 2f, true);
            }
            return;
        }
        Vector3 offset = session.Player.transform.position - ground;
        offset.y = 0f;
        if (offset.magnitude <= Spit.Radius && !session.Movement.IsOverLow) session.Player.TakeDamage(Spit.Damage * ball.Strength, ball.From);
        if (!SurvivalWorld.IsInside(ground) || ForestPlan.IsWater(ground.x, ground.z)) return;
        Puddle puddle = puddles[nextPuddle];
        nextPuddle = (nextPuddle + 1) % puddles.Length;
        puddle.Since = Time.time;
        puddle.Lies = true;
        puddle.Body.SetPositionAndRotation(ground, ForestGround.Tilt(ground.x, ground.z) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        puddle.Body.gameObject.SetActive(true);
    }

    private static void Lie(Puddle puddle)
    {
        float passed = Time.time - puddle.Since;
        if (passed >= Spit.PuddleSeconds)
        {
            puddle.Lies = false;
            puddle.Body.gameObject.SetActive(false);
            return;
        }
        // It spreads at once and dries from the edges.
        float size = Mathf.Min(Mathf.Clamp01(passed / 0.18f), Mathf.Clamp01((Spit.PuddleSeconds - passed) / 0.8f));
        puddle.Body.localScale = new Vector3(size, 1f, size) * 1f;
        PrototypePlayerController legs = SurvivalSession.Current.Movement;
        Vector3 offset = legs.transform.position - puddle.Body.position;
        offset.y = 0f;
        if (offset.magnitude <= Spit.PuddleRadius * size && !legs.IsOverLow && !legs.IsSliding) legs.Mire(Spit.PuddlePace, SlowSeconds);
    }
}
