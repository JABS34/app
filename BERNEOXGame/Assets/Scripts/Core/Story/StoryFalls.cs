using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// Whoever falls again and again at the same point of the story stands a little more with each try, so that nobody is stuck
    /// for good. It is forgotten as soon as a new point is reached, and the game says so instead of hiding it.
    /// </summary>
    public sealed class StoryFalls
    {
        /// <summary>From here on it does not get any easier.</summary>
        public const int Most = 3;
        private const float Each = 0.15f;
        /// <summary>Whoever falls finds at least this much to eat in the backpack.</summary>
        public const int Rations = 5;

        private int chapter = -1, falls;

        public void Fell(int index)
        {
            if (index != chapter) falls = 0;
            chapter = index;
            falls = Math.Min(Most, falls + 1);
        }

        public void Forget() => falls = 0;

        public bool HasFallen(int index) => index == chapter && falls > 0;

        /// <summary>The same backpack with something to eat and the weapons mended: a point kept in a bad moment would never let go.</summary>
        public static ItemStack[] Restock(ItemStack[] pack)
        {
            var stacks = new List<ItemStack>(pack);
            int food = 0, first = -1;
            for (int i = 0; i < stacks.Count; i++)
            {
                ItemStack stack = stacks[i];
                if (stack.Item == ItemId.Food) { food += stack.Amount; if (first < 0) first = i; }
                ItemDefinition item = ItemCatalog.Get(stack.Item);
                if (!item.IsWeapon) continue;
                stack.Durability = Math.Max(stack.Durability, item.Weapon.Durability);
                stacks[i] = stack;
            }
            if (food >= Rations) return stacks.ToArray();
            var rations = new ItemStack { Item = ItemId.Food, Amount = Rations };
            if (first >= 0) { rations.Amount = Math.Min(ItemCatalog.Get(ItemId.Food).StackLimit, stacks[first].Amount + Rations - food); stacks[first] = rations; }
            else if (stacks.Count < SurvivalInventory.SlotCount) stacks.Add(rations);
            return stacks.ToArray();
        }

        /// <summary>Part of each blow that hurts in the next try of that chapter.</summary>
        public float DamageTaken(int index) => index == chapter ? 1f - Each * falls : 1f;
    }
}
