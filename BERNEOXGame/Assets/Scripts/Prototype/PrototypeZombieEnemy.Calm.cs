using Berneox.Survival;
using UnityEngine;

/// <summary>The zombies that belong to no horde: they stand around, walk a few steps and wait to notice somebody.</summary>
public sealed partial class PrototypeZombieEnemy
{
    private const float RouseSeconds = 0.55f;

    private Vector3 haunt, strollTo;
    private float nextStroll;
    private bool strolls;

    /// <summary>True until it notices somebody.</summary>
    public bool IsCalm { get; private set; }

    /// <summary>From now on it stays around where it is, without knowing about anybody.</summary>
    public void Loiter()
    {
        IsCalm = true;
        strolls = false;
        haunt = transform.position;
        nextStroll = Time.time + Random.Range(1f, 6f);
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
    }

    /// <summary>It has seen or heard somebody, or another one has told it.</summary>
    public void Rouse()
    {
        if (!IsCalm) return;
        IsCalm = strolls = false;
        busyUntil = Mathf.Max(busyUntil, Time.time + RouseSeconds);
        nextAttackTime = busyUntil;
        progressPoint = transform.position;
        progressTime = Time.time;
        if (IsLying) Wake();
        else BerneoxSound.PlayAt(Sfx.Wake, transform.position, 0.55f);
    }

    private void UpdateCalm(float step, Vector3 towardPlayer)
    {
        if (Time.time >= nextSense)
        {
            nextSense = Time.time + SenseInterval;
            float distance = towardPlayer.magnitude;
            if (target.IsAlive && distance < Calm.SeenAt * Calm.Loud
                && Calm.Notices(distance, IsWayOpen(), Vector3.Dot(transform.forward, towardPlayer) > 0f, legs.Noise))
            {
                Rouse();
                director.Tell(this);
                return;
            }
        }
        Vector3 before = transform.position, way = strollTo - before;
        way.y = 0f;
        if (strolls && way.sqrMagnitude < 0.09f) strolls = false;
        if (!strolls && Time.time >= nextStroll)
        {
            nextStroll = Time.time + Random.Range(4f, 9f);
            Vector2 aside = Random.insideUnitCircle * Calm.Stroll;
            strollTo = haunt + new Vector3(aside.x, 0f, aside.y);
            strolls = SurvivalWorld.Current != null && SurvivalWorld.Current.Ways.IsOpen(before.x, before.z, strollTo.x, strollTo.z);
        }
        else if (strolls && Time.time >= nextStroll) strolls = false;
        if (strolls) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way, Vector3.up), 3f * step);
        verticalSpeed = controller.isGrounded && verticalSpeed < 0f ? ForestGround.Hold(Calm.Pace) : verticalSpeed + Physics.gravity.y * step;
        controller.Move((strolls ? way.normalized * Calm.Pace : Vector3.zero) * step + Vector3.up * verticalSpeed * step);
        Vector3 moved = transform.position - before;
        moved.y = 0f;
        Pace = step > 0f ? moved.magnitude / step : 0f;
    }
}
