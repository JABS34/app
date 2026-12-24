using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Trivia
{
    public enum TriviaPhase
    {
        /// <summary>Two books are on the table, each one with a subject. The clock does not run.</summary>
        Choosing,
        Asking,
        /// <summary>The right answer and its explanation are shown until the player goes on.</summary>
        Explaining,
        Finished
    }

    /// <summary>
    /// One game of Trivia: a list of questions with four answers each, one help of each kind and, now and then,
    /// two books to choose the subject from. Choosing never puts at risk what has been won: a mistake only
    /// leaves that question without points.
    /// </summary>
    public sealed class TriviaGame
    {
        /// <summary>Time for the first question and for the last one. It goes down a little each time.</summary>
        public const double MostSeconds = 20.0, LeastSeconds = 12.0;
        /// <summary>There is at least this left after the mistake that does not count.</summary>
        public const double SecondsAfterMiss = 6.0;
        /// <summary>The books come before the questions 4, 7 and 10.</summary>
        public const int BooksEvery = 3;
        /// <summary>What the book of the subject that the player should practise adds.</summary>
        public const int PracticePoints = 50;
        /// <summary>Right answers in a row that earn «Vale doble».</summary>
        public const int StreakForDouble = 3;
        public const int HelpCount = 4;

        private const int EasyPoints = 100;
        private const int PointsPerDifficulty = 50;
        private const int StreakStep = 10;
        private const int MostStreakPoints = 50;

        private readonly List<TriviaQuestion> questions;
        private readonly List<TriviaQuestion> spares;
        private readonly List<TriviaQuestion> seen = new List<TriviaQuestion>();
        private readonly Random random;
        private readonly int practice;
        private readonly int[] hitsByCategory = new int[TriviaCategories.Count];
        private readonly int[] askedByCategory = new int[TriviaCategories.Count];
        private readonly int[] helpedByCategory = new int[TriviaCategories.Count];
        private readonly TriviaMark[] marks;
        private readonly TriviaHelpState[] helps = { TriviaHelpState.Ready, TriviaHelpState.Ready, TriviaHelpState.Ready, TriviaHelpState.Locked };
        private readonly bool[] removed = new bool[4];
        private readonly TriviaQuestion[] books = new TriviaQuestion[2];
        private readonly HashSet<string> offered = new HashSet<string>();
        private int bookPoints;
        private bool halved;

        /// <param name="spares">Others to change them for, in random order. Without them there are no books and no question can be changed.</param>
        /// <param name="practice">Subject that the player should practise, or -1.</param>
        public TriviaGame(IReadOnlyList<TriviaQuestion> questions, bool timed, int seed, IEnumerable<TriviaQuestion> spares = null, int practice = -1)
        {
            this.questions = questions.ToList();
            this.spares = spares == null ? new List<TriviaQuestion>() : spares.ToList();
            this.practice = practice;
            marks = new TriviaMark[questions.Count];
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
        /// <summary>The questions of this game that the player has read, and those that wait for their turn.</summary>
        public IEnumerable<TriviaQuestion> Seen => seen.Concat(questions);
        /// <summary>The four answers in the order of this game.</summary>
        public IReadOnlyList<string> Answers { get; private set; }
        /// <summary>Position in <see cref="Answers"/> of the right one.</summary>
        public int RightAnswer { get; private set; }
        /// <summary>The player's answer, or -1 when the time ran out.</summary>
        public int ChosenAnswer { get; private set; }
        public bool WasRight => Phase >= TriviaPhase.Explaining && ChosenAnswer == RightAnswer;
        /// <summary>What there was for the current question.</summary>
        public double SecondsAllowed => SecondsFor(Index, Count);
        public double SecondsLeft { get; private set; }
        public int Score { get; private set; }
        /// <summary>Points of the last answer.</summary>
        public int LastPoints { get; private set; }
        /// <summary>The part of them that the streak has given.</summary>
        public int LastStreakPoints { get; private set; }
        public int Hits { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }

        public int HitsIn(int category) => hitsByCategory[category];
        public int AskedIn(int category) => askedByCategory[category];
        /// <summary>Right answers of a subject that needed «50 y 50» or the second chance.</summary>
        public int HelpedIn(int category) => helpedByCategory[category];
        public TriviaMark MarkOf(int place) => marks[place];
        public static double SecondsFor(int index, int count) =>
            count < 2 ? MostSeconds : MostSeconds + (LeastSeconds - MostSeconds) * index / (count - 1);
        public static int PointsFor(int difficulty) => EasyPoints + PointsPerDifficulty * (difficulty - 1);

        /// <summary>What a right answer gives now, without the streak.</summary>
        public int Worth => (PointsFor(Question.difficulty) + bookPoints) * (StateOf(TriviaHelp.Double) == TriviaHelpState.Active ? 2 : 1) / (HasMissed ? 2 : 1);

        /// <summary>Call once per frame with the time played since the last one; nothing during a pause.</summary>
        public void Tick(double seconds)
        {
            if (!Timed || Phase != TriviaPhase.Asking) return;
            SecondsLeft = Math.Max(0.0, SecondsLeft - seconds);
            if (SecondsLeft == 0.0 && !Forgive(-1)) Resolve(-1);
        }

        /// <summary>
        /// Answers the current question. Returns false when the touch has no effect. After a mistake that the
        /// second chance forgives, the question is still being asked.
        /// </summary>
        public bool Answer(int option)
        {
            if (Phase != TriviaPhase.Asking || removed[option]) return false;
            if (option == RightAnswer || !Forgive(option)) Resolve(option);
            return true;
        }

        public void Next()
        {
            if (Phase != TriviaPhase.Explaining) return;
            if (Index + 1 == Count) Phase = TriviaPhase.Finished;
            else if (!OfferBooks(Index + 1)) Ask(Index + 1);
        }

        // ---- Helps ---------------------------------------------------------------------------

        public TriviaHelpState StateOf(TriviaHelp help) => helps[(int)help];
        /// <summary>Helps that could still have been used.</summary>
        public int HelpsLeft => helps.Count(h => h == TriviaHelpState.Ready) - (spares.Count == 0 && StateOf(TriviaHelp.Swap) == TriviaHelpState.Ready ? 1 : 0);
        /// <summary>The last answer has earned «Vale doble», and there are questions left to use it.</summary>
        public bool HasJustEarned { get; private set; }
        /// <summary>The second chance has already forgiven a mistake in this question.</summary>
        public bool HasMissed { get; private set; }
        /// <summary>The answer of that mistake, or -1 when it was the time that ran out.</summary>
        public int MissedAnswer { get; private set; }
        /// <summary>It cannot be chosen: «50 y 50» has taken it away, or it has already failed.</summary>
        public bool IsRemoved(int option) => removed[option];

        public bool CanUse(TriviaHelp help)
        {
            if (Phase != TriviaPhase.Asking || StateOf(help) != TriviaHelpState.Ready) return false;
            if (help == TriviaHelp.Half) return removed.Count(r => !r) > 2;
            // A question that has been failed once cannot be made to disappear.
            return help != TriviaHelp.Swap || !HasMissed && FindSwap() >= 0;
        }

        /// <summary>Uses a help on the current question. Returns false when the touch has no effect.</summary>
        public bool Use(TriviaHelp help)
        {
            if (!CanUse(help)) return false;
            helps[(int)help] = help == TriviaHelp.Half || help == TriviaHelp.Swap ? TriviaHelpState.Spent : TriviaHelpState.Active;
            if (help == TriviaHelp.Half) RemoveUntilTwo();
            else if (help == TriviaHelp.Swap) Swap();
            return true;
        }

        private void RemoveUntilTwo()
        {
            halved = true;
            List<int> wrong = Enumerable.Range(0, removed.Length).Where(i => i != RightAnswer && !removed[i]).ToList();
            while (wrong.Count > 1)
            {
                int next = random.Next(wrong.Count);
                removed[wrong[next]] = true;
                wrong.RemoveAt(next);
            }
        }

        private int FindSwap()
        {
            int found = -1;
            for (int i = 0; i < spares.Count; i++)
            {
                if (spares[i].difficulty != Question.difficulty) continue;
                if (spares[i].category == Question.category) return i;
                if (found < 0) found = i;
            }
            return found;
        }

        private void Swap()
        {
            int found = FindSwap();
            // It has been read: it does not come back in the next games either.
            seen.Add(Question);
            questions[Index] = spares[found];
            spares.RemoveAt(found);
            Deal();
        }

        /// <summary>The first mistake, or the end of the time, does not count when the second chance is on.</summary>
        private bool Forgive(int option)
        {
            if (StateOf(TriviaHelp.SecondChance) != TriviaHelpState.Active) return false;
            helps[(int)TriviaHelp.SecondChance] = TriviaHelpState.Spent;
            HasMissed = true;
            MissedAnswer = option;
            if (option >= 0) removed[option] = true;
            SecondsLeft = Math.Max(SecondsLeft, SecondsAfterMiss);
            return true;
        }

        // ---- Books ---------------------------------------------------------------------------

        /// <summary>The question that each book holds. Only its subject, its level and its points can be told.</summary>
        public TriviaQuestion Book(int side) => books[side];
        public int BookPoints(int side) => PointsFor(books[side].difficulty) + PracticeIn(books[side]);
        /// <summary>It is the subject that the player should practise.</summary>
        public bool IsPractice(int side) => PracticeIn(books[side]) > 0;

        /// <summary>Opens one of the two books. Returns false when the touch has no effect.</summary>
        public bool OpenBook(int side)
        {
            if (Phase != TriviaPhase.Choosing) return false;
            TriviaQuestion chosen = books[side];
            questions[Index] = chosen;
            spares.Remove(chosen);
            int extra = PracticeIn(chosen);
            Ask(Index);
            bookPoints = extra;
            return true;
        }

        private int PracticeIn(TriviaQuestion question) => practice >= 0 && TriviaCategories.IndexOf(question.category) == practice ? PracticePoints : 0;

        /// <summary>
        /// Next to the question that was coming goes another one of a different subject. The one to practise goes
        /// first, then those that are harder and pay more, then those of subjects not offered yet. An easier one
        /// only comes when there is nothing else.
        /// </summary>
        private bool OfferBooks(int index)
        {
            if (index % BooksEvery != 0) return false;
            TriviaQuestion coming = questions[index], other = null;
            int best = -1;
            foreach (TriviaQuestion spare in spares)
            {
                int harder = spare.difficulty - coming.difficulty;
                if (spare.category == coming.category || Math.Abs(harder) > 1) continue;
                bool isNew = !offered.Contains(spare.category);
                int rank = (isNew && harder >= 0 && PracticeIn(spare) > 0 ? 8 : 0) + 3 * (harder + 1) + (isNew ? 1 : 0);
                if (rank <= best) continue;
                best = rank;
                other = spare;
            }
            if (other == null) return false;
            int side = random.Next(2);
            books[side] = coming;
            books[1 - side] = other;
            offered.Add(coming.category);
            offered.Add(other.category);
            Index = index;
            Phase = TriviaPhase.Choosing;
            return true;
        }

        // ---- Questions -----------------------------------------------------------------------

        private void Ask(int index)
        {
            Index = index;
            LastPoints = LastStreakPoints = 0;
            bookPoints = 0;
            HasJustEarned = false;
            HasMissed = false;
            Phase = TriviaPhase.Asking;
            Deal();
        }

        /// <summary>Puts the answers of the current question on the table.</summary>
        private void Deal()
        {
            string[] answers = Question.answers.OrderBy(_ => random.Next()).ToArray();
            Answers = answers;
            RightAnswer = Array.IndexOf(answers, Question.answers[0]);
            ChosenAnswer = MissedAnswer = -1;
            Array.Clear(removed, 0, removed.Length);
            halved = false;
            SecondsLeft = SecondsAllowed;
        }

        private void Resolve(int option)
        {
            int worth = Worth;
            ChosenAnswer = option;
            Phase = TriviaPhase.Explaining;
            for (int i = 0; i < helps.Length; i++)
                if (helps[i] == TriviaHelpState.Active) helps[i] = TriviaHelpState.Spent;
            int category = TriviaCategories.IndexOf(Question.category);
            askedByCategory[category]++;
            if (!WasRight)
            {
                marks[Index] = TriviaMark.Wrong;
                Streak = 0;
                return;
            }
            marks[Index] = HasMissed ? TriviaMark.RightAtSecond : TriviaMark.Right;
            hitsByCategory[category]++;
            if (HasMissed || halved) helpedByCategory[category]++;
            Hits++;
            // The second chance keeps the streak as it was: only the answers that are right at first make it grow.
            LastStreakPoints = HasMissed ? 0 : Math.Min(MostStreakPoints, Streak * StreakStep);
            LastPoints = worth + LastStreakPoints;
            Score += LastPoints;
            if (HasMissed) return;
            Streak++;
            BestStreak = Math.Max(BestStreak, Streak);
            if (Streak < StreakForDouble || StateOf(TriviaHelp.Double) != TriviaHelpState.Locked || Index + 1 == Count) return;
            helps[(int)TriviaHelp.Double] = TriviaHelpState.Ready;
            HasJustEarned = true;
        }
    }
}
