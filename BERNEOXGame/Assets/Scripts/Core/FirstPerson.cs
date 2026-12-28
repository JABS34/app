using System;

namespace Berneox.Survival
{
    /// <summary>What the small mark in the middle of the screen says in first person.</summary>
    public enum Sight
    {
        /// <summary>Nothing within reach.</summary>
        Far,
        /// <summary>There is something to take, chop or open.</summary>
        Take,
        /// <summary>A blow given now would land.</summary>
        Strike
    }

    /// <summary>
    /// The forest through the eyes of the survivor. Only what is seen changes with the view: damage, reach
    /// and arcs are the same in both, so nobody plays better or worse for having chosen one of them.
    /// </summary>
    public static class FirstPerson
    {
        /// <summary>Degrees that the eyes go up and down. As in Unity, looking down is positive.</summary>
        public const float HighestLook = -65f, LowestLook = 70f;
        /// <summary>The view from behind looks at the survivor from above: these degrees are its horizon.</summary>
        public const float LookFromBehind = 14f;

        /// <summary>Seconds from one view to the other.</summary>
        public const float GlideSeconds = 0.35f;
        /// <summary>Share of that way from which there are hands on the screen instead of a body.</summary>
        public const float HandsFrom = 0.86f;

        /// <summary>Metres from the middle of the body up to its eyes and ahead to the front of its face.</summary>
        public const float EyeHeight = 0.62f, EyeAhead = 0.17f;
        /// <summary>Metres that are kept between the eyes and whatever they look at.</summary>
        public const float EyeRadius = 0.13f;

        /// <summary>Degrees of the picture from top to bottom, and how many more there are at a run.</summary>
        public const float Field = 68f, RunField = 5f;
        public const float NearPlane = 0.03f;

        /// <summary>Metres walked in two steps, and how much the eyes go up and down with them.</summary>
        public const float Stride = 2.7f, StepHeight = 0.014f, StepSide = 0.009f;
        /// <summary>Metres that the eyes go down in a roll, and degrees that the head leans.</summary>
        public const float RollDepth = 0.72f, RollLean = 7f;

        /// <summary>Cosine of how far from the middle of the screen an arrow still corrects itself: some 14 degrees.</summary>
        public const float BowCone = 0.97f;
        /// <summary>Somebody this close can be reached or used even without looking at it, in metres.</summary>
        public const float AtTheFeet = 0.9f;

        /// <summary>Nearest and farthest place of a new piece of the shelter, in metres from the feet.</summary>
        public const float NearestPiece = 1.4f, FarthestPiece = 3.6f;
        /// <summary>From this look up, the roof is asked for over the own head.</summary>
        public const float RoofLook = -32f;

        public static float ClampLook(float degrees, bool firstPerson, float highest, float lowest) =>
            firstPerson ? Clamp(degrees, HighestLook, LowestLook) : Clamp(degrees, highest - LookFromBehind, lowest - LookFromBehind);

        /// <summary>One step of the way between both views, from 0 behind the survivor to 1 in its eyes.</summary>
        public static float Glide(float share, bool inside, float seconds, bool calm) =>
            calm ? inside ? 1f : 0f : Clamp(share + (inside ? seconds : -seconds) / GlideSeconds, 0f, 1f);

        /// <summary>Begins and ends without a jerk.</summary>
        public static float Ease(float share) => share * share * (3f - 2f * share);

        /// <summary>How low the eyes are at each moment of a roll, from 0 to 1: down at once and up without hurry.</summary>
        public static float Dip(float passed)
        {
            if (passed <= 0f || passed >= 1f) return 0f;
            float half = passed < 0.38f ? passed / 0.38f : (1f - passed) / 0.62f;
            return Ease(half);
        }

        /// <summary>Up and down with each step, twice in every stride.</summary>
        public static float StepUp(float stride) => -Math.Abs((float)Math.Sin(stride * Math.PI));
        /// <summary>To one side and to the other, once in every stride.</summary>
        public static float StepAside(float stride) => (float)Math.Cos(stride * Math.PI);

        /// <summary>
        /// Metres from the feet to the place that is being looked at on the ground. Looking at the horizon
        /// or at the sky gives the farthest place, so a piece never leaves the reach of the hands.
        /// </summary>
        public static float PlaceAhead(float eyesOverGround, float look)
        {
            if (look <= 1f) return FarthestPiece;
            return Clamp(eyesOverGround / (float)Math.Tan(look * Math.PI / 180.0), NearestPiece, FarthestPiece);
        }

        /// <summary>
        /// Of all who can be hit, whoever is nearest the middle of the screen. Distance only decides between
        /// two that are equally centred.
        /// </summary>
        /// <param name="facing">Cosine of the angle between the look and them.</param>
        /// <param name="gap">Metres between both bodies.</param>
        public static float AimScore(float facing, float gap) => (1f - facing) * 6f + Math.Max(0f, gap) * 0.35f;

        /// <summary>The same for what can be taken. Smaller is better.</summary>
        public static float TakeScore(float facing, float distance) => (1f - facing) * 4f + distance * 0.5f;

        /// <summary>Degrees clockwise from ahead to where a blow came from: 0 is in front, 90 is the right and 180 is behind.</summary>
        /// <param name="aheadX">Where the survivor looks, on the ground.</param>
        /// <param name="fromX">Way from the survivor to whoever gave the blow.</param>
        public static float SideOf(float aheadX, float aheadZ, float fromX, float fromZ)
        {
            double angle = (Math.Atan2(fromX, fromZ) - Math.Atan2(aheadX, aheadZ)) * 180.0 / Math.PI;
            while (angle <= -180.0) angle += 360.0;
            while (angle > 180.0) angle -= 360.0;
            return (float)angle;
        }

        /// <summary>How much a mark at the edge calls for attention: whoever is about to hit from behind, the most.</summary>
        public static float Alarm(float metres) => Clamp((9f - metres) / 7f, 0f, 1f);

        private static float Clamp(float value, float least, float most) => value < least ? least : value > most ? most : value;
    }
}
