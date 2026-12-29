using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;
using Berneox.Survival;
using NUnit.Framework;

/// <summary>The story: that every chapter can be finished, that nobody is lost on the way and that what is kept can be trusted.</summary>
public sealed class StoryTests
{
    private static bool Exists(Zone zone, string place) => zone.Find(place) != null || zone.Points.ContainsKey(place);

    [Test]
    public void EverybodyHasAHomeInTheCommunity()
    {
        Zone country = Zone.Of(ZoneId.Countryside);
        Assert.That(StoryBook.Homes.Select(h => h.Who), Is.EquivalentTo(Enum.GetValues(typeof(PersonId)).Cast<PersonId>()));
        foreach (StoryRole home in StoryBook.Homes) Assert.That(Exists(country, home.Place), home.Who.ToString());
    }

    [Test]
    public void TheCalmOnesNoticeWhoeverRuns()
    {
        Assert.That(Calm.Notices(8f, true, true, 1f));
        Assert.That(Calm.Notices(8f, true, true, Calm.Quiet), Is.False, "standing still");
        Assert.That(Calm.Notices(8f, true, false, 1f), Is.False, "from behind");
        Assert.That(Calm.Notices(12f, true, true, Calm.Loud));
        Assert.That(Calm.Notices(5f, false, true, 1f), Is.False, "through a wall");
        Assert.That(Calm.Notices(5f, false, true, Calm.Loud), "running is heard");
        for (double chance = 0.0; chance < 1.0; chance += 0.05) Assert.That(Calm.Wanderer(1, chance), Is.EqualTo(ZombieKind.Walker).Or.EqualTo(ZombieKind.Crawler));
        Assert.That(Calm.Wanderer(5, 0.01), Is.EqualTo(ZombieKind.Screamer));
    }

    [Test]
    public void EverythingThatIsUsedHasAName()
    {
        foreach (StoryChapter chapter in StoryBook.Chapters)
            foreach (StoryGoal goal in chapter.Goals)
                if (goal.Kind == GoalKind.Use) Assert.That(Favours.NameOf(goal.Mark), Is.Not.Empty, goal.Mark);
        foreach (string mark in new[] { "use_bed", "use_stove", "use_medicine", "use_saw", "use_bench" }) Assert.That(Favours.NameOf(mark), Is.Not.Empty, mark);
    }

    [Test]
    public void EveryGoalPointsToSomethingThatExists()
    {
        Assert.That(StoryBook.Count, Is.EqualTo(6));
        for (int c = 0; c < StoryBook.Count; c++)
        {
            StoryChapter chapter = StoryBook.Chapters[c];
            Zone zone = Zone.Of(chapter.Zone);
            Assert.That(chapter.Number, Is.EqualTo(c + 1));
            Assert.That(chapter.Start == null || Exists(zone, chapter.Start), chapter.Title);
            Assert.That(chapter.Opening, Is.Not.Empty);
            foreach (StoryGoal goal in chapter.Goals)
            {
                string where = chapter.Title + ": " + goal.Title;
                Assert.That(goal.Place == null || Exists(zone, goal.Place), where);
                Assert.That(goal.Place != null || goal.Kind == GoalKind.Gather || goal.Kind == GoalKind.Build || goal.Kind == GoalKind.Rescue || goal.Kind == GoalKind.Samples, where);
                Assert.That(goal.Kind != GoalKind.Use || !string.IsNullOrEmpty(goal.Mark), where);
                Assert.That(goal.Kind != GoalKind.Talk && goal.Kind != GoalKind.Rescue || goal.People.Length > 0, where);
                foreach (Guests guests in goal.Guests) Assert.That(zone.Find(guests.Place), Is.Not.Null, where + ", " + guests.Place);
            }
            for (int i = 0; i < chapter.Goals.Length; i++) Assert.That(chapter.StartAt(i) == null ? chapter.Start == null : Exists(zone, chapter.StartAt(i)), chapter.Title + ", from goal " + i);
            foreach (StoryRole role in chapter.Roles) Assert.That(role.Follows || Exists(zone, role.Place), chapter.Title + ": " + role.Who);
        }
    }

    [Test]
    public void WhoeverHasToSpeakIsThere()
    {
        foreach (StoryChapter chapter in StoryBook.Chapters)
            for (int i = 0; i < chapter.Goals.Length; i++)
            {
                StoryRole[] roles = chapter.RolesAt(i).ToArray();
                Assert.That(roles.Select(r => r.Who).Distinct().Count(), Is.EqualTo(roles.Length), chapter.Title + ": nobody is in two places at once in goal " + i);
                foreach (PersonId who in chapter.Goals[i].People)
                {
                    StoryRole role = roles.FirstOrDefault(r => r.Who == who);
                    Assert.That(role, Is.Not.Null, chapter.Title + ": " + who);
                    Assert.That(role.Follows, Is.False, "whoever is looked for is waiting somewhere");
                    if (chapter.Goals[i].Kind == GoalKind.Talk) Assert.That(role.Place, Is.EqualTo(chapter.Goals[i].Place));
                }
            }
    }

    [Test]
    public void EveryTextFitsAndIsClean()
    {
        foreach (StoryChapter chapter in StoryBook.Chapters)
        {
            Assert.That(chapter.Title.Length, Is.LessThanOrEqualTo(20), chapter.Title);
            Assert.That(chapter.Summary.Length, Is.LessThanOrEqualTo(64), chapter.Summary);
            foreach (StoryGoal goal in chapter.Goals)
            {
                Assert.That(goal.Title.Length, Is.LessThanOrEqualTo(30), goal.Title);
                Assert.That(goal.Detail.Length, Is.LessThanOrEqualTo(58), goal.Detail);
                Assert.That(goal.Verb.Length, Is.LessThanOrEqualTo(9), goal.Verb);
                foreach (StoryLine line in goal.Said.Concat(chapter.Opening))
                {
                    Assert.That(line.Text.Length, Is.InRange(4, 150), line.Text);
                    Assert.That(line.Text, Does.Match(@"[.!?]$"), line.Text);
                }
            }
        }
        foreach (PersonId who in Enum.GetValues(typeof(PersonId)))
        {
            Assert.That(StoryBook.NameOf(who), Is.Not.Empty);
            Assert.That(Favours.Greeting(who), Is.Not.Empty);
        }
    }

    /// <summary>Does what the goal asks for, and nothing else.</summary>
    private static void Do(StoryRun run)
    {
        StoryGoal goal = run.Goal;
        switch (goal.Kind)
        {
            case GoalKind.Reach: Assert.That(run.Reached("nowhere"), Is.False); run.Reached(goal.Place); break;
            case GoalKind.Search: run.Searched(goal.Place); break;
            case GoalKind.Use: Assert.That(run.Used(goal.Place, "nothing"), Is.False); run.Used(goal.Place, goal.Mark); break;
            case GoalKind.Gather: run.Holds(goal.Amount - 1); Assert.That(run.Goal, Is.SameAs(goal)); run.Holds(goal.Amount); break;
            case GoalKind.Build: run.Built(goal.Amount); break;
            case GoalKind.Endure: for (int i = 0; i < goal.Amount; i++) { Assert.That(run.HasHordes); run.Cleared(); } break;
            case GoalKind.Samples: run.Fell(ZombieKind.Walker); Assert.That(run.Progress, Is.Zero); for (int i = 0; i < goal.Amount; i++) run.Fell(ZombieKind.Leaper); break;
            default:
                foreach (PersonId who in goal.People) { Assert.That(run.Wants(who)); run.Talked(who); Assert.That(run.IsMet(who) || run.Goal != goal); }
                break;
        }
    }

    [Test]
    public void EveryChapterCanBeFinished()
    {
        foreach (StoryChapter chapter in StoryBook.Chapters)
        {
            StoryRun run = new StoryRun(chapter);
            int done = 0;
            run.GoalDone += goal => { Assert.That(goal, Is.SameAs(chapter.Goals[done])); done++; };
            for (int i = 0; i < chapter.Goals.Length; i++)
            {
                Assert.That(run.GoalIndex, Is.EqualTo(i));
                Assert.That(run.Title, Is.Not.Empty);
                Do(run);
            }
            Assert.That(run.IsFinished, chapter.Title);
            Assert.That(done, Is.EqualTo(chapter.Goals.Length));
            Assert.That(run.Goal, Is.Null);
            Assert.That(run.HasHordes, Is.False);
            Assert.That(run.Reached("home") || run.Cleared() || run.Talked(PersonId.Nora), Is.False, "nothing happens after the end");
        }
    }

    [Test]
    public void TheHordesOfTheStoryGrow()
    {
        int last = 0;
        foreach (StoryChapter chapter in StoryBook.Chapters)
        {
            int hordes = chapter.Goals.Where(g => g.Kind == GoalKind.Endure).Sum(g => g.Amount);
            if (hordes == 0) continue;
            int total = HordePlan.ForRound(chapter.RoundsBefore + hordes).Total;
            Assert.That(total, Is.GreaterThanOrEqualTo(last), chapter.Title);
            last = total;
        }
        StoryChapter end = StoryBook.Chapters[5];
        int colossus = Array.FindIndex(end.Goals, g => g.Title.Contains("Coloso"));
        Assert.That(HordePlan.HasBoss(new StoryRun(end, colossus).RoundsBefore + 1), "the Colossus closes the story, also for whoever goes on from there");
        Assert.That(HordePlan.HasBoss(new StoryRun(end, colossus - 1).RoundsBefore + 1), Is.False);
        Assert.That(new StoryRun(end).RoundsBefore, Is.EqualTo(end.RoundsBefore));
    }

    [Test]
    public void TheClockWaitsForTheStory()
    {
        HordeCycle cycle = new HordeCycle(30f, _ => 40f, 3);
        cycle.Hold();
        cycle.Tick(500f);
        Assert.That(cycle.Phase, Is.EqualTo(HordePhase.Preparation));
        Assert.That(cycle.SkipPreparation(), Is.False);
        Assert.That(cycle.CompletedRounds, Is.Zero);
        cycle.LetGo(5f);
        cycle.Tick(5f);
        Assert.That(cycle.Round, Is.EqualTo(4));
        Assert.That(cycle.CompletedRounds, Is.Zero);
        while (cycle.Phase == HordePhase.Horde) { cycle.Tick(2f); if (cycle.TryReleaseZombie(out _)) cycle.ReportDefeated(); }
        Assert.That(cycle.CompletedRounds, Is.EqualTo(1));
    }

    [Test]
    public void WhatIsKeptComesBackAndWhatIsWrongDoesNot()
    {
        SurvivalInventory pack = new SurvivalInventory();
        pack.TryAdd(ItemId.Bat, 1);
        pack.WearWeapon(ItemId.Bat);
        pack.TryAdd(ItemId.Food, 7);
        BoonSet boons = new BoonSet(new Random(3));
        for (int i = 0; i < 9; i++) { boons.Grant(); if (boons.Offer.Count > 0) boons.Take(boons.Offer[0]); }
        StoryRecords records = new StoryRecords();
        Assert.That(records.HasBegun, Is.False);
        records.Keep(0, 2, pack, boons);
        records.Check();
        Assert.That(records.goal, Is.EqualTo(2));
        Assert.That(records.HasBegun);
        SurvivalInventory again = new SurvivalInventory();
        again.Fill(records.Stacks());
        Assert.That(again.GetAmount(ItemId.Food), Is.EqualTo(7));
        Assert.That(again.GetWeaponCondition(ItemId.Bat), Is.EqualTo(pack.GetWeaponCondition(ItemId.Bat)));
        BoonSet learned = new BoonSet(new Random(4));
        learned.Recall(records.boons);
        Assert.That(learned.Written(), Is.EqualTo(boons.Written()));
        Assert.That(learned.Owed, Is.Zero);

        StoryRecords bare = new StoryRecords { done = 1, chapter = 1, pack = new List<PackSlot> { new PackSlot { item = (int)ItemId.Wood, amount = 4 } } };
        Assert.That(bare.PackFor(StoryBook.Chapters[1], true).Any(s => ItemCatalog.IsWeapon(s.Item)), "nobody begins without a weapon");
        Assert.That(bare.PackFor(StoryBook.Chapters[1], true).Any(s => s.Item == ItemId.Wood));
        Assert.That(records.PackFor(StoryBook.Chapters[0], false), Is.Empty, "the first one begins with nothing");

        Assert.That(records.Finish(0, pack, boons));
        Assert.That(records.Finish(0, pack, boons), Is.False, "only the first time counts");
        Assert.That(records.Next, Is.EqualTo(1));
        Assert.That(records.IsOpen(1) && !records.IsOpen(2));

        StoryRecords broken = new StoryRecords
        {
            done = 3, chapter = 9, goal = -4,
            pack = Enumerable.Repeat(new PackSlot { item = 4, amount = 99999, durability = 7 }, 40).Concat(new[] { new PackSlot { item = 77, amount = 1 } }).ToList(),
            boons = new List<int> { -5, 99999, 1 * 16 + 15, 1 * 16 + 15 }
        };
        broken.Check();
        Assert.That(broken.chapter, Is.LessThanOrEqualTo(3));
        Assert.That(broken.goal, Is.Zero);
        Assert.That(broken.pack.Count, Is.EqualTo(SurvivalInventory.SlotCount));
        Assert.That(broken.pack.All(s => s.amount == ItemCatalog.ResourceStackLimit));
        BoonSet few = new BoonSet(new Random(5));
        few.Recall(broken.boons);
        Assert.That(few.Carried.Count, Is.EqualTo(1));
        Assert.That(few.LevelOf(few.Carried[0]), Is.EqualTo(BoonCatalog.Get(few.Carried[0]).Levels));
        StoryRecords empty = new StoryRecords { pack = null, boons = null, done = 400 };
        empty.Check();
        Assert.That(empty.IsOver);
        Assert.That(empty.Next, Is.EqualTo(StoryBook.Count - 1));
        Assert.That(empty.Stacks(), Is.Empty);
    }

    [Test]
    public void AChapterAddsToTheTotalsAndHasNoMarks()
    {
        RunRecords records = new RunRecords();
        RunResult chapter = new RunResult { story = true, round = 5, hordesCleared = 2, zombiesDefeated = 30, secondsSurvived = 400 };
        Assert.That(records.Register(chapter.Checked()), Is.EqualTo(RecordKind.None));
        Assert.That(records.totalZombies, Is.EqualTo(30));
        Assert.That(records.runsPlayed + records.bestRound + records.bestScore, Is.Zero);
    }

    [Test]
    public void FallingAtTheSamePointGetsALittleKinder()
    {
        StoryFalls falls = new StoryFalls();
        Assert.That(falls.DamageTaken(2), Is.EqualTo(1f));
        float last = 1f;
        for (int i = 0; i < StoryFalls.Most; i++)
        {
            falls.Fell(2);
            Assert.That(falls.DamageTaken(2), Is.LessThan(last));
            last = falls.DamageTaken(2);
        }
        falls.Fell(2);
        Assert.That(falls.DamageTaken(2), Is.EqualTo(last), "it stops somewhere");
        Assert.That(last, Is.GreaterThan(0.5f), "the zombies still hurt");
        Assert.That(falls.DamageTaken(3), Is.EqualTo(1f), "another chapter is another matter");
        falls.Forget();
        Assert.That(falls.DamageTaken(2), Is.EqualTo(1f), "a new point is reached");
    }

    [Test]
    public void WhoeverFallsIsGivenFoodAndMendedWeapons()
    {
        ItemStack[] poor = { new ItemStack { Item = ItemId.Hammer, Amount = 1, Durability = 2 }, new ItemStack { Item = ItemId.Food, Amount = 1 }, new ItemStack { Item = ItemId.Wood, Amount = 7 } };
        ItemStack[] helped = StoryFalls.Restock(poor);
        Assert.That(helped[0].Durability, Is.EqualTo(ItemCatalog.Get(ItemId.Hammer).Weapon.Durability));
        Assert.That(helped.Where(s => s.Item == ItemId.Food).Sum(s => s.Amount), Is.EqualTo(StoryFalls.Rations));
        Assert.That(helped[2].Amount, Is.EqualTo(7));
        Assert.That(poor[0].Durability, Is.EqualTo(2), "what is kept does not change");
        ItemStack[] rich = { new ItemStack { Item = ItemId.Food, Amount = 9 } };
        Assert.That(StoryFalls.Restock(rich)[0].Amount, Is.EqualTo(9));
        Assert.That(StoryFalls.Restock(new[] { poor[0] }).Length, Is.EqualTo(2));
        ItemStack[] full = Enumerable.Repeat(new ItemStack { Item = ItemId.Wood, Amount = 1 }, SurvivalInventory.SlotCount).ToArray();
        Assert.That(StoryFalls.Restock(full).Length, Is.EqualTo(SurvivalInventory.SlotCount));
    }

    [Test]
    public void FavoursAreNeverEmptyNorForMoney()
    {
        foreach (Favour favour in Enum.GetValues(typeof(PersonId)).Cast<PersonId>().Select(Favours.Of).Concat(new[] { "use_bed", "use_stove", "use_medicine", "use_saw" }.Select(Favours.Of)))
        {
            if (favour == null) continue;
            Assert.That(favour.Heals > 0f || favour.Repairs || favour.Gives.Length > 0, favour.Verb);
            Assert.That(favour.OncePerHorde || favour.Costs.Length > 0, favour.Verb + ": without a price nor a wait it would never end");
        }
        Assert.That(Favours.Of(PersonId.Marta), Is.Null);
        Assert.That(Favours.Of("use_radio"), Is.Null);
    }
}
