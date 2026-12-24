using System.Collections.Generic;
using System.Linq;

namespace Berneox.Choices
{
    /// <summary>
    /// What a round tells about whoever played it alone. The decisions do not say what kind of person chooses each
    /// option, so nobody is told how they are: only what they did, which is what they chose and how long it took.
    /// </summary>
    public sealed class ChoicesPortrait
    {
        /// <summary>With fewer choices than this there is nothing to compare.</summary>
        public const int Fewest = 5;
        /// <summary>Seconds between the quickest and the slowest one for the difference to mean something.</summary>
        public const double Apart = 2.0;
        // How many of a topic make an average, and how many times slower it has to be.
        private const int FewestOfTopic = 2;
        private const double TopicTimes = 2.0;
        // Share of the choices behind the same door that is worth a comment.
        private const double SameDoor = 0.8;

        public ChoicesPortrait(IReadOnlyList<ChoicesTurn> turns)
        {
            List<ChoicesTurn> chosen = turns.Where(t => t.Chosen != null).ToList();
            if (chosen.Count < Fewest) return;
            List<ChoicesTurn> byTime = chosen.OrderBy(t => t.Seconds).ToList();
            ChoicesTurn first = byTime[0], last = byTime[byTime.Count - 1];
            if (last.Seconds - first.Seconds >= Apart)
            {
                Quickest = first;
                Slowest = last;
            }
            Detail = AboutTopics(chosen) ?? AboutDoors(chosen);
        }

        /// <summary>The one chosen with the least doubt and the one that took longest. Null if all took about the same.</summary>
        public ChoicesTurn Quickest { get; }
        public ChoicesTurn Slowest { get; }
        /// <summary>Something else that stands out in the round, or null.</summary>
        public string Detail { get; }
        public bool IsEmpty => Quickest == null && Detail == null;

        private static string AboutTopics(List<ChoicesTurn> chosen)
        {
            var topics = chosen.GroupBy(t => DilemmaCategories.IndexOf(t.Dilemma.category)).Where(g => g.Key >= 0 && g.Count() >= FewestOfTopic)
                .Select(g => (Name: DilemmaCategories.Names[g.Key], Average: g.Average(t => t.Seconds))).OrderBy(g => g.Average).ToList();
            if (topics.Count < 2) return null;
            var (quick, slow) = (topics[0], topics[topics.Count - 1]);
            return slow.Average - quick.Average < Apart || slow.Average < quick.Average * TopicTimes ? null
                : "En «" + quick.Name + "» fuiste al grano; en «" + slow.Name + "» te lo pensaste más.";
        }

        private static string AboutDoors(List<ChoicesTurn> chosen)
        {
            int upper = chosen.Count(t => t.Choice == Choice.Upper), most = System.Math.Max(upper, chosen.Count - upper);
            return most < chosen.Count * SameDoor ? null
                : "Abriste la puerta de " + (upper == most ? "arriba " : "abajo ") + most + " de " + chosen.Count + " veces, y su sitio se sortea.";
        }
    }
}
