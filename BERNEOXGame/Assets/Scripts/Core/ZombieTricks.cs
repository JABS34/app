using System;

namespace Berneox.Survival
{
    /// <summary>The jump of a leaper. The ring shows where its feet come down, and missing leaves it dizzy.</summary>
    public static class Pounce
    {
        /// <summary>Metres between bodies from which it jumps.</summary>
        public const float Nearest = 2.8f, Farthest = 9f;
        /// <summary>Seconds that it crouches with the ring on the ground.</summary>
        public const float Warning = 0.7f;
        /// <summary>For this long the ring still follows the survivor. Then it stays where it is.</summary>
        public const float Follows = 0.4f;
        public const float Flight = 0.55f, Height = 2.6f;
        public const float Radius = 1.5f, Damage = 17f;
        public const float Interval = 6.5f;
        public const float DizzySeconds = 1.9f;

        public static float HeightAt(float share) => 4f * Height * Math.Max(0f, Math.Min(1f, share)) * (1f - Math.Max(0f, Math.Min(1f, share)));
    }

    /// <summary>Whoever has just missed, or lost what covered it.</summary>
    public static class Dizzy
    {
        public const float DamageTaken = 1.5f;
    }

    /// <summary>What a spitter throws. It flies slowly enough to see it, and a blow sends it back.</summary>
    public static class Spit
    {
        /// <summary>It stops between these distances from the survivor.</summary>
        public const float Nearest = 5f, Farthest = 9.5f;
        public const float Warning = 0.7f, Interval = 4.4f;
        public const float FlightSeconds = 0.95f, Height = 2.3f;
        public const float Radius = 1.15f, Damage = 9f;
        public const float PuddleRadius = 1.5f, PuddleSeconds = 5f;
        /// <summary>Share of the speed that is left inside of a puddle.</summary>
        public const float PuddlePace = 0.5f;
        /// <summary>Metres from the survivor within which a blow finds the ball.</summary>
        public const float ReturnReach = 3f;
        public const float ReturnSeconds = 0.4f, ReturnedDamage = 36f, ReturnedRadius = 1.4f;

        public static float HeightAt(float share, float from) => from * (1f - share) + 4f * Height * share * (1f - share);
    }

    /// <summary>The door that a shielded one holds in front of it. Once it breaks it never comes back.</summary>
    public sealed class DoorShield
    {
        public const float Toughness = 48f;
        /// <summary>Share of a blow that goes through while it holds.</summary>
        public const float Leak = 0.12f;
        /// <summary>What a strong blow does to it, compared with a common one.</summary>
        public const float HeavyBlow = 2.4f;
        /// <summary>Half of the angle that it covers.</summary>
        public const float HalfAngle = 72f;
        /// <summary>Seconds without cover after somebody slides between its legs.</summary>
        public const float OpenSeconds = 2.4f;
        public const float DizzySeconds = 1.6f;

        public DoorShield(float share = 1f) { Most = Left = Toughness * share; }

        public float Most { get; }
        public float Left { get; private set; }
        public bool Holds => Left > 0f;

        /// <summary>What reaches the body. The last blow, the one that breaks it, is also stopped.</summary>
        public float Take(float damage, bool heavy)
        {
            if (!Holds) return damage;
            Left = Math.Max(0f, Left - damage * (heavy ? HeavyBlow : 1f));
            return damage * Leak;
        }

        /// <param name="facing">Cosine between where it looks and where the blow comes from.</param>
        public static bool Covers(float facing) => facing > Math.Cos(HalfAngle * Math.PI / 180.0);
    }

    /// <summary>A burrower comes under the ground, where no wall stops it and nothing reaches it.</summary>
    public static class Burrow
    {
        public const float Speed = 3.3f;
        /// <summary>Metres between the survivor and the trail at which it stops to come out.</summary>
        public const float Near = 0.6f;
        public const float Warning = 0.95f;
        public const float Radius = 1.7f, Damage = 16f;
        /// <summary>It comes out wherever it is after this long, so that a round always ends.</summary>
        public const float Patience = 14f;
        /// <summary>Seconds on the surface before it thinks of going down again, and how far the survivor has to be.</summary>
        public const float SurfaceSeconds = 8f, DiveGap = 3f;
        public const float DiveSeconds = 0.95f, EmergeSeconds = 0.95f;
        /// <summary>How many times it can go down in its life.</summary>
        public const int Dives = 2;
    }

    /// <summary>A shade is only a pair of eyes until some light touches it.</summary>
    public static class Shade
    {
        /// <summary>Metres of the lantern of the survivor and of a campfire.</summary>
        public const float LanternReach = 5f, FireReach = 8.5f;
        /// <summary>A blow gives it away for this long.</summary>
        public const float MarkedSeconds = 2.5f;
        /// <summary>Light also slows it.</summary>
        public const float LitPace = 0.62f;
        public const float FadeSeconds = 0.45f;
        /// <summary>How dark it is by day and in the middle of the night.</summary>
        public const float ByDay = 0.6f, ByNight = 0.95f;

        public static float DarknessAt(float night) => ByDay + (ByNight - ByDay) * Math.Max(0f, Math.Min(1f, night));
    }
}
