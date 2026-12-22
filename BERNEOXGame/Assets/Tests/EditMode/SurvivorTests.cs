using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class SurvivorTests
    {
        [Test]
        public void FoodHealsTwentyWithoutPassingTheMaximum()
        {
            var vitals = new SurvivorVitals();
            Assert.That(vitals.Heal(SurvivorVitals.FoodHealing), Is.False, "a healthy player does not waste food");
            vitals.TakeDamage(50f);
            vitals.Heal(SurvivorVitals.FoodHealing);
            Assert.That(vitals.Health, Is.EqualTo(70f));
            vitals.Heal(SurvivorVitals.FoodHealing);
            vitals.Heal(SurvivorVitals.FoodHealing);
            Assert.That(vitals.Health, Is.EqualTo(100f));
        }

        [Test]
        public void HitsWithinHalfASecondAreIgnored()
        {
            var vitals = new SurvivorVitals();
            Assert.That(vitals.TakeDamage(20f), Is.True);
            Assert.That(vitals.TakeDamage(20f), Is.False);
            vitals.Tick(0.4f, 0f);
            Assert.That(vitals.TakeDamage(20f), Is.False);
            vitals.Tick(0.11f, 0f);
            Assert.That(vitals.TakeDamage(20f), Is.True);
            Assert.That(vitals.Health, Is.EqualTo(60f));
        }

        [Test]
        public void ARoofHealsOnePointEveryFiveSeconds()
        {
            var vitals = new SurvivorVitals();
            vitals.TakeDamage(10f);
            for (int i = 0; i < 100; i++) vitals.Tick(0.1f, 0f);
            Assert.That(vitals.Health, Is.EqualTo(90f));
            for (int i = 0; i < 155; i++) vitals.Tick(0.1f, SurvivorVitals.ShelterHealingInterval);
            Assert.That(vitals.Health, Is.EqualTo(93f));
        }

        [Test]
        public void ADefeatedPlayerCannotHeal()
        {
            var vitals = new SurvivorVitals();
            vitals.TakeDamage(500f);
            Assert.That(vitals.IsAlive, Is.False);
            Assert.That(vitals.Health, Is.Zero);
            Assert.That(vitals.Heal(20f), Is.False);
        }

        [Test]
        public void AWalkerFallsAfterThreeKnifeBlows()
        {
            float health = ZombieStats.For(ZombieKind.Walker).Health;
            float knife = ItemCatalog.Get(ItemId.Knife).Weapon.Damage;
            Assert.That(health - 2 * knife, Is.GreaterThan(0f));
            Assert.That(health - 3 * knife, Is.LessThanOrEqualTo(0f));
        }

        [Test]
        public void ScoreFollowsThePublishedFormula()
        {
            var run = new RunResult { round = 3, hordesCleared = 2, zombiesDefeated = 12, secondsSurvived = 400 };
            Assert.That(run.Score, Is.EqualTo(120 + 200 + 400));
            Assert.That(new RunResult { round = 0, secondsSurvived = 30 }.Score, Is.EqualTo(30));
        }

        [Test]
        public void LeavingBetweenHordesCountsTheLastOne()
        {
            var records = new RunRecords();
            records.Register(new RunResult { round = 3, hordesCleared = 3 });
            Assert.That(records.bestScore, Is.EqualTo(300));
            Assert.That(LocalAchievements.All[1].IsComplete(records), Is.True);
        }

        [Test]
        public void RecordsChangeOnlyWhenBeaten()
        {
            var records = new RunRecords();
            Assert.That(records.Register(new RunResult { round = 2, hordesCleared = 1, zombiesDefeated = 8, secondsSurvived = 300 }),
                Is.EqualTo(RecordKind.None), "the first run sets the baseline");
            Assert.That(records.bestSeconds, Is.EqualTo(300));
            Assert.That(records.Register(new RunResult { round = 2, hordesCleared = 1, zombiesDefeated = 8, secondsSurvived = 300 }),
                Is.EqualTo(RecordKind.None), "a tie is not a record");
            RecordKind beaten = records.Register(new RunResult { round = 3, hordesCleared = 2, zombiesDefeated = 2, secondsSurvived = 200 });
            Assert.That(beaten, Is.EqualTo(RecordKind.Round));
            Assert.That(records.bestZombies, Is.EqualTo(8));
            Assert.That(records.runsPlayed, Is.EqualTo(3));
            Assert.That(records.totalZombies, Is.EqualTo(18));
        }

        [Test]
        public void NothingHurtsWhileRolling()
        {
            var vitals = new SurvivorVitals();
            vitals.Protect(0.4f);
            Assert.That(vitals.TakeDamage(30f), Is.False);
            Assert.That(vitals.Health, Is.EqualTo(vitals.MaximumHealth));
            vitals.Tick(0.5f, SurvivorVitals.ShelterHealingInterval);
            Assert.That(vitals.TakeDamage(30f), Is.True);
        }

        [Test]
        public void TheGuideLeadsFromGatheringToTheFirstWeapon()
        {
            var backpack = new SurvivalInventory();
            var cycle = new HordeCycle(60f, 180f);
            Assert.That(SurvivalGuide.Next(backpack, cycle, 0, false).Title, Does.StartWith("Reúne madera"));
            backpack.TryAdd(ItemId.Wood, 6);
            Assert.That(SurvivalGuide.Next(backpack, cycle, 0, false).Title, Does.StartWith("Reúne fibra"));
            backpack.TryAdd(ItemId.Fiber, 2);
            Assert.That(SurvivalGuide.Next(backpack, cycle, 0, false).Title, Is.EqualTo("Fabrica un bate"));
            backpack.TryCraft(RecipeBook.For(ItemId.Bat), false);
            Assert.That(SurvivalGuide.Next(backpack, cycle, 0, false).Title, Is.EqualTo("Levanta un refugio"));
            cycle.SkipPreparation();
            Assert.That(SurvivalGuide.Next(backpack, cycle, 1, false).Title, Is.EqualTo("Defiéndete de la horda"));
        }

        [Test]
        public void AchievementsFollowTheRecordsAndNeverPassTheirTarget()
        {
            var records = new RunRecords();
            foreach (LocalAchievement goal in LocalAchievements.All)
                Assert.That(goal.Progress(records), Is.EqualTo(0), goal.Title);

            records.Register(new RunResult { round = 4, hordesCleared = 3, zombiesDefeated = 250, secondsSurvived = 1000, resourcesGathered = 120 });

            Assert.That(LocalAchievements.All[0].IsComplete(records), Is.True);
            Assert.That(LocalAchievements.All[1].IsComplete(records), Is.True, "three hordes cleared before falling in the fourth");
            Assert.That(LocalAchievements.All[3].Progress(records), Is.EqualTo(120));
            Assert.That(LocalAchievements.All[4].Progress(records), Is.EqualTo(100));
        }
    }
}
