using System;
using System.Collections.Generic;
using Berneox.Device;

namespace Berneox.Duels
{
    /// <summary>
    /// The challenges that have already been played on this phone. The second time the questions and the cards are known, so
    /// that game no longer counts for the records.
    /// </summary>
    [Serializable]
    public sealed class DuelLog : ISaved
    {
        private const int Most = 60;

        public List<string> played = new List<string>();

        /// <returns>True the first time.</returns>
        public bool Begin(Challenge duel)
        {
            string name = NameOf(duel);
            if (played.Contains(name)) return false;
            played.Add(name);
            if (played.Count > Most) played.RemoveAt(0);
            return true;
        }

        /// <summary>The game without what anybody did in it: whoever sent it and whoever answers have the same.</summary>
        private static string NameOf(Challenge duel) => (int)duel.Game + "." + (duel.Game == DuelGame.Zombie ? 0 : duel.Variant) + "." + duel.Seed;

        public void Check() => played = Saved.Names(played, Most);
    }
}
