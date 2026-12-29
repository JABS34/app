using System;

namespace Berneox.Chess
{
    /// <summary>
    /// What a position is worth in hundredths of a pawn: what each piece is worth and where it stands well, which is not
    /// the same with a full board and when hardly anything is left.
    /// </summary>
    internal static class ChessValue
    {
        /// <summary>Pawn, knight, bishop, rook, queen and king, with a full board and with an empty one.</summary>
        public static readonly int[] Full = { 0, 92, 325, 340, 480, 980, 0 }, Empty = { 0, 115, 300, 320, 530, 960, 0 };
        /// <summary>How much of a full board each piece is.</summary>
        private static readonly int[] Weight = { 0, 0, 1, 1, 2, 4, 0 };
        private const int Whole = 24, PairOfBishops = 32, Doubled = 14, Alone = 12;
        private static readonly int[] Advance = { 0, 0, 4, 10, 20, 40, 66, 0 };
        /// <summary>A pawn that no other can stop any more, by how far it has gone.</summary>
        private static readonly int[] Free = { 0, 8, 12, 22, 42, 74, 120, 0 };

        private static readonly int[][] PlaceFull = Table(true), PlaceEmpty = Table(false);

        private static int[][] Table(bool full)
        {
            int[][] table = new int[7][];
            for (int kind = 1; kind < table.Length; kind++)
            {
                table[kind] = new int[ChessSquare.Numbers];
                for (int square = 0; square < ChessSquare.Numbers; square++)
                    if (ChessSquare.IsInside(square)) table[kind][square] = PlaceOf((ChessKind)kind, ChessSquare.File(square), ChessSquare.Rank(square), full);
            }
            return table;
        }

        /// <summary>Seen from light, whose first rank is 0.</summary>
        private static int PlaceOf(ChessKind kind, int file, int rank, bool full)
        {
            // From 0 in the middle to 3 at the edge, across and along.
            int across = Math.Abs(2 * file - 7) / 2, along = Math.Abs(2 * rank - 7) / 2, edge = Math.Max(across, along);
            switch (kind)
            {
                case ChessKind.Pawn:
                    if (!full) return Advance[rank] * 3 / 2;
                    return Advance[rank] + (across == 0 ? rank == 1 ? -16 : rank == 3 ? 20 : rank == 2 ? 6 : 8 : across == 1 && rank == 3 ? 8 : 0);
                case ChessKind.Knight: return 22 - 13 * edge - 5 * Math.Min(across, along) - (full && rank == 0 ? 6 : 0);
                case ChessKind.Bishop: return 12 - 6 * edge + (file == 1 && rank == 1 || file == 6 && rank == 1 ? 12 : 0) - (full && rank == 0 ? 10 : 0);
                case ChessKind.Rook: return (rank == 6 ? 18 : 0) + (full && rank == 0 && across <= 1 ? 8 : 0);
                case ChessKind.Queen: return full ? (rank == 0 ? 0 : 4 - 2 * edge) : 16 - 8 * edge;
                default:
                    if (!full) return 36 - 18 * edge - 5 * Math.Min(across, along);
                    if (rank > 1) return -40 - 12 * rank;
                    return (rank == 0 ? 8 : -8) + (file == 6 || file == 1 || file == 2 ? 26 : file == 7 || file == 0 ? 18 : -10);
            }
        }

        /// <summary>From the side that moves: more is better for it.</summary>
        public static int Of(ChessBoard board, int[] pawns)
        {
            int full = 0, empty = 0, weight = 0;
            Array.Clear(pawns, 0, pawns.Length);
            int bishopsLight = 0, bishopsDark = 0;
            for (int square = 0; square < ChessSquare.Numbers; square++)
            {
                if (!ChessSquare.IsInside(square)) { square += 7; continue; }
                int piece = board.CodeAt(square);
                if (piece == 0) continue;
                int kind = piece & 7, sign = piece >> 3 == 0 ? 1 : -1, seen = sign > 0 ? square : square ^ 0x70;
                full += sign * (Full[kind] + PlaceFull[kind][seen]);
                empty += sign * (Empty[kind] + PlaceEmpty[kind][seen]);
                weight += Weight[kind];
                if (kind == (int)ChessKind.Pawn)
                {
                    // For each side and file: how many there are, and the first and the last rank, as each side counts them.
                    int at = (sign > 0 ? 0 : 8) + ChessSquare.File(square), rank = ChessSquare.Rank(seen);
                    pawns[at]++;
                    pawns[16 + at] = Math.Max(pawns[16 + at], rank);
                    pawns[32 + at] = pawns[32 + at] == 0 ? rank : Math.Min(pawns[32 + at], rank);
                }
                else if (kind == (int)ChessKind.Bishop) { if (sign > 0) bishopsLight++; else bishopsDark++; }
            }
            int extra = (bishopsLight > 1 ? PairOfBishops : 0) - (bishopsDark > 1 ? PairOfBishops : 0);
            for (int side = 0; side < 2; side++)
            {
                int mine = side * 8, theirs = 8 - mine, sign = side == 0 ? 1 : -1;
                for (int file = 0; file < 8; file++)
                {
                    int count = pawns[mine + file];
                    if (count == 0) continue;
                    if (count > 1) extra -= sign * Doubled * (count - 1);
                    if ((file == 0 || pawns[mine + file - 1] == 0) && (file == 7 || pawns[mine + file + 1] == 0)) extra -= sign * Alone;
                    int rank = pawns[16 + mine + file];
                    bool free = true;
                    // Nobody in front of it, neither on its file nor on those beside it.
                    for (int near = Math.Max(0, file - 1); near <= Math.Min(7, file + 1) && free; near++)
                        free = pawns[theirs + near] == 0 || 7 - pawns[32 + theirs + near] <= rank;
                    if (free) empty += sign * Free[rank];
                    if (free) full += sign * Free[rank] / 2;
                }
            }
            weight = Math.Min(weight, Whole);
            int value = (full * weight + empty * (Whole - weight)) / Whole + extra;
            return board.Turn == ChessSide.Light ? value + 8 : 8 - value;
        }
    }
}
