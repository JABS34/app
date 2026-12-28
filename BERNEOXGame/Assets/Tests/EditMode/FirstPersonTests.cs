using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class FirstPersonTests
    {
        private static readonly HandGrip[] Grips = (HandGrip[])Enum.GetValues(typeof(HandGrip));
        private static readonly HandMood[] Moods = (HandMood[])Enum.GetValues(typeof(HandMood));
        private const float Frame = 1f / 60f;

        // ---- Looking --------------------------------------------------------------------------------

        [Test]
        public void EyesGoFurtherUpAndDownThanTheViewFromBehind()
        {
            Assert.That(FirstPerson.ClampLook(-90f, true, 8f, 48f), Is.EqualTo(-65f));
            Assert.That(FirstPerson.ClampLook(90f, true, 8f, 48f), Is.EqualTo(70f));
            Assert.That(FirstPerson.ClampLook(-90f, false, 8f, 48f) + FirstPerson.LookFromBehind, Is.EqualTo(8f));
            Assert.That(FirstPerson.ClampLook(90f, false, 8f, 48f) + FirstPerson.LookFromBehind, Is.EqualTo(48f));
        }

        [Test]
        public void TheWayBetweenBothViewsLastsAThirdOfASecondAndIsACutForWhoeverAskedForCalm()
        {
            float share = 0f, seconds = 0f, last = 0f;
            while (share < 1f)
            {
                share = FirstPerson.Glide(share, true, Frame, false);
                seconds += Frame;
                Assert.That(FirstPerson.Ease(share), Is.GreaterThanOrEqualTo(last));
                last = FirstPerson.Ease(share);
            }
            Assert.That(seconds, Is.EqualTo(FirstPerson.GlideSeconds).Within(0.03f));
            Assert.That(FirstPerson.Glide(0f, true, Frame, true), Is.EqualTo(1f));
            Assert.That(FirstPerson.Glide(1f, false, Frame, true), Is.EqualTo(0f));
            // Half way it can be sent back, and it comes from where it was.
            Assert.That(FirstPerson.Glide(0.5f, false, Frame, false), Is.EqualTo(0.5f - Frame / FirstPerson.GlideSeconds).Within(1e-4f));
        }

        [Test]
        public void ARollLowersTheEyesAndBringsThemBack()
        {
            Assert.That(FirstPerson.Dip(0f), Is.EqualTo(0f));
            Assert.That(FirstPerson.Dip(1f), Is.EqualTo(0f));
            Assert.That(FirstPerson.Dip(0.38f), Is.EqualTo(1f).Within(1e-4f));
            for (float t = 0f; t < 1f; t += 0.01f) Assert.That(Math.Abs(FirstPerson.Dip(t + 0.01f) - FirstPerson.Dip(t)), Is.LessThan(0.05f));
        }

        [Test]
        public void APieceGoesWhereTheEyesLookAndNeverOutOfReach()
        {
            Assert.That(FirstPerson.PlaceAhead(1.62f, 45f), Is.EqualTo(1.62f).Within(1e-3f));
            Assert.That(FirstPerson.PlaceAhead(1.62f, 70f), Is.EqualTo(FirstPerson.NearestPiece));
            foreach (float look in new[] { -65f, -5f, 0f, 1f, 3f, 10f }) Assert.That(FirstPerson.PlaceAhead(1.62f, look), Is.EqualTo(FirstPerson.FarthestPiece), look.ToString());
            float last = FirstPerson.FarthestPiece;
            for (float look = 1f; look <= 70f; look += 1f)
            {
                float place = FirstPerson.PlaceAhead(1.62f, look);
                Assert.That(place, Is.LessThanOrEqualTo(last));
                last = place;
            }
        }

        [Test]
        public void WhoeverIsInTheMiddleOfTheScreenIsChosenBeforeWhoeverIsNearer()
        {
            float centred = FirstPerson.AimScore(1f, 1.2f), aside = FirstPerson.AimScore(0.8f, 0.1f);
            Assert.That(centred, Is.LessThan(aside));
            Assert.That(FirstPerson.AimScore(1f, 0.2f), Is.LessThan(FirstPerson.AimScore(1f, 0.9f)));
            Assert.That(FirstPerson.TakeScore(1f, 2f), Is.LessThan(FirstPerson.TakeScore(0.5f, 1f)));
        }

        [Test]
        public void ABlowIsShownOnTheSideThatItCameFrom()
        {
            // Looking north (0, 1).
            Assert.That(FirstPerson.SideOf(0f, 1f, 0f, 3f), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(FirstPerson.SideOf(0f, 1f, 2f, 0f), Is.EqualTo(90f).Within(1e-3f));
            Assert.That(FirstPerson.SideOf(0f, 1f, -2f, 0f), Is.EqualTo(-90f).Within(1e-3f));
            Assert.That(Math.Abs(FirstPerson.SideOf(0f, 1f, 0f, -2f)), Is.EqualTo(180f).Within(1e-3f));
            // Looking east, somebody in the north is at the left.
            Assert.That(FirstPerson.SideOf(1f, 0f, 0f, 5f), Is.EqualTo(-90f).Within(1e-3f));
            Assert.That(FirstPerson.Alarm(1.5f), Is.EqualTo(1f));
            Assert.That(FirstPerson.Alarm(20f), Is.EqualTo(0f));
        }

        // ---- Hands ----------------------------------------------------------------------------------

        [Test]
        public void EveryBlowOfTheHandsLandsInTheInstantOfTheRules()
        {
            foreach (HandGrip grip in Grips)
            {
                ItemId? weapon = WeaponOf(grip);
                WeaponStats stats = weapon.HasValue ? ItemCatalog.Get(weapon.Value).Weapon : ItemCatalog.Unarmed;
                Assert.That(HandMoves.GripOf(weapon), Is.EqualTo(grip));
                for (int step = 1; step <= StrikeCombo.Length; step++)
                    Assert.That(HandMoves.Blow(grip, BlowStyle.Chain, step).Contact, Is.EqualTo(stats.WindUp), grip + " " + step);
                Assert.That(HandMoves.Blow(grip, BlowStyle.Charge, 0).Contact, Is.EqualTo(SpecialBlow.Charge.WindUp));
                Assert.That(HandMoves.Blow(grip, BlowStyle.Spin, 0).Contact, Is.EqualTo(SpecialBlow.Spin.WindUp));
                if (grip != HandGrip.Bow && grip != HandGrip.Hammer) Assert.That(HandMoves.Work(grip, grip == HandGrip.Fists ? "Tug" : grip == HandGrip.Knife ? "Hack" : "Chop").Contact, Is.EqualTo(SurvivorMoves.WorkContact));
            }
        }

        [Test]
        public void ABlowLandsInTheMiddleOfTheScreen()
        {
            foreach (HandGrip grip in Grips)
            {
                if (grip == HandGrip.Bow) continue;
                HandPose rest = HandMoves.Rest(grip, HandMood.Ready);
                foreach ((string name, HandTrack track) in Tracks(grip))
                {
                    if (!name.StartsWith("Golpe") && name != "Chop" && name != "Mine" && name != "Hack") continue;
                    HandLayout layout = HandLayout.Of(grip, track.Sample(rest, rest, track.Contact));
                    Vector3 end = grip != HandGrip.Fists ? layout.Item.Point(0f, HandLayout.SlideOf(grip) + HandLayout.LengthOf(grip), 0f)
                        : layout.RightHand.At.Z > layout.LeftHand.At.Z ? layout.RightHand.At : layout.LeftHand.At;
                    double off = Math.Atan2(Math.Sqrt(end.X * end.X + end.Y * end.Y), end.Z) * 180.0 / Math.PI;
                    Assert.That(off, Is.LessThan(8.0), $"{grip} {name}: {end}");
                    Assert.That(end.Z, Is.GreaterThan(0.55f), $"{grip} {name}");
                }
            }
        }

        [Test]
        public void NoPoseShowsASleeveCutInTheAirOrABrokenWrist()
        {
            var wrong = new List<string>();
            foreach (HandGrip grip in Grips)
                foreach (HandMood mood in Moods)
                    foreach (bool arrows in new[] { true, false })
                    {
                        HandPose rest = HandMoves.Rest(grip, mood, arrows);
                        See(grip, rest, $"{grip} {mood}", wrong);
                        foreach ((string name, HandTrack track) in Tracks(grip))
                            for (float time = 0f; time <= track.Length; time += Frame)
                                See(grip, track.Sample(rest, rest, time), $"{grip} {mood} {name} {time:0.00}", wrong);
                    }
            Tell(wrong);
        }

        /// <summary>All that is wrong at once, a line each, because one figure usually mends several.</summary>
        private static void Tell(List<string> wrong) =>
            Assert.That(wrong, Is.Empty, wrong.Count + " wrong:\nFailed " + string.Join("\nFailed ", wrong.GetRange(0, Math.Min(18, wrong.Count))));

        private static void See(HandGrip grip, in HandPose pose, string name, List<string> wrong)
        {
            HandLayout layout = HandLayout.Of(grip, pose);
            Limb(layout.RightHand, layout.RightSleeve, grip == HandGrip.Fists || pose.RightOpen, name + " derecha", wrong);
            Limb(layout.LeftHand, layout.LeftSleeve, pose.LeftOpen || grip != HandGrip.Bow && pose.LeftFree >= 0.5f, name + " izquierda", wrong);
        }

        private static void Limb(HandPart hand, HandPart sleeve, bool empty, string name, List<string> wrong)
        {
            if (hand.At.Z < 0.2f) wrong.Add(name + ": too near, " + hand.At);
            // The end of the sleeve, with its thickness, is out of the widest picture that there is.
            Vector3 end = HandLayout.EndOf(sleeve);
            double half = (FirstPerson.Field + FirstPerson.RunField) * 0.5 * Math.PI / 180.0;
            double below = -end.Y * Math.Cos(half) - end.Z * Math.Sin(half);
            if (below < HandLayout.SleeveRadius && end.Z > -HandLayout.SleeveRadius) wrong.Add(name + ": the sleeve ends in sight, " + end);
            double bend = Math.Acos(Math.Max(-1f, Math.Min(1f, Vector3.Dot(hand.Way(0f, 0f, 1f), sleeve.Way(0f, 0f, 1f))))) * 180.0 / Math.PI;
            if (bend > (empty ? 75.0 : 72.0)) wrong.Add($"{name}: the wrist bends {bend:0}");
        }

        [Test]
        public void HandsNeverJump()
        {
            var wrong = new List<string>();
            foreach (HandGrip grip in Grips)
                foreach ((string name, HandTrack track) in Tracks(grip))
                {
                    var motion = new HandMotion();
                    HandPose rest = HandMoves.Rest(grip, HandMood.Ready);
                    motion.Place(rest);
                    float now = 0f;
                    motion.Play(track, now);
                    Vector3 right = rest.Right, left = HandLayout.Of(grip, rest).LeftHand.At;
                    int frames = 0;
                    while (motion.IsBusy)
                    {
                        now += Frame * 0.5f;
                        motion.Advance(now, Frame * 0.5f, rest);
                        HandLayout layout = HandLayout.Of(grip, motion.Pose);
                        float most = Math.Max((layout.RightHand.At - right).Length(), (layout.LeftHand.At - left).Length());
                        if (most > 0.09f) wrong.Add($"{grip} {name} {now:0.000}: {most:0.000}");
                        right = layout.RightHand.At;
                        left = layout.LeftHand.At;
                        Assert.That(++frames, Is.LessThan(400));
                    }
                    Assert.That((right - rest.Right).Length(), Is.LessThan(0.02f), $"{grip} {name}");
                }
            Tell(wrong);
        }

        [Test]
        public void AHitHoldsTheWeaponWhereItLandedAndThenItGoesOn()
        {
            var motion = new HandMotion();
            HandPose rest = HandMoves.Rest(HandGrip.Axe, HandMood.Ready);
            HandTrack track = HandMoves.Blow(HandGrip.Axe, BlowStyle.Chain, 1);
            motion.Place(rest);
            motion.Play(track, 10f);
            float landed = 10f + track.Contact + 0.007f;
            motion.Advance(landed, Frame, rest);
            motion.Stop(landed, 0.09f);
            motion.Advance(landed, Frame, rest);
            Vector3 there = motion.Pose.Right;
            Assert.That((there - track.Sample(rest, rest, track.Contact).Right).Length(), Is.LessThan(1e-3f));
            motion.Advance(landed + 0.08f, Frame, rest);
            Assert.That((motion.Pose.Right - there).Length(), Is.LessThan(1e-3f));
            motion.Advance(landed + 0.09f + 0.05f, Frame, rest);
            Assert.That((motion.Pose.Right - there).Length(), Is.GreaterThan(0.03f));
            Assert.That(motion.Passed(landed + 0.09f + 0.05f), Is.EqualTo(track.Contact + 0.05f).Within(1e-3f));
        }

        [Test]
        public void TheArrowLeavesTheStringInTheInstantOfTheShot()
        {
            HandPose rest = HandMoves.Rest(HandGrip.Bow, HandMood.Ready);
            HandTrack shot = HandMoves.Blow(HandGrip.Bow, BlowStyle.Chain, 1);
            Assert.That(rest.Arrow, Is.EqualTo(HandArrow.Nocked));
            Assert.That(shot.Sample(rest, rest, shot.Contact - 0.001f).Arrow, Is.EqualTo(HandArrow.Nocked));
            Assert.That(shot.Sample(rest, rest, shot.Contact + 0.02f).Arrow, Is.EqualTo(HandArrow.None));
            Assert.That(shot.Sample(rest, rest, shot.Length - 0.15f).Arrow, Is.EqualTo(HandArrow.Carried));
            Assert.That(shot.Length, Is.LessThan(ItemCatalog.Get(ItemId.Bow).Weapon.Cooldown));
            Assert.That(HandMoves.Rest(HandGrip.Bow, HandMood.Calm, false).Arrow, Is.EqualTo(HandArrow.None));
        }

        [Test]
        public void EveryGestureOfTheBodyHasHands()
        {
            foreach (HandGrip grip in Grips)
            {
                ItemId? weapon = WeaponOf(grip);
                foreach (ItemId resource in new[] { ItemId.Wood, ItemId.Stone, ItemId.Scrap, ItemId.Fiber, ItemId.Food })
                    Assert.That(HandMoves.Work(grip, SurvivorMoves.Work(resource, weapon)), Is.Not.Null, grip + " " + resource);
                foreach (string gesture in new[] { "Push", "PickUp", "Search", "Repair", "Eat", "Draw", "Cheer", "Fury" })
                    Assert.That(HandMoves.Work(grip, gesture), Is.Not.Null, grip + " " + gesture);
            }
        }

        private static ItemId? WeaponOf(HandGrip grip) => grip == HandGrip.Fists ? (ItemId?)null : (ItemId)Enum.Parse(typeof(ItemId), grip.ToString());

        private static IEnumerable<(string Name, HandTrack Track)> Tracks(HandGrip grip)
        {
            for (int step = 1; step <= (grip == HandGrip.Bow ? 1 : StrikeCombo.Length); step++) yield return ("Golpe" + step, HandMoves.Blow(grip, BlowStyle.Chain, step));
            if (grip != HandGrip.Bow)
            {
                yield return ("GolpeEmbestida", HandMoves.Blow(grip, BlowStyle.Charge, 0));
                yield return ("GolpeGiro", HandMoves.Blow(grip, BlowStyle.Spin, 0));
            }
            foreach (KeyValuePair<string, HandTrack> work in HandMoves.WorksOf(grip)) yield return (work.Key, work.Value);
        }
    }
}
