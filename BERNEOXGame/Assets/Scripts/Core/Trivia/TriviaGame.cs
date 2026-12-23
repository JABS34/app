using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Trivia
{
    public enum TriviaPhase
    {
        Asking,
        /// <summary>The right answer and its explanation are shown until the player goes on.</summary>
        Explaining,
        Finished
    }

    /// <summary>One game of Trivia: a list of questions with four answers each.</summary>
    public sealed class TriviaGame
    {
        /// <summary>Time for the first question and for the last one. It goes down a little each time.</summary>
        public const double MostSeconds = 20.0, LeastSeconds = 12.0;

        private const int EasyPoints = 100;
        private const int PointsPerDifficulty = 50;
        private const int StreakStep = 10;
        private const int MostStreakPoints = 50;

        private readonly IReadOnlyList<TriviaQuestion> questions;
        private readonly Random random;
        private readonly int[] hitsByCategory = new int[TriviaCategories.Count];
        private readonly int[] askedByCategory = new int[TriviaCategories.Count];

        public TriviaGame(IReadOnlyList<TriviaQuestion> questions, bool timed, int seed)
        {
            this.questions = questions;
            Timed = timed;
            random = new Random(seed);
            Ask(0);
        }

        public bool Timed { get; }
        public TriviaPhase Phase { get; private set; }
        /// <summary>Position of the current question, from 0.</summary>
        public int Index { get; private set; }
        public int Count => questions.Count;
        public TriviaQuestion Question => questions[Index];
        public IReadOnlyList<TriviaQuestion> Questions => questions;
        /// <summary>The four answers in the order of this game.</summary>
        public IReadOnlyList<string> Answers { get; private set; }
        /// <summary>Position in <see cref="Answers"/> of the right one.</summary>
        public int RightAnswer { get; private set; }
        /// <summary>The player's answer, or -1 when the time ran out.</summary>
        public int ChosenAnswer { get; private set; }
        public bool WasRight => Phase != TriviaPhase.Asking && ChosenAnswer == RightAnswer;
        /// <summary>What there was for the current question.</summary>
        public double SecondsAllowed => SecondsFor(Index, Count);
        public double SecondsLeft { get; private set; }
        public int Score { get; private set; }
        /// <summary>Points of the last answer.</summary>
        public int LastPoints { get; private set; }
        public int Hits { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }

        public int HitsIn(int category) => hitsByCategory[category];
        public int AskedIn(int category) => askedByCategory[category];
        public static double SecondsFor(int index, int count) =>
            count < 2 ? MostSeconds : MostSeconds + (LeastSeconds - MostSeconds) * index / (count - 1);
        public static int PointsFor(int difficulty) => EasyPoints + PointsPerDifficulty * (difficulty - 1);

        /// <summary>Call once per frame with the time played since the last one; nothing during a pause.</summary>
        public void Tick(double seconds)
        {
            if (!Timed || Phase != TriviaPhase.Asking) return;
            SecondsLeft = Math.Max(0.0, SecondsLeft - seconds);
            if (SecondsLeft == 0.0) Resolve(-1);
        }

        /// <summary>Answers the current question. Returns false when the touch has no effect.</summary>
        public bool Answer(int option)
        {
            if (Phase != TriviaPhase.Asking) return false;
            Resolve(option);
            return true;
        }

        public void Next()
        {
            if (Phase != TriviaPhase.Explaining) return;
            if (Index + 1 == Count) Phase = TriviaPhase.Finished;
            else Ask(Index + 1);
        }

        private void Ask(int index)
        {
            Index = index;
            string[] answers = Question.answers.OrderBy(_ => random.Next()).ToArray();
            Answers = answers;
            RightAnswer = Array.IndexOf(answers, Question.answers[0]);
            ChosenAnswer = -1;
            LastPoints = 0;
            SecondsLeft = SecondsAllowed;
            Phase = TriviaPhase.Asking;
        }

        private void Resolve(int option)
        {
            ChosenAnswer = option;
            Phase = TriviaPhase.Explaining;
            int category = TriviaCategories.IndexOf(Question.category);
            askedByCategory[category]++;
            if (!WasRight)
            {
                Streak = 0;
                return;
            }
            hitsByCategory[category]++;
            Hits++;
            LastPoints = PointsFor(Question.difficulty) + Math.Min(MostStreakPoints, Streak * StreakStep);
            Score += LastPoints;
            Streak++;
            BestStreak = Math.Max(BestStreak, Streak);
        }
    }
}
