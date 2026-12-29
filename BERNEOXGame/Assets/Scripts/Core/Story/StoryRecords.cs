using System;
using System.Collections.Generic;
using Berneox.Device;

namespace Berneox.Survival
{
    [Serializable]
    public struct PackSlot
    {
        public int item, amount, durability;
    }

    /// <summary>How far the story has gone on this device, and the last point that was kept, with the backpack of that moment.</summary>
    [Serializable]
    public sealed class StoryRecords : ISaved
    {
        /// <summary>Chapters finished, one after another.</summary>
        public int done;
        /// <summary>Where whoever goes on begins: the chapter, counting from zero, and the goal.</summary>
        public int chapter, goal;
        public List<PackSlot> pack = new List<PackSlot>();
        /// <summary>What the lantern had taught by then. See <see cref="BoonSet.Written"/>.</summary>
        public List<int> boons = new List<int>();

        public bool IsOver => done >= StoryBook.Count;
        /// <summary>Something has been kept, so there is a point to go on from.</summary>
        public bool HasBegun => done > 0 || goal > 0;
        /// <summary>The chapter that comes next, or the last one when the story is over.</summary>
        public int Next => Math.Min(chapter, StoryBook.Count - 1);

        public bool IsOpen(int index) => index >= 0 && index < StoryBook.Count && index <= done;

        /// <summary>Whether that person has already come to live in the community.</summary>
        public bool Knows(PersonId who) => done >= (who == PersonId.Salas ? 5 : 4);

        /// <summary>Keeps a point in the middle of a chapter.</summary>
        public void Keep(int index, int reached, SurvivalInventory backpack, BoonSet learned)
        {
            chapter = index;
            goal = reached;
            pack = Pack(backpack);
            boons = learned.Written();
        }

        /// <summary>A chapter is over, and the next one begins with what is in the backpack.</summary>
        /// <returns>True the first time.</returns>
        public bool Finish(int index, SurvivalInventory backpack, BoonSet learned)
        {
            bool first = index >= done;
            done = Math.Max(done, index + 1);
            Keep(index + 1, 0, backpack, learned);
            return first;
        }

        public void Check()
        {
            done = Saved.Count(done, StoryBook.Count);
            chapter = IsOver ? done : Saved.Count(chapter, done);
            // A point that no chapter keeps is forgotten: it begins again.
            if (chapter >= StoryBook.Count || goal < 0 || goal >= StoryBook.Chapters[chapter].Goals.Length || goal > 0 && !StoryBook.Chapters[chapter].Goals[goal - 1].IsKept) goal = 0;
            List<PackSlot> kept = new List<PackSlot>();
            foreach (PackSlot slot in pack ?? new List<PackSlot>())
            {
                if (kept.Count == SurvivalInventory.SlotCount || !Enum.IsDefined(typeof(ItemId), slot.item) || slot.amount <= 0) continue;
                ItemDefinition item = ItemCatalog.Get((ItemId)slot.item);
                kept.Add(new PackSlot { item = slot.item, amount = Math.Min(slot.amount, item.StackLimit), durability = item.IsWeapon ? Saved.Count(slot.durability, item.Weapon.Durability) : 0 });
            }
            pack = kept;
            boons = boons ?? new List<int>();
            if (boons.Count > BoonCatalog.Count) boons.RemoveRange(BoonCatalog.Count, boons.Count - BoonCatalog.Count);
        }

        public ItemStack[] Stacks()
        {
            var stacks = new ItemStack[pack.Count];
            for (int i = 0; i < stacks.Length; i++) stacks[i] = new ItemStack { Item = (ItemId)pack[i].item, Amount = pack[i].amount, Durability = pack[i].durability };
            return stacks;
        }

        public static List<PackSlot> Pack(SurvivalInventory backpack)
        {
            var slots = new List<PackSlot>();
            for (int i = 0; i < SurvivalInventory.SlotCount; i++)
            {
                ItemStack stack = backpack.GetSlot(i);
                if (!stack.IsEmpty) slots.Add(new PackSlot { item = (int)stack.Item, amount = stack.Amount, durability = stack.Durability });
            }
            return slots;
        }
    }
}
