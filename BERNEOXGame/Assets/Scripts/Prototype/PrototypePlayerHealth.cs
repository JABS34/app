using System;
using Berneox.Survival;
using UnityEngine;

/// <summary>Connects the survivor's health rules to the scene.</summary>
public sealed class PrototypePlayerHealth : MonoBehaviour
{
    [SerializeField] private float maximumHealth = 100f;
    private SurvivorVitals vitals;

    public float MaximumHealth => maximumHealth;
    public float CurrentHealth => Vitals.Health;
    public bool IsAlive => Vitals.IsAlive;
    public bool IsHurt => Vitals.IsHurt;
    /// <summary>True while the campfire heals, between hordes.</summary>
    public bool IsByTheFire { get; private set; }

    public event Action<float, float> HealthChanged;
    public event Action Damaged;
    public event Action Defeated;

    private SurvivorVitals Vitals => vitals ?? (vitals = new SurvivorVitals(maximumHealth));

    private void Update()
    {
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
        if (TryGetComponent(out PrototypePlayerController movement)) movement.enabled = false;
        if (TryGetComponent(out PrototypeMeleeAttack attack)) attack.enabled = false;
        if (TryGetComponent(out PrototypePickupInteractor interactor)) interactor.enabled = false;
        Defeated?.Invoke();
    }

    public bool Heal(float amount)
    {
        if (!Vitals.Heal(amount)) return false;
        HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        return true;
    }
}
