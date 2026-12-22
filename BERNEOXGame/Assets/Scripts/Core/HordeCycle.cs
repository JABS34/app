using System;

namespace Berneox.Survival
{
    public enum ZombieKind
    {
        Walker,
        Runner,
        Brute
    }

    /// <summary>Provisional figures from table 4.4 of the master document.</summary>
    public sealed class ZombieStats
    {
        public readonly float Health;
        public readonly float Damage;
        public readonly float Speed;
        public readonly float StructureDamageMultiplier;

        private ZombieStats(float health, float damage, float speed, float structureDamageMultiplier)
        {
            Health = health;
            Damage = damage;
            Speed = speed;
            StructureDamageMultiplier = structureDamageMultiplier;
        }

        public const float AttackInterval = 1.5f;

        private static readonly ZombieStats Walker = new ZombieStats(30f, 8f, 1.2f, 1f);
        private static readonly ZombieStats Runner = new ZombieStats(20f, 6f, 2.8f, 1f);
        private static readonly ZombieStats Brute = new ZombieStats(120f, 20f, 0.9f, 2f);

        public static ZombieStats For(ZombieKind kind) =>
            kind == ZombieKind.Runner ? Runner : kind == ZombieKind.Brute ? Brute : Walker;
    }

    /// <summary>Who takes part in one round, and how tough they are.</summary>
    public readonly struct HordePlan
    {
        public readonly int Walkers;
        public readonly int Runners;
        public readonly int Brutes;
        public readonly float HealthMultiplier;

        public int Total => Walkers + Runners + Brutes;

        private HordePlan(int walkers, int runners, int brutes, float healthMultiplier)
        {
            Walkers = walkers;
            Runners = runners;
            Brutes = brutes;
            HealthMultiplier = healthMultiplier;
        }

        /// <summary>
        /// Round one stays at three walkers so the player can learn. Runners join in round
        /// three and brutes in round five; from round six on, health also grows by 5 % a round.
        /// </summary>
        public static HordePlan ForRound(int round)
        {
            switch (Math.Max(1, round))
            {
                case 1: return new HordePlan(3, 0, 0, 1f);
                case 2: return new HordePlan(5, 0, 0, 1f);
                case 3: return new HordePlan(6, 2, 0, 1f);
                case 4: return new HordePlan(8, 3, 0, 1f);
                case 5: return new HordePlan(9, 4, 1, 1f);
            }
            int total = 14 + (round - 5) * 3;
            int brutes = Math.Max(1, (int)Math.Round(total * 0.15, MidpointRounding.AwayFromZero));
            int runners = (int)Math.Round(total * 0.30, MidpointRounding.AwayFromZero);
            return new HordePlan(total - runners - brutes, runners, brutes, 1f + (round - 5) * 0.05f);
        }

        /// <summary>Deterministic, evenly mixed spawn order: brutes and runners never arrive in one block.</summary>
        public ZombieKind KindAt(int index)
        {
            if (index < 0 || index >= Total) throw new ArgumentOutOfRangeException(nameof(index));
            if (CountUpTo(index + 1, Brutes) > CountUpTo(index, Brutes)) return ZombieKind.Brute;
            int slot = index - CountUpTo(index, Brutes);
            int rest = Total - Brutes;
            return slot * Runners / rest != (slot + 1) * Runners / rest ? ZombieKind.Runner : ZombieKind.Walker;
        }

        private int CountUpTo(int index, int share) => index * share / Total;
    }

    public enum HordePhase
    {
        Preparation,
        Horde
    }

    /// <summary>
    /// The round clock. Preparation counts down, a horde releases its zombies in groups up to
    /// a simultaneous cap, and the next preparation starts only when the last one is defeated.
    /// </summary>
    public sealed class HordeCycle
    {
        public const int MaximumActive = 25;
        private const float SpawnInterval = 0.7f;

        private readonly float preparationSeconds;
        private HordePlan plan;
        private int released;
        private float spawnTimer;

        public HordeCycle(float firstPreparationSeconds, float preparationSeconds)
        {
            this.preparationSeconds = Math.Max(1f, preparationSeconds);
            TimeToNextHorde = Math.Max(0f, firstPreparationSeconds);
            PhaseDuration = Math.Max(1f, firstPreparationSeconds);
        }

        public HordePhase Phase { get; private set; } = HordePhase.Preparation;
        /// <summary>Number of the last horde that started. Zero before the first one.</summary>
        public int Round { get; private set; }
        public float TimeToNextHorde { get; private set; }
        public float PhaseDuration { get; private set; }
        public int Active { get; private set; }
        public int Defeated { get; private set; }
        public int Remaining => Phase == HordePhase.Horde ? plan.Total - released + Active : 0;
        public int CompletedRounds => Phase == HordePhase.Horde ? Round - 1 : Round;
        public float HealthMultiplier => plan.HealthMultiplier;

        public event Action<int> HordeStarted;
        public event Action<int> HordeCleared;

        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return;
            if (Phase == HordePhase.Horde)
            {
                spawnTimer -= deltaSeconds;
                return;
            }
            TimeToNextHorde = Math.Max(0f, TimeToNextHorde - deltaSeconds);
            if (TimeToNextHorde <= 0f) BeginHorde();
        }

        /// <summary>Ends the preparation early. Returns false while a horde is running.</summary>
        public bool SkipPreparation()
        {
            if (Phase != HordePhase.Preparation) return false;
            TimeToNextHorde = 0f;
            BeginHorde();
            return true;
        }

        /// <summary>Hands out the next zombie when its turn arrives and the cap allows it.</summary>
        public bool TryReleaseZombie(out ZombieKind kind)
        {
            kind = ZombieKind.Walker;
            if (Phase != HordePhase.Horde || released >= plan.Total || Active >= MaximumActive || spawnTimer > 0f)
                return false;
            kind = plan.KindAt(released);
            released++;
            Active++;
            spawnTimer = SpawnInterval;
            return true;
        }

        public void ReportDefeated()
        {
            if (Active <= 0) return;
            Active--;
            Defeated++;
            if (Active > 0 || released < plan.Total) return;
            Phase = HordePhase.Preparation;
            TimeToNextHorde = preparationSeconds;
            PhaseDuration = preparationSeconds;
            HordeCleared?.Invoke(Round);
        }

        private void BeginHorde()
        {
            Round++;
            plan = HordePlan.ForRound(Round);
            released = 0;
            Active = 0;
            spawnTimer = 0f;
            Phase = HordePhase.Horde;
            HordeStarted?.Invoke(Round);
        }
    }
}
