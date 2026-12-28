namespace Berneox.Survival
{
    public enum ZombieKind
    {
        Walker,
        Runner,
        Brute,
        /// <summary>The guardian that closes every fifth round.</summary>
        Colossus,
        /// <summary>One leg short: it pulls itself through the grass and grabs ankles.</summary>
        Crawler,
        /// <summary>Swollen with spores. It bursts when it reaches the player, and when it falls.</summary>
        Bloater,
        /// <summary>Carries a tool: it reaches farther and breaks walls.</summary>
        Armed,
        /// <summary>Lies on the ground as if it were dead until somebody comes near.</summary>
        Fallen,
        /// <summary>It does not look for a fight: it calls the others.</summary>
        Screamer,
        /// <summary>Crosses the clearing in one jump, and does not know where it is if it misses.</summary>
        Leaper,
        /// <summary>Throws mud that sticks to the ground.</summary>
        Spitter,
        /// <summary>Behind the door of a car.</summary>
        Shielded,
        /// <summary>Comes under the ground and under the walls.</summary>
        Burrower,
        /// <summary>Only its eyes are seen until some light reaches it.</summary>
        Shade
    }

    /// <summary>Provisional figures, from table 4.4 of the master document and from the simulated runs.</summary>
    public sealed class ZombieStats
    {
        public float Health { get; private set; }
        public float Damage { get; private set; }
        public float Speed { get; private set; }
        public float StructureDamageMultiplier { get; private set; } = 1f;
        /// <summary>Metres between bodies from which it can hit.</summary>
        public float Reach { get; private set; } = 0.55f;
        /// <summary>Metres around the point where both fists land. Zero for those who never do it.</summary>
        public float SlamRadius { get; private set; }
        public float SlamDamage { get; private set; }

        public const float AttackInterval = 1.5f;
        /// <summary>Seconds that the ring on the ground is seen before a slam lands: enough to step out.</summary>
        public const float SlamWarning = 1f;
        /// <summary>Seconds that a zombie takes to climb out of the ground.</summary>
        public const float RiseSeconds = 1.8f;

        /// <summary>Nobody goes faster than the survivor at an easy run, however furious or late in the run.</summary>
        public const float Fastest = 4.46f;

        /// <summary>Metres per second in a round with that pace.</summary>
        public float SpeedAt(float pace, bool furious) => System.Math.Min(Fastest, Speed * pace * (furious ? Scream.FuryPace : 1f));

        private static readonly ZombieStats[] All =
        {
            new ZombieStats { Health = 30f, Damage = 8f, Speed = 1.2f },
            new ZombieStats { Health = 20f, Damage = 7f, Speed = 3.3f },
            new ZombieStats { Health = 120f, Damage = 20f, Speed = 0.9f, StructureDamageMultiplier = 2f, SlamRadius = 2f, SlamDamage = 24f },
            new ZombieStats { Health = 320f, Damage = 22f, Speed = 1.25f, StructureDamageMultiplier = 3f, SlamRadius = 3.4f, SlamDamage = 30f },
            new ZombieStats { Health = 18f, Damage = 5f, Speed = 0.95f, Reach = 0.7f },
            new ZombieStats { Health = 45f, Damage = 0f, Speed = 1.1f },
            new ZombieStats { Health = 45f, Damage = 14f, Speed = 1.15f, StructureDamageMultiplier = 2.5f, Reach = 1.1f },
            new ZombieStats { Health = 28f, Damage = 10f, Speed = 1.7f },
            new ZombieStats { Health = 26f, Damage = 4f, Speed = 1.8f },
            // The five that take turns hit alike, so that a horde is never easier for the ones that it brings.
            new ZombieStats { Health = 34f, Damage = 12f, Speed = 2.1f },
            new ZombieStats { Health = 32f, Damage = 12f, Speed = 1.5f },
            new ZombieStats { Health = 38f, Damage = 12f, Speed = 1.15f, StructureDamageMultiplier = 2f },
            new ZombieStats { Health = 40f, Damage = 12f, Speed = 1.5f, StructureDamageMultiplier = 1.5f },
            new ZombieStats { Health = 32f, Damage = 12f, Speed = 2.5f }
        };

        public static ZombieStats For(ZombieKind kind) => All[(int)kind];
    }

    /// <summary>The spores of a bloater. The ring shows exactly where they reach.</summary>
    public static class Burst
    {
        /// <summary>Seconds of hiss when it gets next to the player.</summary>
        public const float Warning = 1.15f;
        /// <summary>Seconds between its fall and the burst: enough to step away from it.</summary>
        public const float WarningAfterFall = 0.8f;
        /// <summary>Metres between bodies from which it stops and begins to hiss.</summary>
        public const float Trigger = 0.9f;
        public const float Radius = 3.1f;
        public const float DamageToPlayer = 26f;
        /// <summary>The others suffer more, so luring it towards them is worth it.</summary>
        public const float DamageToZombies = 45f;
        public const float DamageToShelter = 55f;
    }

    /// <summary>The hands of a crawler around an ankle: they slow, they never stop.</summary>
    public static class Grab
    {
        public const float Seconds = 1.4f;
        /// <summary>Share of the speed that is kept meanwhile. A dodge breaks free.</summary>
        public const float Pace = 0.45f;
    }

    /// <summary>The call of a screamer. Any blow interrupts it.</summary>
    public static class Scream
    {
        public const float Warning = 1.4f;
        public const float Interval = 12f;
        /// <summary>How many times one screamer can do it, so that a round always ends.</summary>
        public const int Limit = 2;
        public const int Called = 2;
        /// <summary>Metres around it where the others get furious.</summary>
        public const float Radius = 20f;
        public const float FurySeconds = 6f;
        public const float FuryPace = 1.35f;
        /// <summary>It stops between these distances from the player and backs away when they come closer.</summary>
        public const float Nearest = 6f, Farthest = 10f;
    }

    /// <summary>Whoever plays dead.</summary>
    public static class Ambush
    {
        /// <summary>Metres to the player at which it gets up.</summary>
        public const float WakeDistance = 3.8f;
        public const float WakeSeconds = 1.1f;
        /// <summary>During a horde nobody stays on the ground for longer, so that a round always ends.</summary>
        public const float Patience = 20f;
        /// <summary>Those that wait by the houses between hordes.</summary>
        public static int LurkersAfter(int round) => round <= 0 ? 0 : round >= 4 ? 4 : round;
    }

    /// <summary>Some walkers do not fall for good: they lose a leg and keep coming along the ground.</summary>
    public static class LostLeg
    {
        public const float Chance = 0.2f;
        public const float HealthLeft = 0.45f;
        public const int FirstRound = 2;

        /// <param name="roll">A number from 0 to 1.</param>
        public static bool Happens(ZombieKind kind, int round, float roll) => kind == ZombieKind.Walker && round >= FirstRound && roll < Chance;
    }

    /// <summary>Names and advice, for the first time each one appears.</summary>
    public static class ZombieCatalog
    {
        public const int Kinds = 14;

        private static readonly (string One, string Many, string Advice)[] Words =
        {
            ("caminante", "caminantes", "Lento y terco. Tres golpes seguidos lo tumban."),
            ("corredor", "corredores", "Corre a cuatro patas y salta. Esquiva justo entonces."),
            ("bruto", "brutos", "Sal del círculo rojo antes de que golpee."),
            ("Coloso", "Colosos", "Aléjate del círculo rojo y golpéalo después."),
            ("arrastrado", "arrastrados", "Se esconde en la hierba y agarra los tobillos. Mira al suelo."),
            ("hinchado", "hinchados", "Estalla al llegar a ti. Usa el arco o llévalo hacia los demás."),
            ("armado", "armados", "Llega más lejos que los otros. Golpea después de su golpe."),
            ("caído", "caídos", "Parece muerto. Si un cuerpo se mueve, no te acerques."),
            ("gritón", "gritones", "Su grito llama a más. Golpéalo antes de que termine."),
            ("saltador", "saltadores", "Salta desde lejos. Sal del círculo y golpéalo mareado."),
            ("escupidor", "escupidores", "Su barro te frena. Sáltalo, o devuélveselo de un golpe."),
            ("acorazado", "acorazados", "Rodéalo, deslízate entre sus piernas o rompe la puerta."),
            ("excavador", "excavadores", "Viene bajo tierra. Aléjate de donde el suelo se mueve."),
            ("sombra", "sombras", "Solo se ven sus ojos. La luz del fuego la descubre.")
        };

        public static string Name(ZombieKind kind, int amount = 1) => amount == 1 ? Words[(int)kind].One : Words[(int)kind].Many;
        public static string Advice(ZombieKind kind) => Words[(int)kind].Advice;
    }
}
