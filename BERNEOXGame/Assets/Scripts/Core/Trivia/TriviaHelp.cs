namespace Berneox.Trivia
{
    /// <summary>The helps of a game: one of each, given or earned by playing. They are never sold.</summary>
    public enum TriviaHelp
    {
        /// <summary>«50 y 50»: only the right answer and a wrong one are left.</summary>
        Half,
        /// <summary>«Otra pregunta»: changes it for another of the same level, and of the same subject if there is one.</summary>
        Swap,
        /// <summary>«Segunda oportunidad»: the first mistake in this question does not count.</summary>
        SecondChance,
        /// <summary>«Vale doble»: earned with a streak, for the question where the player wants it.</summary>
        Double
    }

    public enum TriviaHelpState
    {
        /// <summary>It has to be earned.</summary>
        Locked,
        Ready,
        /// <summary>It works on the question that is being asked.</summary>
        Active,
        Spent
    }

    /// <summary>How each question of a game ended.</summary>
    public enum TriviaMark
    {
        None,
        Right,
        /// <summary>Right after the mistake that the second chance forgave.</summary>
        RightAtSecond,
        Wrong
    }
}
