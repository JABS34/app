using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>A crafting formula. Advanced formulas can only be made next to a workbench.</summary>
    public sealed class Recipe
    {
        public readonly ItemId Product;
        public readonly int Amount;
        public readonly bool NeedsWorkbench;
        public readonly ItemCost[] Costs;

        public Recipe(ItemId product, int amount, bool needsWorkbench, params ItemCost[] costs)
        {
            Product = product;
            Amount = amount;
            NeedsWorkbench = needsWorkbench;
            Costs = costs;
        }

        /// <summary>Repairing costs half of every material, rounded up.</summary>
        public ItemCost[] RepairCosts()
        {
            ItemCost[] half = new ItemCost[Costs.Length];
            for (int i = 0; i < Costs.Length; i++)
                half[i] = new ItemCost(Costs[i].Item, (Costs[i].Amount + 1) / 2);
            return half;
        }
    }

    /// <summary>Crafting table 4.7 of the master document. Costs are provisional.</summary>
    public static class RecipeBook
    {
        public static readonly IReadOnlyList<Recipe> All = new[]
        {
            new Recipe(ItemId.Knife, 1, false, Cost(ItemId.Stone, 2), Cost(ItemId.Wood, 1), Cost(ItemId.Fiber, 1)),
            new Recipe(ItemId.Bat, 1, false, Cost(ItemId.Wood, 6), Cost(ItemId.Fiber, 2)),
            new Recipe(ItemId.Arrow, 5, false, Cost(ItemId.Wood, 1), Cost(ItemId.Stone, 1)),
            new Recipe(ItemId.Axe, 1, true, Cost(ItemId.Wood, 4), Cost(ItemId.Stone, 3), Cost(ItemId.Fiber, 2)),
            new Recipe(ItemId.Pickaxe, 1, true, Cost(ItemId.Wood, 4), Cost(ItemId.Stone, 4), Cost(ItemId.Fiber, 2)),
            new Recipe(ItemId.Hammer, 1, true, Cost(ItemId.Wood, 3), Cost(ItemId.Stone, 4), Cost(ItemId.Scrap, 2)),
            new Recipe(ItemId.Bow, 1, true, Cost(ItemId.Wood, 5), Cost(ItemId.Fiber, 4))
        };

        public static Recipe For(ItemId product)
        {
            foreach (Recipe recipe in All)
                if (recipe.Product == product) return recipe;
            throw new ArgumentOutOfRangeException(nameof(product), product, "No recipe for this item");
        }

        private static ItemCost Cost(ItemId item, int amount) => new ItemCost(item, amount);
    }

    public enum CraftResult
    {
        Crafted,
        MissingMaterials,
        NeedsWorkbench,
        BackpackFull,
        NothingToRepair
    }
}
