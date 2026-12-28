using System.Collections.Generic;
using Berneox.Survival;
using NUnit.Framework;

public sealed class ForestDayTests
{
    private static HordeCycle NewCycle() => new HordeCycle(120f, 180f);

    private static void Fight(HordeCycle cycle, System.Action each = null)
    {
        while (cycle.Phase == HordePhase.Horde)
        {
            cycle.Tick(1f);
            if (!cycle.TryReleaseZombie(out _) && cycle.Active == 0) continue;
            cycle.ReportDefeated();
            each?.Invoke();
        }
    }

    [Test]
    public void TheClockNeverGoesBack()
    {
        HordeCycle cycle = NewCycle();
        float last = ForestDay.Hours(cycle);
        void Check()
        {
            float now = ForestDay.Hours(cycle);
            Assert.GreaterOrEqual(now, last, "round " + cycle.Round);
            last = now;
        }
        for (int round = 0; round < 8; round++)
        {
            while (cycle.Phase == HordePhase.Preparation) { cycle.Tick(1f); Check(); }
            Fight(cycle, Check);
            Check();
            Assert.AreEqual(cycle.Round + 1, ForestDay.NumberOf(last));
        }
    }

    [Test]
    public void ARunSeesEveryPartOfTheDayInItsOrder()
    {
        HordeCycle cycle = NewCycle();
        cycle.SkipPreparation();
        Fight(cycle);
        var parts = new List<DayPart>();
        void See()
        {
            DayPart part = ForestDay.PartOf(ForestDay.Hours(cycle));
            if (parts.Count == 0 || parts[parts.Count - 1] != part) parts.Add(part);
        }
        while (cycle.Phase == HordePhase.Preparation) { See(); cycle.Tick(0.5f); }
        See();
        CollectionAssert.AreEqual(new[] { DayPart.Dawn, DayPart.Morning, DayPart.Noon, DayPart.Afternoon, DayPart.Dusk, DayPart.Night }, parts);
    }

    [Test]
    public void TheNightMovesWithThoseWhoFallAndEndsWithTheLastOne()
    {
        HordeCycle cycle = NewCycle();
        cycle.SkipPreparation();
        float begins = ForestDay.Hours(cycle);
        Assert.AreEqual(ForestDay.Nightfall, begins, 0.001f);
        cycle.Tick(30f);
        Assert.AreEqual(begins, ForestDay.Hours(cycle), 0.001f, "waiting does not bring the dawn");
        Assert.IsTrue(cycle.TryReleaseZombie(out _));
        cycle.ReportDefeated();
        Assert.Greater(ForestDay.Hours(cycle), begins + 1f);
        Assert.AreEqual(DayPart.Night, ForestDay.PartOf(ForestDay.Hours(cycle)));
        Fight(cycle);
        Assert.AreEqual(DayPart.Dawn, ForestDay.PartOf(ForestDay.Hours(cycle)));
        Assert.AreEqual(2, ForestDay.NumberOf(ForestDay.Hours(cycle)));
    }

    [Test]
    public void AScreamThatCallsMoreDoesNotTakeTheMoonBackBeforeItsRise()
    {
        HordeCycle cycle = NewCycle();
        cycle.SkipPreparation();
        cycle.TryReleaseZombie(out _);
        for (int i = 0; i < 6; i++) cycle.TryReinforce();
        Assert.AreEqual(ForestDay.Nightfall, ForestDay.Hours(cycle), 0.001f);
    }

    [Test]
    public void TheSunAndTheMoonNeverShineTogetherNorJump()
    {
        bool sun = ForestDay.IsSun(0f);
        float way = ForestDay.WayOf(0f);
        for (float hour = 0.01f; hour < 48f; hour += 0.01f)
        {
            bool now = ForestDay.IsSun(hour);
            float next = ForestDay.WayOf(hour);
            Assert.That(next, Is.InRange(0f, 1f));
            if (now != sun) Assert.AreEqual(0f, ForestDay.Glow(hour), 0.05f, "it changes in the dark, at " + hour);
            else Assert.AreEqual(way, next, 0.01f, "it moves little by little, at " + hour);
            sun = now;
            way = next;
        }
        Assert.IsTrue(ForestDay.IsSun(12f));
        Assert.IsFalse(ForestDay.IsSun(2f));
        Assert.AreEqual(1f, ForestDay.Glow(12f));
        Assert.AreEqual(1f, ForestDay.Glow(24f));
    }

    [Test]
    public void TheClockThatIsSeenAlwaysCatchesUp()
    {
        foreach (float gap in new[] { 0.01f, 1f, 12f, 40f })
        {
            float shown = 10f, seconds = 0f;
            while (shown < 10f + gap && seconds < 60f)
            {
                float next = ForestDay.Follow(shown, 10f + gap, 1f / 30f);
                Assert.Greater(next, shown);
                shown = next;
                seconds += 1f / 30f;
            }
            Assert.AreEqual(10f + gap, shown, 0.001f);
            Assert.Less(seconds, 18f, "a gap of " + gap);
        }
        // An ordinary day is not left behind.
        Assert.AreEqual(10.1f, ForestDay.Follow(10f, 10.1f, 1f));
    }

    [Test]
    public void ItOnlySaysThatTheDawnWasNearWhenItWas()
    {
        HordeCycle cycle = NewCycle();
        Assert.AreEqual(0, ForestDay.LeftForDawn(cycle), "nobody has come yet");
        for (int round = 1; round < 12; round++)
        {
            cycle.SkipPreparation();
            Assert.AreEqual(0, ForestDay.LeftForDawn(cycle), "the horde has just come");
            bool said = false;
            while (cycle.Phase == HordePhase.Horde)
            {
                cycle.Tick(1f);
                if (!cycle.TryReleaseZombie(out _)) continue;
                cycle.ReportDefeated();
                int left = ForestDay.LeftForDawn(cycle);
                if (left == 0) continue;
                said = true;
                Assert.AreEqual(cycle.Remaining, left);
                Assert.LessOrEqual(left, System.Math.Max(2, cycle.Plan.Total / 5));
            }
            Assert.IsTrue(said, "round " + round);
            Assert.AreEqual(0, ForestDay.LeftForDawn(cycle));
        }
    }

    [Test]
    public void EveryPartHasItsOwnName()
    {
        var names = new HashSet<string>();
        foreach (DayPart part in System.Enum.GetValues(typeof(DayPart))) Assert.IsTrue(names.Add(ForestDay.NameOf(part)));
    }
}
