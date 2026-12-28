using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class ZombieTricksTests
    {
        [Test]
        public void ADoorStopsWhatComesFromTheFrontUntilItBreaks()
        {
            Assert.That(DoorShield.Covers(1f), Is.True);
            Assert.That(DoorShield.Covers(0f), Is.False, "from the side");
            Assert.That(DoorShield.Covers(-1f), Is.False, "from behind");
            var door = new DoorShield();
            Assert.That(door.Take(10f, false), Is.EqualTo(10f * DoorShield.Leak).Within(0.001f));
            int light = 1;
            while (door.Holds) { door.Take(10f, false); light++; }
            Assert.That(door.Take(10f, false), Is.EqualTo(10f), "broken for good");
            var other = new DoorShield();
            int heavy = 0;
            while (other.Holds) { other.Take(10f, true); heavy++; }
            Assert.That(heavy, Is.LessThanOrEqualTo(light / 2), "a strong blow is worth more than two");
            Assert.That(new DoorShield(2f).Left, Is.EqualTo(DoorShield.Toughness * 2f));
        }

        [Test]
        public void AJumpBeginsAndEndsOnTheGround()
        {
            Assert.That(Pounce.HeightAt(0f), Is.Zero);
            Assert.That(Pounce.HeightAt(0.5f), Is.EqualTo(Pounce.Height).Within(0.001f));
            Assert.That(Pounce.HeightAt(1f), Is.Zero);
            Assert.That(Pounce.HeightAt(3f), Is.Zero);
            Assert.That(Spit.HeightAt(0f, 1.4f), Is.EqualTo(1.4f));
            Assert.That(Spit.HeightAt(1f, 1.4f), Is.Zero.Within(0.001f));
        }

        [Test]
        public void AShadeIsDarkerWhenTheSunIsGoneButNeverInvisible()
        {
            Assert.That(Shade.DarknessAt(1f), Is.GreaterThan(Shade.DarknessAt(0f)).And.LessThan(1f));
            Assert.That(Shade.DarknessAt(5f), Is.EqualTo(Shade.ByNight).Within(0.001f));
            Assert.That(Shade.FireReach, Is.GreaterThan(Shade.LanternReach));
        }

        [Test]
        public void ARoundAlwaysEnds()
        {
            Assert.That(Burrow.Dives, Is.GreaterThan(0));
            Assert.That(Burrow.Patience, Is.LessThan(20f));
            Assert.That(Spit.Farthest, Is.GreaterThan(Spit.Nearest).And.LessThan(12f));
        }
    }
}
