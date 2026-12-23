using System.Collections.Generic;
using Berneox.Survival;
using NUnit.Framework;

public sealed class AttentionTests
{
    [Test]
    public void WhoeverMayStrikeIsAttendedToInEveryFrame()
    {
        foreach (ZombieKind kind in System.Enum.GetValues(typeof(ZombieKind)))
            Assert.Greater(Attention.Close, ZombieStats.For(kind).Reach + 2f, kind.ToString());
        Assert.Greater(Attention.Close, Burst.Radius);
        Assert.AreEqual(1, Attention.FramesApart(false, Attention.Close));
        Assert.AreEqual(1, Attention.FramesApart(true, 0f));
    }

    [Test]
    public void WhatIsNotSeenNeverCostsMoreThanWhatIs()
    {
        for (float distance = 0f; distance < 80f; distance += 0.5f)
        {
            Assert.GreaterOrEqual(Attention.FramesApart(false, distance), Attention.FramesApart(true, distance));
            Assert.GreaterOrEqual(Attention.FramesApart(true, distance + 5f), Attention.FramesApart(true, distance));
            Assert.LessOrEqual(Attention.FramesApart(false, distance), 4);
        }
    }

    [Test]
    public void EverybodyGetsATurnAndACrowdIsSpreadOverTheFrames()
    {
        const int apart = 4, crowd = 24;
        for (int frame = 100; frame < 100 + apart; frame++)
        {
            int busy = 0;
            for (int place = 0; place < crowd; place++) if (Attention.IsTurn(frame, place, apart)) busy++;
            Assert.AreEqual(crowd / apart, busy);
        }
        Assert.IsTrue(Attention.IsTurn(7, 3, 1));
    }

    [Test]
    public void AQueueGoesFromTheMostUrgentToTheLeast()
    {
        var done = new List<string>();
        var queue = new StepQueue();
        queue.Add(5f, () => done.Add("far"));
        queue.Add(1f, () => done.Add("near"));
        queue.Add(1f, () => done.Add("near too"));
        queue.Add(3f, () => done.Add("middle"));
        Assert.AreEqual(2, queue.LeftBefore(3f));
        queue.Run(1.0, () => 0.0);
        CollectionAssert.AreEqual(new[] { "near", "near too", "middle", "far" }, done);
        Assert.AreEqual(0, queue.Left);
    }

    [Test]
    public void AQueueStopsWhenItsTimeRunsOutAndAlwaysMovesOn()
    {
        double now = 0.0;
        int done = 0;
        var queue = new StepQueue();
        for (int i = 0; i < 10; i++) queue.Add(i, () => { done++; now += 0.002; });
        queue.Run(0.005, () => now);
        Assert.AreEqual(3, done);
        // A step that takes too long does not stop the queue for ever.
        queue.Run(0.0, () => now);
        Assert.AreEqual(4, done);
        Assert.AreEqual(6, queue.Left);
        Assert.AreEqual(10, queue.Asked);
    }

    [Test]
    public void AStepCanAskForMoreSteps()
    {
        var done = new List<int>();
        var queue = new StepQueue();
        queue.Add(1f, () => { done.Add(1); queue.Add(0f, () => done.Add(0)); });
        queue.Add(2f, () => done.Add(2));
        queue.Run(1.0, () => 0.0);
        CollectionAssert.AreEqual(new[] { 1, 0, 2 }, done);
    }
}
