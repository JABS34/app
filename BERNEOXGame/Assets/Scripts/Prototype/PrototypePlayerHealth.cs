using System;
using Berneox.Survival;
using UnityEngine;

/// <summary>Connects the survivor's health rules to the scene.</summary>
public sealed class PrototypePlayerHealth : MonoBehaviour
{
    /// <summary>From the ground to standing. Nobody walks or strikes until then.</summary>
    public const float GettingUpSeconds = 0.8f;

    [SerializeField] private float maximumHealth = 100f;
    private SurvivorVitals vitals;
    private float standsAt = -1f;

    public float MaximumHealth => maximumHealth;
    public float CurrentHealth => Vitals.Health;
    public bool IsAlive => Vitals.IsAlive;
    public bool IsHurt => Vitals.IsHurt;
    /// <summary>True while the campfire heals, between hordes.</summary>
    public bool IsByTheFire { get; private set; }

    public event Action<float, float> HealthChanged;
    public event Action Damaged;
    public event Action Defeated;
    /// <summary>It gets up again after being defeated.</summary>
    public event Action Revived;

    private SurvivorVitals Vitals => vitals ?? (vitals = new SurvivorVitals(maximumHealth));

    private void Update()
    {
        if (standsAt >= 0f && Time.time >= standsAt)
        {
            standsAt = -1f;
            SetFree(true);
        }
        SurvivalSession session = SurvivalSession.Current;
        IsByTheFire = session != null && !session.Horde.HordeActive && SurvivalWorld.IsByTheFire(transform.position);
        float healing = IsByTheFire ? SurvivorVitals.CampfireHealingInterval
            : session != null && session.Shelter.IsUnderRoof(transform.position) ? SurvivorVitals.ShelterHealingInterval : 0f;
        if (Vitals.Tick(Time.deltaTime, healing)) HealthChanged?.Invoke(CurrentHealth, maximumHealth);
    }

    /// <summary>Nothing hurts for a moment.</summary>
    public void Protect(float seconds) => Vitals.Protect(seconds);

    public void TakeDamage(float damage)
    {
        if (!Vitals.TakeDamage(damage)) return;
        HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        Damaged?.Invoke();
        if (IsAlive) return;
        SetFree(false);
        Defeated?.Invoke();
    }

    /// <summary>Stands up with part of the health, and nothing hurts for a moment.</summary>
    public bool Revive()
    {
        if (!Vitals.Revive()) return false;
        standsAt = Time.time + GettingUpSeconds;
        HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        Revived?.Invoke();
        return true;
    }

    private void SetFree(bool free)
    {
        if (TryGetComponent(out PrototypePlayerController movement)) movement.enabled = free;
        if (TryGetComponent(out PrototypeMeleeAttack attack)) attack.enabled = free;
        if (TryGetComponent(out PrototypePickupInteractor interactor)) interactor.enabled = free;
    }

    public bool Heal(float amount)
    {
        if (!Vitals.Heal(amount)) return false;
        HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        return true;
    }
}
