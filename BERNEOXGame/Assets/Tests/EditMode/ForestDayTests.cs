using System.Collections.Generic;
using Berneox.Survival;
using NUnit.Framework;

public sealed class ForestDayTests
{
    private static HordeCycle NewCycle() => new HordeCycle(120f, _ => 180f);

    [Test]
    public void TheClockAlwaysRunsAtTheSameSlowPace()
    {
        const float Step = 1f / 30f;
        float last = ForestDay.Hours(0f);
        Assert.AreEqual(ForestDay.FirstHour, last);
        // Two whole days: twenty minutes each.
        for (int frame = 1; frame <= 2 * 20 * 60 * 30; frame++)
        {
            float now = ForestDay.Hours(frame * Step);
            Assert.GreaterOrEqual(now, last);
            // Slower than the eye notices, and never in a hurry.
            Assert.Less((now - last) / Step, 1f / ForestDay.SecondsPerHour + 0.001f, "at " + frame * Step + " seconds");
            last = now;
        }
        Assert.AreEqual(ForestDay.FirstHour + 2f * ForestDay.Length, last, 0.01f);
        Assert.AreEqual(ForestDay.FirstHour, ForestDay.Hours(-5f), "there is no time before the run");
    }

    [Test]
    public void NoHordeHurriesTheClockNorStopsIt()
    {
        // The same seconds of play, for somebody who calls every horde and for somebody who waits.
        float[] hours = new float[2];
        for (int who = 0; who < 2; who++)
        {
            HordeCycle cycle = NewCycle();
            float played = 0f;
            while (played < 900f)
            {
                if (who == 0) cycle.SkipPreparation();
                cycle.Tick(1f);
                played += 1f;
                if (cycle.TryReleaseZombie(out _)) cycle.ReportDefeated();
            }
            hours[who] = ForestDay.Hours(played);
        }
        Assert.AreEqual(hours[0], hours[1]);
    }

    [Test]
    public void ARunBeginsInTheEveningAndTheFirstHordeComesUnderARedSky()
    {
        Assert.AreEqual(DayPart.Afternoon, ForestDay.PartOf(ForestDay.Hours(0f)));
        Assert.AreEqual(DayPart.Dusk, ForestDay.PartOf(ForestDay.Hours(120f)));
        Assert.IsTrue(ForestDay.IsDark(ForestDay.Hours(240f)), "after four minutes it is night");
        Assert.AreEqual(1, ForestDay.NumberOf(ForestDay.Hours(240f)));
    }

    [Test]
    public void EveryPartOfTheDayComesInItsOrderAndLastsLongEnoughToBeLivedIn()
    {
        var parts = new List<DayPart>();
        var lasts = new List<float>();
        for (float seconds = 0f; seconds < 26f * 60f; seconds += 0.5f)
        {
            DayPart part = ForestDay.PartOf(ForestDay.Hours(seconds));
            if (parts.Count == 0 || parts[parts.Count - 1] != part) { parts.Add(part); lasts.Add(0f); }
            lasts[lasts.Count - 1] += 0.5f;
        }
        CollectionAssert.AreEqual(new[] { DayPart.Afternoon, DayPart.Dusk, DayPart.Night, DayPart.Dawn, DayPart.Morning, DayPart.Noon, DayPart.Afternoon, DayPart.Dusk, DayPart.Night }, parts);
        for (int i = 1; i < parts.Count - 1; i++) Assert.GreaterOrEqual(lasts[i], 95f, parts[i] + " is over too soon");
        Assert.Greater(lasts[2], 6f * 60f, "a night is long");
        Assert.AreEqual(2, ForestDay.NumberOf(ForestDay.Hours(26f * 60f)), "and only one dawn has been seen");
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
    public void ItOnlySaysThatTheHordeWasNearlyDoneWhenItWas()
    {
        HordeCycle cycle = NewCycle();
        Assert.AreEqual(0, cycle.NearlyCleared, "nobody has come yet");
        for (int round = 1; round < 12; round++)
        {
            cycle.SkipPreparation();
            Assert.AreEqual(0, cycle.NearlyCleared, "the horde has just come");
            bool said = false;
            while (cycle.Phase == HordePhase.Horde)
            {
                cycle.Tick(1f);
                if (!cycle.TryReleaseZombie(out _)) continue;
                cycle.ReportDefeated();
                int left = cycle.NearlyCleared;
                if (left == 0) continue;
                said = true;
                Assert.AreEqual(cycle.Remaining, left);
                Assert.LessOrEqual(left, System.Math.Max(2, cycle.Plan.Total / 5));
            }
            Assert.IsTrue(said, "round " + round);
            Assert.AreEqual(0, cycle.NearlyCleared);
        }
    }

    [Test]
    public void EveryPartHasItsOwnName()
    {
        var names = new HashSet<string>();
        foreach (DayPart part in System.Enum.GetValues(typeof(DayPart))) Assert.IsTrue(names.Add(ForestDay.NameOf(part)));
    }
}
