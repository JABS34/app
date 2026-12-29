using System;

namespace Berneox.Chess
{
    public enum ChessKind { None, Pawn, Knight, Bishop, Rook, Queen, King }

    public enum ChessSide { Light, Dark }

    /// <summary>
    /// The squares of the board, numbered so that whoever leaves it by any edge is noticed at once: the file goes in the
    /// first three bits, the rank in the fifth to seventh, and any other bit means outside.
    /// </summary>
    public static class ChessSquare
    {
        public const int None = -1, Numbers = 128;

        public static int At(int file, int rank) => rank * 16 + file;
        public static int File(int square) => square & 7;
        public static int Rank(int square) => square >> 4;
        public static bool IsInside(int square) => (square & 0x88) == 0;
        /// <summary>Whether it is one of the pale squares.</summary>
        public static bool IsPale(int square) => ((File(square) + Rank(square)) & 1) == 1;
        public static string Name(int square) => (char)('a' + File(square)) + (Rank(square) + 1).ToString();

        public static int Parse(string name) => At(name[0] - 'a', name[1] - '1');
    }

    /// <summary>A piece that goes from one square to another. Castling is written as the step of the king.</summary>
    public readonly struct ChessMove : IEquatable<ChessMove>
    {
        private readonly int code;

        public ChessMove(int from, int to, ChessKind promotion = ChessKind.None) => code = from | to << 7 | (int)promotion << 14;

        public int From => code & 127;
        public int To => code >> 7 & 127;
        /// <summary>What a pawn turns into when it gets to the end.</summary>
        public ChessKind Promotion => (ChessKind)(code >> 14);
        /// <summary>Nothing goes from a square to the same one.</summary>
        public bool IsNone => code == 0;
        internal int Code => code;

        public bool Equals(ChessMove other) => code == other.code;
        public override bool Equals(object other) => other is ChessMove move && Equals(move);
        public override int GetHashCode() => code;
        public static bool operator ==(ChessMove a, ChessMove b) => a.code == b.code;
        public static bool operator !=(ChessMove a, ChessMove b) => a.code != b.code;

        /// <summary>As engines write it: «e2e4», «e7e8q».</summary>
        public override string ToString() => IsNone ? "-" : ChessSquare.Name(From) + ChessSquare.Name(To) + (Promotion == ChessKind.None ? string.Empty : ".pnbrqk"[(int)Promotion].ToString());

        public static ChessMove Parse(string text) =>
            new ChessMove(ChessSquare.Parse(text), ChessSquare.Parse(text.Substring(2)), text.Length > 4 ? (ChessKind)".pnbrqk".IndexOf(text[4]) : ChessKind.None);
    }
}
