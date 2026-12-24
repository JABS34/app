using System;

namespace Berneox.Survival
{
    /// <summary>Player health rules: brief invulnerability, food, and slow recovery in a safe place.</summary>
    public sealed class SurvivorVitals
    {
        public const float FoodHealing = 20f;
        public const float InvulnerabilitySeconds = 0.5f;
        /// <summary>Seconds per point under a roof, at any moment.</summary>
        public const float ShelterHealingInterval = 5f;
        /// <summary>Seconds per point beside the campfire, while no horde is near.</summary>
        public const float CampfireHealingInterval = 1.2f;

        /// <summary>What a survivor who gets up again has: enough to run, not to forget the danger.</summary>
        public const float RevivedShare = 0.6f;
        public const float RevivedProtection = 3f;

        /// <summary>What the last breath leaves, and how long nothing hurts after it.</summary>
        public const float LastBreathShare = 0.3f;
        public const float LastBreathProtection = 2f;

        private float protectedFor;
        private float restTimer;

        public SurvivorVitals(float maximumHealth = 100f)
        {
            MaximumHealth = Math.Max(1f, maximumHealth);
            Health = MaximumHealth;
        }

        public float MaximumHealth { get; private set; }
        /// <summary>Once, instead of falling, the survivor resists.</summary>
        public bool HasLastBreath { get; private set; }
        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        public bool IsHurt => IsAlive && Health < MaximumHealth;

        public bool TakeDamage(float damage)
        {
            if (!IsAlive || damage <= 0f || protectedFor > 0f) return false;
            Health = Math.Max(0f, Health - damage);
            protectedFor = InvulnerabilitySeconds;
            restTimer = 0f;
            if (Health > 0f || !HasLastBreath) return true;
            HasLastBreath = false;
            Health = MaximumHealth * LastBreathShare;
            protectedFor = LastBreathProtection;
            return true;
        }

        public void KeepLastBreath() => HasLastBreath = true;

        /// <summary>More health for the rest of the run, which arrives full and closes some wounds.</summary>
        public void Grow(float amount)
        {
            if (amount <= 0f) return;
            MaximumHealth += amount;
            if (IsAlive) Health = Math.Min(MaximumHealth, Health + amount * 2f);
        }

        /// <summary>Nothing hurts for a moment, such as while the survivor rolls.</summary>
        public void Protect(float seconds) => protectedFor = Math.Max(protectedFor, seconds);

        /// <summary>Gets up again after falling, with part of the health and a moment without danger.</summary>
        public bool Revive()
        {
            if (IsAlive) return false;
            Health = MaximumHealth * RevivedShare;
            protectedFor = RevivedProtection;
            restTimer = 0f;
            return true;
        }

        public bool Heal(float amount)
        {
            if (!IsHurt || amount <= 0f) return false;
            Health = Math.Min(MaximumHealth, Health + amount);
            return true;
        }

        /// <summary>Advances the timers. Returns true when resting healed a point.</summary>
        /// <param name="healingInterval">Seconds per point where the survivor stands, or zero where nobody can rest.</param>
        public bool Tick(float deltaSeconds, float healingInterval)
        {
            protectedFor = Math.Max(0f, protectedFor - deltaSeconds);
            if (healingInterval <= 0f || !IsHurt)
            {
                restTimer = 0f;
                return false;
            }
            restTimer += deltaSeconds;
            if (restTimer < healingInterval) return false;
            restTimer -= healingInterval;
            return Heal(1f);
        }
    }
}
