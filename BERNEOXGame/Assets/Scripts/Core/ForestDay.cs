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
    /// What time it is in the forest. A day goes from one dawn to the next: it is light while the survivor gets ready,
    /// and the sun sets when the horde comes. At night the clock is moved by those who fall, not by the seconds: the
    /// last zombie brings the dawn.
    /// </summary>
    public static class ForestDay
    {
        public const float Length = 24f;
        public const float Dawn = 6f, Sunset = 20f, Nightfall = 21f;
        /// <summary>The first run begins with the morning already on its way.</summary>
        public const float FirstHour = 9f;
        /// <summary>When the last one falls it is still dark. The light comes afterwards.</summary>
        private const float LastDark = 28.4f;

        /// <summary>Hours since the midnight before the first day. It never goes back.</summary>
        public static float Hours(HordeCycle cycle)
        {
            if (cycle.Phase == HordePhase.Horde)
            {
                float left = Math.Min(1f, cycle.Remaining / (float)Math.Max(1, cycle.Plan.Total));
                return (cycle.Round - 1) * Length + Nightfall + (LastDark - Nightfall) * (1f - left);
            }
            float passed = Math.Max(0f, Math.Min(1f, 1f - cycle.TimeToNextHorde / cycle.PhaseDuration));
            float from = cycle.Round == 0 ? FirstHour : Dawn;
            return cycle.Round * Length + from + (Sunset - from) * passed;
        }

        /// <summary>From 0 to 24.</summary>
        public static float HourOf(float hours) => hours - (float)Math.Floor(hours / Length) * Length;

        /// <summary>The first one is number 1. A night belongs to the day that it closes.</summary>
        public static int NumberOf(float hours) => 1 + Math.Max(0, (int)Math.Floor((hours - Dawn + 0.5f) / Length));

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

        /// <summary>
        /// The clock that is seen runs after the real one: slowly as the day goes by, and like a film played fast when
        /// somebody calls the horde before its time.
        /// </summary>
        public static float Follow(float shown, float hours, float seconds)
        {
            float left = hours - shown;
            if (left <= 0f) return hours;
            return shown + Math.Min(left, Math.Max(SlowestRun, Math.Min(FastestRun, left / RunSeconds)) * seconds);
        }

        /// <summary>How many were left for the dawn, when they were so few that it was nearly there; otherwise zero.</summary>
        public static int LeftForDawn(HordeCycle cycle)
        {
            if (cycle.Phase != HordePhase.Horde) return 0;
            return cycle.Remaining <= Math.Max(2, cycle.Plan.Total / 5) && cycle.Defeated > 0 ? cycle.Remaining : 0;
        }

        private const float RunSeconds = 1.5f, SlowestRun = 0.24f, FastestRun = 4f;

        private static float Share(float value, float from, float to) => Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));
    }
}
