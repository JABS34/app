using System;

namespace Berneox.Trivia
{
    /// <summary>A question as questions.json keeps it. The first answer is the right one.</summary>
    [Serializable]
    public sealed class TriviaQuestion
    {
        public string id;
        public string category;
        /// <summary>1 easy, 2 medium, 3 hard.</summary>
        public int difficulty;
        /// <summary>Recommended from this age.</summary>
        public int age;
        public string question;
        public string[] answers;
        public string explanation;
        public string source;
        public string url;
        /// <summary>Person who checked it. Empty while it is a draft.</summary>
        public string reviewer;
        public string reviewedOn;

        /// <summary>It can be asked: nothing is missing and its four answers are different.</summary>
        public bool IsComplete => !string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(question) && TriviaCategories.IndexOf(category) >= 0
            && answers != null && answers.Length == 4 && Array.TrueForAll(answers, a => !string.IsNullOrWhiteSpace(a)) && new System.Collections.Generic.HashSet<string>(answers).Count == 4;

        public bool IsReviewed => !string.IsNullOrEmpty(source) && !string.IsNullOrEmpty(reviewer) && !string.IsNullOrEmpty(reviewedOn);
    }

    [Serializable]
    public sealed class TriviaBank
    {
        public TriviaQuestion[] questions = new TriviaQuestion[0];
    }

    public static class TriviaCategories
    {
        private static readonly string[] Ids = { "cultura", "tecnologia", "ciencia", "historia", "entretenimiento", "videojuegos", "deportes" };
        public static readonly string[] Names = { "Cultura general", "Tecnología", "Ciencia", "Historia", "Entretenimiento", "Videojuegos", "Deportes" };

        public static int Count => Ids.Length;
        public static int IndexOf(string id) => Array.IndexOf(Ids, id);
    }
}
