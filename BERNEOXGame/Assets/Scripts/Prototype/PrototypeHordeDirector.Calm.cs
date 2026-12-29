using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>What there is between hordes in the story: who waits in a place and who wanders around.</summary>
public sealed partial class PrototypeHordeDirector
{
    private readonly HashSet<PrototypeZombieEnemy> wanderers = new HashSet<PrototypeZombieEnemy>();

    /// <summary>Those that wander around, without any horde or place of their own.</summary>
    public int Wandering => wanderers.Count;

    /// <summary>How many already know where the survivor is.</summary>
    public int AwakeCount
    {
        get
        {
            int awake = 0;
            foreach (PrototypeZombieEnemy zombie in active) if (!zombie.IsCalm && !zombie.IsLying) awake++;
            return awake;
        }
    }

    /// <summary>Leaves one in a place, where it stays until it notices somebody.</summary>
    /// <param name="strength">As a round.</param>
    public PrototypeZombieEnemy Station(ZombieKind kind, Vector3 place, int strength)
    {
        PrototypeZombieEnemy zombie = Take();
        bool lies = kind == ZombieKind.Fallen;
        zombie.Activate(this, player, kind, RoundStrength.For(strength), ForestGround.Floor(place, PrototypeZombieEnemy.SizeOf(kind)), false, lies);
        zombie.Loiter();
        if (lies) zombie.WaitForever();
        active.Add(zombie);
        lurkers.Add(zombie);
        return zombie;
    }

    /// <summary>One more that wanders at some distance, where nobody is looking.</summary>
    /// <param name="nearest">How near it may be.</param>
    public bool Wander(int strength, float nearest)
    {
        Vector3 center = player.transform.position;
        for (int attempt = 0; attempt < SpawnAttempts; attempt++)
        {
            Vector3 point = center + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(nearest, Calm.Farthest);
            if (!SurvivalWorld.IsInside(point) || !SurvivalWorld.Current.Ways.IsFree(point.x, point.z) || IsInCamp(point)) continue;
            if (nearest >= Calm.Nearest && SceneryView.Sees(ForestGround.Floor(point, 1f), 1f)) continue;
            wanderers.Add(Station(Calm.Wanderer(strength, Random.value), point, strength));
            return true;
        }
        return false;
    }

    /// <summary>Those that were left far behind go away, and with a horde coming, everybody who has not seen anything.</summary>
    public void ForgetWanderers(bool all)
    {
        leaving.Clear();
        foreach (PrototypeZombieEnemy zombie in wanderers)
        {
            float distance = (zombie.transform.position - player.transform.position).magnitude;
            if (distance > Calm.Forgotten || all && zombie.IsCalm && distance > Calm.SeenAt * 2f && !zombie.IsInSight) leaving.Add(zombie);
        }
        foreach (PrototypeZombieEnemy zombie in leaving)
        {
            wanderers.Remove(zombie);
            lurkers.Remove(zombie);
            active.Remove(zombie);
            Recycle(zombie);
        }
    }

    private readonly List<PrototypeZombieEnemy> leaving = new List<PrototypeZombieEnemy>();

    /// <summary>One that has noticed something tells those who are near.</summary>
    public void Tell(PrototypeZombieEnemy source)
    {
        foreach (PrototypeZombieEnemy zombie in active)
            if (zombie.IsCalm && !zombie.IsLying && (zombie.transform.position - source.transform.position).sqrMagnitude < Calm.TellsWithin * Calm.TellsWithin) zombie.Rouse();
    }

    private static bool IsInCamp(Vector3 point)
    {
        if (!Zone.Current.HasCamp) return false;
        Vector3 fromYard = point - SurvivalWorld.YardCenter;
        fromYard.y = 0f;
        return fromYard.magnitude < SurvivalWorld.YardRadius + YardMargin;
    }
}
