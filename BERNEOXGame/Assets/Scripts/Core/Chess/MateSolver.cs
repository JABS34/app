using System.Collections.Generic;

namespace Berneox.Chess
{
    /// <summary>Knows whether a position is won by checkmate in so many moves, whatever the other side does.</summary>
    public static class MateSolver
    {
        /// <summary>The first moves that give checkmate in at most so many moves.</summary>
        public static List<ChessMove> Keys(ChessBoard board, int moves, int most = int.MaxValue)
        {
            List<ChessMove> found = new List<ChessMove>();
            foreach (ChessMove move in board.Moves())
            {
                if (!Holds(board, move, moves)) continue;
                found.Add(move);
                if (found.Count >= most) break;
            }
            return found;
        }

        /// <summary>Whether after this move the other side is lost in at most so many, this one included.</summary>
        public static bool Holds(ChessBoard board, ChessMove move, int moves)
        {
            board.Make(move);
            bool holds = IsLost(board, moves - 1);
            board.TakeBack();
            return holds;
        }

        /// <summary>Whether the side that moves is checkmated already, or will be in so many moves of the other.</summary>
        private static bool IsLost(ChessBoard board, int moves)
        {
            bool check = board.IsInCheck;
            // The last move is always a check: without it there is nothing to look at.
            if (moves == 0) return check && !board.HasMoves;
            List<ChessMove> replies = board.Moves();
            if (replies.Count == 0) return check;
            foreach (ChessMove reply in replies)
            {
                board.Make(reply);
                bool won = Wins(board, moves);
                board.TakeBack();
                if (!won) return false;
            }
            return true;
        }

        private static bool Wins(ChessBoard board, int moves)
        {
            List<ChessMove> tries = board.Moves();
            for (int i = 0; i < tries.Count; i++) if (Holds(board, tries[i], 1)) return true;
            if (moves < 2) return false;
            for (int i = 0; i < tries.Count; i++) if (Holds(board, tries[i], moves)) return true;
            return false;
        }

        /// <summary>The answer that resists longest. The board is that of the side that is losing.</summary>
        /// <param name="moves">Moves that the winner still has.</param>
        public static ChessMove Defend(ChessBoard board, int moves)
        {
            ChessMove best = default;
            int longest = -1, fewest = int.MaxValue;
            foreach (ChessMove reply in board.Moves())
            {
                board.Make(reply);
                int lasts = 1;
                while (lasts < moves && !Wins(board, lasts)) lasts++;
                // Between two that last the same, the one that leaves fewer ways to win.
                int ways = Keys(board, lasts).Count;
                board.TakeBack();
                if (lasts < longest || lasts == longest && ways >= fewest) continue;
                longest = lasts;
                fewest = ways;
                best = reply;
            }
            return best;
        }
    }
}
