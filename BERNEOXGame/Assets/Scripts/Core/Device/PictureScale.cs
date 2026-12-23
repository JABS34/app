using System;

namespace Berneox.Device
{
    /// <summary>
    /// Decides how sharp the 3D picture is drawn from the time that the phone needs for each one. It goes
    /// down soon, comes back slowly, and waits longer every time that coming back was a mistake.
    /// </summary>
    public sealed class PictureScale
    {
        public const float Lowest = 0.7f, Step = 0.075f;
        /// <summary>Seconds of play that are averaged before each decision.</summary>
        public const float Window = 1.5f;
        public const float CalmBeforeRising = 12f, ShortestWait = 45f, LongestWait = 480f;
        /// <summary>A frame longer than this is something loading, and says nothing about the drawing.</summary>
        public const float Hitch = 0.2f;
        private const float TooSlow = 1.15f, Fine = 1.05f, SoonAfterRising = 15f;

        private float total, sum, calm, graphics, wait = ShortestWait, riseFrom, roseAt = float.MinValue;
        private int frames, measured;

        /// <summary>Share of the full size, in each direction.</summary>
        public float Value { get; private set; } = 1f;

        /// <param name="frame">Seconds since the last picture.</param>
        /// <param name="drawing">Seconds that the graphics chip worked, or 0 when the phone does not say.</param>
        /// <param name="target">Seconds that a picture should take.</param>
        /// <param name="ceiling">Highest value allowed now, lower while the phone is hot.</param>
        /// <returns>True when the value has changed.</returns>
        public bool Measure(float frame, float drawing, float target, float ceiling = 1f)
        {
            if (!(frame > 0f) || frame > Hitch) return false;
            float before = Value;
            Value = Math.Max(Lowest, Math.Min(Value, ceiling));
            total += frame;
            sum += frame;
            frames++;
            if (drawing > 0f) { graphics += drawing; measured++; }
            if (sum < Window) return Value != before;

            float average = sum / frames;
            // When the graphics chip has time to spare, a smaller picture would not help.
            bool drawingIsSlow = measured == 0 || graphics / measured > target * 0.8f;
            calm = average <= target * Fine ? calm + sum : 0f;
            sum = graphics = 0f;
            frames = measured = 0;

            if (average > target * TooSlow && drawingIsSlow && Value > Lowest)
            {
                wait = total - roseAt < SoonAfterRising ? Math.Min(LongestWait, wait * 2f) : wait;
                Value = Math.Max(Lowest, Value - Step);
                riseFrom = total + wait;
            }
            else if (calm >= CalmBeforeRising && total >= riseFrom && Value < Math.Min(1f, ceiling))
            {
                Value = Math.Min(Math.Min(1f, ceiling), Value + Step);
                roseAt = total;
                calm = 0f;
            }
            return Value != before;
        }
    }
}
