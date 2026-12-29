namespace Berneox.Survival
{
    /// <summary>
    /// Which movement of the survivor goes with each weapon, job and speed. The names are those of the
    /// clips in art/blender/moves.py, which also uses the same speeds and moments of contact.
    /// </summary>
    public static class SurvivorMoves
    {
        /// <summary>Seconds from the start of a stroke of work until the tool lands.</summary>
        public const float WorkContact = 0.2f;

        /// <summary>Below this speed the survivor is standing.</summary>
        public const float Still = 0.2f;
        public const float JogFrom = 2.7f, RunFrom = 5.6f;
        private const float WalkPace = 1.6f, JogPace = 4.4f, RunPace = 6.9f;

        private const string Light = "", Heavy = "_Heavy", Bow = "_Bow";

        /// <summary>How that weapon is carried: beside the body, on the shoulder or in the other hand.</summary>
        private static string CarryOf(ItemId? weapon)
        {
            switch (weapon)
            {
                case ItemId.Bat:
                case ItemId.Axe:
                case ItemId.Pickaxe:
                case ItemId.Hammer: return Heavy;
                case ItemId.Bow: return Bow;
                default: return Light;
            }
        }

        /// <summary>The step for a speed in metres per second, and how fast it has to be played so that the boots do not slide.</summary>
        public static string Step(float speed, ItemId? weapon, out float rate)
        {
            string step = speed < JogFrom ? "Walk" : speed < RunFrom ? "Jog" : "Run";
            float pace = speed < JogFrom ? WalkPace : speed < RunFrom ? JogPace : RunPace;
            rate = speed / pace;
            return step + CarryOf(weapon);
        }

        public static string Rest(ItemId? weapon) => "Idle" + CarryOf(weapon);

        /// <summary>Ready for a fight, with the weapon in front.</summary>
        public static string Guard(ItemId? weapon) => weapon == ItemId.Knife ? "Guard_Knife" : "Guard" + CarryOf(weapon);

        /// <param name="step">Position of the blow in its chain, from 1 to 3.</param>
        public static string Blow(ItemId? weapon, int step)
        {
            if (weapon == ItemId.Bow) return "Bow_1";
            // A pick falls like a hammer.
            string family = weapon == ItemId.Pickaxe ? ItemId.Hammer.ToString() : weapon.HasValue ? weapon.Value.ToString() : "Fist";
            return family + "_" + (step < 1 ? 1 : step > StrikeCombo.Length ? StrikeCombo.Length : step);
        }

        /// <summary>The blows that begin from a run or from a roll. Tools for two hands have their own.</summary>
        public static string Special(BlowStyle style, ItemId? weapon) => style + CarryOf(weapon);
        /// <summary>The end of a falling blow, which begins when the feet touch the ground.</summary>
        public static string Slam(ItemId? weapon) => "Slam" + CarryOf(weapon);

        /// <summary>
        /// What each material is worked with. The survivor carries the three simple ones on its back and takes out the right
        /// one by itself: nobody fells a tree with a knife.
        /// </summary>
        public static ItemId? ToolFor(ItemId resource)
        {
            switch (resource)
            {
                case ItemId.Wood: return ItemId.Axe;
                case ItemId.Stone: return ItemId.Pickaxe;
                case ItemId.Scrap: return ItemId.Hammer;
                default: return null;
            }
        }

        /// <summary>One stroke of work on a tree, a rock, a wreck or a bush, with its own tool.</summary>
        public static string Work(ItemId resource)
        {
            if (resource == ItemId.Fiber || resource == ItemId.Food) return "Gather";
            return resource == ItemId.Wood ? "Chop" : "Mine";
        }

        /// <summary>The bow goes in the left hand.</summary>
        public static bool IsLeftHanded(ItemId weapon) => weapon == ItemId.Bow;
    }
}
