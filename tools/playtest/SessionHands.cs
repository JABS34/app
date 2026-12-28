using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Berneox.Survival;

namespace Berneox.Playtest
{
    public static partial class Program
    {
        /// <summary>
        /// Writes every pose of the hands in first person, without the forest, for hands.py to draw them all in one sheet.
        /// It is the quick way to see a pose after changing its figures.
        /// </summary>
        private static void Hands()
        {
            var poses = new List<string>();
            foreach (HandGrip grip in (HandGrip[])System.Enum.GetValues(typeof(HandGrip)))
            {
                foreach (HandMood mood in (HandMood[])System.Enum.GetValues(typeof(HandMood))) poses.Add(Write(grip, mood.ToString(), HandMoves.Rest(grip, mood)));
                HandPose from = HandMoves.Rest(grip, HandMood.Ready);
                for (int step = 1; step <= (grip == HandGrip.Bow ? 1 : StrikeCombo.Length); step++) Film(poses, grip, "Golpe" + step, from, HandMoves.Blow(grip, BlowStyle.Chain, step));
                if (grip != HandGrip.Bow)
                {
                    Film(poses, grip, "Embestida", from, HandMoves.Blow(grip, BlowStyle.Charge, 0));
                    Film(poses, grip, "Giro", from, HandMoves.Blow(grip, BlowStyle.Spin, 0));
                }
                foreach (var work in HandMoves.WorksOf(grip).OrderBy(w => w.Key)) Film(poses, grip, work.Key, from, work.Value);
            }
            File.WriteAllText(Path.Combine(folder, "manos.json"), "[\n" + string.Join(",\n", poses) + "\n]\n");
            Log(poses.Count + " posturas de las manos escritas");
        }

        /// <summary>Half way back, when it lands, just after and coming back.</summary>
        private static void Film(List<string> poses, HandGrip grip, string name, HandPose from, HandTrack track)
        {
            float after = track.Length - track.Contact;
            foreach (float time in new[] { track.Contact * .5f, track.Contact, track.Contact + after * .3f, track.Contact + after * .6f })
                poses.Add(Write(grip, name + " " + time.ToString("0.00", CultureInfo.InvariantCulture), track.Sample(from, from, time)));
        }

        private static string Write(HandGrip grip, string name, HandPose pose)
        {
            HandLayout layout = HandLayout.Of(grip, pose);
            var text = new StringBuilder();
            text.Append("{\"grip\":\"").Append(grip).Append("\",\"name\":\"").Append(name).Append("\",\"arrow\":").Append((int)pose.Arrow)
                .Append(",\"open\":[").Append(pose.RightOpen ? 1 : 0).Append(',').Append(pose.LeftOpen ? 1 : 0).Append("],\"free\":").Append(pose.LeftFree >= 0.5f ? 1 : 0).Append(",\"parts\":[");
            text.Append(string.Join(",", new[] { layout.Item, layout.RightHand, layout.LeftHand, layout.RightSleeve, layout.LeftSleeve, layout.Arrow, new HandPart(layout.Notch, layout.Item.Turn) }.Select(Part)));
            return text.Append("]}").ToString();
        }

        private static string Part(HandPart part) => string.Format(CultureInfo.InvariantCulture, "[{0:0.####},{1:0.####},{2:0.####},{3:0.#####},{4:0.#####},{5:0.#####},{6:0.#####}]",
            part.At.X, part.At.Y, part.At.Z, part.Turn.X, part.Turn.Y, part.Turn.Z, part.Turn.W);
    }
}
