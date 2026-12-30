using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class ShelterTests
    {
        private const ShelterSlot.Place AlongX = ShelterSlot.Place.EdgeAlongX;
        private const ShelterSlot.Place AlongZ = ShelterSlot.Place.EdgeAlongZ;

        private static ShelterGrid NewGrid() => new ShelterGrid(0f, -27f, 7.5f);

        [Test]
        public void SnappedWallsShareCornersWithoutGaps()
        {
            ShelterGrid grid = NewGrid();
            ShelterSlot south = grid.Snap(ShelterPieceType.Wall, 1.2f, -26.7f, 0);
            ShelterSlot west = grid.Snap(ShelterPieceType.Wall, 0.3f, -25.1f, 1);
            Assert.That(south, Is.EqualTo(new ShelterSlot(AlongX, 0, 0)));
            Assert.That(west, Is.EqualTo(new ShelterSlot(AlongZ, 0, 0)));
            grid.GetCenter(south, out float sx, out float sz);
            grid.GetCenter(west, out float wx, out float wz);
            // The south wall spans x 0..3 at z -27 and the west wall spans z -27..-24 at x 0.
            Assert.That(sx - 1.5f, Is.EqualTo(wx).Within(0.001f));
            Assert.That(wz - 1.5f, Is.EqualTo(sz).Within(0.001f));
        }

        [Test]
        public void RotationByHalfTurnKeepsTheSameEdge()
        {
            ShelterGrid grid = NewGrid();
            Assert.That(grid.Snap(ShelterPieceType.Wall, 1f, -27f, 2), Is.EqualTo(grid.Snap(ShelterPieceType.Wall, 1f, -27f, 0)));
            Assert.That(grid.Snap(ShelterPieceType.Wall, 1f, -27f, 3), Is.EqualTo(grid.Snap(ShelterPieceType.Wall, 1f, -27f, 1)));
        }

        [Test]
        public void TwoPiecesCannotShareAnEdge()
        {
            ShelterGrid grid = NewGrid();
            var edge = new ShelterSlot(AlongX, 0, 0);
            Assert.That(grid.TryAdd(ShelterPieceType.Wall, edge), Is.True);
            Assert.That(grid.Check(ShelterPieceType.Barricade, edge), Is.EqualTo(PlacementCheck.Occupied));
            Assert.That(grid.TryAdd(ShelterPieceType.Wall, edge), Is.False);
        }

        [Test]
        public void PiecesOutsideTheClearingAreRejected()
        {
            ShelterGrid grid = NewGrid();
            Assert.That(grid.Check(ShelterPieceType.Wall, new ShelterSlot(AlongX, 4, 0)), Is.EqualTo(PlacementCheck.OutsideZone));
        }

        [Test]
        public void ADoorOnlyFitsInAnEmptyDoorway()
        {
            ShelterGrid grid = NewGrid();
            var edge = new ShelterSlot(AlongX, 0, 0);
            Assert.That(grid.Check(ShelterPieceType.Door, edge), Is.EqualTo(PlacementCheck.NeedsDoorway));
            grid.TryAdd(ShelterPieceType.Wall, new ShelterSlot(AlongX, 1, 0));
            Assert.That(grid.Check(ShelterPieceType.Door, new ShelterSlot(AlongX, 1, 0)), Is.EqualTo(PlacementCheck.NeedsDoorway));

            grid.TryAdd(ShelterPieceType.Doorway, edge);
            ShelterSlot snapped = grid.Snap(ShelterPieceType.Door, 2.4f, -25.4f, 1);
            Assert.That(snapped, Is.EqualTo(edge), "the door jumps to the doorway whatever its rotation");
            Assert.That(grid.TryAdd(ShelterPieceType.Door, snapped), Is.True);
            Assert.That(grid.Check(ShelterPieceType.Door, edge), Is.EqualTo(PlacementCheck.Occupied));
        }

        [Test]
        public void ARoofNeedsTwoWallsAndBarricadesDoNotCount()
        {
            ShelterGrid grid = NewGrid();
            var cell = new ShelterSlot(ShelterSlot.Place.Cell, 0, 0);
            grid.TryAdd(ShelterPieceType.Wall, new ShelterSlot(AlongX, 0, 0));
            grid.TryAdd(ShelterPieceType.Barricade, new ShelterSlot(AlongX, 0, 1));
            Assert.That(grid.Check(ShelterPieceType.Roof, cell), Is.EqualTo(PlacementCheck.NeedsWalls));
            grid.TryAdd(ShelterPieceType.Doorway, new ShelterSlot(AlongZ, 0, 0));
            Assert.That(grid.TryAdd(ShelterPieceType.Roof, cell), Is.True);
            Assert.That(grid.IsUnderRoof(1.5f, -25.5f), Is.True);
            Assert.That(grid.IsUnderRoof(-1.5f, -25.5f), Is.False);
        }

        [Test]
        public void LosingAWallDropsItsDoorAndTheUnsupportedRoof()
        {
            ShelterGrid grid = NewGrid();
            var doorway = new ShelterSlot(AlongX, 0, 0);
            var wall = new ShelterSlot(AlongX, 0, 1);
            var spare = new ShelterSlot(AlongZ, 0, 0);
            var roof = new ShelterSlot(ShelterSlot.Place.Cell, 0, 0);
            grid.TryAdd(ShelterPieceType.Doorway, doorway);
            grid.TryAdd(ShelterPieceType.Door, doorway);
            grid.TryAdd(ShelterPieceType.Wall, wall);
            grid.TryAdd(ShelterPieceType.Wall, spare);
            grid.TryAdd(ShelterPieceType.Roof, roof);

            Assert.That(grid.Remove(ShelterPieceType.Wall, spare), Is.Empty, "two walls still hold the roof");
            var fallen = grid.Remove(ShelterPieceType.Doorway, doorway);
            Assert.That(fallen, Has.Count.EqualTo(2));
            Assert.That(fallen.Exists(p => p.Key == ShelterPieceType.Door), Is.True);
            Assert.That(fallen.Exists(p => p.Key == ShelterPieceType.Roof), Is.True);
            Assert.That(grid.Count, Is.EqualTo(1));
            Assert.That(grid.IsUnderRoof(1.5f, -25.5f), Is.False);
        }

        [Test]
        public void RemovingADoorKeepsItsFrame()
        {
            ShelterGrid grid = NewGrid();
            var edge = new ShelterSlot(AlongX, 0, 0);
            grid.TryAdd(ShelterPieceType.Doorway, edge);
            grid.TryAdd(ShelterPieceType.Door, edge);
            Assert.That(grid.Remove(ShelterPieceType.Door, edge), Is.Empty);
            Assert.That(grid.Check(ShelterPieceType.Door, edge), Is.EqualTo(PlacementCheck.Valid));
        }

        /// <summary>A room of one cell whose south side is what is asked for.</summary>
        private static ShelterGrid Room(ShelterPieceType front, bool withDoor = false)
        {
            ShelterGrid grid = NewGrid();
            Assert.That(grid.TryAdd(front, new ShelterSlot(AlongX, 0, 0)), Is.True);
            Assert.That(grid.TryAdd(ShelterPieceType.Wall, new ShelterSlot(AlongX, 0, 1)), Is.True);
            Assert.That(grid.TryAdd(ShelterPieceType.Wall, new ShelterSlot(AlongZ, 0, 0)), Is.True);
            Assert.That(grid.TryAdd(ShelterPieceType.Wall, new ShelterSlot(AlongZ, 1, 0)), Is.True);
            if (withDoor) Assert.That(grid.TryAdd(ShelterPieceType.Door, new ShelterSlot(AlongX, 0, 0)), Is.True);
            return grid;
        }

        [Test]
        public void OnlyWhoeverIsBehindFourClosedSidesIsClosedIn()
        {
            Assert.That(Room(ShelterPieceType.Wall).IsClosedIn(1.5f, -25.5f, _ => false), Is.True);
            Assert.That(Room(ShelterPieceType.Wall).IsClosedIn(1.5f, -28.5f, _ => false), Is.False, "outside, beside the wall");
            Assert.That(Room(ShelterPieceType.Wall).IsClosedIn(40f, 40f, _ => false), Is.False, "far away");
            Assert.That(Room(ShelterPieceType.Doorway).IsClosedIn(1.5f, -25.5f, _ => false), Is.False, "there is no door");
            Assert.That(Room(ShelterPieceType.Doorway, true).IsClosedIn(1.5f, -25.5f, _ => false), Is.True);
            Assert.That(Room(ShelterPieceType.Doorway, true).IsClosedIn(1.5f, -25.5f, _ => true), Is.False, "the door is open");
            Assert.That(NewGrid().IsClosedIn(0f, -27f, _ => false), Is.False);
        }

        [Test]
        public void TheHordeWalksAroundTheShelterOfWhoeverIsOutside()
        {
            var ways = new WayMap(60f);
            ShelterGrid grid = Room(ShelterPieceType.Doorway, true);
            grid.Close(ways, _ => false);
            // The survivor is in front of the house and the zombie behind it.
            ways.Aim(1.5f, -30f, 40f);
            Assert.That(ways.IsOpen(1.5f, -20f, 1.5f, -30f), Is.False);
            float x = 1.5f, z = -20f;
            for (int step = 0; step < 400 && ForestPlan.Distance(x, z, 1.5f, -30f) > 1.2f; step++)
            {
                Assert.That(ways.TryDirection(x, z, out float dx, out float dz), Is.True, "at " + x + ", " + z);
                x += dx * 0.1f;
                z += dz * 0.1f;
                Assert.That(x > -0.15f && x < 3.15f && z > -27.15f && z < -23.85f, Is.False, "through a wall at " + x + ", " + z);
            }
            Assert.That(ForestPlan.Distance(x, z, 1.5f, -30f), Is.LessThan(1.3f));
        }

        [Test]
        public void TheWayInIsFoundOnlyWithTheDoorOpen()
        {
            var ways = new WayMap(60f);
            ShelterGrid grid = Room(ShelterPieceType.Doorway, true);
            grid.Close(ways, _ => false);
            ways.Aim(1.5f, -25.5f, 40f);
            Assert.That(ways.IsReached(1.5f, -20f), Is.False);
            grid.Close(ways, _ => true);
            ways.Aim(1.5f, -25.5f, 40f);
            Assert.That(ways.IsReached(1.5f, -20f), Is.True);
            // What falls leaves the land as it was.
            ways.ClearBuilt();
            Assert.That(ways.IsOpen(1.5f, -20f, 1.5f, -30f), Is.True);
        }

        [Test]
        public void AimingOutsideTheClearingFindsAPlaceInside()
        {
            ShelterGrid grid = NewGrid();
            foreach (ShelterPieceType type in new[] { ShelterPieceType.Wall, ShelterPieceType.Barricade, ShelterPieceType.Doorway })
                for (int angle = 0; angle < 360; angle += 15)
                    for (int turn = 0; turn < 2; turn++)
                    {
                        double way = angle * System.Math.PI / 180.0;
                        ShelterSlot slot = grid.SnapInside(type, (float)System.Math.Cos(way) * 16f, -27f + (float)System.Math.Sin(way) * 16f, turn);
                        Assert.That(grid.Check(type, slot), Is.EqualTo(PlacementCheck.Valid), type + " at " + angle);
                    }
            // Inside nothing changes.
            Assert.That(grid.SnapInside(ShelterPieceType.Wall, 1.2f, -26.7f, 0), Is.EqualTo(grid.Snap(ShelterPieceType.Wall, 1.2f, -26.7f, 0)));
        }
    }
}
