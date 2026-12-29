using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// Every item that can occupy a backpack slot. Values are serialized in scenes:
    /// append new entries at the end and never renumber the existing ones.
    /// </summary>
    public enum ItemId
    {
        Wood = 0,
        Stone = 1,
        Fiber = 2,
        Scrap = 3,
        Food = 4,
        Knife = 5,
        Bat = 6,
        Axe = 7,
        Hammer = 8,
        Bow = 9,
        Arrow = 10,
        Pickaxe = 11
    }

    /// <summary>Combat numbers for a weapon. All figures are provisional (master document 4.5).</summary>
    public sealed class WeaponStats
    {
        public readonly float Damage;
        public readonly float Reach;
        public readonly float Cooldown;
        public readonly int Durability;
        public readonly bool IsRanged;
        /// <summary>Seconds from the start of a blow until it lands. A heavy tool has to be raised first.</summary>
        public readonly float WindUp;

        public WeaponStats(float damage, float reach, float cooldown, int durability, float windUp, bool isRanged = false)
        {
            WindUp = windUp;
            Damage = damage;
            Reach = reach;
            Cooldown = cooldown;
            Durability = durability;
            IsRanged = isRanged;
        }
    }

    public sealed class ItemDefinition
    {
        public readonly ItemId Id;
        public readonly string Name;
        public readonly int StackLimit;
        public readonly WeaponStats Weapon;

        public ItemDefinition(ItemId id, string name, int stackLimit, WeaponStats weapon = null)
        {
            Id = id;
            Name = name;
            StackLimit = stackLimit;
            Weapon = weapon;
        }

        public bool IsWeapon => Weapon != null;
    }

    /// <summary>Single source of truth for item names, stack sizes and weapon values.</summary>
    public static class ItemCatalog
    {
        public const int ResourceStackLimit = 30;

        /// <summary>Used when no usable weapon is equipped, so a broken weapon never leaves the player helpless.</summary>
        public static readonly WeaponStats Unarmed = new WeaponStats(5f, 0.9f, 0.5f, 0, 0.12f);

        private static readonly Dictionary<ItemId, ItemDefinition> Definitions = new Dictionary<ItemId, ItemDefinition>
        {
            { ItemId.Wood, new ItemDefinition(ItemId.Wood, "Madera", ResourceStackLimit) },
            { ItemId.Stone, new ItemDefinition(ItemId.Stone, "Piedra", ResourceStackLimit) },
            { ItemId.Fiber, new ItemDefinition(ItemId.Fiber, "Fibra", ResourceStackLimit) },
            { ItemId.Scrap, new ItemDefinition(ItemId.Scrap, "Chatarra", ResourceStackLimit) },
            { ItemId.Food, new ItemDefinition(ItemId.Food, "Comida", ResourceStackLimit) },
            { ItemId.Knife, new ItemDefinition(ItemId.Knife, "Cuchillo", 1, new WeaponStats(10f, 1.0f, 0.4f, 60, 0.12f)) },
            { ItemId.Bat, new ItemDefinition(ItemId.Bat, "Bate", 1, new WeaponStats(18f, 1.4f, 0.7f, 80, 0.17f)) },
            { ItemId.Axe, new ItemDefinition(ItemId.Axe, "Hacha", 1, new WeaponStats(28f, 1.3f, 1.0f, 70, 0.21f)) },
            { ItemId.Hammer, new ItemDefinition(ItemId.Hammer, "Martillo", 1, new WeaponStats(35f, 1.2f, 1.4f, 60, 0.28f)) },
            { ItemId.Pickaxe, new ItemDefinition(ItemId.Pickaxe, "Pico", 1, new WeaponStats(30f, 1.3f, 1.2f, 70, 0.25f)) },
            { ItemId.Bow, new ItemDefinition(ItemId.Bow, "Arco", 1, new WeaponStats(22f, 12f, 1.2f, 50, 0.16f, true)) },
            { ItemId.Arrow, new ItemDefinition(ItemId.Arrow, "Flechas", ResourceStackLimit) }
        };

        public static readonly ItemId[] Resources =
            { ItemId.Wood, ItemId.Stone, ItemId.Fiber, ItemId.Scrap, ItemId.Food };

        public static ItemDefinition Get(ItemId id)
        {
            if (Definitions.TryGetValue(id, out ItemDefinition definition)) return definition;
            throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown item");
        }

        public static bool IsWeapon(ItemId id) => Get(id).IsWeapon;
    }

    public readonly struct ItemCost
    {
        public readonly ItemId Item;
        public readonly int Amount;

        public ItemCost(ItemId item, int amount)
        {
            Item = item;
            Amount = amount;
        }
    }
}
