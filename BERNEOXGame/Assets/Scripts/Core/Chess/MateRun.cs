using System;
using System.Collections.Generic;

namespace Berneox.Chess
{
    /// <summary>A position in which light moves and gives checkmate in so many moves. There is only one way to begin.</summary>
    public sealed class MateProblem
    {
        public readonly string Position;
        public readonly int Moves;

        public MateProblem(string position, int moves)
        {
            Position = position;
            Moves = moves;
        }

        /// <summary>One in each line: the moves and the position. What cannot be read is left out.</summary>
        public static List<MateProblem> Read(string text)
        {
            List<MateProblem> found = new List<MateProblem>();
            foreach (string line in text.Split('\n'))
            {
                string clean = line.Trim();
                int space = clean.IndexOf(' ');
                if (space > 0 && int.TryParse(clean.Substring(0, space), out int moves) && moves >= 1) found.Add(new MateProblem(clean.Substring(space + 1), moves));
            }
            return found;
        }
    }

    public enum MateStep
    {
        /// <summary>It is not the way, or it is not allowed.</summary>
        Wrong,
        /// <summary>The way goes on: the other side answers now.</summary>
        Right,
        Mate
    }

    public enum MatePhase { Solving, Solved, Shown, Finished }

    /// <summary>
    /// Five checkmates, one after the other and each a bit harder. Solving them quickly and at the first try gives more
    /// points, but there is no clock that ends the game: whoever needs time takes it.
    /// </summary>
    public sealed class MateRun
    {
        public const int Tries = 3, PerMove = 100, Quick = 100, Miss = 30, HintCost = 50, StreakPoints = 20;
        /// <summary>Seconds of each move in which something is still won by being quick.</summary>
        public const float QuickSeconds = 40f;
        /// <summary>In how many moves each one of the five is.</summary>
        public static readonly IReadOnlyList<int> Order = new[] { 1, 1, 2, 2, 3 };

        private readonly IReadOnlyList<MateProblem> problems;
        private float seconds;

        private MateRun(List<MateProblem> problems)
        {
            this.problems = problems;
            Begin();
        }

        public static bool IsEnough(IReadOnlyList<MateProblem> bank)
        {
            foreach (int moves in Order)
            {
                int there = 0, needed = 0;
                foreach (MateProblem each in bank) if (each.Moves == moves) there++;
                foreach (int each in Order) if (each == moves) needed++;
                if (there < needed) return false;
            }
            return true;
        }

        /// <summary>The same seed brings the same five.</summary>
        public static MateRun Deal(IReadOnlyList<MateProblem> bank, int seed) => new MateRun(Pick(bank, seed));

        /// <summary>The five of a number, always the same ones.</summary>
        public static List<MateProblem> Pick(IReadOnlyList<MateProblem> bank, int seed)
        {
            Random luck = new Random(seed);
            List<MateProblem> dealt = new List<MateProblem>();
            foreach (int moves in Order)
            {
                List<MateProblem> options = new List<MateProblem>();
                foreach (MateProblem each in bank) if (each.Moves == moves && !dealt.Contains(each)) options.Add(each);
                dealt.Add(options[luck.Next(options.Count)]);
            }
            return dealt;
        }

        public int Count => problems.Count;
        public int Index { get; private set; }
        public MateProblem Problem => problems[Index];
        public MatePhase Phase { get; private set; }
        public ChessBoard Board { get; private set; }
        /// <summary>Moves that are left to give checkmate.</summary>
        public int MovesLeft { get; private set; }
        public int Misses { get; private set; }
        public bool HasHint { get; private set; }
        public int Score { get; private set; }
        /// <summary>What the last solved one has given.</summary>
        public int LastPoints { get; private set; }
        public int Solved { get; private set; }
        /// <summary>Solved one after the other without a mistake or a hint.</summary>
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public int TriesLeft => Tries - Misses;

        /// <summary>What it would give if it were solved now.</summary>
        public int Worth
        {
            get
            {
                float limit = QuickSeconds * Problem.Moves;
                int quick = (int)Math.Ceiling(Quick * Math.Max(0f, 1f - seconds / limit) / 5f) * 5;
                return Math.Max(PerMove / 2, PerMove * Problem.Moves + quick - Miss * Misses - (HasHint ? HintCost : 0));
            }
        }

        private void Begin()
        {
            Board = new ChessBoard(Problem.Position);
            MovesLeft = Problem.Moves;
            Misses = 0;
            HasHint = false;
            seconds = 0f;
            Phase = MatePhase.Solving;
        }

        public void Tick(float delta)
        {
            if (Phase == MatePhase.Solving && delta > 0f) seconds += delta;
        }

        /// <summary>
        /// Tries a move. The right ones are made on the board and the others are not: they only cost points, and at the
        /// third one the problem is given up and the way is shown.
        /// </summary>
        public MateStep Try(ChessMove move)
        {
            if (Phase != MatePhase.Solving || !Board.Moves().Contains(move)) return MateStep.Wrong;
            if (!MateSolver.Holds(Board, move, MovesLeft))
            {
                Misses++;
                Streak = 0;
                if (Misses >= Tries) Phase = MatePhase.Shown;
                return MateStep.Wrong;
            }
            Board.Make(move);
            MovesLeft--;
            if (Board.HasMoves) return MateStep.Right;
            LastPoints = Worth;
            if (Misses == 0 && !HasHint)
            {
                Streak++;
                LastPoints += StreakPoints * (Streak - 1);
                BestStreak = Math.Max(BestStreak, Streak);
            }
            Score += LastPoints;
            Solved++;
            Phase = MatePhase.Solved;
            return MateStep.Mate;
        }

        /// <summary>The answer of the other side to a right move, which it makes on the board.</summary>
        public ChessMove Answer()
        {
            ChessMove answer = MateSolver.Defend(Board, MovesLeft);
            Board.Make(answer);
            return answer;
        }

        /// <summary>The move that goes on with the way. Asking for it costs points once in each problem.</summary>
        public ChessMove Hint()
        {
            if (Phase == MatePhase.Solving && !HasHint)
            {
                HasHint = true;
                Streak = 0;
            }
            return Way();
        }

        /// <summary>The move that goes on with the way, for whoever has given up.</summary>
        public ChessMove Way() => MateSolver.Keys(Board, MovesLeft, 1)[0];

        /// <summary>Makes the next move of the way once it has been given up.</summary>
        public ChessMove Show()
        {
            ChessMove move = Way();
            Board.Make(move);
            MovesLeft--;
            return move;
        }

        public void Next()
        {
            if (Phase != MatePhase.Solved && Phase != MatePhase.Shown) return;
            if (Index + 1 == Count)
            {
                Phase = MatePhase.Finished;
                return;
            }
            Index++;
            Begin();
        }
    }
}
