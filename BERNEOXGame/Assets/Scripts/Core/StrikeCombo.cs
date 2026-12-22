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
}
