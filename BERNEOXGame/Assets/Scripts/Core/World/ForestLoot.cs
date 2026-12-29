using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>What kind of things a structure hides.</summary>
    public enum LootKind { Home, Farm, Shop, Travel, Lookout, Garden, Mine, Lake, Lost, Clinic, Garage }

    /// <summary>
    /// What is found when a structure is searched. Each place can be searched once per round, and
    /// three of them keep a weapon for whoever gets there first.
    /// </summary>
    public static class ForestLoot
    {
        private static readonly Dictionary<LootKind, ItemCost[]> Common = new Dictionary<LootKind, ItemCost[]>
        {
            { LootKind.Home, new[] { new ItemCost(ItemId.Food, 2), new ItemCost(ItemId.Fiber, 3), new ItemCost(ItemId.Scrap, 3) } },
            { LootKind.Farm, new[] { new ItemCost(ItemId.Wood, 6), new ItemCost(ItemId.Fiber, 4), new ItemCost(ItemId.Food, 1) } },
            { LootKind.Shop, new[] { new ItemCost(ItemId.Food, 3), new ItemCost(ItemId.Scrap, 5) } },
            { LootKind.Travel, new[] { new ItemCost(ItemId.Scrap, 4), new ItemCost(ItemId.Food, 1), new ItemCost(ItemId.Fiber, 3) } },
            { LootKind.Lookout, new[] { new ItemCost(ItemId.Arrow, 6), new ItemCost(ItemId.Wood, 4) } },
            { LootKind.Garden, new[] { new ItemCost(ItemId.Food, 2), new ItemCost(ItemId.Fiber, 6) } },
            { LootKind.Mine, new[] { new ItemCost(ItemId.Stone, 7), new ItemCost(ItemId.Scrap, 5) } },
            { LootKind.Lake, new[] { new ItemCost(ItemId.Food, 2), new ItemCost(ItemId.Fiber, 4) } },
            { LootKind.Clinic, new[] { new ItemCost(ItemId.Fiber, 5), new ItemCost(ItemId.Food, 3), new ItemCost(ItemId.Scrap, 3) } },
            { LootKind.Garage, new[] { new ItemCost(ItemId.Scrap, 7), new ItemCost(ItemId.Wood, 4), new ItemCost(ItemId.Scrap, 5) } },
            { LootKind.Lost, new[] { new ItemCost(ItemId.Stone, 5), new ItemCost(ItemId.Fiber, 3), new ItemCost(ItemId.Arrow, 3) } }
        };

        /// <summary>The weapon that a kind of place keeps, only for the first search of the run.</summary>
        public static ItemId? FirstFind(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Farm: return ItemId.Axe;
                case LootKind.Lookout: return ItemId.Bow;
                case LootKind.Mine: return ItemId.Pickaxe;
                default: return null;
            }
        }

        /// <summary>One thing out of the usual ones, a little more or less of it each time.</summary>
        /// <param name="roll">A number from 0 up to, but not including, 1.</param>
        /// <param name="round">Horde number. Later rounds find a little more.</param>
        public static ItemCost Find(LootKind kind, double roll, int round)
        {
            ItemCost[] options = Common[kind];
            double scaled = Math.Max(0.0, Math.Min(0.999999, roll)) * options.Length;
            ItemCost found = options[(int)scaled];
            double part = scaled - (int)scaled;
            int extra = (int)Math.Round((part - 0.5) * found.Amount * 0.6) + Math.Min(3, Math.Max(0, round) / 3);
            return new ItemCost(found.Item, Math.Max(1, found.Amount + extra));
        }
    }
}
