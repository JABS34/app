using System;

namespace Berneox.Choices
{
    /// <summary>Two options as dilemmas.json keeps them. Neither one is right.</summary>
    [Serializable]
    public sealed class Dilemma
    {
        public string id;
        public string category;
        public string first;
        public string second;
        /// <summary>Person who checked it. Empty while it is a draft.</summary>
        public string reviewer;
        public string reviewedOn;

        /// <summary>It can be shown: nothing is missing and there is something to choose.</summary>
        public bool IsComplete => !string.IsNullOrEmpty(id) && DilemmaCategories.IndexOf(category) >= 0
            && !string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(second) && first != second;

        public bool IsReviewed => !string.IsNullOrEmpty(reviewer) && !string.IsNullOrEmpty(reviewedOn);
    }

    [Serializable]
    public sealed class DilemmaBank
    {
        public Dilemma[] dilemmas = new Dilemma[0];
    }

    public static class DilemmaCategories
    {
        /// <summary>Instead of a category: all of them mixed.</summary>
        public const int All = -1;

        private static readonly string[] Ids = { "superpoderes", "viajes", "comida", "imposibles", "vida" };
        public static readonly string[] Names = { "Superpoderes", "Viajes", "Comida", "Imposibles", "Vida diaria" };

        public static int Count => Ids.Length;
        public static int IndexOf(string id) => Array.IndexOf(Ids, id);
    }
}
