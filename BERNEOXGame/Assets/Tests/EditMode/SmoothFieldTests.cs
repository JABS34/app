using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class SmoothFieldTests
    {
        [Test]
        public void ItReadsTheTrailsAlmostAsIfTheyWereMeasuredThere()
        {
            var field = new SmoothField(160f, 160, ForestPlan.DistanceToTrail);
            float worst = 0f, sum = 0f;
            int count = 0;
            for (float x = -61.7f; x < 62f; x += 1.37f)
                for (float z = -61.7f; z < 62f; z += 1.37f, count++)
                {
                    float error = System.Math.Abs(field.At(x, z) - ForestPlan.DistanceToTrail(x, z));
                    worst = System.Math.Max(worst, error);
                    sum += error;
                }
            Assert.That(sum / count, Is.LessThan(0.03f));
            Assert.That(worst, Is.LessThan(0.55f), "only along the middle line of a trail, where it does not matter");
        }

        [Test]
        public void ItKeepsItsEdgeBeyondIt()
        {
            var field = new SmoothField(10f, 10, (x, z) => x + z * 2f);
            Assert.That(field.At(2.25f, -1.5f), Is.EqualTo(-0.75f).Within(0.001f));
            Assert.That(field.At(5f, 5f), Is.EqualTo(15f).Within(0.001f));
            Assert.That(field.At(90f, 5f), Is.EqualTo(15f).Within(0.001f));
            Assert.That(field.At(-90f, -90f), Is.EqualTo(-15f).Within(0.001f));
        }
    }
}
