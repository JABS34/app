using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;

namespace Berneox.Choices
{
    /// <summary>Rounds played and dilemmas seen on this device. What was chosen is never stored.</summary>
    [Serializable]
    public sealed class ChoicesRecords : ISaved
    {
        private const int MostNames = 5000;

        public int rounds;
        /// <summary>Times that every dilemma of each category was seen.</summary>
        public int[] completed = new int[DilemmaCategories.Count];
        /// <summary>Dilemmas already seen of the categories that have not run out.</summary>
        public List<string> seen = new List<string>();
        /// <summary>Dilemmas shown in the last round.</summary>
        public List<string> last = new List<string>();

        public void Check()
        {
            rounds = Saved.Count(rounds);
            completed = Saved.Counts(completed, DilemmaCategories.Count);
            seen = Saved.Names(seen, MostNames);
            last = Saved.Names(last, MostNames);
        }

        public int SeenIn(int category, IEnumerable<Dilemma> available) =>
            available.Count(d => DilemmaCategories.IndexOf(d.category) == category && seen.Contains(d.id));

        public void StartRound() => last.Clear();

        /// <summary>Call when a dilemma appears. A category starts again once all of its dilemmas were seen.</summary>
        public void See(Dilemma shown, IReadOnlyCollection<Dilemma> available)
        {
            last.Add(shown.id);
            if (!seen.Contains(shown.id)) seen.Add(shown.id);
            List<string> whole = available.Where(d => d.category == shown.category).Select(d => d.id).ToList();
            if (!whole.All(seen.Contains)) return;
            completed[DilemmaCategories.IndexOf(shown.category)]++;
            seen.RemoveAll(whole.Contains);
        }
    }
}
