using System;

namespace Berneox.Survival
{
    /// <summary>Zombies that belong to no horde: they stand around until they notice somebody. Whoever goes slowly gets past them.</summary>
    public static class Calm
    {
        /// <summary>How near somebody who walks has to come to be seen, and to be heard through a wall.</summary>
        public const float SeenAt = 9f, HeardAt = 4.5f;
        /// <summary>How much farther a race or a blow is noticed, and how much less whoever stands still.</summary>
        public const float Loud = 1.5f, Quiet = 0.6f;
        /// <summary>From behind they notice later.</summary>
        public const float Behind = 0.6f;
        /// <summary>One that has noticed something tells those who are this near.</summary>
        public const float TellsWithin = 7f;
        /// <summary>The first blow to one that had not noticed anything.</summary>
        public const float Surprise = 2f;
        /// <summary>Where new ones come from, and how far one is forgotten.</summary>
        public const float Nearest = 26f, Farthest = 44f, Forgotten = 62f;
        /// <summary>Metres per second of a walk without a purpose, and how far it goes.</summary>
        public const float Pace = 0.55f, Stroll = 3f;

        /// <param name="sees">Nothing stands between them.</param>
        /// <param name="noise">1 when walking, <see cref="Loud"/> or <see cref="Quiet"/>.</param>
        public static bool Notices(float distance, bool sees, bool inFront, float noise) => distance < (sees ? inFront ? SeenAt : SeenAt * Behind : HeardAt) * noise;

        /// <summary>Who wanders around, for a chance from 0 to 1. The later the chapter, the more variety.</summary>
        /// <param name="strength">As a round.</param>
        public static ZombieKind Wanderer(int strength, double chance)
        {
            if (strength >= 4 && chance < 0.08) return ZombieKind.Screamer;
            if (strength >= 3 && chance < 0.2) return ZombieKind.Armed;
            if (strength >= 2 && chance < 0.4) return ZombieKind.Runner;
            return chance > 0.85 ? ZombieKind.Crawler : ZombieKind.Walker;
        }
    }
}
