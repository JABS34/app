using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Berneox.Chess;
using NUnit.Framework;

/// <summary>The rules of chess, the rivals that think and the checkmate problems.</summary>
public sealed class ChessTests
{
    private const string Crowded = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";

    private static long Count(ChessBoard board, int depth)
    {
        List<ChessMove> moves = board.Moves();
        if (depth == 1) return moves.Count;
        long total = 0;
        foreach (ChessMove move in moves)
        {
            board.Make(move);
            total += Count(board, depth - 1);
            board.TakeBack();
        }
        return total;
    }

    /// <summary>These totals are known all over the world: a single wrong rule would change them.</summary>
    [TestCase(ChessBoard.Beginning, 1, 20)]
    [TestCase(ChessBoard.Beginning, 2, 400)]
    [TestCase(ChessBoard.Beginning, 3, 8902)]
    [TestCase(ChessBoard.Beginning, 4, 197281)]
    [TestCase(Crowded, 1, 48)]
    [TestCase(Crowded, 2, 2039)]
    [TestCase(Crowded, 3, 97862)]
    [TestCase("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4, 43238)]
    [TestCase("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3, 9467)]
    [TestCase("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3, 62379)]
    public void ThereAreExactlyTheMovesThatTheRulesAllow(string position, int depth, long expected) =>
        Assert.That(Count(new ChessBoard(position), depth), Is.EqualTo(expected));

    [Test]
    public void TakingBackLeavesEverythingAsItWas()
    {
        Random random = new Random(4);
        for (int game = 0; game < 30; game++)
        {
            ChessBoard board = new ChessBoard(game % 2 == 0 ? ChessBoard.Beginning : Crowded);
            Stack<(string, ulong)> before = new Stack<(string, ulong)>();
            for (int i = 0; i < 80; i++)
            {
                List<ChessMove> moves = board.Moves();
                if (moves.Count == 0) break;
                before.Push((board.Write(), board.Key));
                board.Make(moves[random.Next(moves.Count)]);
                Assert.That(new ChessBoard(board.Write()).Key, Is.EqualTo(board.Key), "the number of a position does not depend on how it was reached: " + board.Write());
            }
            while (before.Count > 0)
            {
                board.TakeBack();
                (string position, ulong key) = before.Pop();
                Assert.That(board.Write(), Is.EqualTo(position));
                Assert.That(board.Key, Is.EqualTo(key));
            }
        }
    }

    private static ChessGame Play(string position, params string[] moves)
    {
        ChessGame game = new ChessGame(null, ChessSide.Light, 1, position);
        foreach (string move in moves) Assert.That(game.TryPlay(ChessMove.Parse(move)), Is.True, move + " in " + game.Board.Write());
        return game;
    }

    [Test]
    public void AGameEndsInCheckmateAndSomebodyWins()
    {
        ChessGame game = Play(ChessBoard.Beginning, "e2e4", "e7e5", "f1c4", "b8c6", "d1h5", "g8f6", "h5f7");
        Assert.That(game.End, Is.EqualTo(ChessEnd.Checkmate));
        Assert.That(game.Winner, Is.EqualTo(ChessSide.Light));
        Assert.That(game.Played.Select(p => p.Text), Is.EqualTo(new[] { "e4", "e5", "Ac4", "Cc6", "Dh5", "Cf6", "Dxf7#" }));
        Assert.That(ChessWords.Tell(game.Played.Last()), Is.EqualTo("La dama come el peón en f7"));
        Assert.That(game.TryPlay(ChessMove.Parse("e8f7")), Is.False);
    }

    [Test]
    public void NobodyWinsWhenThereIsNothingLeftToDo()
    {
        Assert.That(Play("7k/5Q2/8/8/8/8/8/K7 w - - 0 1", "f7f1").End, Is.EqualTo(ChessEnd.None));
        Assert.That(Play("7k/8/8/6Q1/8/8/8/K7 w - - 0 1", "g5g6").End, Is.EqualTo(ChessEnd.Stalemate));
        Assert.That(Play("8/8/4k3/8/8/3p4/4K3/8 w - - 0 1", "e2d3").End, Is.EqualTo(ChessEnd.NothingLeft));
        Assert.That(Play(ChessBoard.Beginning, "g1f3", "g8f6", "f3g1", "f6g8", "g1f3", "g8f6", "f3g1").End, Is.EqualTo(ChessEnd.None));
        Assert.That(Play(ChessBoard.Beginning, "g1f3", "g8f6", "f3g1", "f6g8", "g1f3", "g8f6", "f3g1", "f6g8").End, Is.EqualTo(ChessEnd.Repetition));
        Assert.That(Play("4k3/8/8/8/8/8/R7/4K3 w - - 99 80", "a2a3").End, Is.EqualTo(ChessEnd.FiftyMoves));
    }

    [Test]
    public void SpecialMovesAreToldApart()
    {
        ChessGame castling = Play("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1g1", "e8c8");
        Assert.That(castling.Played.Select(p => p.Text), Is.EqualTo(new[] { "O-O", "O-O-O" }));
        Assert.That(castling.Board.KindAt(ChessSquare.Parse("f1")), Is.EqualTo(ChessKind.Rook));
        Assert.That(castling.Board.KindAt(ChessSquare.Parse("d8")), Is.EqualTo(ChessKind.Rook));

        ChessGame passing = Play("4k3/3p4/8/4P3/8/8/8/4K3 b - - 0 1", "d7d5", "e5d6");
        Assert.That(passing.Played[1].Taken, Is.EqualTo(ChessKind.Pawn));
        Assert.That(ChessSquare.Name(passing.Played[1].TakenAt), Is.EqualTo("d5"));
        Assert.That(passing.Board.IsEmpty(ChessSquare.Parse("d5")), Is.True);

        ChessGame crowning = Play("7k/P7/8/8/8/8/8/K7 w - - 0 1");
        Assert.That(crowning.Promotes(ChessSquare.Parse("a7"), ChessSquare.Parse("a8")), Is.True);
        Assert.That(crowning.From(ChessSquare.Parse("a7")).Count, Is.EqualTo(1), "a promotion is one step, whatever it turns into");
        Assert.That(crowning.TryPlay(ChessMove.Parse("a7a8")), Is.False, "it has to say into what");
        Assert.That(crowning.TryPlay(ChessMove.Parse("a7a8q")), Is.True);
        Assert.That(crowning.Played[0].Text, Is.EqualTo("a8=D+"));

        Assert.That(Play("4k3/8/8/8/8/8/8/R3K2R w - - 0 1", "a1d1").Played[0].Text, Is.EqualTo("Td1"));
        Assert.That(Play("6k1/8/8/8/8/8/K7/R6R w - - 0 1", "a1d1").Played[0].Text, Is.EqualTo("Tad1"));
    }

    [Test]
    public void ThePlayerCanTakeBackAndAskForHintsButNotForever()
    {
        ChessGame game = new ChessGame(ChessRivals.All[0], ChessSide.Light, 7);
        ChessThinker thinker = new ChessThinker();
        Assert.That(game.CanRegret, Is.False);
        for (int i = 0; i < ChessGame.MostRegrets; i++)
        {
            string before = game.Board.Write();
            Assert.That(game.TryPlay(game.Allowed[3]), Is.True);
            Assert.That(game.CanRegret, Is.False, "it is the turn of the rival");
            Assert.That(game.TryPlay(game.Rival.Choose(game.Board, thinker, game.Luck)), Is.True);
            Assert.That(game.Regret(), Is.EqualTo(2));
            Assert.That(game.Board.Write(), Is.EqualTo(before));
        }
        game.TryPlay(game.Allowed[3]);
        game.TryPlay(game.Rival.Choose(game.Board, thinker, game.Luck));
        Assert.That(game.CanRegret, Is.False);
        for (int i = 0; i < ChessGame.MostHints; i++) Assert.That(game.TakeHint(), Is.True);
        Assert.That(game.TakeHint(), Is.False);
        Assert.That(game.IsAlone, Is.False);
    }

    [Test]
    public void ADefeatCanGoBackToWhenItWasStillOpen()
    {
        ChessGame game = new ChessGame(ChessRivals.All[2], ChessSide.Light, 7);
        foreach (string move in new[] { "f2f3", "e7e5", "g2g4", "d8h4" }) game.TryPlay(ChessMove.Parse(move));
        Assert.That(game.End, Is.EqualTo(ChessEnd.Checkmate));
        Assert.That(game.HasWon, Is.False);
        Assert.That(game.GoBack(1), Is.EqualTo(2));
        Assert.That(game.IsMyTurn, Is.True);
        Assert.That(game.IsAlone, Is.False, "whoever goes on does not win the crown");
        Assert.That(game.Played.Count, Is.EqualTo(2));
    }

    [Test]
    public void AGameLeftHalfwayGoesOnAnotherDay()
    {
        ChessGame game = new ChessGame(ChessRivals.All[3], ChessSide.Dark, 91);
        game.TryPlay(ChessMove.Parse("e2e4"));
        game.TakeHint();
        game.TryPlay(ChessMove.Parse("c7c5"));
        ChessGame again = new ChessMemo(game).Open();
        Assert.That(again.Board.Write(), Is.EqualTo(game.Board.Write()));
        Assert.That(again.Rival, Is.SameAs(game.Rival));
        Assert.That((again.Mine, again.Luck, again.HintsUsed, again.Played.Count), Is.EqualTo((game.Mine, 91, 1, 2)));

        Assert.That(new ChessMemo().Open(), Is.Null);
        foreach (string broken in new[] { "e2e5", "e2e4 e2e4", "hola", "e2e4  e7e5", "f2f3 e7e5 g2g4 d8h4" })
        {
            ChessMemo memo = new ChessMemo(game) { moves = broken, hints = 90 };
            memo.Check();
            Assert.That(memo.Open(), Is.Null, broken);
        }
    }

    // ---- The finger ------------------------------------------------------------------------------

    /// <summary>A camera like the one of the game looks at a point; the ray through it is the finger.</summary>
    private static int Touch(ChessBoard board, double x, double y, double z, Func<int, bool> useful) =>
        ChessReach.Find(board, 0, 14, -15, x, y - 14, z + 15, useful);

    [Test]
    public void AFingerFindsWhatItPointsAt()
    {
        ChessBoard board = new ChessBoard();
        Func<int, bool> own = s => !board.IsEmpty(s) && board.SideAt(s) == ChessSide.Light;
        for (int square = 0; square < ChessSquare.Numbers; square++)
        {
            if (!ChessSquare.IsInside(square)) continue;
            double x = ChessReach.X(square), z = ChessReach.Z(square);
            Assert.That(ChessReach.SquareAt(x, z), Is.EqualTo(square));
            // The middle of the body of every piece of the player.
            if (own(square)) Assert.That(Touch(board, x, ChessReach.HeightOf(board.KindAt(square)) * 0.4, z, own), Is.EqualTo(square), ChessSquare.Name(square));
        }
        Assert.That(Touch(board, 9, 0, 0, own), Is.EqualTo(ChessSquare.None));
        Assert.That(ChessReach.Find(board, 0, 5, 0, 0, 1, 0, own), Is.EqualTo(ChessSquare.None), "up to the sky");
    }

    [Test]
    public void AnEmptySquareBehindAPieceCanBeReached()
    {
        // The pawn of e2 hides a part of e3 and e4, where it can go.
        ChessBoard board = new ChessBoard();
        int e2 = ChessSquare.Parse("e2"), e3 = ChessSquare.Parse("e3"), e4 = ChessSquare.Parse("e4");
        Func<int, bool> useful = s => s == e3 || s == e4 || !board.IsEmpty(s) && board.SideAt(s) == ChessSide.Light;
        Assert.That(Touch(board, ChessReach.X(e3), 0, ChessReach.Z(e3), useful), Is.EqualTo(e3));
        Assert.That(Touch(board, ChessReach.X(e4), 0, ChessReach.Z(e4), useful), Is.EqualTo(e4));
        Assert.That(Touch(board, ChessReach.X(e2), 0.35, ChessReach.Z(e2), useful), Is.EqualTo(e2));
        // A tall queen does not hide the square behind it once it has been chosen, not even from a lower seat.
        ChessBoard late = new ChessBoard("5k2/3QR3/8/1p6/5P1p/1p2P3/2P5/6K1 w - - 0 2");
        int d7 = ChessSquare.Parse("d7"), d8 = ChessSquare.Parse("d8");
        Func<int, bool> asks = s => s == d8 || !late.IsEmpty(s) && late.SideAt(s) == ChessSide.Light;
        double low = ChessReach.Z(d8) + 12.6;
        Assert.That(ChessReach.Find(late, 0, 16.8, -12.6, ChessReach.X(d8), -16.8, low, asks, d7), Is.EqualTo(d8));
        Assert.That(ChessReach.Find(late, 0, 16.8, -12.6, ChessReach.X(d7), -16.8, low - 1, asks, d7), Is.EqualTo(d7), "and it can still be let go");
        // The head of a king that can be taken is enough, even if there is wood behind it.
        int e8 = ChessSquare.Parse("e8");
        Assert.That(Touch(board, ChessReach.X(e8), 1.3, ChessReach.Z(e8), s => s == e8), Is.EqualTo(e8));
    }

    // ---- The rivals ------------------------------------------------------------------------------

    [Test]
    public void TheThinkerSeesWhatIsInFrontOfIt()
    {
        ChessThinker thinker = new ChessThinker();
        ChessThought mate = thinker.Think(new ChessBoard("6k1/5ppp/8/8/8/8/5PPP/3R2K1 w - - 0 1"), 4, 50000);
        Assert.That(mate.Move.ToString(), Is.EqualTo("d1d8"));
        Assert.That(mate.IsMate, Is.True);
        Assert.That(thinker.Think(new ChessBoard("4k3/8/8/3q4/4P3/8/8/4K3 w - - 0 1"), 3, 50000).Move.ToString(), Is.EqualTo("e4d5"), "a queen for nothing");
        Assert.That(thinker.Think(new ChessBoard("4k3/2p5/3p4/8/8/8/3Q4/4K3 w - - 0 1"), 3, 50000).Move.ToString(), Is.Not.EqualTo("d2d6"), "a queen is not given for a pawn");
        Assert.That(thinker.Think(new ChessBoard("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"), 3, 1000).Move.IsNone, Is.True, "there is nothing to do");
    }

    [Test]
    public void ARivalAlwaysAnswersTheSameToTheSame()
    {
        foreach (ChessRival rival in ChessRivals.All)
        {
            ChessBoard board = new ChessBoard(Crowded);
            ChessMove first = rival.Choose(board, new ChessThinker(), 11);
            Assert.That(board.Moves(), Does.Contain(first));
            Assert.That(rival.Choose(board, new ChessThinker(), 11), Is.EqualTo(first), rival.Name);
            Assert.That(board.Write(), Is.EqualTo(new ChessBoard(Crowded).Write()), "it thinks on another board");
        }
    }

    [Test]
    public void EveryRivalIsHarderThanTheOneBefore()
    {
        for (int i = 1; i < ChessRivals.All.Count; i++)
        {
            ChessRival easy = ChessRivals.All[i - 1], hard = ChessRivals.All[i];
            Assert.That(hard.Positions, Is.GreaterThan(easy.Positions));
            Assert.That(hard.Doubt, Is.LessThan(easy.Doubt));
            Assert.That(hard.Slips, Is.LessThanOrEqualTo(easy.Slips));
        }
        // Not only on paper: the third one wins almost everything against the first.
        ChessThinker one = new ChessThinker(), other = new ChessThinker();
        int points = 0;
        for (int game = 0; game < 6; game++)
        {
            ChessSide strong = (ChessSide)(game % 2);
            ChessGame played = new ChessGame(null, ChessSide.Light, game);
            while (!played.IsOver && played.Played.Count < 160)
                played.TryPlay(played.Board.Turn == strong ? ChessRivals.All[2].Choose(played.Board, one, game) : ChessRivals.All[0].Choose(played.Board, other, game));
            points += played.Winner == strong ? 2 : played.Winner == null ? 1 : 0;
        }
        Assert.That(points, Is.GreaterThanOrEqualTo(10));
    }

    [Test]
    public void ThinkingCanBeStoppedAndKeepsWhatItHad()
    {
        int asked = 0;
        ChessThought thought = new ChessThinker().Think(new ChessBoard(Crowded), 20, 10_000_000, 0, null, () => ++asked > 3);
        Assert.That(thought.Move.IsNone, Is.False);
        Assert.That(thought.Nodes, Is.LessThan(20000));
    }

    // ---- The checkmates --------------------------------------------------------------------------

    private static List<MateProblem> Bank([CallerFilePath] string here = "")
    {
        string file = Path.Combine(Path.GetDirectoryName(here), "../../Resources/BERNEOX/Chess/mates.txt");
        return MateProblem.Read(File.ReadAllText(file));
    }

    [Test]
    public void EveryProblemHasOneWayToBeginAndNoShorterOne()
    {
        List<MateProblem> bank = Bank();
        Assert.That(bank.Select(p => p.Position).Distinct().Count(), Is.EqualTo(bank.Count));
        foreach (int moves in MateRun.Order.Distinct()) Assert.That(bank.Count(p => p.Moves == moves), Is.GreaterThanOrEqualTo(60), "in " + moves);
        // The longest take a while: a part of them is enough to notice a wrong rule.
        foreach (MateProblem problem in bank.Where((p, i) => p.Moves < 3 || i % 6 == 0))
        {
            ChessBoard board = new ChessBoard(problem.Position);
            Assert.That(board.Turn, Is.EqualTo(ChessSide.Light), problem.Position);
            Assert.That(MateSolver.Keys(board, problem.Moves).Count, Is.EqualTo(1), problem.Position);
            if (problem.Moves > 1) Assert.That(MateSolver.Keys(board, problem.Moves - 1), Is.Empty, problem.Position);
        }
    }

    [Test]
    public void ARunIsSolvedStepByStep()
    {
        MateRun run = MateRun.Deal(Bank(), 5);
        Assert.That(run.Count, Is.EqualTo(5));
        int points = 0;
        for (int i = 0; i < run.Count; i++)
        {
            Assert.That(run.Problem.Moves, Is.EqualTo(MateRun.Order[i]));
            MateStep step = run.Try(run.Way());
            for (int left = run.Problem.Moves - 1; step == MateStep.Right; left--)
            {
                Assert.That(run.MovesLeft, Is.EqualTo(left));
                run.Answer();
                step = run.Try(run.Way());
            }
            Assert.That(step, Is.EqualTo(MateStep.Mate));
            Assert.That(run.LastPoints, Is.EqualTo(MateRun.PerMove * run.Problem.Moves + MateRun.Quick + MateRun.StreakPoints * i));
            points += run.LastPoints;
            run.Next();
        }
        Assert.That(run.Phase, Is.EqualTo(MatePhase.Finished));
        Assert.That(run.Score, Is.EqualTo(points));
        Assert.That(run.BestStreak, Is.EqualTo(5));
    }

    [Test]
    public void MistakesCostPointsAndTheThirdOneShowsTheWay()
    {
        MateRun run = MateRun.Deal(Bank(), 9);
        int full = run.Worth;
        ChessMove way = run.Way(), wrong = run.Board.Moves().First(m => m != way);
        Assert.That(run.Try(wrong), Is.EqualTo(MateStep.Wrong));
        Assert.That(run.Worth, Is.EqualTo(full - MateRun.Miss));
        Assert.That(run.Hint(), Is.EqualTo(way));
        Assert.That(run.Worth, Is.EqualTo(full - MateRun.Miss - MateRun.HintCost));
        run.Hint();
        Assert.That(run.Worth, Is.EqualTo(full - MateRun.Miss - MateRun.HintCost), "the same hint is not paid twice");
        run.Tick(1000f);
        Assert.That(run.Worth, Is.GreaterThanOrEqualTo(MateRun.PerMove / 2));
        run.Try(wrong);
        run.Try(wrong);
        Assert.That(run.Phase, Is.EqualTo(MatePhase.Shown));
        Assert.That(run.Try(way), Is.EqualTo(MateStep.Wrong), "it has been given up");
        Assert.That(run.Show(), Is.EqualTo(way));
        Assert.That(run.Board.HasMoves, Is.False);
        Assert.That(run.Score, Is.Zero);
        run.Next();
        Assert.That(run.Index, Is.EqualTo(1));
    }

    [Test]
    public void TheSameSeedBringsTheSameFive()
    {
        List<MateProblem> bank = Bank();
        string Five(int seed)
        {
            MateRun run = MateRun.Deal(bank, seed);
            List<string> all = new List<string>();
            while (run.Phase != MatePhase.Finished)
            {
                all.Add(run.Problem.Position);
                ChessMove way = run.Way();
                while (run.Phase == MatePhase.Solving) if (run.Try(way) == MateStep.Right) { run.Answer(); way = run.Way(); }
                run.Next();
            }
            return string.Join("\n", all);
        }
        Assert.That(Five(77), Is.EqualTo(Five(77)));
        Assert.That(Five(78), Is.Not.EqualTo(Five(77)));
    }

    // ---- What is remembered ----------------------------------------------------------------------

    [Test]
    public void VictoriesAndCrownsAreWrittenDown()
    {
        ChessRecords records = new ChessRecords();
        ChessGame Won(bool helped)
        {
            ChessGame game = new ChessGame(ChessRivals.All[1], ChessSide.Light, 1);
            if (helped) game.TakeHint();
            foreach (string move in new[] { "e2e4", "e7e5", "f1c4", "b8c6", "d1h5", "g8f6", "h5f7" }) game.TryPlay(ChessMove.Parse(move));
            return game;
        }
        Assert.That(records.Register(Won(true)), Is.EqualTo(ChessRecordKind.Rival));
        Assert.That(records.Crowns, Is.Zero);
        Assert.That(records.Register(Won(false)), Is.EqualTo(ChessRecordKind.Crown));
        Assert.That(records.Register(Won(false)), Is.EqualTo(ChessRecordKind.None));
        Assert.That(records.gamesWon, Is.EqualTo(3));
        Assert.That(records.RivalsBeaten, Is.EqualTo(1));
        Assert.That(records.shortest[1], Is.EqualTo(4));
        Assert.That(records.movesMade, Is.EqualTo(12));
        Assert.That(records.piecesTaken, Is.EqualTo(3));
        Assert.That(records.NextRival, Is.Zero);

        ChessGame left = new ChessGame(ChessRivals.All[0], ChessSide.Light, 1);
        left.TryPlay(ChessMove.Parse("e2e4"));
        left.GiveUp();
        Assert.That(records.Register(left), Is.EqualTo(ChessRecordKind.None));
        Assert.That(records.gamesPlayed, Is.EqualTo(3), "a game that is left is not a finished one");
        Assert.That(records.movesMade, Is.EqualTo(13));
    }

    [Test]
    public void BrokenRecordsAreMended()
    {
        ChessRecords records = new ChessRecords { gamesPlayed = 2, gamesWon = 9, wins = new[] { 1 }, crowns = null, bestStreak = 99, movesMade = -4 };
        records.crowns = new[] { 5, 5, 5, 5, 5, 5, 5, 5 };
        records.Check();
        Assert.That(records.gamesWon, Is.EqualTo(2));
        Assert.That(records.wins.Length, Is.EqualTo(ChessRivals.Count));
        Assert.That(records.crowns.Length, Is.EqualTo(ChessRivals.Count));
        Assert.That(records.crowns.Sum(), Is.LessThanOrEqualTo(records.wins.Sum()));
        Assert.That(records.bestStreak, Is.EqualTo(5));
        Assert.That(records.movesMade, Is.Zero);
    }
}
