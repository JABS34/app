using System;
using System.Collections.Generic;
using System.Numerics;

namespace Berneox.Survival
{
    /// <summary>What the hands do while nothing else asks for them.</summary>
    public enum HandMood { Calm, Ready, Running, Struggling, Rolling, Hanging }

    /// <summary>One movement of the hands: from wherever they are, through its poses, and back to rest.</summary>
    public sealed class HandTrack
    {
        internal enum Way { Smooth, Leaving, Arriving }

        internal readonly struct Key
        {
            public readonly float At;
            public readonly HandPose Pose;
            public readonly Way Way;

            public Key(float at, HandPose pose, Way way)
            {
                At = at;
                Pose = pose;
                Way = way;
            }
        }

        private readonly Key[] keys;

        /// <summary>Second in which it lands, or in which one thing is changed for another.</summary>
        public readonly float Contact;
        public readonly float Length;

        internal HandTrack(float contact, float length, params Key[] keys)
        {
            Contact = contact;
            Length = length;
            this.keys = keys;
        }

        /// <param name="from">Where the hands were when it began.</param>
        /// <param name="home">Where they go when it is over.</param>
        public HandPose Sample(in HandPose from, in HandPose home, float time)
        {
            float before = 0f;
            HandPose last = from;
            for (int i = 0; i <= keys.Length; i++)
            {
                bool over = i == keys.Length;
                float at = over ? Length : keys[i].At;
                HandPose next = over ? home : keys[i].Pose;
                if (time < at)
                {
                    float share = Math.Max(0f, (time - before) / (at - before));
                    switch (over ? Way.Smooth : keys[i].Way)
                    {
                        case Way.Smooth: share = FirstPerson.Ease(share); break;
                        case Way.Leaving: share = 1f - (1f - share) * (1f - share); break;
                        case Way.Arriving: share *= (float)Math.Sqrt(share); break;
                    }
                    return HandPose.Lerp(last, next, share);
                }
                last = next;
                before = at;
            }
            return home;
        }
    }

    /// <summary>
    /// Every pose of the hands in first person. The blows come from the same side and land in the same instant as those
    /// of the whole body in art/blender/moves.py, because the moment of the blow is a rule and not a picture.
    /// </summary>
    public static class HandMoves
    {
        private static readonly Dictionary<string, HandTrack>[] Works = new Dictionary<string, HandTrack>[Grips];
        private static readonly HandTrack[,] Blows = new HandTrack[Grips, StrikeCombo.Length + 3];
        private const int Grips = (int)HandGrip.Bow + 1;
        /// <summary>Seconds that the hand takes to go through whatever it hit, and to come back.</summary>
        private const float Through = 0.1f, Back = 0.3f;

        static HandMoves()
        {
            for (int g = 0; g < Grips; g++)
            {
                var grip = (HandGrip)g;
                float windUp = StatsOf(grip).WindUp;
                for (int step = 1; step <= StrikeCombo.Length; step++) Blows[g, step - 1] = Chain(grip, step, windUp);
                Blows[g, StrikeCombo.Length] = Special(grip, BlowStyle.Charge);
                Blows[g, StrikeCombo.Length + 1] = Special(grip, BlowStyle.Spin);
                Blows[g, StrikeCombo.Length + 2] = Falling(grip);
                Works[g] = AllWorks(grip);
            }
        }

        public static HandGrip GripOf(ItemId? weapon)
        {
            switch (weapon)
            {
                case ItemId.Knife: return HandGrip.Knife;
                case ItemId.Bat: return HandGrip.Bat;
                case ItemId.Axe: return HandGrip.Axe;
                case ItemId.Hammer: return HandGrip.Hammer;
                case ItemId.Bow: return HandGrip.Bow;
                default: return HandGrip.Fists;
            }
        }

        private static WeaponStats StatsOf(HandGrip grip)
        {
            switch (grip)
            {
                case HandGrip.Knife: return ItemCatalog.Get(ItemId.Knife).Weapon;
                case HandGrip.Bat: return ItemCatalog.Get(ItemId.Bat).Weapon;
                case HandGrip.Axe: return ItemCatalog.Get(ItemId.Axe).Weapon;
                case HandGrip.Hammer: return ItemCatalog.Get(ItemId.Hammer).Weapon;
                case HandGrip.Bow: return ItemCatalog.Get(ItemId.Bow).Weapon;
                default: return ItemCatalog.Unarmed;
            }
        }

        /// <param name="step">Position of the blow in its chain, from 1 to 3.</param>
        public static HandTrack Blow(HandGrip grip, BlowStyle style, int step)
        {
            int index = style == BlowStyle.Charge ? StrikeCombo.Length : style == BlowStyle.Spin ? StrikeCombo.Length + 1 : style == BlowStyle.Drop ? StrikeCombo.Length + 2 : Math.Max(0, Math.Min(StrikeCombo.Length, step) - 1);
            return Blows[(int)grip, index];
        }

        /// <summary>The movement that goes with a gesture of the whole body, or null when the hands have none.</summary>
        public static HandTrack Work(HandGrip grip, string gesture) => Works[(int)grip].TryGetValue(gesture, out HandTrack track) ? track : null;
        public static IEnumerable<KeyValuePair<string, HandTrack>> WorksOf(HandGrip grip) => Works[(int)grip];

        // ---- At rest ------------------------------------------------------------------------------

        /// <param name="arrows">With the bow: there is an arrow for the string.</param>
        public static HandPose Rest(HandGrip grip, HandMood mood, bool arrows = true)
        {
            // Both hands around the bar of a cable, over the eyes. Whatever they had is put away before.
            if (mood == HandMood.Hanging) return Bare(.15f, .13f, .50f, -.95f, .15f, .05f).Raise(.06f, .02f, 0f).Fist(-.15f, .13f, .50f, .95f, .15f, .05f).RaiseLeft(-.06f, .02f, 0f);
            switch (grip)
            {
                case HandGrip.Knife:
                    switch (mood)
                    {
                        case HandMood.Ready: return Hold(.17f, -.18f, .50f, -.32f, .78f, .54f, -.8f, -.4f, .35f).Fist(-.17f, -.215f, .47f, .55f, .8f, .2f);
                        case HandMood.Running: return Hold(.25f, -.27f, .46f, .10f, .93f, .22f, -.8f, -.2f, .5f).Fist(-.27f, -.33f, .44f, .4f, .9f, .1f);
                        case HandMood.Struggling: return Hold(.15f, -.25f, .50f, -.45f, .72f, .52f, 0f, -.6f, .8f).Fist(-.13f, -.26f, .50f, .5f, .8f, .2f);
                        case HandMood.Rolling: return Hold(.16f, -.27f, .42f, -.70f, .62f, .34f, 0f, -.6f, .8f).Fist(-.15f, -.28f, .42f, .7f, .7f, .1f);
                        default: return Hold(.215f, -.215f, .52f, -.18f, .86f, .47f, -.8f, -.3f, .4f).Fist(-.25f, -.29f, .48f, .5f, .85f, .2f);
                    }
                case HandGrip.Bat:
                    switch (mood)
                    {
                        case HandMood.Ready: return Hold(.155f, -.165f, .50f, .13f, .93f, .33f, -.5f, -.3f, .8f);
                        case HandMood.Running: return Hold(.24f, -.22f, .50f, .44f, .88f, -.16f, -.5f, 0f, .8f);
                        case HandMood.Struggling: return Hold(.11f, -.23f, .50f, -.45f, .82f, .36f, -.5f, -.3f, .8f);
                        case HandMood.Rolling: return Hold(.17f, -.25f, .44f, .55f, .80f, .20f, -.5f, 0f, .8f);
                        default: return Hold(.20f, -.185f, .53f, .27f, .88f, .39f, -.5f, -.2f, .8f);
                    }
                case HandGrip.Axe:
                case HandGrip.Hammer:
                    switch (mood)
                    {
                        case HandMood.Ready: return Hold(.15f, -.165f, .50f, .10f, .92f, .37f, -.55f, -.2f, .8f);
                        case HandMood.Running: return Hold(.25f, -.24f, .52f, .34f, .92f, -.10f, -.6f, 0f, .8f);
                        case HandMood.Struggling: return Hold(.11f, -.24f, .50f, -.42f, .84f, .34f, -.6f, -.2f, .8f);
                        case HandMood.Rolling: return Hold(.17f, -.27f, .44f, .50f, .84f, .18f, -.6f, 0f, .8f);
                        default: return Hold(.20f, -.185f, .54f, .16f, .89f, .42f, -.55f, -.2f, .8f);
                    }
                case HandGrip.Bow:
                    switch (mood)
                    {
                        case HandMood.Ready: return arrows ? Bow(-.01f, -.20f, .72f, .50f, .10f) : Slack(-.12f, -.20f, .64f, .30f);
                        case HandMood.Running: return Slack(-.21f, -.25f, .58f, -.62f);
                        case HandMood.Struggling: return Slack(-.16f, -.26f, .54f, -.40f);
                        case HandMood.Rolling: return Slack(-.18f, -.28f, .48f, -.55f);
                        default: return arrows ? Across(-.15f, -.20f, .62f, -.42f) : Slack(-.15f, -.20f, .62f, -.42f);
                    }
                default:
                    switch (mood)
                    {
                        case HandMood.Ready: return Bare(.155f, -.185f, .48f, -.55f, .80f, .15f).Fist(-.14f, -.155f, .54f, .55f, .80f, .15f);
                        case HandMood.Running: return Bare(.24f, -.27f, .46f, -.35f, .92f, .10f).Fist(-.24f, -.27f, .46f, .35f, .92f, .10f);
                        case HandMood.Struggling: return Bare(.13f, -.25f, .50f, -.60f, .75f, .20f).Fist(-.13f, -.25f, .50f, .60f, .75f, .20f);
                        case HandMood.Rolling: return Bare(.14f, -.27f, .42f, -.75f, .60f, .10f).Fist(-.14f, -.27f, .42f, .75f, .60f, .10f);
                        default: return Bare(.215f, -.245f, .52f, -.45f, .86f, .22f).Fist(-.215f, -.245f, .52f, .45f, .86f, .22f);
                    }
            }
        }

        /// <summary>The right hand around a handle, and the left one just under it.</summary>
        private static HandPose Hold(float x, float y, float z, float alongX, float alongY, float alongZ, float edgeX, float edgeY, float edgeZ) => new HandPose
        {
            Right = new Vector3(x, y, z), RightTurn = HandPose.Aim(alongX, alongY, alongZ, edgeX, edgeY, edgeZ),
            Left = new Vector3(-.25f, -.33f, .48f), LeftTurn = HandPose.Aim(.5f, .85f, .2f, 0f, 0f, 1f)
        };

        private static HandPose Bare(float x, float y, float z, float alongX, float alongY, float alongZ) => Hold(x, y, z, alongX, alongY, alongZ, 0f, 0f, 1f);

        private static HandPose Fist(this HandPose pose, float x, float y, float z, float alongX, float alongY, float alongZ)
        {
            pose.Left = new Vector3(x, y, z);
            pose.LeftTurn = HandPose.Aim(alongX, alongY, alongZ, 0f, 0f, 1f);
            pose.LeftFree = 1f;
            pose.LeftOpen = false;
            return pose;
        }

        /// <summary>The left hand open: where its thumb points and where its fingers do.</summary>
        private static HandPose Palm(this HandPose pose, float x, float y, float z, float thumbX, float thumbY, float thumbZ, float fingersX, float fingersY, float fingersZ)
        {
            pose.Left = new Vector3(x, y, z);
            pose.LeftTurn = HandPose.Aim(thumbX, thumbY, thumbZ, fingersX, fingersY, fingersZ);
            pose.LeftFree = 1f;
            pose.LeftOpen = true;
            return pose;
        }

        private static HandPose RightPalm(this HandPose pose, float x, float y, float z, float thumbX, float thumbY, float thumbZ, float fingersX, float fingersY, float fingersZ)
        {
            pose.Right = new Vector3(x, y, z);
            pose.RightTurn = HandPose.Aim(thumbX, thumbY, thumbZ, fingersX, fingersY, fingersZ);
            pose.RightOpen = true;
            return pose;
        }

        private static HandPose Raise(this HandPose pose, float x, float y, float z)
        {
            pose.RightElbow = new Vector3(x, y, z);
            return pose;
        }

        private static HandPose RaiseLeft(this HandPose pose, float x, float y, float z)
        {
            pose.LeftElbow = new Vector3(x, y, z);
            return pose;
        }

        // ---- The bow --------------------------------------------------------------------------------

        /// <summary>Metres behind the grip where the string rests, and above it where the arrow does.</summary>
        public const float StringBack = 0.11f, ArrowUp = 0.062f;
        /// <summary>Metres from the grip to each end of the string.</summary>
        public const float BowHalf = 0.56f;
        /// <summary>The fingers hold the string under the arrow, or they would cover it.</summary>
        public const float UnderArrow = 0.047f;
        private const float FullDraw = 0.25f;

        /// <summary>The bow in the left hand and the right one on the string.</summary>
        /// <param name="lean">How much its upper end goes to the right, so that it never covers the middle.</param>
        private static HandPose Bow(float x, float y, float z, float lean, float draw)
        {
            HandPose pose = Slack(x, y, z, lean);
            pose.Right = pose.Left + Vector3.Transform(new Vector3(-.012f, ArrowUp - UnderArrow, -StringBack - draw), pose.LeftTurn);
            pose.RightTurn = HandPose.Aim(Vector3.Transform(Vector3.UnitY, pose.LeftTurn), Vector3.UnitZ);
            pose.RightElbow = new Vector3(.02f, .10f * draw / FullDraw, -.06f);
            pose.Arrow = HandArrow.Nocked;
            return pose;
        }

        private static HandPose Slack(float x, float y, float z, float lean)
        {
            HandPose pose = Bare(.22f, -.30f, .44f, -.4f, .88f, .2f);
            pose.Left = new Vector3(x, y, z);
            // The arrow looks at a point far ahead in the middle of the screen.
            pose.LeftTurn = HandPose.Aim(new Vector3(lean, 1f, 0f), new Vector3(-x, -y, 2.4f));
            pose.LeftFree = 1f;
            return pose;
        }

        /// <summary>Between two shots the arrow waits across the bow, held by the right hand.</summary>
        private static HandPose Across(float x, float y, float z, float lean)
        {
            HandPose pose = Slack(x, y, z, lean);
            pose.Right = new Vector3(.17f, -.25f, .47f);
            pose.RightTurn = HandPose.Aim(-.25f, .90f, .30f, 0f, 0f, 1f);
            pose.Arrow = HandArrow.Carried;
            return pose;
        }

        private static HandTrack Shot(float windUp)
        {
            HandPose drawn = Bow(.05f, -.19f, .76f, .55f, FullDraw), loose = drawn;
            loose.Right += new Vector3(.05f, -.01f, -.05f);
            loose.Left += new Vector3(-.012f, .012f, .02f);
            loose.Arrow = HandArrow.None;
            // Another arrow from the back, and to the string.
            HandPose fetch = Slack(-.10f, -.20f, .64f, .10f), bring;
            fetch.Right = new Vector3(.36f, -.38f, .26f);
            fetch.RightElbow = new Vector3(.10f, 0f, -.10f);
            fetch.Arrow = HandArrow.Carried;
            bring = Bow(-.08f, -.20f, .66f, .36f, .06f);
            bring.Right += new Vector3(.07f, -.05f, -.03f);
            bring.Arrow = HandArrow.Carried;
            return Track(windUp, windUp + 0.92f, To(windUp * .82f, drawn, HandTrack.Way.Leaving), To(windUp, drawn), To(windUp + .07f, loose, HandTrack.Way.Leaving), To(windUp + .2f, loose),
                To(windUp + .48f, fetch), To(windUp + .74f, bring));
        }

        // ---- Blows ----------------------------------------------------------------------------------

        private static HandTrack.Key To(float at, HandPose pose, HandTrack.Way way = HandTrack.Way.Smooth) => new HandTrack.Key(at, pose, way);
        private static HandTrack Track(float contact, float length, params HandTrack.Key[] keys) => new HandTrack(contact, length, keys);

        /// <summary>Back for half of the time, and then faster and faster until it lands.</summary>
        private static HandTrack Swing(float contact, HandPose drawn, HandPose landed, HandPose after, float back = Back, float through = Through) =>
            Track(contact, contact + through + back, To(contact * .5f, drawn, HandTrack.Way.Leaving), To(contact, landed, HandTrack.Way.Arriving), To(contact + through, after, HandTrack.Way.Leaving));

        private static HandTrack Chain(HandGrip grip, int step, float windUp)
        {
            switch (grip)
            {
                case HandGrip.Knife: return KnifeBlow(step, windUp);
                case HandGrip.Bat:
                    return step == 1 ? FromRight(windUp, .62f, .0f) : step == 2 ? FromLeft(windUp, .62f, .0f) : FromAbove(windUp, .62f, .36f);
                case HandGrip.Axe:
                    return step == 1 ? FromRight(windUp, .36f, .55f) : step == 2 ? FromLeft(windUp, .36f, .55f) : FromAbove(windUp, .36f, .42f);
                case HandGrip.Hammer:
                    return step == 1 ? FromAbove(windUp, .34f, .42f) : step == 2 ? FromBelow(windUp) : FromAbove(windUp, .34f, .5f);
                case HandGrip.Bow: return Shot(windUp);
                default: return Punch(step, windUp);
            }
        }

        /// <summary>From the right shoulder to the left side.</summary>
        /// <param name="length">Metres from the right hand to the end of the weapon, which lands in the middle of the screen.</param>
        /// <param name="fall">How much of the blow goes down.</param>
        private static HandTrack FromRight(float windUp, float length, float fall)
        {
            HandPose drawn = Hold(.33f, -.10f + fall * .10f, .42f, .48f, .84f, -.26f, -.5f, .2f, .85f).Raise(.04f, .10f, 0f);
            HandPose landed = Centred(.12f, -.20f, length, -.92f, -.12f - fall * .7f, .30f);
            HandPose after = Hold(-.15f, -.21f - fall * .10f, .50f, -.88f, .34f - fall * .75f, .40f, -.35f, -.6f - fall, -.6f);
            return Swing(windUp, drawn, landed, after);
        }

        /// <summary>The way back, from the left side to the right one.</summary>
        private static HandTrack FromLeft(float windUp, float length, float fall)
        {
            HandPose drawn = Hold(-.10f, -.13f + fall * .10f, .46f, -.72f, .70f, -.05f, .6f, .1f, .8f).Raise(-.06f, .02f, 0f);
            HandPose landed = Centred(.05f, -.20f, length, .92f, -.12f - fall * .7f, .30f);
            HandPose after = Hold(.29f, -.21f - fall * .08f, .47f, .84f, .40f - fall * .7f, .38f, .5f, -.6f - fall, -.5f);
            return Swing(windUp, drawn, landed, after);
        }

        /// <summary>Straight down from behind the head.</summary>
        private static HandTrack FromAbove(float windUp, float length, float depth)
        {
            HandPose drawn = Hold(.13f, .03f, .42f, .10f, .74f, -.66f, 0f, .66f, .74f).Raise(.06f, .06f, 0f).RaiseLeft(-.04f, .04f, 0f);
            HandPose landed = Centred(.07f, -.215f, length, -.05f, -.95f, .3f);
            HandPose after = Hold(.06f, -.24f - depth * .22f, .52f, -.04f, .30f - depth * .75f, .95f, 0f, -.95f, 0f).Raise(-.02f, .14f, -.04f).RaiseLeft(.02f, .14f, -.04f);
            return Swing(windUp, drawn, landed, after, .36f, .12f);
        }

        /// <summary>Low and round, from the ground up.</summary>
        private static HandTrack FromBelow(float windUp)
        {
            HandPose drawn = Hold(.30f, -.27f, .46f, .92f, .34f, .20f, -.3f, .5f, .8f);
            HandPose landed = Centred(.12f, -.20f, .34f, -.80f, .45f, .3f);
            HandPose after = Hold(-.12f, -.09f, .52f, -.72f, .66f, .20f, -.5f, .6f, -.4f);
            return Swing(windUp, drawn, landed, after);
        }

        /// <summary>A pose whose weapon ends in the middle of the screen, a metre ahead.</summary>
        private static HandPose Centred(float x, float y, float length, float edgeX, float edgeY, float edgeZ)
        {
            // How deep the hands are comes from how long the weapon is.
            Vector2 aside = new Vector2(x, y + .01f);
            float deep = (float)Math.Sqrt(Math.Max(.03f, length * length - aside.LengthSquared()));
            float z = Math.Min(.62f, .96f - deep);
            return Hold(x, y, z, -x, -y - .01f, deep, edgeX, edgeY, edgeZ).Raise(.02f, -.05f, -.02f);
        }

        private static HandTrack KnifeBlow(int step, float windUp)
        {
            if (step == 1)
                return Swing(windUp, Hold(.33f, -.09f, .44f, .34f, .86f, .10f, -.6f, 0f, .8f).Fist(-.17f, -.21f, .46f, .55f, .8f, .2f), Centred(.10f, -.14f, .25f, -.9f, -.2f, .3f).Fist(-.21f, -.25f, .44f, .55f, .8f, .2f),
                    Hold(-.13f, -.20f, .52f, -.84f, .42f, .34f, -.4f, -.6f, -.4f).Fist(-.24f, -.29f, .42f, .55f, .8f, .2f), .26f, .08f);
            if (step == 2)
                return Swing(windUp, Hold(-.06f, -.12f, .46f, -.80f, .58f, .10f, .6f, 0f, .8f).Fist(-.24f, -.28f, .44f, .55f, .8f, .2f), Centred(.05f, -.14f, .25f, .9f, -.2f, .3f).Fist(-.24f, -.28f, .44f, .55f, .8f, .2f),
                    Hold(.31f, -.18f, .48f, .74f, .60f, .30f, .5f, -.4f, -.5f).Fist(-.22f, -.27f, .44f, .55f, .8f, .2f), .26f, .08f);
            // A lunge with the whole arm.
            HandPose lunge = Hold(.06f, -.125f, .72f, -.13f, .42f, .90f, 0f, -.8f, .4f).Raise(-.02f, -.04f, 0f).Fist(-.27f, -.30f, .40f, .5f, .85f, .1f), stay = lunge;
            stay.Right += new Vector3(.01f, -.015f, -.05f);
            return Swing(windUp, Hold(.24f, -.21f, .36f, -.10f, .66f, .74f, 0f, -.7f, .7f).Fist(-.13f, -.16f, .52f, .55f, .8f, .2f), lunge, stay, .32f, .12f);
        }

        private static HandTrack Punch(int step, float windUp)
        {
            if (step == 1)
                return Swing(windUp, Bare(.16f, -.18f, .46f, -.55f, .8f, .15f).Fist(-.17f, -.17f, .40f, .55f, .8f, .1f), Bare(.18f, -.19f, .44f, -.55f, .8f, .15f).Fist(-.035f, -.075f, .76f, .80f, .60f, 0f),
                    Bare(.18f, -.19f, .44f, -.55f, .8f, .15f).Fist(-.045f, -.09f, .70f, .75f, .65f, 0f), .24f, .07f);
            if (step == 2)
                return Swing(windUp, Bare(.22f, -.17f, .38f, -.5f, .85f, .1f).Fist(-.12f, -.15f, .54f, .55f, .8f, .15f), Bare(.035f, -.07f, .78f, -.82f, .57f, 0f).Fist(-.17f, -.20f, .43f, .55f, .8f, .15f),
                    Bare(.045f, -.085f, .71f, -.78f, .62f, 0f).Fist(-.17f, -.20f, .43f, .55f, .8f, .15f), .26f, .07f);
            // The heavy one comes from below, with the legs.
            return Swing(windUp, Bare(.20f, -.33f, .42f, -.7f, .5f, -.5f).Fist(-.13f, -.16f, .52f, .55f, .8f, .15f), Bare(.04f, -.075f, .62f, -.86f, .28f, -.42f).Raise(-.10f, -.06f, .20f).Fist(-.19f, -.22f, .42f, .55f, .8f, .15f),
                Bare(-.02f, .06f, .58f, -.84f, .10f, -.52f).Raise(-.12f, -.02f, .22f).Fist(-.20f, -.24f, .42f, .55f, .8f, .15f), .34f, .1f);
        }

        /// <summary>Blows that begin from a run or a roll.</summary>
        private static HandTrack Special(HandGrip grip, BlowStyle style)
        {
            bool charge = style == BlowStyle.Charge;
            float windUp = charge ? SpecialBlow.Charge.WindUp : SpecialBlow.Spin.WindUp;
            if (grip == HandGrip.Bow) return Shot(windUp);
            float length = HandLayout.LengthOf(grip) + .03f;
            if (grip == HandGrip.Fists)
                return charge
                    ? Swing(windUp, Bare(.24f, -.16f, .36f, -.45f, .88f, .1f).Fist(-.12f, -.16f, .54f, .55f, .8f, .15f), Bare(.03f, -.065f, .82f, -.84f, .54f, 0f).Fist(-.20f, -.24f, .40f, .55f, .8f, .15f),
                        Bare(.04f, -.085f, .74f, -.80f, .6f, 0f).Fist(-.20f, -.24f, .40f, .55f, .8f, .15f), .34f, .12f)
                    : Swing(windUp, Bare(.40f, -.12f, .46f, -.2f, .95f, .2f).Fist(-.18f, -.20f, .44f, .55f, .8f, .15f), Bare(.05f, -.08f, .72f, -.70f, .70f, .1f).Fist(-.24f, -.24f, .40f, .55f, .8f, .15f),
                        Bare(-.26f, -.15f, .52f, -.75f, .62f, .1f).Raise(-.08f, 0f, 0f).Fist(-.30f, -.29f, .40f, .55f, .8f, .15f), .3f, .12f);
            if (grip == HandGrip.Knife)
                return charge
                    ? Swing(windUp, Hold(.25f, -.17f, .36f, -.06f, .70f, .70f, 0f, -.7f, .7f).Fist(-.12f, -.15f, .54f, .55f, .8f, .2f), Hold(.04f, -.115f, .76f, -.10f, .40f, .92f, 0f, -.8f, .4f).Raise(-.02f, -.04f, 0f).Fist(-.28f, -.30f, .40f, .5f, .85f, .1f),
                        Hold(.05f, -.135f, .70f, -.10f, .42f, .90f, 0f, -.8f, .4f).Raise(-.02f, -.04f, 0f).Fist(-.27f, -.30f, .40f, .5f, .85f, .1f), .34f, .13f)
                    : Swing(windUp, Hold(.42f, -.11f, .46f, .74f, .64f, .20f, -.3f, 0f, .9f).Fist(-.20f, -.22f, .44f, .55f, .8f, .2f), Centred(.05f, -.17f, .25f, -.95f, 0f, .3f).Fist(-.25f, -.25f, .42f, .55f, .8f, .2f),
                        Hold(-.25f, -.16f, .52f, -.80f, .40f, .10f, -.3f, -.5f, -.6f).Fist(-.32f, -.31f, .40f, .55f, .8f, .2f), .3f, .12f);
            if (!charge)
                return Swing(windUp, Hold(.40f, -.12f, .46f, .86f, .48f, .10f, -.2f, 0f, .95f), Centred(.12f, -.18f, length, -.95f, 0f, .3f), Hold(-.24f, -.17f, .50f, -.90f, .36f, .16f, -.2f, -.3f, -.9f).Raise(-.06f, 0f, 0f), .32f, .13f);
            HandPose above = Hold(.12f, .05f, .40f, .10f, .72f, -.68f, 0f, .68f, .72f).Raise(.06f, .06f, 0f).RaiseLeft(-.04f, .04f, 0f);
            HandPose down = Hold(.05f, -.34f, .54f, -.03f, -.05f, .97f, 0f, -.95f, 0f).Raise(-.02f, .16f, -.04f).RaiseLeft(.02f, .16f, -.04f);
            return Swing(windUp, above, Centred(.06f, -.21f, length, -.05f, -.95f, .3f), down, .38f, .14f);
        }

        /// <summary>Over the head for as long as a fall can last.</summary>
        private static HandPose Lifted(HandGrip grip)
        {
            if (grip == HandGrip.Fists) return Bare(.15f, .02f, .44f, -.50f, .80f, -.30f).Fist(-.17f, -.06f, .46f, .55f, .80f, .10f);
            if (grip == HandGrip.Knife) return Hold(.16f, .02f, .43f, .06f, .80f, -.55f, 0f, .55f, .80f).Raise(.05f, .06f, 0f).Fist(-.18f, -.12f, .48f, .55f, .8f, .2f);
            return Hold(.12f, .05f, .40f, .10f, .72f, -.68f, 0f, .68f, .72f).Raise(.06f, .06f, 0f).RaiseLeft(-.04f, .04f, 0f);
        }

        private static HandTrack Falling(HandGrip grip)
        {
            if (grip == HandGrip.Bow) return Shot(SpecialBlow.Spin.WindUp);
            HandPose up = Lifted(grip);
            return Track(.16f, Leaps.LongestDrop + .3f, To(.16f, up, HandTrack.Way.Leaving), To(Leaps.LongestDrop, up));
        }

        /// <summary>The end of a falling blow: it begins when the feet touch the ground.</summary>
        private static HandTrack Slam(HandGrip grip)
        {
            float length = HandLayout.LengthOf(grip) + .03f;
            HandPose down = grip == HandGrip.Fists ? Bare(.05f, -.20f, .62f, -.70f, .20f, -.65f).Fist(-.21f, -.26f, .42f, .55f, .8f, .15f)
                : grip == HandGrip.Knife ? Centred(.05f, -.22f, length, 0f, -.95f, .3f).Fist(-.24f, -.28f, .42f, .55f, .8f, .2f) : Centred(.06f, -.21f, length, -.05f, -.95f, .3f);
            HandPose rest = down;
            rest.Right += new Vector3(0f, -.05f, -.02f);
            if (HandLayout.NeedsBoth(grip)) rest = Hold(.05f, -.34f, .54f, -.03f, -.05f, .97f, 0f, -.95f, 0f).Raise(-.02f, .16f, -.04f).RaiseLeft(.02f, .16f, -.04f);
            return Track(.07f, .56f, To(.07f, down, HandTrack.Way.Arriving), To(.20f, rest, HandTrack.Way.Leaving));
        }

        // ---- Work and the rest ------------------------------------------------------------------------

        private static Dictionary<string, HandTrack> AllWorks(HandGrip grip)
        {
            HandPose rest = Rest(grip, HandMood.Calm);
            // The hand that holds something stays where it is, a little lower, while the other one works.
            HandPose low = rest;
            low.Right += new Vector3(.05f, -.06f, -.03f);
            bool bow = grip == HandGrip.Bow, bare = grip == HandGrip.Fists;
            const float hit = SurvivorMoves.WorkContact;
            var all = new Dictionary<string, HandTrack>();
            if (HandLayout.NeedsBoth(grip))
            {
                float length = HandLayout.LengthOf(grip) + .03f;
                HandPose bite = Centred(.12f, -.20f, length, -.9f, -.25f, .3f), pull = bite;
                pull.Right += new Vector3(.02f, .015f, -.01f);
                all["Chop"] = Swing(hit, Hold(.33f, -.10f, .44f, .52f, .80f, -.28f, -.5f, .2f, .85f).Raise(.04f, .10f, 0f), bite, pull, .24f, .09f);
                HandPose down = Centred(.06f, -.23f, length, 0f, -.95f, .3f), bounce = down;
                bounce.Right += new Vector3(.01f, .05f, -.03f);
                bounce.RightTurn = HandPose.Aim(-.04f, .72f, .70f, 0f, -.7f, .7f);
                all["Mine"] = Swing(hit, Hold(.14f, -.0f, .42f, .12f, .80f, -.58f, 0f, .6f, .8f).Raise(.06f, .06f, 0f).RaiseLeft(-.04f, .04f, 0f), down, bounce, .24f, .08f);
            }
            if (grip == HandGrip.Knife)
                all["Hack"] = Swing(hit, Hold(.24f, -.03f, .42f, .20f, .90f, -.20f, 0f, .2f, .9f).Fist(-.20f, -.25f, .48f, .5f, .8f, .2f), Centred(.07f, -.16f, .25f, -.4f, -.9f, .2f).Fist(-.20f, -.26f, .47f, .5f, .8f, .2f),
                    Hold(.07f, -.20f, .56f, -.20f, .50f, .84f, -.4f, -.9f, .2f).Fist(-.20f, -.26f, .47f, .5f, .8f, .2f), .24f, .07f);

            HandPose Other(float x, float y, float z, float thumbX, float thumbY, float thumbZ, float fingersX, float fingersY, float fingersZ)
            {
                // With the bow in the left one, the right hand does everything else.
                if (!bow) return low.Palm(-x, y, z, -thumbX, thumbY, thumbZ, -fingersX, fingersY, fingersZ);
                HandPose pose = Slack(-.19f, -.25f, .60f, -.2f);
                return pose.RightPalm(x, y, z, thumbX, thumbY, thumbZ, fingersX, fingersY, fingersZ);
            }

            HandPose Both(float x, float y, float z, float fingersX, float fingersY)
            {
                HandPose pose = Other(x, y, z, -.55f, .82f, 0f, fingersX, fingersY, 1f);
                return bare ? pose.RightPalm(x, y - .01f, z - .04f, -.55f, .82f, 0f, fingersX, fingersY, 1f) : pose;
            }

            all["Gather"] = Track(.16f, .62f, To(.16f, Both(.09f, -.21f, .68f, -.1f, -.25f)), To(.27f, Both(.12f, -.27f, .50f, -.1f, -.05f)), To(.38f, Both(.05f, -.22f, .66f, -.15f, -.25f)), To(.48f, Both(.12f, -.29f, .46f, -.1f, -.05f)));
            all["Search"] = Track(.16f, .78f, To(.16f, Both(.08f, -.22f, .66f, .1f, -.35f)), To(.30f, Both(.15f, -.23f, .70f, .2f, -.3f)), To(.46f, Both(.03f, -.24f, .62f, -.2f, -.35f)), To(.58f, Both(.12f, -.28f, .48f, 0f, -.1f)));
            // Bare hands: hold with both and pull with the weight of the body.
            HandPose hold = Both(.09f, -.17f, .72f, -.15f, -.1f), tug = Both(.12f, -.26f, .47f, -.15f, .1f);
            all["Tug"] = Track(hit, .56f, To(.10f, hold, HandTrack.Way.Leaving), To(hit, hold), To(hit + .1f, tug, HandTrack.Way.Leaving));
            all["PickUp"] = Track(.17f, .52f, To(.17f, Other(.10f, -.31f, .62f, -.7f, .6f, .2f, -.1f, -.55f, 1f)), To(.24f, Other(.09f, -.33f, .60f, -.7f, .6f, .2f, -.1f, -.55f, 1f)), To(.38f, Other(.14f, -.29f, .42f, -.7f, .7f, 0f, -.2f, .1f, 1f)));
            all["Push"] = Track(.2f, .5f, To(.09f, Other(.14f, -.18f, .46f, -.95f, .1f, 0f, -.05f, .85f, .5f)), To(.2f, Other(.05f, -.09f, .72f, -.95f, .1f, 0f, -.05f, .95f, .3f), HandTrack.Way.Arriving), To(.28f, Other(.05f, -.10f, .70f, -.95f, .1f, 0f, -.05f, .95f, .3f)));
            all["Repair"] = Knocks(grip, low);
            HandPose bite1 = Other(.055f, -.135f, .30f, -.85f, .45f, .1f, -.45f, .80f, .15f), bite2 = Other(.06f, -.165f, .33f, -.85f, .45f, .1f, -.45f, .80f, .20f);
            all["Eat"] = Track(.28f, .84f, To(.26f, bite1), To(.36f, bite2), To(.48f, bite1), To(.60f, bite2));
            // Out of sight, and back with another thing in the hand.
            HandPose under = rest;
            under.Right += new Vector3(.06f, -.34f, -.10f);
            under.Left += new Vector3(-.03f, bow ? -.44f : -.10f, -.06f);
            under.Arrow = HandArrow.None;
            all["Draw"] = Track(.13f, .42f, To(.13f, under, HandTrack.Way.Leaving));
            HandPose up = rest, shake;
            up.Right += new Vector3(-.03f, .13f, .04f);
            if (bow) up.Left += new Vector3(0f, .10f, .02f);
            up.Arrow = HandArrow.None;
            shake = up;
            shake.Right += new Vector3(.005f, -.05f, -.01f);
            all["Cheer"] = Track(.2f, .95f, To(.2f, up, HandTrack.Way.Leaving), To(.36f, shake), To(.50f, up), To(.64f, shake));
            HandPose closed = rest, opened = rest;
            closed.Right = rest.Right * .75f + new Vector3(0f, -.05f, .06f);
            opened.Right += new Vector3(.08f, .10f, .02f);
            if (!HandLayout.NeedsBoth(grip))
            {
                closed.Left = new Vector3(-closed.Right.X, closed.Right.Y, closed.Right.Z);
                opened.Left += new Vector3(-.07f, .11f, .02f);
            }
            closed.Arrow = opened.Arrow = HandArrow.None;
            // Off the ground: the arms go up with the body, and one hand leans on whatever is gone over.
            HandPose risen = rest, sunk = rest;
            risen.Right += new Vector3(.02f, .06f, .01f);
            risen.Left += new Vector3(-.02f, bow ? .05f : .06f, .01f);
            sunk.Right += new Vector3(.01f, -.05f, -.02f);
            sunk.Left += new Vector3(-.01f, -.05f, -.02f);
            all["Jump"] = Track(.12f, .82f, To(.12f, risen, HandTrack.Way.Leaving), To(.40f, risen), To(.62f, rest), To(.70f, sunk));
            all["Land"] = Track(.07f, .34f, To(.07f, sunk, HandTrack.Way.Leaving));
            HandPose lean = Other(.17f, -.25f, .56f, -.92f, .2f, 0f, -.1f, .1f, 1f), pushed = Other(.22f, -.36f, .40f, -.92f, .2f, 0f, -.1f, .0f, 1f);
            all["Vault"] = Track(.10f, .56f, To(.10f, lean, HandTrack.Way.Leaving), To(.30f, pushed));
            if (!bow) all["Slam"] = Slam(grip);
            all["Fury"] = Track(.26f, .84f, To(.13f, closed), To(.26f, opened, HandTrack.Way.Leaving), To(.40f, opened), To(.55f, opened));
            return all;
        }

        /// <summary>Three short knocks on a nail that the other hand holds.</summary>
        private static HandTrack Knocks(HandGrip grip, HandPose low)
        {
            if (grip == HandGrip.Bow)
            {
                HandPose away = Slack(-.21f, -.27f, .58f, -.3f), near = away;
                near.Right = new Vector3(.07f, -.16f, .66f);
                away.Right = new Vector3(.13f, -.18f, .52f);
                return Three(away, near);
            }
            float reach = Math.Min(.36f, HandLayout.LengthOf(grip) + .03f);
            HandPose nail = grip == HandGrip.Fists ? Bare(.05f, -.14f, .68f, -.7f, .7f, 0f) : Centred(.11f, -.20f, reach, -.6f, -.7f, .3f), lifted = nail;
            lifted.Right += new Vector3(.06f, .05f, -.10f);
            if (grip != HandGrip.Fists) lifted.RightTurn = HandPose.Aim(.10f, .95f, .25f, -.4f, -.2f, .9f);
            HandPose Holding(HandPose pose) => pose.Palm(-.10f, -.20f, .66f, .6f, .8f, 0f, .25f, -.05f, 1f);
            return Three(Holding(lifted), Holding(nail));
        }

        private static HandTrack Three(HandPose away, HandPose near) => Track(.11f, .78f, To(.06f, away), To(.11f, near), To(.23f, away), To(.34f, near, HandTrack.Way.Arriving),
            To(.46f, away), To(.57f, near, HandTrack.Way.Arriving));
    }

    /// <summary>What both hands are doing now: they follow their mood until a movement takes them away.</summary>
    public sealed class HandMotion
    {
        private const float Sharpness = 9f;

        private HandPose home, from;
        private HandTrack track;
        private float since, heldAt, held;

        public HandPose Pose { get; private set; }
        public bool IsBusy => track != null;
        /// <summary>Seconds since the movement began, without those that it stood still.</summary>
        public float Passed(float now) => now < heldAt + held ? heldAt - since : now - since - held;

        /// <summary>At once in that pose.</summary>
        public void Place(in HandPose pose)
        {
            home = from = Pose = pose;
            track = null;
        }

        public void Play(HandTrack next, float now)
        {
            if (next == null) return;
            from = Pose;
            track = next;
            since = now;
            held = 0f;
            heldAt = now;
        }

        /// <summary>The weapon meets something and stays there for an instant.</summary>
        public void Stop(float now, float seconds)
        {
            if (track == null) return;
            // Exactly in the blow, although this frame came a little later.
            since = Math.Max(since, now - held - track.Contact);
            heldAt = now;
            // What it had already waited has to go on counting.
            since += held;
            held = seconds;
        }

        public void Cancel()
        {
            if (track == null) return;
            home = Pose;
            track = null;
        }

        /// <param name="rest">Where the hands want to be when nothing else moves them.</param>
        public void Advance(float now, float seconds, in HandPose rest)
        {
            HandArrow arrow = rest.Arrow;
            home = HandPose.Lerp(home, rest, 1f - (float)Math.Exp(-Sharpness * seconds));
            home.Arrow = arrow;
            home.RightOpen = rest.RightOpen;
            home.LeftOpen = rest.LeftOpen;
            if (track == null)
            {
                Pose = home;
                return;
            }
            float time = Passed(now);
            Pose = track.Sample(from, home, time);
            if (time >= track.Length) track = null;
        }
    }
}
