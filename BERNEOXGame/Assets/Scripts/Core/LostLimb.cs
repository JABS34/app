namespace Berneox.Survival
{
    public enum Limb { None, Head, LeftArm, RightArm, Leg }

    /// <summary>
    /// What comes off a zombie, and when. They are made of old wood and roots, so there is never blood. The
    /// arm lost by whoever is still standing matters: it hits less from then on.
    /// </summary>
    public static class LostLimb
    {
        public const float WalkerArmChance = 0.4f, BruteArmChance = 0.75f, DisarmChance = 0.45f;
        /// <summary>A brute only comes apart when it has lost this much.</summary>
        public const float BruteHealthShare = 0.55f;
        public const float HeavyFallChance = 0.8f, LightFallChance = 0.35f;
        /// <summary>Share of the damage that is kept with one arm, and by whoever loses its tool.</summary>
        public const float OneArmDamage = 0.65f, DisarmedDamage = 0.5f;

        /// <summary>The one that bursts leaves nothing behind, the guardian is all one trunk and a shade is only smoke.</summary>
        public static bool ComesApart(ZombieKind kind) => kind != ZombieKind.Bloater && kind != ZombieKind.Colossus && kind != ZombieKind.Shade;

        /// <summary>The arm that a heavy blow takes off whoever survives it.</summary>
        /// <param name="roll">A number from 0 to 1.</param>
        public static Limb OnHeavyBlow(ZombieKind kind, float healthShare, float roll)
        {
            switch (kind)
            {
                case ZombieKind.Walker: return roll < WalkerArmChance ? Limb.LeftArm : Limb.None;
                case ZombieKind.Brute: return healthShare <= BruteHealthShare && roll < BruteArmChance ? Limb.LeftArm : Limb.None;
                case ZombieKind.Armed: return roll < DisarmChance ? Limb.RightArm : Limb.None;
                default: return Limb.None;
            }
        }

        /// <summary>What the last blow takes off, never something that was already missing.</summary>
        /// <param name="roll">A number from 0 to 1: whether something comes off.</param>
        /// <param name="pick">Another one: what.</param>
        public static Limb OnFall(ZombieKind kind, bool heavy, Limb missingArm, bool missingLeg, float roll, float pick)
        {
            if (!ComesApart(kind) || roll >= (heavy ? HeavyFallChance : LightFallChance)) return Limb.None;
            Limb limb = pick < 0.5f ? Limb.Head : pick < 0.68f ? Limb.LeftArm : pick < 0.86f ? Limb.RightArm : Limb.Leg;
            return limb == missingArm || limb == Limb.Leg && missingLeg ? Limb.Head : limb;
        }

        /// <summary>Share of its damage that a zombie keeps.</summary>
        public static float DamageWithout(Limb arm) => arm == Limb.RightArm ? DisarmedDamage : arm == Limb.LeftArm ? OneArmDamage : 1f;
    }
}
