using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Berneox.Chess;

/// <summary>
/// mates [seconds] [file]: plays games against itself and keeps the positions with a single checkmate in one, two or three.
/// league [games]: the rivals play against each other, to see that each one is harder than the one before.
/// </summary>
internal static class Program
{
    private static readonly int[] Wanted = { 0, 90, 120, 90 };

    private static int Main(string[] args)
    {
        string task = args.Length > 0 ? args[0] : "league";
        if (task == "mates") Mates(args.Length > 1 ? int.Parse(args[1]) : 50, args.Length > 2 ? args[2] : null);
        else League(args.Length > 1 ? int.Parse(args[1]) : 4);
        return 0;
    }

    private static void Mates(int seconds, string file)
    {
        List<(string Position, int Moves, int Beauty)>[] found = { null, new(), new(), new() };
        HashSet<string> known = new HashSet<string>();
        Stopwatch clock = Stopwatch.StartNew();
        Parallel.For(0, Environment.ProcessorCount, worker =>
        {
            ChessThinker thinker = new ChessThinker();
            for (int game = 0; clock.Elapsed.TotalSeconds < seconds; game++)
            {
                Random luck = new Random(worker * 100003 + game);
                ChessBoard board = new ChessBoard();
                // One of each length in a game at most, so that they do not look like each other.
                bool[] has = new bool[4];
                for (int ply = 0; ply < 140 && clock.Elapsed.TotalSeconds < seconds; ply++)
                {
                    List<ChessMove> moves = board.Moves();
                    if (moves.Count == 0 || !board.CanBeWon || board.IsExhausted) break;
                    ChessThought thought = thinker.Think(board, 2 + ply % 2, 6000, 60, luck);
                    if (ply > 12 && thought.Value > 250)
                        for (int n = 1; n <= 3; n++)
                        {
                            List<ChessMove> keys = MateSolver.Keys(board, n, 2);
                            if (keys.Count == 0) continue;
                            if (keys.Count > 1 || has[n]) break;
                            int beauty = Beauty(board, keys[0], n);
                            if (beauty < 0) break;
                            string position = Turned(board);
                            lock (known)
                                if (known.Add(position.Split(' ')[0])) found[n].Add((position, n, beauty));
                            has[n] = true;
                            break;
                        }
                    board.Make(ply < 4 || luck.Next(100) < 8 ? moves[luck.Next(moves.Count)] : thought.Move);
                }
            }
        });
        List<string> lines = new List<string>();
        for (int n = 1; n <= 3; n++)
        {
            Console.WriteLine("en " + n + ": " + found[n].Count);
            foreach (var each in found[n].OrderByDescending(f => f.Beauty).ThenBy(f => f.Position, StringComparer.Ordinal).Take(Wanted[n])) lines.Add(n + " " + each.Position);
        }
        if (file != null) File.WriteAllText(file, string.Join("\n", lines) + "\n");
    }

    /// <summary>How good a problem it is, or less than nothing when it is not worth keeping.</summary>
    private static int Beauty(ChessBoard board, ChessMove key, int moves)
    {
        int pieces = 0, mine = 0, theirs = 0;
        for (int square = 0; square < ChessSquare.Numbers; square++)
        {
            if (!ChessSquare.IsInside(square) || board.IsEmpty(square)) continue;
            pieces++;
            int worth = ChessGame.Worth(board.KindAt(square));
            if (board.SideAt(square) == board.Turn) mine += worth;
            else theirs += worth;
        }
        // On the small screen of a phone a crowded board is hard to read, and an empty one says little.
        if (pieces > 26 || pieces < 6) return -1;
        // Nor is there any merit in winning with an army against a lone king.
        if (mine - theirs > 14) return -1;
        ChessKind piece = board.KindAt(key.From), taken = board.KindAt(key.To);
        int checks = 0;
        foreach (ChessMove move in board.Moves())
        {
            board.Make(move);
            if (board.IsInCheck) checks++;
            board.TakeBack();
        }
        // With a single check on the board there is nothing to choose.
        if (checks < (moves == 1 ? 3 : 2)) return -1;
        int beauty = Math.Min(checks, 8) * 3 - Math.Max(0, mine - theirs) - Math.Abs(pieces - 15);
        board.Make(key);
        bool quiet = !board.IsInCheck, given = board.IsAttacked(key.To, board.Turn);
        board.TakeBack();
        if (moves > 1 && quiet) beauty += 14;
        // Giving something away to win is what makes a problem worth telling.
        if (given && ChessGame.Worth(piece) > ChessGame.Worth(taken)) beauty += moves == 1 ? 6 : 4 * (ChessGame.Worth(piece) - ChessGame.Worth(taken));
        if (piece == ChessKind.Knight || piece == ChessKind.Pawn || piece == ChessKind.King || key.Promotion == ChessKind.Knight) beauty += 8;
        if (taken != ChessKind.None && !given) beauty -= 8;
        return Math.Max(0, beauty + 20);
    }

    /// <summary>The same position with light to move: the board is turned upside down and the colours are changed.</summary>
    private static string Turned(ChessBoard board)
    {
        string[] parts = board.Write().Split(' ');
        if (parts[1] == "b")
        {
            string Swap(string text) => new string(text.Select(c => char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c)).ToArray());
            parts[0] = Swap(string.Join("/", parts[0].Split('/').Reverse()));
            parts[2] = parts[2] == "-" ? "-" : string.Concat(Swap(parts[2]).OrderBy(c => "KQkq".IndexOf(c)));
            if (parts[3] != "-") parts[3] = parts[3][0] + (parts[3][1] == '3' ? "6" : "3");
        }
        return parts[0] + " w " + parts[2] + " " + parts[3] + " 0 1";
    }

    private static void League(int games)
    {
        for (int hard = 1; hard < ChessRivals.Count; hard++)
        {
            int[] ends = new int[3];
            long moves = 0;
            Stopwatch clock = Stopwatch.StartNew();
            Parallel.For(0, games, game =>
            {
                ChessThinker one = new ChessThinker(), other = new ChessThinker();
                ChessSide strong = (ChessSide)(game % 2);
                ChessGame played = new ChessGame(null, ChessSide.Light, game);
                while (!played.IsOver && played.Played.Count < 200)
                    played.TryPlay(played.Board.Turn == strong ? ChessRivals.All[hard].Choose(played.Board, one, game) : ChessRivals.All[hard - 1].Choose(played.Board, other, game));
                lock (ends)
                {
                    ends[played.Winner == strong ? 0 : played.Winner == null ? 1 : 2]++;
                    moves += played.Played.Count;
                }
            });
            Console.WriteLine(ChessRivals.All[hard].Name + " contra " + ChessRivals.All[hard - 1].Name + ": gana " + ends[0] + ", empata " + ends[1] + ", pierde " + ends[2] + " (" + clock.ElapsedMilliseconds / Math.Max(1, moves) + " ms por jugada)");
        }
    }
}
