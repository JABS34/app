namespace Berneox.Survival
{
    /// <summary>Rewards rhythm: the third blow in a row is a heavy one.</summary>
    public sealed class StrikeCombo
    {
        public const int Length = 3;
        public const float HeavyDamage = 1.6f;
        public const float HeavyPush = 2.2f;
        /// <summary>Seconds after a weapon is ready again in which the next blow still counts as following.</summary>
        public const float Grace = 0.55f;

        private float chainUntil = -1f;

        /// <summary>Position of the last blow in the chain, from 1 to 3. Zero before the first one.</summary>
        public int Step { get; private set; }
        public bool IsHeavy => Step == Length;

        /// <summary>Counts a blow and returns its position in the chain.</summary>
        public int Next(float time, float cooldown)
        {
            Step = time <= chainUntil && Step < Length ? Step + 1 : 1;
            chainUntil = time + cooldown + Grace;
            return Step;
        }

        public void Break()
        {
            Step = 0;
            chainUntil = -1f;
        }
    }

    /// <summary>Blows that begin from a movement.</summary>
    public enum BlowStyle
    {
        /// <summary>Standing or walking: the chain of three.</summary>
        Chain,
        /// <summary>Running: a leap that ends in a heavy blow.</summary>
        Charge,
        /// <summary>Coming out of a roll: all the way round.</summary>
        Spin,
        /// <summary>In the air: down with the whole weight, and a ring that throws back whoever is around.</summary>
        Drop
    }

    /// <summary>Figures of the blows that begin from a movement, compared with a plain one.</summary>
    public readonly struct SpecialBlow
    {
        public readonly float Damage, Push, ExtraReach, WindUp;
        /// <summary>Cosine of the widest angle that it covers. Minus one is all the way round.</summary>
        public readonly float Arc;

        private SpecialBlow(float damage, float push, float extraReach, float windUp, float arc)
        {
            Damage = damage;
            Push = push;
            ExtraReach = extraReach;
            WindUp = windUp;
            Arc = arc;
        }

        /// <summary>Strength that a charge takes. Without it the blow is a plain one.</summary>
        public const float ChargeCost = 20f;
        public const float ChargeSeconds = 0.3f, ChargeSpeed = 12.5f;
        /// <summary>Seconds after a roll in which a blow still turns all the way round.</summary>
        public const float SpinWindow = 0.35f;
        /// <summary>Seconds to answer after dodging at the last moment, and how much stronger the answer is.</summary>
        public const float CounterSeconds = 1.6f, CounterDamage = 2f;
        /// <summary>A blow about to land in this time makes a dodge a perfect one.</summary>
        public const float PerfectSeconds = 0.36f;

        public static readonly SpecialBlow Charge = new SpecialBlow(1.5f, 2.6f, 0.55f, 0.28f, 0f);
        public static readonly SpecialBlow Spin = new SpecialBlow(1.15f, 2f, 0.3f, 0.17f, -1f);
        /// <summary>Its wind-up is only the longest that it can take: it lands when the feet do.</summary>
        public static readonly SpecialBlow Drop = new SpecialBlow(1.35f, 3f, 0.75f, Leaps.LongestDrop, -1f);

        public static SpecialBlow Of(BlowStyle style) => style == BlowStyle.Charge ? Charge : style == BlowStyle.Drop ? Drop : Spin;
    }
}
