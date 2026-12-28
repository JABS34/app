using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Piano;
using NUnit.Framework;

/// <summary>The one map of the road: that nothing in it is cut, and that each piece stands on what it needs.</summary>
public sealed class PianoLandTests
{
    /// <summary>A quick song, a slow one and another in three by four are enough: the map only knows how long the landscapes are.</summary>
    private static readonly PianoSong[] Songs = PianoSongs.All.OrderBy(s => s.Tempo).Where((s, i) => i % Math.Max(1, PianoSongs.All.Count / 4) == 0).ToArray();
    private const int Laps = 2;

    private static double End(PianoLand land) => land.StartOf(PianoRoute.Places * Laps + 1);

    [Test]
    public void NoLandscapeIsCutFromTheNextOne()
    {
        foreach (PianoSong song in Songs)
        {
            PianoLand land = new PianoLand(new PianoRoute(song));
            double before = Whole(land.At(0)), end = End(land);
            for (double metres = 0.5; metres < end; metres += 0.5)
            {
                double now = Whole(land.At(metres));
                Assert.That(now - before, Is.InRange(-1e-9, 0.03), $"{song.Id} at {metres} m");
                before = now;
            }
        }
        double Whole(in PianoSpot spot) => spot.From + (spot.IsBetween ? spot.Share : 0);
    }

    [Test]
    public void TheWayFromOneToAnotherIsLongEnoughToBeSeen()
    {
        foreach (PianoSong song in PianoSongs.All)
        {
            PianoLand land = new PianoLand(new PianoRoute(song));
            for (int i = 1; i <= PianoRoute.Places * Laps; i++)
            {
                Assert.That(land.EdgeOf(i) * 2, Is.GreaterThan(PianoLand.Long * 1.5), song.Id + ", landscape " + i);
                Assert.That(land.StartOf(i) + land.EdgeOf(i), Is.LessThan(land.StartOf(i + 1) - land.EdgeOf(i + 1)), "every landscape is also itself for a while");
                Assert.That(land.At(land.StartOf(i)).Share, Is.EqualTo(0.5).Within(1e-9));
                Assert.AreEqual(i, land.IndexAt(land.StartOf(i)));
                Assert.AreEqual(i - 1, land.IndexAt(land.StartOf(i) - 0.01));
            }
        }
    }

    [Test]
    public void TheGroundAndTheSeaHaveNoSteps()
    {
        foreach (PianoSong song in Songs)
        {
            PianoLand land = new PianoLand(new PianoRoute(song));
            double end = End(land);
            foreach (double across in new[] { 0.0, 4, 9, 13, 25, 60, 180 })
            {
                double ground = double.NaN, sea = 0, share = 0;
                int from = 0;
                for (double metres = 0; metres < end; metres += 0.5)
                {
                    PianoSpot spot = land.At(metres);
                    double high = land.HeightAt(spot, metres, across, 1), level = PianoLand.SeaAt(spot), mixed = land_Share(land, spot, metres, across);
                    if (!double.IsNaN(ground))
                    {
                        Assert.That(Math.Abs(high - ground), Is.LessThan(2.2), $"{song.Id} at {metres} m, {across} m away");
                        Assert.That(Math.Abs(level - sea), Is.LessThan(1.6), $"the sea of {song.Id} at {metres} m");
                        if (from == spot.From) Assert.That(Math.Abs(mixed - share), Is.LessThan(0.35), $"{song.Id} at {metres} m, {across} m away");
                    }
                    ground = high;
                    sea = level;
                    share = mixed;
                    from = spot.From;
                }
            }
        }
        static double land_Share(PianoLand land, in PianoSpot spot, double metres, double across) => PianoLand.ShareAt(spot, metres, across, 1);
    }

    [Test]
    public void TheGroundNeverComesUpOverTheRoad()
    {
        foreach (PianoSong song in Songs)
        {
            PianoLand land = new PianoLand(new PianoRoute(song));
            for (double metres = 0; metres < End(land); metres += 1)
            {
                PianoSpot spot = land.At(metres);
                for (int side = -1; side <= 1; side += 2)
                {
                    Assert.That(land.HeightAt(spot, metres, 0, side), Is.LessThan(0));
                    Assert.That(land.HeightAt(spot, metres, PianoLand.Near, side), Is.LessThan(1.1), "beside the road there are no walls");
                }
            }
        }
    }

    [Test]
    public void OnlyInTheReefIsTheRoadUnderTheSea()
    {
        PianoLand land = new PianoLand(new PianoRoute(PianoSongs.All[0]));
        bool dived = false, dry = false;
        for (double metres = 0; metres < End(land); metres += 0.5)
        {
            PianoSpot spot = land.At(metres);
            double level = PianoLand.SeaAt(spot), apart = PianoLand.PartingAt(spot);
            bool reef = spot.Left == PianoPlace.Reef || spot.Right == PianoPlace.Reef;
            if (!reef) Assert.That(level, Is.LessThan(-4.5), "the sea stays under the road at " + metres);
            // From the ground to over the camera, the water stands aside: it never crosses the road as a wall.
            if (level > 0 && level < PianoLens.Height + 2.5) Assert.That(apart, Is.GreaterThan(0.9), $"level {level} at {metres} m");
            if (reef && !spot.IsBetween)
            {
                Assert.That(level, Is.GreaterThan(PianoLens.Height + 5));
                Assert.AreEqual(0, apart, 1e-9);
                Assert.AreEqual(0, PianoLand.CurtainAt(spot), 1e-9);
                dived = true;
            }
            else if (!reef) dry = true;
        }
        Assert.IsTrue(dived && dry);
    }

    [Test]
    public void TheSamePlaceAlwaysHasTheSame()
    {
        PianoSong song = PianoSongs.All[0];
        PianoLand one = new PianoLand(new PianoRoute(song)), other = new PianoLand(new PianoRoute(song));
        // Asked from the end, as after a jump.
        for (int stretch = 200; stretch >= -3; stretch--)
            for (int side = 0; side < 2; side++)
            {
                PianoPiece a = one.PieceAt(stretch, side), b = other.PieceAt(stretch, side);
                Assert.AreEqual((a.Place, a.IsBetween, a.Kind, a.IsFlipped, a.Height), (b.Place, b.IsBetween, b.Kind, b.IsFlipped, b.Height));
            }
        Assert.AreEqual(one.HeightAt(one.At(321), 321, 20, 1), other.HeightAt(other.At(321), 321, 20, 1));
    }

    [Test]
    public void EveryLandscapeGetsItsOwnPiecesAndThoseThatLeadToTheNext()
    {
        foreach (PianoSong song in PianoSongs.All)
        {
            PianoLand land = new PianoLand(new PianoRoute(song));
            var own = new HashSet<PianoPlace>();
            var between = new HashSet<PianoPlace>();
            int last = (int)(End(land) / PianoLand.Long);
            for (int stretch = -3; stretch < last; stretch++)
                for (int side = 0; side < 2; side++)
                {
                    PianoPiece piece = land.PieceAt(stretch, side);
                    PianoSpot spot = land.At((stretch + 0.5) * PianoLand.Long);
                    Assert.IsTrue(piece.Place == spot.Left || piece.Place == spot.Right, song.Id);
                    Assert.That(piece.Kind, Is.InRange(0, piece.IsBetween ? PianoLand.BetweenKinds - 1 : piece.Place == PianoPlace.Bridge ? PianoLand.BridgeKinds - 1 : PianoLand.Kinds - 1));
                    Assert.That(piece.Height, Is.InRange(0.5, 1.0));
                    (piece.IsBetween ? between : own).Add(piece.Place);
                }
            Assert.AreEqual(PianoRoute.Places, own.Count, song.Id);
            Assert.AreEqual(PianoRoute.Places, between.Count, song.Id);
        }
    }

    [Test]
    public void NothingWithRootsStandsInTheAirOrInTheSea()
    {
        foreach (PianoSong song in PianoSongs.All)
        {
            PianoLand land = new PianoLand(new PianoRoute(song));
            int last = (int)(End(land) / PianoLand.Long);
            for (int stretch = 0; stretch < last; stretch++)
            {
                PianoSpot spot = land.At((stretch + 0.5) * PianoLand.Long);
                PianoPiece left = land.PieceAt(stretch, 0), right = land.PieceAt(stretch, 1);
                bool bridge = left.Place == PianoPlace.Bridge && !left.IsBetween;
                if (bridge) Assert.AreEqual((left.Place, left.Kind, left.IsBetween), (right.Place, right.Kind, right.IsBetween), "a bridge has two equal sides");
                foreach (PianoPiece piece in new[] { left, right })
                {
                    // The bridge, the clouds and what goes down with the ground to the beach or up to the roofs have their own way.
                    if (piece.Place == PianoPlace.Bridge || piece.Place == PianoPlace.Stars || piece.IsBetween) continue;
                    Assert.That(PianoLand.GroundAt(spot), Is.GreaterThan(PianoLand.Firm), $"{piece.Place} in {song.Id}, stretch {stretch}, share {spot.Share:0.00}");
                    if (piece.Place != PianoPlace.Reef) Assert.That(PianoLand.SeaAt(spot), Is.LessThan(0.5), $"{piece.Place} in {song.Id}, stretch {stretch}, share {spot.Share:0.00}");
                }
            }
        }
    }

    [Test]
    public void ThePiecesFitOverTheReliefTurnedRoundOrNot()
    {
        for (double across = 0; across <= PianoLand.Near; across += 0.5)
        {
            Assert.AreEqual(PianoLand.ReliefAt(across, -PianoLand.Long / 2), PianoLand.ReliefAt(across, PianoLand.Long / 2), 1e-9);
            for (double along = 0; along <= PianoLand.Long / 2; along += 0.5) Assert.AreEqual(PianoLand.ReliefAt(across, along), PianoLand.ReliefAt(across, -along), 1e-9);
        }
        Assert.AreEqual(0, PianoLand.ReliefAt(2.5, 1), 1e-9, "the strip beside the road is flat");
    }
}
