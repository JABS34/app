using System.Text;

namespace Berneox.Choices
{
    /// <summary>
    /// How the two players of «¿Cuánto me conoces?» are called. A name is optional, only has letters and lives
    /// while the screen is open: it is never kept on the phone nor sent anywhere.
    /// </summary>
    public static class PairNames
    {
        /// <summary>Letters of the longest name that fits in every sentence.</summary>
        public const int Longest = 10;
        /// <summary>Letters that can be touched to write a name.</summary>
        public const string Keys = "ABCDEFGHIJKLMNÑOPQRSTUVWXYZ";
        /// <summary>Whoever does not write a name is called like the drawing that stands for them.</summary>
        private static readonly string[] Unnamed = { "Gato", "Pez" };

        private const string Letters = "abcdefghijklmnñopqrstuvwxyzáéíóúü";
        // A second touch takes the accent away again. The u also has two dots.
        private static readonly string[] Accents = { "aáa", "eée", "iíi", "oóo", "uúüu" };

        public static string Default(int player) => Unnamed[player];

        /// <summary>A name with only letters and single spaces, its first letters in capitals and not too long. Empty if nothing is left.</summary>
        public static string Clean(string written)
        {
            StringBuilder name = new StringBuilder(Longest);
            foreach (char sign in written ?? string.Empty)
            {
                char letter = char.ToLowerInvariant(sign);
                bool starts = name.Length == 0 || name[name.Length - 1] == ' ';
                if (name.Length == Longest) break;
                if (Letters.IndexOf(letter) >= 0) name.Append(starts ? char.ToUpperInvariant(letter) : letter);
                else if (sign == ' ' && !starts) name.Append(' ');
            }
            return name.ToString().TrimEnd();
        }

        /// <summary>The name after touching a letter or the space. What does not fit changes nothing.</summary>
        public static string Type(string draft, char sign)
        {
            string whole = Clean(draft + sign);
            // The space at the end waits for the letter that follows it.
            return sign == ' ' && whole.Length > 0 && whole.Length < Longest - 1 ? whole + ' ' : whole;
        }

        /// <summary>Puts or takes the accent of the last letter.</summary>
        public static string Accent(string draft)
        {
            if (draft.Length == 0) return draft;
            char last = draft[draft.Length - 1], small = char.ToLowerInvariant(last);
            foreach (string turn in Accents)
            {
                int at = turn.IndexOf(small);
                if (at < 0) continue;
                char next = turn[at + 1];
                return draft.Substring(0, draft.Length - 1) + (last == small ? next : char.ToUpperInvariant(next));
            }
            return draft;
        }

        public static string Erase(string draft) => draft.Length == 0 ? draft : draft.Substring(0, draft.Length - 1);

        /// <summary>What each one is called in the game. Two people with the same name are told apart.</summary>
        public static string[] Both(string first, string second)
        {
            string one = Clean(first), other = Clean(second);
            if (one.Length == 0) one = Unnamed[0];
            if (other.Length == 0) other = Unnamed[1];
            return new[] { one, other == one ? other + " 2" : other };
        }
    }
}
