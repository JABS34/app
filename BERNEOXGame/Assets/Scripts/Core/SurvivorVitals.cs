using System;

namespace Berneox.Survival
{
    /// <summary>Player health rules: brief invulnerability, food, and slow recovery under a roof.</summary>
    public sealed class SurvivorVitals
    {
        public const float FoodHealing = 20f;
        public const float InvulnerabilitySeconds = 0.5f;
        public const float ShelterHealingInterval = 5f;

        private float sinceLastHit = float.MaxValue;
        private float shelterTimer;

        public SurvivorVitals(float maximumHealth = 100f)
        {
            MaximumHealth = Math.Max(1f, maximumHealth);
            Health = MaximumHealth;
        }

        public float MaximumHealth { get; }
        public float Health { get; private set; }
        public bool IsAlive => Health > 0f;
        public bool IsHurt => IsAlive && Health < MaximumHealth;

        public bool TakeDamage(float damage)
        {
            if (!IsAlive || damage <= 0f || sinceLastHit < InvulnerabilitySeconds) return false;
            Health = Math.Max(0f, Health - damage);
            sinceLastHit = 0f;
            shelterTimer = 0f;
            return true;
        }

        public bool Heal(float amount)
        {
            if (!IsHurt || amount <= 0f) return false;
            Health = Math.Min(MaximumHealth, Health + amount);
            return true;
        }

        /// <summary>Advances the timers. Returns true when shelter recovery healed a point.</summary>
        public bool Tick(float deltaSeconds, bool underRoof)
        {
            if (sinceLastHit < float.MaxValue) sinceLastHit += deltaSeconds;
            if (!underRoof || !IsHurt)
            {
                shelterTimer = 0f;
                return false;
            }
            shelterTimer += deltaSeconds;
            if (shelterTimer < ShelterHealingInterval) return false;
            shelterTimer -= ShelterHealingInterval;
            return Heal(1f);
        }
    }
}
