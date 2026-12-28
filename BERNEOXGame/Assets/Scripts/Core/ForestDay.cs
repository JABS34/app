using System;

namespace Berneox.Survival
{
    public enum DayPart
    {
        Night,
        Dawn,
        Morning,
        Noon,
        Afternoon,
        Dusk
    }

    /// <summary>
    /// What time it is in the forest. The clock only knows about the time that somebody has been playing: it always runs
    /// at the same pace, as slowly as a real sky, and no horde can hurry it or stop it. They come by day and by night.
    /// </summary>
    public static class ForestDay
    {
        public const float Length = 24f;
        public const float Dawn = 6f, Sunset = 20f, Nightfall = 21f;
        /// <summary>A whole day lasts twenty minutes.</summary>
        public const float SecondsPerHour = 50f;
        /// <summary>A run begins with the evening on its way: the first horde comes when the sky turns red, and then it is night.</summary>
        public const float FirstHour = 17f;

        /// <summary>Hours since the midnight before the first day, after so many seconds of play.</summary>
        public static float Hours(float seconds) => FirstHour + Math.Max(0f, seconds) / SecondsPerHour;

        /// <summary>From 0 to 24.</summary>
        public static float HourOf(float hours) => hours - (float)Math.Floor(hours / Length) * Length;

        /// <summary>The first one is number 1. A night belongs to the day that it closes.</summary>
        public static int NumberOf(float hours) => 1 + Math.Max(0, (int)Math.Floor((hours - Dawn + 0.5f) / Length));

        public static bool IsDark(float hours) => PartOf(hours) == DayPart.Night;

        public static DayPart PartOf(float hours)
        {
            float hour = HourOf(hours);
            if (hour < 5.5f || hour >= Sunset) return DayPart.Night;
            if (hour < 8f) return DayPart.Dawn;
            if (hour < 12f) return DayPart.Morning;
            if (hour < 14f) return DayPart.Noon;
            return hour < 18f ? DayPart.Afternoon : DayPart.Dusk;
        }

        public static string NameOf(DayPart part)
        {
            switch (part)
            {
                case DayPart.Dawn: return "Amanecer";
                case DayPart.Morning: return "Mañana";
                case DayPart.Noon: return "Mediodía";
                case DayPart.Afternoon: return "Tarde";
                case DayPart.Dusk: return "Atardecer";
                default: return "Noche";
            }
        }

        private const float SunRises = 5.3f, SunSets = 20f, MoonRises = 20.2f, MoonSets = 29.2f;

        /// <summary>True while the light of the forest is the one of the sun, false while it is the one of the moon.</summary>
        public static bool IsSun(float hours)
        {
            float hour = HourOf(hours);
            return hour >= SunRises && hour < SunSets + (MoonRises - SunSets) * 0.5f;
        }

        /// <summary>Where the sun or the moon is on its way over the forest: 0 when it rises and 1 when it sets.</summary>
        public static float WayOf(float hours)
        {
            float hour = HourOf(hours);
            if (IsSun(hours)) return Share(hour, SunRises, SunSets);
            return Share(hour < SunRises ? hour + Length : hour, MoonRises, MoonSets);
        }

        /// <summary>One goes out before the other comes, so shadows never jump from one side to the other.</summary>
        public static float Glow(float hours)
        {
            float way = WayOf(hours);
            return Share(Math.Min(way, 1f - way), 0f, 0.035f);
        }

        private static float Share(float value, float from, float to) => Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));
    }
}
