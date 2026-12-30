using System.Collections.Generic;
using System.Text;

namespace Berneox.Duels
{
    public enum CodeKind
    {
        /// <summary>There is no code in it, or some letter is wrong.</summary>
        None,
        /// <summary>A game of somebody who has already played it.</summary>
        Challenge,
        /// <summary>A room where somebody is waiting to play now.</summary>
        Room
    }

    /// <summary>
    /// The codes that are read aloud or sent: twelve letters for a challenge and six for a room. They have no vowels, so
    /// that they never make a word, nor letters that are mistaken for others. One wrong letter is noticed nearly always.
    /// </summary>
    public static class ChallengeCode
    {
        /// <summary>The same ones as in the rooms of server/supabase.</summary>
        public const string Letters = "23456789BCDFGHJKMNPQRSTVWXYZ";
        public const int Length = 12, RoomLength = 6, Group = 4;
        private const int CheckBits = 9;

        // From the last letters to the first: the check, the edition, the mark, the seed, the variant and the game.
        private const int EditionAt = CheckBits, MarkAt = EditionAt + 4, SeedAt = MarkAt + 17, VariantAt = SeedAt + 16, GameAt = VariantAt + 8, End = GameAt + 3;

        public static string Write(Challenge challenge)
        {
            ulong whole = (ulong)challenge.Game << GameAt | (ulong)challenge.Variant << VariantAt | (ulong)challenge.Seed << SeedAt | (ulong)challenge.Mark << MarkAt | (ulong)challenge.Edition << EditionAt;
            whole |= CheckOf(whole);
            char[] letters = new char[Length];
            for (int i = Length - 1; i >= 0; i--, whole /= (ulong)Letters.Length) letters[i] = Letters[(int)(whole % (ulong)Letters.Length)];
            return new string(letters);
        }

        /// <param name="code">Twelve letters, without anything between them.</param>
        public static bool TryRead(string code, out Challenge challenge)
        {
            challenge = default;
            if (code == null || code.Length != Length) return false;
            ulong whole = 0;
            foreach (char letter in code)
            {
                int value = Letters.IndexOf(letter);
                if (value < 0) return false;
                whole = whole * (ulong)Letters.Length + (ulong)value;
            }
            if (whole >> End != 0 || (whole & (1UL << CheckBits) - 1) != CheckOf(whole)) return false;
            challenge = new Challenge((DuelGame)Part(whole, GameAt, 3), Part(whole, VariantAt, 8), Part(whole, SeedAt, 16), Part(whole, EditionAt, 4), Part(whole, MarkAt, 17));
            // What is played together has no mark to beat, so nobody writes it in a code.
            return challenge.IsSane && !challenge.IsMatch;
        }

        private static int Part(ulong whole, int at, int bits) => (int)(whole >> at & (1UL << bits) - 1);

        private static ulong CheckOf(ulong whole)
        {
            // Every part of the number ends up in every one of these nine. Added first, so that nothing at all is not a code either.
            ulong mixed = ((whole >> CheckBits) + 0xBE27E0) * 0x9E3779B97F4A7C15UL;
            return (mixed ^ mixed >> 32) * 0xD6E8FEB86659FD93UL >> 64 - CheckBits;
        }

        /// <summary>What was typed, only with letters of the codes and not longer than one. Small ones count as capitals.</summary>
        public static string Clean(string typed)
        {
            StringBuilder letters = new StringBuilder(Length);
            foreach (char sign in typed ?? string.Empty)
            {
                char letter = char.ToUpperInvariant(sign);
                if (letters.Length < Length && Letters.IndexOf(letter) >= 0) letters.Append(letter);
            }
            return letters.ToString();
        }

        /// <summary>In groups, as it is read: «K7RM-P3XD-9TQ4», «K7R-M3X».</summary>
        public static string Show(string code)
        {
            int group = code.Length == RoomLength ? RoomLength / 2 : Group;
            StringBuilder shown = new StringBuilder(Length + 2);
            for (int i = 0; i < code.Length; i++)
            {
                if (i > 0 && i % group == 0) shown.Append('-');
                shown.Append(code[i]);
            }
            return shown.ToString();
        }

        /// <summary>
        /// Finds the code in a message that was copied whole. A challenge is known by its check; a room, by standing in two
        /// groups of three or on its own, because any six letters could be one.
        /// </summary>
        public static CodeKind Find(string message, out string code)
        {
            code = string.Empty;
            string whole = message ?? string.Empty;
            // Nobody sends a book. What comes from outside is not read without an end.
            if (whole.Length > 2000) whole = whole.Substring(0, 2000);
            List<string> words = new List<string>();
            foreach (string word in whole.ToUpperInvariant().Split(' ', '\n', '\r', '\t', '.', ',', ':', ';', '«', '»', '"', '\'', '(', ')', '*', '_', '!', '?'))
                if (word.Length > 0) words.Add(word);
            for (int i = 0; i < words.Count; i++)
            {
                // Somebody can write the groups apart.
                string together = string.Empty;
                for (int j = i; j < words.Count && j < i + 3 && together.Length < Length; j++)
                {
                    together += words[j].Replace("-", string.Empty);
                    if (!TryRead(together, out _)) continue;
                    code = together;
                    return CodeKind.Challenge;
                }
            }
            foreach (string word in words)
            {
                bool grouped = word.Length == RoomLength + 1 && word[RoomLength / 2] == '-';
                string letters = word.Replace("-", string.Empty);
                if (letters.Length != RoomLength || !grouped && words.Count > 1 || !IsRoom(letters)) continue;
                code = letters;
                return CodeKind.Room;
            }
            return CodeKind.None;
        }

        public static bool IsRoom(string code)
        {
            if (code == null || code.Length != RoomLength) return false;
            foreach (char letter in code) if (Letters.IndexOf(letter) < 0) return false;
            return true;
        }
    }
}
