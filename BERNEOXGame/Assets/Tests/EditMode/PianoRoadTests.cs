using System;
using System.Linq;
using Berneox.Device;
using Berneox.Piano;
using NUnit.Framework;

public sealed class PianoRoadTests
{
    /// <summary>A long phone, an old one and a tablet.</summary>
    private static readonly double[] Screens = { 9.0 / 21, 9.0 / 16, 3.0 / 4 };

    [Test]
    public void TheWayBeginsInTheCityAndThenGoesIntoTheForest()
    {
        PianoRoute route = new PianoRoute(PianoSongs.All[0]);
        Assert.AreEqual(PianoPlace.City, PianoRoute.PlaceOf(route.IndexAt(0)));
        Assert.AreEqual(PianoPlace.Forest, PianoRoute.PlaceOf(route.IndexAt(route.StartOf(1))));
        PianoPlace[] all = Enumerable.Range(0, PianoRoute.Places).Select(PianoRoute.PlaceOf).ToArray();
        CollectionAssert.AreEqual(Enum.GetValues(typeof(PianoPlace)), all, "every landscape comes once before any comes back");
        Assert.AreEqual(PianoPlace.City, PianoRoute.PlaceOf(PianoRoute.Places));
        Assert.AreEqual(PianoRoute.Places, all.Select(PianoRoute.NameOf).Distinct().Count());
    }

    [Test]
    public void EveryLandscapeLastsEnoughAndBeginsWithABar()
    {
        foreach (PianoSong song in PianoSongs.All)
        {
            PianoRoute route = new PianoRoute(song);
            for (int i = 0; i < route.PerRound * 2; i++)
            {
                double start = route.StartOf(i), seconds = (route.StartOf(i + 1) - start) / song.Tempo;
                Assert.That(seconds, Is.InRange(8.0, 23.0), song.Id + ", landscape " + i);
                Assert.IsTrue(song.BarStarts.Any(b => Math.Abs(b - start % song.Length) < 0.001), song.Id + " changes in the middle of a bar");
                Assert.AreEqual(i, route.IndexAt(start), song.Id);
                Assert.AreEqual(Math.Max(0, i - 1), route.IndexAt(start - 0.01), song.Id);
            }
            Assert.AreEqual(song.Length, route.StartOf(route.PerRound), 0.001, song.Id + ": a star opens a landscape");
        }
    }

    [Test]
    public void TheKeysThatAreMissingForALandscapeAreThoseOfItsRound()
    {
        foreach (PianoSong song in PianoSongs.All)
        {
            PianoRoute route = new PianoRoute(song);
            Assert.AreEqual(0, route.KeysBefore(0), song.Id);
            for (int i = 1; i < route.PerRound; i++)
            {
                Assert.Greater(route.KeysBefore(i), route.KeysBefore(i - 1), song.Id);
                Assert.Less(route.KeysBefore(i), song.Melody.Count, song.Id);
                Assert.AreEqual(route.KeysBefore(i), route.KeysBefore(i + route.PerRound), song.Id);
            }
        }
    }

    [Test]
    public void EveryLandscapeHasItsOwnNameAlsoInsideAPhrase()
    {
        var names = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < PianoRoute.Places; i++)
        {
            string name = PianoRoute.NameOf(PianoRoute.PlaceOf(i)), inside = PianoRoute.InPhrase(PianoRoute.PlaceOf(i));
            Assert.IsTrue(names.Add(name));
            Assert.IsTrue(char.IsLower(inside[0]));
            Assert.AreEqual(name.Substring(1), inside.Substring(1));
        }
    }

    [Test]
    public void AFingerTouchesWhatItSees()
    {
        foreach (double aspect in Screens)
        {
            PianoLens lens = new PianoLens(aspect);
            for (int lane = 0; lane < PianoGame.Lanes; lane++)
                for (double keys = -PianoGame.Below + 0.1; keys <= PianoGame.Above; keys += 0.25)
                {
                    lens.Project((lane + 0.5) * lens.Lane - lens.HalfRoad, keys * PianoLens.KeyMetres, 0, out double x, out double y);
                    Assert.IsTrue(lens.Touch(x, y, out double across, out double along));
                    Assert.AreEqual(lane, lens.LaneAt(across));
                    Assert.AreEqual(keys, along / PianoLens.KeyMetres, 0.001);
                }
        }
    }

    [Test]
    public void TheLanesFillTheScreenAtTheLineAndAreWideEnoughWhereTheyCanBeTouched()
    {
        foreach (double aspect in Screens)
        {
            PianoLens lens = new PianoLens(aspect);
            lens.Project(lens.HalfRoad, 0, 0, out double edge, out double line);
            Assert.AreEqual(PianoLens.Line, line, 0.0001);
            Assert.That(edge, Is.InRange(0.97, 1.0));
            lens.Project(lens.HalfRoad, PianoGame.Above * PianoLens.KeyMetres, 0, out double far, out double high);
            // A phone is about 411 dp wide, and a finger needs 48.
            Assert.That((far - 0.5) * 2 * 411 / PianoGame.Lanes, Is.GreaterThan(48), "the furthest key that may be touched");
            Assert.Less(high, PianoLens.Horizon);
        }
    }

    [Test]
    public void TheSkyIsNotAKey()
    {
        PianoLens lens = new PianoLens(9.0 / 20);
        Assert.IsFalse(lens.Touch(0.5, PianoLens.Horizon, out _, out _));
        Assert.IsFalse(lens.Touch(0.5, 0.95, out _, out _));
        lens.Project(0, 100000, 0, out _, out double end);
        Assert.AreEqual(PianoLens.Horizon, end, 0.001, "the road ends at the horizon");
    }

    [Test]
    public void TheLandscapesThatHaveBeenSeenAreKept()
    {
        PianoRecords records = new PianoRecords();
        records.Register(new PianoResult { song = "elisa", landscapes = 3 });
        Assert.AreEqual(3, records.landscapes);
        records.Register(new PianoResult { song = "elisa", landscapes = 2 });
        Assert.AreEqual(3, records.landscapes);
        records.Register(new PianoResult { song = "elisa", landscapes = 30 });
        Assert.AreEqual(PianoRoute.Places, records.landscapes);
        records.landscapes = -4;
        records.Check();
        Assert.AreEqual(0, records.landscapes);
    }
}
