using System;
using System.Collections.Generic;

namespace Berneox.Chess
{
    public enum ChessEnd
    {
        None,
        Checkmate,
        /// <summary>Whoever moves is not in check and cannot move.</summary>
        Stalemate,
        Repetition,
        FiftyMoves,
        /// <summary>With what is left nobody can win.</summary>
        NothingLeft,
        GivenUp,
        /// <summary>Both have agreed on a draw.</summary>
        Agreed,
        /// <summary>One of the two has left the room where they were playing.</summary>
        Left
    }

    /// <summary>A move of a game that has already been made, with what is needed to tell it and to draw it.</summary>
    public readonly struct ChessPlayed
    {
        public readonly ChessMove Move;
        public readonly ChessSide Side;
        public readonly ChessKind Piece, Taken;
        /// <summary>Where the taken piece was: in taking in passing it is not where the pawn ends.</summary>
        public readonly int TakenAt;
        public readonly bool IsCastling;
        /// <summary>As it is written in Spanish: «Cf3», «Dxh7#».</summary>
        public readonly string Text;

        public ChessPlayed(ChessMove move, ChessSide side, ChessKind piece, ChessKind taken, int takenAt, bool isCastling, string text)
        {
            Move = move;
            Side = side;
            Piece = piece;
            Taken = taken;
            TakenAt = takenAt;
            IsCastling = isCastling;
            Text = text;
        }
    }

    /// <summary>A game of chess, against a rival of the forest, between two people who share the phone, or against somebody with theirs.</summary>
    public sealed class ChessGame
    {
        public const int MostHints = 3, MostRegrets = 3;

        private readonly List<ChessPlayed> played = new List<ChessPlayed>();
        private readonly List<ChessMove> moves = new List<ChessMove>();

        /// <param name="rival">Null when two people play.</param>
        /// <param name="mine">The side of the player. Between two people, the one that is nearer at the beginning.</param>
        public ChessGame(ChessRival rival, ChessSide mine, int luck, string position = ChessBoard.Beginning)
        {
            Rival = rival;
            Mine = mine;
            Luck = luck;
            Board = new ChessBoard(position);
            Look();
        }

        /// <summary>A game against somebody who plays with another phone: only one side is moved from here.</summary>
        public static ChessGame Far(ChessSide mine) => new ChessGame(null, mine, 0) { IsFar = true };

        public ChessBoard Board { get; }
        public ChessRival Rival { get; }
        public ChessSide Mine { get; }
        public int Luck { get; }
        public IReadOnlyList<ChessPlayed> Played => played;
        public IReadOnlyList<ChessMove> Allowed => moves;
        public ChessEnd End { get; private set; }
        /// <summary>Who has won. Only when the game has ended and somebody has.</summary>
        public ChessSide? Winner { get; private set; }
        public int HintsUsed { get; private set; }
        public int RegretsUsed { get; private set; }

        public bool IsOver => End != ChessEnd.None;
        /// <summary>The other one is on another phone.</summary>
        public bool IsFar { get; private set; }
        /// <summary>Both are at the same phone, and both sides are moved from here.</summary>
        public bool IsFriendly => Rival == null && !IsFar;
        public bool IsMyTurn => !IsOver && (IsFriendly || Board.Turn == Mine);
        public bool HasWon => Winner == Mine && !IsFriendly;
        /// <summary>Whether nothing but the player has decided the game.</summary>
        public bool IsAlone => HintsUsed == 0 && RegretsUsed == 0;
        public int HintsLeft => MostHints - HintsUsed;
        public int RegretsLeft => MostRegrets - RegretsUsed;

        /// <summary>Where a piece may go. A pawn that is promoted counts once.</summary>
        public List<int> From(int square)
        {
            List<int> found = new List<int>();
            foreach (ChessMove move in moves) if (move.From == square && !found.Contains(move.To)) found.Add(move.To);
            return found;
        }

        /// <summary>Whether that step ends in a promotion, so that it has to be asked into what.</summary>
        public bool Promotes(int from, int to)
        {
            foreach (ChessMove move in moves) if (move.From == from && move.To == to) return move.Promotion != ChessKind.None;
            return false;
        }

        /// <summary>Makes a move if the rules allow it.</summary>
        public bool TryPlay(ChessMove move)
        {
            if (IsOver || !moves.Contains(move)) return false;
            played.Add(ChessWords.Record(Board, move, moves));
            Board.Make(move);
            Look();
            return true;
        }

        private void Look()
        {
            moves.Clear();
            moves.AddRange(Board.Moves());
            End = ChessEnd.None;
            Winner = null;
            if (moves.Count == 0)
            {
                End = Board.IsInCheck ? ChessEnd.Checkmate : ChessEnd.Stalemate;
                if (Board.IsInCheck) Winner = ChessBoard.Against(Board.Turn);
            }
            else if (!Board.CanBeWon) End = ChessEnd.NothingLeft;
            else if (Board.Repeats >= 3) End = ChessEnd.Repetition;
            else if (Board.IsExhausted) End = ChessEnd.FiftyMoves;
        }

        /// <summary>Whether there is a move of the player to take back.</summary>
        public bool CanRegret => !IsFar && (IsFriendly || RegretsLeft > 0) && !IsOver && IsMyTurn && played.Count >= (IsFriendly ? 1 : 2);

        /// <summary>Takes back the last move of the player and the answer to it. Between two people, only the last move.</summary>
        /// <returns>How many moves have been taken back.</returns>
        public int Regret()
        {
            if (!CanRegret) return 0;
            if (IsFriendly) return TakeBack(1);
            RegretsUsed++;
            return TakeBack(2);
        }

        /// <summary>After a defeat: the game goes back some moves, to when it was still open, and it is the turn of the player.</summary>
        /// <returns>How many moves have been taken back.</returns>
        public int GoBack(int turns)
        {
            if (End != ChessEnd.Checkmate || HasWon || IsFriendly || IsFar) return 0;
            RegretsUsed = Math.Min(MostRegrets, RegretsUsed + 1);
            // The last move was the checkmate of the rival; before it there is one of each in every turn.
            int count = Math.Min(played.Count, 2 * turns);
            if (count % 2 != 0) count--;
            return TakeBack(count);
        }

        private int TakeBack(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Board.TakeBack();
                played.RemoveAt(played.Count - 1);
            }
            Look();
            return count;
        }

        /// <summary>Notes down that a hint has been asked for.</summary>
        public bool TakeHint()
        {
            if (IsFriendly || IsFar || !IsMyTurn || HintsLeft <= 0) return false;
            HintsUsed++;
            return true;
        }

        /// <summary>The help that had been used before the game was left halfway.</summary>
        internal void Remember(int hints, int regrets)
        {
            HintsUsed = Math.Max(0, Math.Min(MostHints, hints));
            RegretsUsed = Math.Max(0, Math.Min(MostRegrets, regrets));
        }

        public void GiveUp() => GiveUp(IsFriendly ? Board.Turn : Mine);

        public void GiveUp(ChessSide who) => EndBy(ChessEnd.GivenUp, ChessBoard.Against(who));

        /// <summary>The other one has left the room, and with it the game.</summary>
        public void WinAlone() => EndBy(ChessEnd.Left, Mine);

        public void Agree() => EndBy(ChessEnd.Agreed, null);

        private void EndBy(ChessEnd end, ChessSide? winner)
        {
            if (IsOver) return;
            End = end;
            Winner = winner;
        }

        /// <summary>The last move had not got to the other phone, and it turns out that it could not be made.</summary>
        internal void Unplay()
        {
            if (played.Count > 0) TakeBack(1);
        }

        /// <summary>Pieces that a side has taken, the most valuable first.</summary>
        public List<ChessKind> TakenBy(ChessSide side)
        {
            List<ChessKind> found = new List<ChessKind>();
            foreach (ChessPlayed each in played) if (each.Side == side && each.Taken != ChessKind.None) found.Add(each.Taken);
            found.Sort((a, b) => b.CompareTo(a));
            return found;
        }

        /// <summary>How much more a side has than the other, as it is counted at any table: a queen is nine pawns.</summary>
        public int Ahead(ChessSide side)
        {
            int total = 0;
            for (int square = 0; square < ChessSquare.Numbers; square++)
                if (ChessSquare.IsInside(square) && !Board.IsEmpty(square)) total += (Board.SideAt(square) == side ? 1 : -1) * Worth(Board.KindAt(square));
            return total;
        }

        public static int Worth(ChessKind kind)
        {
            switch (kind)
            {
                case ChessKind.Pawn: return 1;
                case ChessKind.Knight: case ChessKind.Bishop: return 3;
                case ChessKind.Rook: return 5;
                case ChessKind.Queen: return 9;
                default: return 0;
            }
        }
    }
}
