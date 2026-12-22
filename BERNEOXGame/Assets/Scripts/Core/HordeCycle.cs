using System;

namespace Berneox.Survival
{
    /// <summary>Who takes part in one round, how tough they are and in which order they arrive.</summary>
    public sealed class HordePlan
    {
        /// <summary>Before the first round there is nobody.</summary>
        public static readonly HordePlan None = new HordePlan(1f);

        private readonly int[] counts = new int[ZombieCatalog.Kinds];
        private readonly ZombieKind[] order;

        public readonly float HealthMultiplier;

        public int Total => order.Length;
        public int Walkers => Count(ZombieKind.Walker);
        public int Runners => Count(ZombieKind.Runner);
        public int Brutes => Count(ZombieKind.Brute);
        public int Bosses => Count(ZombieKind.Colossus);

        private HordePlan(float healthMultiplier, params (ZombieKind Kind, int Amount)[] guests)
        {
            HealthMultiplier = healthMultiplier;
            int total = 0;
            foreach ((ZombieKind kind, int amount) in guests)
            {
                counts[(int)kind] += amount;
                total += amount;
            }
            order = new ZombieKind[total];
            Arrange();
        }

        public int Count(ZombieKind kind) => counts[(int)kind];

        /// <summary>
        /// Round one stays at three walkers so the player can learn. Every round up to the sixth brings
        /// somebody new, a Colossus closes every fifth one, and from round six on health also grows by
        /// 5 % a round.
        /// </summary>
        public static HordePlan ForRound(int round)
        {
            switch (Math.Max(1, round))
            {
                case 1: return new HordePlan(1f, (ZombieKind.Walker, 3));
                case 2: return new HordePlan(1f, (ZombieKind.Walker, 4), (ZombieKind.Crawler, 1));
                case 3: return new HordePlan(1f, (ZombieKind.Walker, 4), (ZombieKind.Runner, 2), (ZombieKind.Crawler, 1), (ZombieKind.Bloater, 1));
                case 4: return new HordePlan(1f, (ZombieKind.Walker, 5), (ZombieKind.Runner, 2), (ZombieKind.Crawler, 1), (ZombieKind.Bloater, 1), (ZombieKind.Armed, 2));
                case 5: return new HordePlan(1f, (ZombieKind.Walker, 5), (ZombieKind.Runner, 3), (ZombieKind.Crawler, 1), (ZombieKind.Bloater, 1), (ZombieKind.Armed, 1),
                    (ZombieKind.Fallen, 2), (ZombieKind.Colossus, 1));
            }
            int total = 14 + (round - 5) * 3;
            int bosses = HasBoss(round) ? 1 : 0;
            // The Colossus takes the place of a brute.
            int brutes = Math.Max(0, Share(total, 0.08) - bosses);
            int runners = Share(total, 0.20), armed = Share(total, 0.11), bloaters = Share(total, 0.08), crawlers = Share(total, 0.07), fallen = Share(total, 0.08);
            int screamers = 1 + (round - 6) / 5;
            int walkers = total - bosses - brutes - runners - armed - bloaters - crawlers - fallen - screamers;
            return new HordePlan(1f + (round - 5) * 0.05f, (ZombieKind.Walker, walkers), (ZombieKind.Runner, runners), (ZombieKind.Brute, brutes), (ZombieKind.Crawler, crawlers),
                (ZombieKind.Bloater, bloaters), (ZombieKind.Armed, armed), (ZombieKind.Fallen, fallen), (ZombieKind.Screamer, screamers), (ZombieKind.Colossus, bosses));
        }

        private static int Share(int total, double share) => Math.Max(1, (int)Math.Round(total * share, MidpointRounding.AwayFromZero));

        public static bool HasBoss(int round) => round > 0 && round % 5 == 0;

        /// <summary>Who arrives in that place of the queue.</summary>
        public ZombieKind KindAt(int index)
        {
            if (index < 0 || index >= Total) throw new ArgumentOutOfRangeException(nameof(index));
            return order[index];
        }

        /// <summary>
        /// Always the same order, evenly mixed: whoever is most behind its share goes next, so no kind arrives
        /// in one block. The Colossus appears when the horde is already well under way.
        /// </summary>
        private void Arrange()
        {
            int entrance = Bosses > 0 ? Total * 3 / 5 : -1, common = Total - Bosses, placed = 0;
            var given = new int[ZombieCatalog.Kinds];
            for (int i = 0; i < order.Length; i++)
            {
                // A slow one opens the way, so that nobody meets the fastest before being ready.
                if (i == 0)
                {
                    given[(int)ZombieKind.Walker] = placed = 1;
                    continue;
                }
                if (i == entrance)
                {
                    order[i] = ZombieKind.Colossus;
                    continue;
                }
                placed++;
                int next = 0;
                double most = double.MinValue;
                for (int kind = 0; kind < counts.Length; kind++)
                {
                    if (kind == (int)ZombieKind.Colossus || given[kind] >= counts[kind]) continue;
                    double behind = (double)placed * counts[kind] / common - given[kind];
                    if (behind <= most) continue;
                    most = behind;
                    next = kind;
                }
                given[next]++;
                order[i] = (ZombieKind)next;
            }
        }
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
        private HordePlan plan = HordePlan.None;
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
        /// <summary>Who takes part in the horde that is running, or in the last one.</summary>
        public HordePlan Plan => plan;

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

        /// <summary>One more that was not in the plan, called by a scream. It also has to be defeated.</summary>
        public bool TryReinforce()
        {
            if (Phase != HordePhase.Horde || Active <= 0 || Active >= MaximumActive) return false;
            Active++;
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
