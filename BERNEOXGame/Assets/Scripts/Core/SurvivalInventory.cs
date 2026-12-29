using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    public struct ItemStack
    {
        public ItemId Item;
        public int Amount;
        public int Durability;

        public bool IsEmpty => Amount <= 0;
    }

    /// <summary>
    /// Fixed-size backpack. Every operation either completes entirely or changes nothing,
    /// so a full backpack or a failed craft can never destroy items.
    /// </summary>
    public sealed class SurvivalInventory
    {
        public const int SlotCount = 12;

        private readonly ItemStack[] slots = new ItemStack[SlotCount];

        public event Action Changed;

        public ItemStack GetSlot(int index) =>
            index >= 0 && index < SlotCount ? slots[index] : default;

        public int GetAmount(ItemId item)
        {
            int total = 0;
            for (int i = 0; i < SlotCount; i++)
                if (!slots[i].IsEmpty && slots[i].Item == item) total += slots[i].Amount;
            return total;
        }

        public bool CanAdd(ItemId item, int amount)
        {
            if (amount <= 0) return false;
            int limit = ItemCatalog.Get(item).StackLimit;
            int room = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty) room += limit;
                else if (slots[i].Item == item) room += Math.Max(0, limit - slots[i].Amount);
            }
            return room >= amount;
        }

        public bool TryAdd(ItemId item, int amount)
        {
            if (!AddSilently(item, amount)) return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Returns something taken out before. A weapon keeps the wear it had.</summary>
        public bool TryPutBack(ItemStack stack)
        {
            if (stack.IsEmpty) return false;
            if (!ItemCatalog.IsWeapon(stack.Item)) return TryAdd(stack.Item, stack.Amount);
            for (int i = 0; i < SlotCount; i++)
            {
                if (!slots[i].IsEmpty) continue;
                slots[i] = stack;
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>Leaves only what is given, each thing in its slot.</summary>
        public void Fill(IReadOnlyList<ItemStack> stacks)
        {
            for (int i = 0; i < SlotCount; i++) slots[i] = i < stacks.Count ? stacks[i] : default;
            Changed?.Invoke();
        }

        /// <summary>That weapon is not as it was when it was new.</summary>
        public bool IsWorn(ItemId weapon)
        {
            int slot = FindBestWeaponSlot(weapon);
            return slot >= 0 && slots[slot].Durability < ItemCatalog.Get(weapon).Weapon.Durability;
        }

        /// <summary>Leaves the most worn copy of a weapon as new, without materials.</summary>
        public bool TryRestore(ItemId weapon)
        {
            int slot = FindBestWeaponSlot(weapon), whole = ItemCatalog.Get(weapon).Weapon?.Durability ?? 0;
            if (slot < 0 || slots[slot].Durability >= whole) return false;
            slots[slot].Durability = whole;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Empties a slot and hands over what it held.</summary>
        public ItemStack TakeSlot(int index)
        {
            ItemStack taken = GetSlot(index);
            if (taken.IsEmpty) return taken;
            slots[index] = default;
            Changed?.Invoke();
            return taken;
        }

        public bool Has(IReadOnlyList<ItemCost> costs)
        {
            for (int i = 0; i < costs.Count; i++)
                if (GetAmount(costs[i].Item) < costs[i].Amount) return false;
            return true;
        }

        public bool TrySpend(IReadOnlyList<ItemCost> costs)
        {
            if (!Has(costs)) return false;
            SpendSilently(costs);
            Changed?.Invoke();
            return true;
        }

        public bool TrySpend(ItemId item, int amount)
        {
            if (amount <= 0 || GetAmount(item) < amount) return false;
            RemoveSilently(item, amount);
            Changed?.Invoke();
            return true;
        }

        public CraftResult CanCraft(Recipe recipe, bool nearWorkbench)
        {
            if (recipe.NeedsWorkbench && !nearWorkbench) return CraftResult.NeedsWorkbench;
            return Has(recipe.Costs) ? CraftResult.Crafted : CraftResult.MissingMaterials;
        }

        public CraftResult TryCraft(Recipe recipe, bool nearWorkbench)
        {
            CraftResult check = CanCraft(recipe, nearWorkbench);
            if (check != CraftResult.Crafted) return check;

            // Spending first may free the very slot the product needs.
            ItemStack[] before = (ItemStack[])slots.Clone();
            SpendSilently(recipe.Costs);
            if (!AddSilently(recipe.Product, recipe.Amount))
            {
                Array.Copy(before, slots, SlotCount);
                return CraftResult.BackpackFull;
            }
            Changed?.Invoke();
            return CraftResult.Crafted;
        }

        /// <summary>Finds the copy of a weapon with the most durability left, or -1.</summary>
        public int FindBestWeaponSlot(ItemId weapon)
        {
            int best = -1;
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty || slots[i].Item != weapon) continue;
                if (best < 0 || slots[i].Durability > slots[best].Durability) best = i;
            }
            return best;
        }

        public bool HasUsableWeapon(ItemId weapon)
        {
            int slot = FindBestWeaponSlot(weapon);
            return slot >= 0 && slots[slot].Durability > 0;
        }

        /// <summary>Durability left, from 0 to 1, of the best copy of a weapon.</summary>
        public float GetWeaponCondition(ItemId weapon)
        {
            int slot = FindBestWeaponSlot(weapon);
            if (slot < 0) return 0f;
            int maximum = ItemCatalog.Get(weapon).Weapon.Durability;
            return maximum > 0 ? (float)slots[slot].Durability / maximum : 0f;
        }

        /// <summary>Consumes one point of durability. Returns true when this blow broke the weapon.</summary>
        public bool WearWeapon(ItemId weapon)
        {
            int slot = FindBestWeaponSlot(weapon);
            if (slot < 0 || slots[slot].Durability <= 0) return false;
            slots[slot].Durability--;
            Changed?.Invoke();
            return slots[slot].Durability == 0;
        }

        /// <summary>Restores the most worn copy of a weapon for half of its crafting cost.</summary>
        public CraftResult TryRepairWeapon(ItemId weapon, bool nearWorkbench)
        {
            Recipe recipe = RecipeBook.For(weapon);
            int maximum = ItemCatalog.Get(weapon).Weapon.Durability;
            int worst = -1;
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].IsEmpty || slots[i].Item != weapon || slots[i].Durability >= maximum) continue;
                if (worst < 0 || slots[i].Durability < slots[worst].Durability) worst = i;
            }
            if (worst < 0) return CraftResult.NothingToRepair;
            if (recipe.NeedsWorkbench && !nearWorkbench) return CraftResult.NeedsWorkbench;
            ItemCost[] costs = recipe.RepairCosts();
            if (!Has(costs)) return CraftResult.MissingMaterials;
            SpendSilently(costs);
            slots[worst].Durability = maximum;
            Changed?.Invoke();
            return CraftResult.Crafted;
        }

        private bool AddSilently(ItemId item, int amount)
        {
            if (!CanAdd(item, amount)) return false;
            ItemDefinition definition = ItemCatalog.Get(item);
            int remaining = amount;
            for (int i = 0; i < SlotCount && remaining > 0; i++)
            {
                if (slots[i].IsEmpty || slots[i].Item != item) continue;
                int moved = Math.Min(remaining, definition.StackLimit - slots[i].Amount);
                if (moved <= 0) continue;
                slots[i].Amount += moved;
                remaining -= moved;
            }
            for (int i = 0; i < SlotCount && remaining > 0; i++)
            {
                if (!slots[i].IsEmpty) continue;
                int moved = Math.Min(remaining, definition.StackLimit);
                slots[i] = new ItemStack
                {
                    Item = item,
                    Amount = moved,
                    Durability = definition.IsWeapon ? definition.Weapon.Durability : 0
                };
                remaining -= moved;
            }
            return remaining == 0;
        }

        private void SpendSilently(IReadOnlyList<ItemCost> costs)
        {
            for (int i = 0; i < costs.Count; i++) RemoveSilently(costs[i].Item, costs[i].Amount);
        }

        private void RemoveSilently(ItemId item, int amount)
        {
            // Take from the last stacks first so the order the player sees stays stable.
            for (int i = SlotCount - 1; i >= 0 && amount > 0; i--)
            {
                if (slots[i].IsEmpty || slots[i].Item != item) continue;
                int removed = Math.Min(amount, slots[i].Amount);
                slots[i].Amount -= removed;
                amount -= removed;
                if (slots[i].Amount <= 0) slots[i] = default;
            }
        }
    }
}
