using System.Collections.Generic;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class MovesTests
    {
        private static readonly ItemId?[] Hands = { null, ItemId.Knife, ItemId.Bat, ItemId.Axe, ItemId.Hammer, ItemId.Bow };

        [Test]
        public void EveryWeaponStrikesInItsOwnWay()
        {
            var seen = new HashSet<string>();
            foreach (ItemId? weapon in Hands)
                for (int step = 1; step <= (weapon == ItemId.Bow ? 1 : StrikeCombo.Length); step++)
                    Assert.That(seen.Add(SurvivorMoves.Blow(weapon, step)), Is.True, weapon + " " + step);
            Assert.That(seen.Count, Is.EqualTo(16));
        }

        [Test]
        public void ABlowLandsBeforeTheNextOneAndHeavyToolsTakeLonger()
        {
            foreach (ItemId? weapon in Hands)
            {
                WeaponStats stats = weapon.HasValue ? ItemCatalog.Get(weapon.Value).Weapon : ItemCatalog.Unarmed;
                Assert.That(stats.WindUp, Is.InRange(0.1f, stats.Cooldown * 0.5f), weapon.ToString());
            }
            Assert.That(ItemCatalog.Get(ItemId.Hammer).Weapon.WindUp, Is.GreaterThan(ItemCatalog.Get(ItemId.Axe).Weapon.WindUp));
            Assert.That(ItemCatalog.Get(ItemId.Axe).Weapon.WindUp, Is.GreaterThan(ItemCatalog.Get(ItemId.Knife).Weapon.WindUp));
        }

        [Test]
        public void TheStepFollowsTheSpeedSoThatTheBootsDoNotSlide()
        {
            // From an easy walk to the fastest run of the survivor, 4.5 m/s by 1.55.
            for (float speed = 0.9f; speed <= 7f; speed += 0.1f)
            {
                string step = SurvivorMoves.Step(speed, null, out float rate);
                Assert.That(rate, Is.InRange(0.55f, 1.75f), step + " at " + speed);
            }
            Assert.That(SurvivorMoves.Step(1.5f, null, out _), Is.EqualTo("Walk"));
            Assert.That(SurvivorMoves.Step(4.5f, ItemId.Axe, out _), Is.EqualTo("Jog_Heavy"));
            Assert.That(SurvivorMoves.Step(6.9f, ItemId.Bow, out _), Is.EqualTo("Run_Bow"));
        }

        [Test]
        public void TheRightToolWorksWithItsOwnMovement()
        {
            Assert.That(SurvivorMoves.Work(ItemId.Wood), Is.EqualTo("Chop"));
            Assert.That(SurvivorMoves.Work(ItemId.Stone), Is.EqualTo("Mine"));
            Assert.That(SurvivorMoves.Work(ItemId.Scrap), Is.EqualTo("Mine"));
            Assert.That(SurvivorMoves.Work(ItemId.Fiber), Is.EqualTo("Gather"));
        }

        [Test]
        public void ATreeIsFelledWithAnAxeAndARockIsBrokenWithAPick()
        {
            Assert.That(SurvivorMoves.ToolFor(ItemId.Wood), Is.EqualTo(ItemId.Axe));
            Assert.That(SurvivorMoves.ToolFor(ItemId.Stone), Is.EqualTo(ItemId.Pickaxe));
            Assert.That(SurvivorMoves.ToolFor(ItemId.Scrap), Is.EqualTo(ItemId.Hammer));
            Assert.That(SurvivorMoves.ToolFor(ItemId.Food), Is.Null);
            foreach (ItemId resource in ItemCatalog.Resources)
                if (SurvivorMoves.ToolFor(resource) is ItemId tool) Assert.That(HandLayout.NeedsBoth(HandMoves.GripOf(tool)), Is.True, tool.ToString());
        }
    }
}
