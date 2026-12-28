using System;

namespace Berneox.Survival
{
    /// <summary>
    /// Figures of what the survivor does with its legs: jumping, sliding, going over low things and falling on somebody.
    /// Heights are metres from the ground to the feet.
    /// </summary>
    public static class Leaps
    {
        // ---- Jumping --------------------------------------------------------------------------------

        /// <summary>Heavier than a real one, so that a jump answers at once and does not float.</summary>
        public const float Gravity = 19f;
        public const float JumpHeight = 1.1f, JumpCost = 12f;
        /// <summary>A jump asked for this long before landing is made on landing, and one asked for just after an edge still counts.</summary>
        public const float EarlySeconds = 0.16f, LateSeconds = 0.1f;
        /// <summary>Share of the usual change of speed that there is in the air: it can be steered, but not turned round.</summary>
        public const float AirControl = 0.4f;
        /// <summary>From this height, hands on the ground and blows against the ground pass under the feet.</summary>
        public const float OverLow = 0.35f;

        public static float JumpSpeed => (float)Math.Sqrt(2.0 * Gravity * JumpHeight);
        public static float AirSeconds => 2f * JumpSpeed / Gravity;
        /// <summary>Height of the feet some seconds after leaving the ground.</summary>
        public static float HeightAt(float seconds) => Math.Max(0f, (JumpSpeed - Gravity * 0.5f * seconds) * seconds);

        // ---- Sliding --------------------------------------------------------------------------------

        /// <summary>A roll that begins at a run becomes a slide: longer, lower and with the boots ahead.</summary>
        public const float SlideSeconds = 0.62f, SlideSpeed = 10.4f, SlideProtection = 0.46f;
        /// <summary>What it does to whoever it touches: hardly any harm, but they fall aside.</summary>
        public const float TripDamage = 6f, TripPush = 4.2f, TripMargin = 0.3f;

        /// <param name="passed">How much of the slide has gone, from 0 to 1.</param>
        public static float SlideSpeedAt(float passed) => SlideSpeed * (1f - 0.55f * passed * passed);

        // ---- Over low things ------------------------------------------------------------------------

        /// <summary>Lower than this is only a step, and higher is a wall. Measured from the ground of the forest, so nobody climbs from one thing to the next up to a roof.</summary>
        public const float LowestEdge = 0.35f, HighestEdge = 1.45f;
        /// <summary>Metres from the body to the thing, and from one side of it to the other.</summary>
        public const float VaultReach = 0.8f, FarthestSide = 2.9f;
        public const float VaultSeconds = 0.46f, ClimbSeconds = 0.4f, VaultCost = 8f;
        /// <summary>What the boots clear over the edge.</summary>
        private const float Clearance = 0.12f;

        public static bool IsLow(float top) => top >= LowestEdge && top <= HighestEdge;

        /// <summary>Height of the feet on the way over, from one height to another.</summary>
        /// <param name="passed">From 0 to 1.</param>
        public static float VaultHeight(float from, float edge, float to, float passed)
        {
            float line = from + (to - from) * passed;
            // Up at once, over the edge in the middle and down on the other side.
            float peak = Math.Max(edge + Clearance, Math.Max(from, to)) - (from + to) * 0.5f;
            float arch = 1f - (2f * passed - 1f) * (2f * passed - 1f);
            return line + peak * (float)Math.Pow(arch, 0.7);
        }

        /// <summary>Share of the way done: slower in the middle, where the weight is on the hand.</summary>
        public static float VaultShare(float passed) => passed + 0.08f * (float)Math.Sin(2.0 * Math.PI * passed);

        // ---- Falling on somebody --------------------------------------------------------------------

        /// <summary>Lowest height of the feet from which a blow becomes a falling one.</summary>
        public const float DropFrom = 0.35f;
        public const float DropCost = 14f, DropSpeed = 13f;
        /// <summary>It always lands before this, whatever is underneath.</summary>
        public const float LongestDrop = 0.7f;

        // ---- Landing --------------------------------------------------------------------------------

        /// <summary>Nobody stays on anything higher than this: they slip off it. Zombies must always have somebody to reach.</summary>
        public const float HighestPerch = 1.7f, PerchSeconds = 0.5f, SlipSpeed = 3.4f;
        /// <summary>How much further the dead reach towards whoever stands on something: half a car.</summary>
        public const float PerchReach = 1.1f;
        /// <summary>Seconds that the knees and the eyes take to come back up, and how far down the eyes go after a jump.</summary>
        public const float LandSeconds = 0.26f, LandDip = 0.13f;
        /// <summary>Speeds of a fall, in metres per second, from which a landing is noticed at all and with everything.</summary>
        private const float SoftFall = 2.5f, HardFall = 12f;

        /// <summary>How much a landing is noticed, from 0 to 1.</summary>
        public static float Weight(float fall) => Math.Max(0f, Math.Min(1f, (fall - SoftFall) / (HardFall - SoftFall)));
    }
}
