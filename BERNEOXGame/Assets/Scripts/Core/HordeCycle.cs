using System;

namespace Berneox.Survival
{
    /// <summary>
    /// How much stronger everybody is in a round than in the first one. Nothing ever goes down, and health
    /// has no limit, so each round is harder than the one before however far a run goes.
    /// </summary>
    public readonly struct RoundStrength
    {
        private const float HealthStep = 0.04f, DamageStep = 0.03f, PaceStep = 0.012f, IntervalStep = 0.02f;
        // The first round already asks for care: nobody has to wait ten minutes for the forest to be dangerous.
        private const float FirstHealth = 1.1f, FirstDamage = 1.1f, FirstPace = 1.03f;
        // The boons of the survivor multiply each other, so the forest also has to grow faster and faster.
        private const float HealthRush = 0.009f, DamageRush = 0.0055f;
        // Blows that kill at once or zombies that cannot be outrun would not be a challenge.
        private const float MostDamage = 3f, MostPace = 1.2f, ShortestInterval = 0.35f, FirstInterval = 0.7f;

        public readonly float Health;
        public readonly float Damage;
        public readonly float Pace;
        /// <summary>Seconds between one zombie and the next one while a horde arrives.</summary>
        public readonly float SpawnInterval;

        public RoundStrength(float health, float damage = 1f, float pace = 1f, float spawnInterval = FirstInterval)
        {
            Health = health;
            Damage = damage;
            Pace = pace;
            SpawnInterval = spawnInterval;
        }

        public static RoundStrength For(int round)
        {
            int passed = Math.Max(0, round - 1);
            return new RoundStrength(FirstHealth + passed * (HealthStep + passed * HealthRush), Math.Min(MostDamage, FirstDamage + passed * (DamageStep + passed * DamageRush)),
                Math.Min(MostPace, FirstPace + passed * PaceStep), Math.Max(ShortestInterval, FirstInterval - passed * IntervalStep));
        }
    }

    /// <summary>Who takes part in one round, how tough they are and in which order they arrive.</summary>
    public sealed class HordePlan
    {
        /// <summary>Before the first round there is nobody.</summary>
        public static readonly HordePlan None = new HordePlan(1);

        private readonly int[] counts = new int[ZombieCatalog.Kinds];
        private readonly ZombieKind[] order;

        public readonly RoundStrength Strength;

        public int Total => order.Length;
        public int Walkers => Count(ZombieKind.Walker);
        public int Runners => Count(ZombieKind.Runner);
        public int Brutes => Count(ZombieKind.Brute);
        public int Bosses => Count(ZombieKind.Colossus);

        private HordePlan(int round, params (ZombieKind Kind, int Amount)[] guests)
        {
            Strength = RoundStrength.For(round);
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
        /// Round one already brings one that runs and another one that crawls. Every round up to the eleventh brings
        /// somebody new and a Colossus closes every fifth one. From there on, three of the five that came last take
        /// turns, so no two hordes in a row are the same. Health, blows, pace and hurry grow in all of them.
        /// </summary>
        public static HordePlan ForRound(int round)
        {
            switch (Math.Max(1, round))
            {
                case 1: return new HordePlan(1, (ZombieKind.Walker, 4), (ZombieKind.Runner, 1), (ZombieKind.Crawler, 1));
                case 2: return new HordePlan(2, (ZombieKind.Walker, 5), (ZombieKind.Runner, 1), (ZombieKind.Crawler, 1), (ZombieKind.Bloater, 1));
                case 3: return new HordePlan(3, (ZombieKind.Walker, 5), (ZombieKind.Runner, 2), (ZombieKind.Crawler, 1), (ZombieKind.Bloater, 1), (ZombieKind.Armed, 2));
                case 4: return new HordePlan(4, (ZombieKind.Walker, 6), (ZombieKind.Runner, 3), (ZombieKind.Crawler, 1), (ZombieKind.Bloater, 1), (ZombieKind.Armed, 2),
                    (ZombieKind.Fallen, 1));
                case 5: return new HordePlan(5, (ZombieKind.Walker, 6), (ZombieKind.Runner, 3), (ZombieKind.Crawler, 1), (ZombieKind.Bloater, 1), (ZombieKind.Armed, 2),
                    (ZombieKind.Fallen, 3), (ZombieKind.Colossus, 1));
            }
            int total = FifthRound + (round - 5) * 3;
            int bosses = HasBoss(round) ? 1 : 0;
            // The Colossus takes the place of a brute, and the round after it brings one more: without its
            // guardian it would be easier than the one before.
            int brutes = Math.Max(0, Share(total, 0.08) - bosses) + (HasBoss(round - 1) ? 1 : 0);
            bool crowded = round > FirstNewcomer;
            int runners = Share(total, crowded ? 0.16 : 0.20), armed = Share(total, crowded ? 0.07 : 0.11), bloaters = Share(total, crowded ? 0.06 : 0.08);
            int crawlers = Share(total, crowded ? 0.05 : 0.07), fallen = Share(total, crowded ? 0.05 : 0.08);
            int screamers = 1 + (round - 6) / 5;
            var last = new int[Newcomers.Length];
            int came = 0;
            for (int i = 0; i < NewAtOnce && round - FirstNewcomer - i >= 0; i++) came += last[(round - FirstNewcomer - i) % last.Length] = Share(total, NewcomerShare);
            int walkers = total - bosses - brutes - runners - armed - bloaters - crawlers - fallen - screamers - came;
            return new HordePlan(round, (ZombieKind.Walker, walkers), (ZombieKind.Runner, runners), (ZombieKind.Brute, brutes), (ZombieKind.Crawler, crawlers),
                (ZombieKind.Bloater, bloaters), (ZombieKind.Armed, armed), (ZombieKind.Fallen, fallen), (ZombieKind.Screamer, screamers), (ZombieKind.Colossus, bosses),
                (Newcomers[0], last[0]), (Newcomers[1], last[1]), (Newcomers[2], last[2]), (Newcomers[3], last[3]), (Newcomers[4], last[4]));
        }

        // One in each round from the seventh.
        private const int FirstNewcomer = 7, NewAtOnce = 3, FifthRound = 17;
        private const double NewcomerShare = 0.065;
        private static readonly ZombieKind[] Newcomers = { ZombieKind.Leaper, ZombieKind.Spitter, ZombieKind.Shielded, ZombieKind.Burrower, ZombieKind.Shade };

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
    /// How long the forest leaves in peace. Never more than a minute, and a little less after each horde. Who
    /// beats a Colossus gets the whole minute again.
    /// </summary>
    public static class HordeRest
    {
        public const float First = 45f, Longest = 60f, Shortest = 36f;
        private const float Step = 3f;

        public static float After(int round) => HordePlan.HasBoss(round) ? Longest : Math.Max(Shortest, Longest - Step * Math.Max(0, round - 1));
    }

    /// <summary>
    /// The round clock. Preparation counts down, a horde releases its zombies in groups up to
    /// a simultaneous cap, and the next preparation starts only when the last one is defeated.
    /// </summary>
    public sealed class HordeCycle
    {
        public const int MaximumActive = 25;

        private readonly Func<int, float> rest;
        private HordePlan plan = HordePlan.None;
        private int released;
        private float spawnTimer;

        public HordeCycle() : this(HordeRest.First, HordeRest.After) { }

        /// <param name="rest">Seconds in peace after that round.</param>
        /// <param name="roundsBefore">Rounds that are taken as fought, so that the first horde is the one after them.</param>
        public HordeCycle(float firstPreparationSeconds, Func<int, float> rest, int roundsBefore = 0)
        {
            Round = RoundsBefore = Math.Max(0, roundsBefore);
            this.rest = rest;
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
        /// <summary>How many were left to get through the horde, when they were so few that it was nearly done; otherwise zero.</summary>
        public int NearlyCleared => Phase == HordePhase.Horde && Defeated > 0 && Remaining <= Math.Max(2, plan.Total / 5) ? Remaining : 0;
        public int CompletedRounds => Phase == HordePhase.Horde ? Round - 1 - RoundsBefore : Round - RoundsBefore;
        public int RoundsBefore { get; }
        /// <summary>The clock stands still and no horde comes until it is let go.</summary>
        public bool IsHeld { get; private set; }
        public RoundStrength Strength => plan.Strength;
        /// <summary>Who takes part in the horde that is running, or in the last one.</summary>
        public HordePlan Plan => plan;

        public event Action<int> HordeStarted;
        public event Action<int> HordeCleared;

        public void Hold() => IsHeld = true;

        /// <summary>The clock runs again, with that much time until the next horde.</summary>
        public void LetGo(float seconds)
        {
            IsHeld = false;
            if (Phase == HordePhase.Preparation) TimeToNextHorde = PhaseDuration = Math.Max(1f, seconds);
        }

        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return;
            if (Phase == HordePhase.Horde)
            {
                spawnTimer -= deltaSeconds;
                return;
            }
            if (IsHeld) return;
            TimeToNextHorde = Math.Max(0f, TimeToNextHorde - deltaSeconds);
            if (TimeToNextHorde <= 0f) BeginHorde();
        }

        /// <summary>Ends the preparation early. Returns false while a horde is running.</summary>
        public bool SkipPreparation()
        {
            if (Phase != HordePhase.Preparation || IsHeld) return false;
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
            spawnTimer = plan.Strength.SpawnInterval;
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
            TimeToNextHorde = PhaseDuration = Math.Max(1f, rest(Round));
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
