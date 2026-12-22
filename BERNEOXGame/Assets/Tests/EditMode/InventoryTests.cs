using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class InventoryTests
    {
        [Test]
        public void ResourcesStackUpToThirtyPerSlot()
        {
            var backpack = new SurvivalInventory();
            Assert.That(backpack.TryAdd(ItemId.Wood, 65), Is.True);
            Assert.That(backpack.GetSlot(0).Amount, Is.EqualTo(30));
            Assert.That(backpack.GetSlot(1).Amount, Is.EqualTo(30));
            Assert.That(backpack.GetSlot(2).Amount, Is.EqualTo(5));
            Assert.That(backpack.GetAmount(ItemId.Wood), Is.EqualTo(65));
        }

        [Test]
        public void FullBackpackRejectsWithoutChangingAnything()
        {
            var backpack = new SurvivalInventory();
            backpack.TryAdd(ItemId.Stone, 30 * 11);
            backpack.TryAdd(ItemId.Wood, 28);
            int notifications = 0;
            backpack.Changed += () => notifications++;

            Assert.That(backpack.TryAdd(ItemId.Fiber, 1), Is.False, "there is no free slot");
            Assert.That(backpack.TryAdd(ItemId.Wood, 3), Is.False, "only two fit in the open stack");
            Assert.That(backpack.GetAmount(ItemId.Wood), Is.EqualTo(28));
            Assert.That(notifications, Is.Zero);
            Assert.That(backpack.TryAdd(ItemId.Wood, 2), Is.True);
        }

        [Test]
        public void DroppingAndPickingUpAWeaponKeepsItsWear()
        {
            var backpack = new SurvivalInventory();
            backpack.TryAdd(ItemId.Knife, 1);
            backpack.WearWeapon(ItemId.Knife);
            int worn = backpack.GetSlot(0).Durability;

            ItemStack dropped = backpack.TakeSlot(0);
            Assert.That(backpack.GetSlot(0).IsEmpty, Is.True);
            Assert.That(backpack.TakeSlot(0).IsEmpty, Is.True, "an empty slot gives nothing");
            Assert.That(backpack.TryPutBack(dropped), Is.True);
            Assert.That(backpack.GetSlot(0).Durability, Is.EqualTo(worn));
        }

        [Test]
        public void EveryRecipeSpendsExactlyItsCostAndGivesItsProduct()
        {
            foreach (Recipe recipe in RecipeBook.All)
            {
                var backpack = new SurvivalInventory();
                foreach (ItemCost cost in recipe.Costs) backpack.TryAdd(cost.Item, cost.Amount + 1);
                Assert.That(backpack.TryCraft(recipe, true), Is.EqualTo(CraftResult.Crafted), recipe.Product.ToString());
                Assert.That(backpack.GetAmount(recipe.Product), Is.EqualTo(recipe.Amount));
                foreach (ItemCost cost in recipe.Costs)
                    Assert.That(backpack.GetAmount(cost.Item), Is.EqualTo(1), recipe.Product + " / " + cost.Item);
            }
        }

        [Test]
        public void MissingOneMaterialCraftsNothingAndSpendsNothing()
        {
            foreach (Recipe recipe in RecipeBook.All)
            {
                var backpack = new SurvivalInventory();
                for (int i = 0; i < recipe.Costs.Length; i++)
                {
                    int amount = recipe.Costs[i].Amount - (i == 0 ? 1 : 0);
                    if (amount > 0) backpack.TryAdd(recipe.Costs[i].Item, amount);
                }
                Assert.That(backpack.TryCraft(recipe, true), Is.EqualTo(CraftResult.MissingMaterials));
                Assert.That(backpack.GetAmount(recipe.Product), Is.Zero);
                for (int i = 1; i < recipe.Costs.Length; i++)
                    Assert.That(backpack.GetAmount(recipe.Costs[i].Item), Is.EqualTo(recipe.Costs[i].Amount));
            }
        }

        [Test]
        public void AdvancedRecipesNeedAWorkbenchAndBasicOnesDoNot()
        {
            var backpack = new SurvivalInventory();
            foreach (ItemId resource in ItemCatalog.Resources) backpack.TryAdd(resource, 30);
            Assert.That(backpack.TryCraft(RecipeBook.For(ItemId.Axe), false), Is.EqualTo(CraftResult.NeedsWorkbench));
            Assert.That(backpack.GetAmount(ItemId.Wood), Is.EqualTo(30));
            Assert.That(backpack.TryCraft(RecipeBook.For(ItemId.Bat), false), Is.EqualTo(CraftResult.Crafted));
        }

        [Test]
        public void CraftingWithAFullBackpackReturnsTheMaterials()
        {
            var backpack = new SurvivalInventory();
            backpack.TryAdd(ItemId.Scrap, 30 * 10);
            backpack.TryAdd(ItemId.Wood, 20);
            backpack.TryAdd(ItemId.Fiber, 20);
            Assert.That(backpack.TryCraft(RecipeBook.For(ItemId.Bat), true), Is.EqualTo(CraftResult.BackpackFull));
            Assert.That(backpack.GetAmount(ItemId.Wood), Is.EqualTo(20));
            Assert.That(backpack.GetAmount(ItemId.Fiber), Is.EqualTo(20));
        }

        [Test]
        public void CraftingMayUseTheSlotItsMaterialsLeaveFree()
        {
            var backpack = new SurvivalInventory();
            backpack.TryAdd(ItemId.Scrap, 30 * 10);
            backpack.TryAdd(ItemId.Wood, 6);
            backpack.TryAdd(ItemId.Fiber, 2);
            Assert.That(backpack.TryCraft(RecipeBook.For(ItemId.Bat), true), Is.EqualTo(CraftResult.Crafted));
        }

        [Test]
        public void WeaponsWearOutAndRepairForHalfTheCost()
        {
            var backpack = new SurvivalInventory();
            backpack.TryAdd(ItemId.Knife, 1);
            for (int i = 1; i <= 59; i++) Assert.That(backpack.WearWeapon(ItemId.Knife), Is.False);
            Assert.That(backpack.WearWeapon(ItemId.Knife), Is.True, "the sixtieth blow breaks it");
            Assert.That(backpack.HasUsableWeapon(ItemId.Knife), Is.False);
            Assert.That(backpack.WearWeapon(ItemId.Knife), Is.False);
            Assert.That(backpack.GetAmount(ItemId.Knife), Is.EqualTo(1), "a broken weapon stays in the backpack");

            Assert.That(backpack.TryRepairWeapon(ItemId.Knife, false), Is.EqualTo(CraftResult.MissingMaterials));
            backpack.TryAdd(ItemId.Stone, 1);
            backpack.TryAdd(ItemId.Wood, 1);
            backpack.TryAdd(ItemId.Fiber, 1);
            Assert.That(backpack.TryRepairWeapon(ItemId.Knife, false), Is.EqualTo(CraftResult.Crafted));
            Assert.That(backpack.GetWeaponCondition(ItemId.Knife), Is.EqualTo(1f));
            Assert.That(backpack.GetAmount(ItemId.Stone) + backpack.GetAmount(ItemId.Wood) + backpack.GetAmount(ItemId.Fiber), Is.Zero);
            Assert.That(backpack.TryRepairWeapon(ItemId.Knife, false), Is.EqualTo(CraftResult.NothingToRepair));
        }

        [Test]
        public void SpendingIsAllOrNothing()
        {
            var backpack = new SurvivalInventory();
            backpack.TryAdd(ItemId.Wood, 5);
            var costs = ShelterCatalog.Get(ShelterPieceType.Door).Costs;
            Assert.That(backpack.TrySpend(costs), Is.False);
            Assert.That(backpack.GetAmount(ItemId.Wood), Is.EqualTo(5));
            backpack.TryAdd(ItemId.Scrap, 1);
            Assert.That(backpack.TrySpend(costs), Is.True);
            Assert.That(backpack.GetAmount(ItemId.Wood), Is.Zero);
        }
    }
}
