using System;
using System.Numerics;

namespace Berneox.Survival
{
    /// <summary>What the hands of the first person hold.</summary>
    public enum HandGrip { Fists, Knife, Bat, Axe, Hammer, Bow, Pickaxe }

    /// <summary>Where the arrow is.</summary>
    public enum HandArrow { None, Carried, Nocked }

    /// <summary>
    /// Both hands at one moment. Metres and directions are those of the eyes: X to the right, Y up and Z ahead.
    /// What is held goes along the Y of its turn, and its edge along the Z.
    /// </summary>
    public struct HandPose
    {
        public Vector3 Right, Left;
        public Quaternion RightTurn, LeftTurn;
        /// <summary>Metres that each elbow leaves its usual place, which is out of the screen.</summary>
        public Vector3 RightElbow, LeftElbow;
        /// <summary>0 with the left hand on the same handle as the right one, 1 with it on its own.</summary>
        public float LeftFree;
        public bool RightOpen, LeftOpen;
        public HandArrow Arrow;

        /// <summary>One turn from where the length of a thing points and where its edge does.</summary>
        public static Quaternion Aim(float alongX, float alongY, float alongZ, float edgeX, float edgeY, float edgeZ) =>
            Aim(new Vector3(alongX, alongY, alongZ), new Vector3(edgeX, edgeY, edgeZ));

        public static Quaternion Aim(Vector3 along, Vector3 edge)
        {
            Vector3 y = Vector3.Normalize(along);
            Vector3 z = edge - y * Vector3.Dot(edge, y);
            if (z.LengthSquared() < 1e-6f) z = Math.Abs(y.Y) < 0.9f ? Vector3.UnitY - y * y.Y : Vector3.UnitZ - y * y.Z;
            z = Vector3.Normalize(z);
            Vector3 x = Vector3.Cross(y, z);
            return FromAxes(x, y, z);
        }

        private static Quaternion FromAxes(Vector3 x, Vector3 y, Vector3 z)
        {
            float trace = x.X + y.Y + z.Z;
            Quaternion q;
            if (trace > 0f)
            {
                float s = (float)Math.Sqrt(trace + 1f) * 2f;
                q = new Quaternion((y.Z - z.Y) / s, (z.X - x.Z) / s, (x.Y - y.X) / s, 0.25f * s);
            }
            else if (x.X > y.Y && x.X > z.Z)
            {
                float s = (float)Math.Sqrt(1f + x.X - y.Y - z.Z) * 2f;
                q = new Quaternion(0.25f * s, (y.X + x.Y) / s, (z.X + x.Z) / s, (y.Z - z.Y) / s);
            }
            else if (y.Y > z.Z)
            {
                float s = (float)Math.Sqrt(1f + y.Y - x.X - z.Z) * 2f;
                q = new Quaternion((y.X + x.Y) / s, 0.25f * s, (z.Y + y.Z) / s, (z.X - x.Z) / s);
            }
            else
            {
                float s = (float)Math.Sqrt(1f + z.Z - x.X - y.Y) * 2f;
                q = new Quaternion((z.X + x.Z) / s, (z.Y + y.Z) / s, 0.25f * s, (x.Y - y.X) / s);
            }
            return Quaternion.Normalize(q);
        }

        public static HandPose Lerp(in HandPose a, in HandPose b, float share)
        {
            HandPose result = share < 0.5f ? a : b;
            result.Right = Vector3.Lerp(a.Right, b.Right, share);
            result.Left = Vector3.Lerp(a.Left, b.Left, share);
            result.RightTurn = Quaternion.Slerp(a.RightTurn, b.RightTurn, share);
            result.LeftTurn = Quaternion.Slerp(a.LeftTurn, b.LeftTurn, share);
            result.RightElbow = Vector3.Lerp(a.RightElbow, b.RightElbow, share);
            result.LeftElbow = Vector3.Lerp(a.LeftElbow, b.LeftElbow, share);
            result.LeftFree = a.LeftFree + (b.LeftFree - a.LeftFree) * share;
            // An arrow that leaves the string is gone at once. A new one appears when the hand has gone for it, and is on the string a little before arriving.
            result.Arrow = share >= 1f || a.Arrow == HandArrow.Carried && share > 0.6f ? b.Arrow : a.Arrow < b.Arrow ? a.Arrow : b.Arrow;
            return result;
        }
    }

    /// <summary>Place and turn of one part, in metres from the eyes.</summary>
    public struct HandPart
    {
        public Vector3 At;
        public Quaternion Turn;

        public HandPart(Vector3 at, Quaternion turn)
        {
            At = at;
            Turn = turn;
        }

        public Vector3 Point(float x, float y, float z) => At + Vector3.Transform(new Vector3(x, y, z), Turn);
        public Vector3 Way(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Turn);
    }

    /// <summary>
    /// From a pose to every part on the screen. The forearms always leave towards the elbows, below the screen, and the
    /// fists turn around the handle until they agree with them: that way there is never a wrist cut in the air.
    /// </summary>
    public struct HandLayout
    {
        /// <summary>Where a sleeve begins, from the middle of the fist. The same as in art/blender/hands.py.</summary>
        public static readonly Vector3 Wrist = new Vector3(0.004f, -0.004f, -0.082f);
        /// <summary>Metres of a sleeve, and its thickness at the end that must never be seen.</summary>
        public const float SleeveLength = 0.67f, SleeveRadius = 0.08f;
        public static readonly Vector3 RightElbow = new Vector3(0.36f, -0.54f, 0.02f), LeftElbow = new Vector3(-0.36f, -0.54f, 0.02f);

        // Degrees that a handle may cross the palm, and how much the knuckles look for the natural place.
        private const float MostLean = 26f, Habit = 0.6f;
        /// <summary>Degrees that a wrist bends. From there on it is the elbow that moves.</summary>
        public const float MostBend = 70f;

        public HandPart Item, RightHand, LeftHand, RightSleeve, LeftSleeve;
        /// <summary>With the bow: the arrow, that begins in the string, and the middle of the string itself.</summary>
        public HandPart Arrow;
        public Vector3 Notch;

        /// <summary>Metres along the handle from its origin to the right hand, and from there down to the left one.</summary>
        public static float SlideOf(HandGrip grip) => grip == HandGrip.Axe || grip == HandGrip.Pickaxe ? 0.13f : grip == HandGrip.Hammer ? 0.12f : grip == HandGrip.Bat ? 0.08f : 0f;
        public const float BetweenHands = 0.135f;
        public static bool NeedsBoth(HandGrip grip) => grip == HandGrip.Bat || grip == HandGrip.Axe || grip == HandGrip.Hammer || grip == HandGrip.Pickaxe;
        /// <summary>Metres from the right hand to the end that does the damage.</summary>
        public static float LengthOf(HandGrip grip)
        {
            switch (grip)
            {
                case HandGrip.Knife: return 0.24f;
                case HandGrip.Bat: return 0.62f;
                case HandGrip.Axe: return 0.33f;
                case HandGrip.Pickaxe: return 0.38f;
                case HandGrip.Hammer: return 0.31f;
                default: return 0.05f;
            }
        }

        public static HandLayout Of(HandGrip grip, in HandPose pose)
        {
            var layout = new HandLayout();
            bool bow = grip == HandGrip.Bow, armed = grip != HandGrip.Fists;
            Vector3 along = Vector3.Transform(Vector3.UnitY, pose.RightTurn);
            Vector3 left = Vector3.Lerp(pose.Right - along * BetweenHands, pose.Left, pose.LeftFree);
            Quaternion leftTurn = pose.LeftFree >= 1f ? pose.LeftTurn : pose.LeftFree <= 0f ? pose.RightTurn : Quaternion.Slerp(pose.RightTurn, pose.LeftTurn, pose.LeftFree);
            layout.Item = bow ? new HandPart(pose.Left, pose.LeftTurn) : new HandPart(pose.Right - along * SlideOf(grip), pose.RightTurn);
            layout.RightHand = Hand(pose.Right, pose.RightTurn, RightElbow + pose.RightElbow, 1f, armed, pose.RightOpen);
            layout.LeftHand = Hand(left, leftTurn, LeftElbow + pose.LeftElbow, -1f, bow || pose.LeftFree < 0.5f, pose.LeftOpen);
            layout.RightSleeve = Sleeve(layout.RightHand, RightElbow + pose.RightElbow, 1f);
            layout.LeftSleeve = Sleeve(layout.LeftHand, LeftElbow + pose.LeftElbow, -1f);
            if (!bow) return layout;
            Vector3 fingers = pose.Right + Vector3.Transform(new Vector3(0f, HandMoves.UnderArrow, 0f), pose.RightTurn);
            layout.Arrow = new HandPart(fingers, LookAlong(layout.Item.Point(-.012f, HandMoves.ArrowUp, 0f) - fingers, layout.Item.Way(0f, 1f, 0f)));
            layout.Notch = pose.Arrow == HandArrow.Nocked ? fingers : layout.Item.Point(0f, 0f, -HandMoves.StringBack);
            return layout;
        }

        private static HandPart Hand(Vector3 at, Quaternion turn, Vector3 elbow, float side, bool holds, bool open)
        {
            // An open hand is where its pose says; a closed one follows the forearm.
            if (open) return new HandPart(at, turn);
            Vector3 along = Vector3.Transform(Vector3.UnitY, turn), arm = Vector3.Normalize(at - elbow);
            float share = Vector3.Dot(along, arm);
            Vector3 aside = along - arm * share;
            if (aside.LengthSquared() < 1e-4f) aside = Vector3.UnitY - arm * arm.Y;
            aside = Vector3.Normalize(aside);
            double angle = Math.Acos(Math.Max(-1f, Math.Min(1f, share))) * 180.0 / Math.PI;
            // No handle is square to the forearm: it crosses the palm.
            double most = holds ? MostLean : 90.0;
            double leant = angle < 90.0 ? Math.Min(90.0, angle + most) : Math.Max(90.0, angle - most);
            double radians = leant * Math.PI / 180.0;
            Vector3 y = arm * (float)Math.Cos(radians) + aside * (float)Math.Sin(radians);
            Vector3 knuckles = holds ? arm + new Vector3(-0.1f * side, -0.89f, 0.45f) * Habit : arm;
            return new HandPart(at, HandPose.Aim(y, knuckles));
        }

        private static HandPart Sleeve(HandPart hand, Vector3 elbow, float side)
        {
            Vector3 wrist = hand.Point(Wrist.X * side, Wrist.Y, Wrist.Z);
            Vector3 up = hand.Way(0f, 1f, 0f);
            Vector3 way = Vector3.Normalize(wrist - elbow), ahead = hand.Way(0f, 0f, 1f);
            float share = Vector3.Dot(way, ahead);
            double most = MostBend * Math.PI / 180.0;
            if (share < Math.Cos(most))
            {
                Vector3 aside = way - ahead * share;
                if (aside.LengthSquared() < 1e-6f) aside = -up;
                way = ahead * (float)Math.Cos(most) + Vector3.Normalize(aside) * (float)Math.Sin(most);
            }
            return new HandPart(wrist, LookAlong(way, up));
        }

        /// <summary>A turn whose Z goes along the way and whose Y stays as near as it can to the one given.</summary>
        public static Quaternion LookAlong(Vector3 way, Vector3 up)
        {
            Vector3 z = Vector3.Normalize(way);
            Vector3 y = up - z * Vector3.Dot(up, z);
            if (y.LengthSquared() < 1e-6f) y = Vector3.UnitY - z * z.Y;
            return HandPose.Aim(y, z);
        }

        /// <summary>The end of a sleeve that must stay out of the picture.</summary>
        public static Vector3 EndOf(HandPart sleeve) => sleeve.Point(0f, 0f, -SleeveLength);
    }
}
