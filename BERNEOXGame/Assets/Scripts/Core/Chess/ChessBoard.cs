using System;
using System.Collections.Generic;
using System.Text;

namespace Berneox.Chess
{
    /// <summary>
    /// A position with all the rules of chess: castling, taking in passing, promotion, and what is needed to know when
    /// nobody can win any more. Moves are made and taken back on the same board, which is how the rival thinks.
    /// </summary>
    public sealed class ChessBoard
    {
        public const string Beginning = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        /// <summary>Who may still castle: bits of the short and the long side of light, and then of dark.</summary>
        private const int LightShort = 1, LightLong = 2, DarkShort = 4, DarkLong = 8;

        private static readonly int[] KnightSteps = { 33, 31, 18, 14, -33, -31, -18, -14 };
        private static readonly int[] Straight = { 16, -16, 1, -1 };
        private static readonly int[] Slanted = { 17, 15, -17, -15 };
        private static readonly int[] Around = { 16, -16, 1, -1, 17, 15, -17, -15 };
        private static readonly ChessKind[] Promotions = { ChessKind.Queen, ChessKind.Knight, ChessKind.Rook, ChessKind.Bishop };

        private static readonly ulong[][] Keys = new ulong[15][];
        private static readonly ulong[] CastlingKeys = new ulong[16], PassingKeys = new ulong[8];
        private static readonly ulong DarkKey;
        /// <summary>What is lost of the right to castle when something leaves or gets to each square.</summary>
        private static readonly int[] Keeps = new int[ChessSquare.Numbers];

        /// <summary>What cannot be worked out backwards from a move.</summary>
        private struct Before
        {
            public ChessMove Move;
            public int Taken, Castling, Passing, Quiet;
            public ulong Key;
        }

        private readonly int[] pieces = new int[ChessSquare.Numbers];
        private readonly int[] kings = new int[2];
        private readonly List<Before> past = new List<Before>(256);
        private int castling, passing, quiet, number;

        static ChessBoard()
        {
            ulong state = 0x9E3779B97F4A7C15;
            ulong Next()
            {
                state += 0x9E3779B97F4A7C15;
                ulong z = state;
                z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9;
                z = (z ^ z >> 27) * 0x94D049BB133111EB;
                return z ^ z >> 31;
            }
            for (int piece = 0; piece < Keys.Length; piece++)
            {
                Keys[piece] = new ulong[ChessSquare.Numbers];
                for (int square = 0; square < ChessSquare.Numbers; square++) Keys[piece][square] = Next();
            }
            for (int i = 0; i < CastlingKeys.Length; i++) CastlingKeys[i] = Next();
            for (int i = 0; i < PassingKeys.Length; i++) PassingKeys[i] = Next();
            DarkKey = Next();
            for (int i = 0; i < Keeps.Length; i++) Keeps[i] = 15;
            Keeps[ChessSquare.Parse("a1")] = 15 & ~LightLong;
            Keeps[ChessSquare.Parse("h1")] = 15 & ~LightShort;
            Keeps[ChessSquare.Parse("e1")] = 15 & ~(LightShort | LightLong);
            Keeps[ChessSquare.Parse("a8")] = 15 & ~DarkLong;
            Keeps[ChessSquare.Parse("h8")] = 15 & ~DarkShort;
            Keeps[ChessSquare.Parse("e8")] = 15 & ~(DarkShort | DarkLong);
        }

        public ChessBoard(string position = Beginning) => Set(position);

        /// <summary>The same position with the same past, to think with it apart.</summary>
        public ChessBoard(ChessBoard other)
        {
            Array.Copy(other.pieces, pieces, pieces.Length);
            Array.Copy(other.kings, kings, kings.Length);
            past.AddRange(other.past);
            castling = other.castling;
            passing = other.passing;
            quiet = other.quiet;
            number = other.number;
            Turn = other.Turn;
            Key = other.Key;
        }

        /// <summary>Whose turn it is.</summary>
        public ChessSide Turn { get; private set; }
        /// <summary>The same number for the same position, and almost certainly another one for any other.</summary>
        public ulong Key { get; private set; }
        /// <summary>Moves made on this board since it was set.</summary>
        public int Played => past.Count;
        public ChessMove Last => past.Count == 0 ? default : past[past.Count - 1].Move;

        public ChessKind KindAt(int square) => (ChessKind)(pieces[square] & 7);
        /// <summary>Only for a square that is not empty.</summary>
        public ChessSide SideAt(int square) => (ChessSide)(pieces[square] >> 3);
        public bool IsEmpty(int square) => pieces[square] == 0;
        public int KingOf(ChessSide side) => kings[(int)side];
        internal int CodeAt(int square) => pieces[square];

        public static ChessSide Against(ChessSide side) => (ChessSide)(1 - (int)side);
        private static int CodeOf(ChessSide side, ChessKind kind) => (int)side << 3 | (int)kind;

        // ---- Written down ----------------------------------------------------------------------------

        private void Set(string position)
        {
            string[] parts = position.Split(' ');
            Array.Clear(pieces, 0, pieces.Length);
            kings[0] = kings[1] = ChessSquare.None;
            past.Clear();
            int rank = 7, file = 0;
            foreach (char sign in parts[0])
            {
                if (sign == '/') { rank--; file = 0; }
                else if (char.IsDigit(sign)) file += sign - '0';
                else
                {
                    ChessKind kind = (ChessKind)".pnbrqk".IndexOf(char.ToLowerInvariant(sign));
                    ChessSide side = char.IsUpper(sign) ? ChessSide.Light : ChessSide.Dark;
                    int square = ChessSquare.At(file++, rank);
                    pieces[square] = CodeOf(side, kind);
                    if (kind == ChessKind.King) kings[(int)side] = square;
                }
            }
            Turn = parts.Length > 1 && parts[1] == "b" ? ChessSide.Dark : ChessSide.Light;
            castling = 0;
            if (parts.Length > 2)
                foreach (char sign in parts[2])
                    castling |= sign == 'K' ? LightShort : sign == 'Q' ? LightLong : sign == 'k' ? DarkShort : sign == 'q' ? DarkLong : 0;
            passing = parts.Length > 3 && parts[3] != "-" ? ChessSquare.Parse(parts[3]) : ChessSquare.None;
            quiet = parts.Length > 4 ? int.Parse(parts[4]) : 0;
            number = parts.Length > 5 ? int.Parse(parts[5]) : 1;
            Key = CastlingKeys[castling] ^ (Turn == ChessSide.Dark ? DarkKey : 0) ^ (passing >= 0 ? PassingKeys[ChessSquare.File(passing)] : 0);
            for (int square = 0; square < ChessSquare.Numbers; square++)
                if (ChessSquare.IsInside(square) && pieces[square] != 0) Key ^= Keys[pieces[square]][square];
        }

        /// <summary>The position in the usual notation of positions.</summary>
        public string Write()
        {
            StringBuilder text = new StringBuilder();
            for (int rank = 7; rank >= 0; rank--)
            {
                int empty = 0;
                for (int file = 0; file < 8; file++)
                {
                    int piece = pieces[ChessSquare.At(file, rank)];
                    if (piece == 0) { empty++; continue; }
                    if (empty > 0) text.Append(empty);
                    empty = 0;
                    char sign = ".pnbrqk"[piece & 7];
                    text.Append(piece >> 3 == 0 ? char.ToUpperInvariant(sign) : sign);
                }
                if (empty > 0) text.Append(empty);
                if (rank > 0) text.Append('/');
            }
            text.Append(Turn == ChessSide.Light ? " w " : " b ");
            if (castling == 0) text.Append('-');
            if ((castling & LightShort) != 0) text.Append('K');
            if ((castling & LightLong) != 0) text.Append('Q');
            if ((castling & DarkShort) != 0) text.Append('k');
            if ((castling & DarkLong) != 0) text.Append('q');
            text.Append(' ').Append(passing < 0 ? "-" : ChessSquare.Name(passing)).Append(' ').Append(quiet).Append(' ').Append(number);
            return text.ToString();
        }

        // ---- What can be done ------------------------------------------------------------------------

        public bool IsAttacked(int square, ChessSide by)
        {
            int side = (int)by << 3, back = by == ChessSide.Light ? -16 : 16;
            for (int way = -1; way <= 1; way += 2)
            {
                int from = square + back + way;
                if (ChessSquare.IsInside(from) && pieces[from] == (side | (int)ChessKind.Pawn)) return true;
            }
            foreach (int step in KnightSteps)
                if (ChessSquare.IsInside(square + step) && pieces[square + step] == (side | (int)ChessKind.Knight)) return true;
            for (int i = 0; i < Around.Length; i++)
            {
                int step = Around[i], away = 1;
                for (int from = square + step; ChessSquare.IsInside(from); from += step, away++)
                {
                    int piece = pieces[from];
                    if (piece == 0) continue;
                    if ((piece & 8) == side)
                    {
                        ChessKind kind = (ChessKind)(piece & 7);
                        if (kind == ChessKind.Queen || kind == (i < 4 ? ChessKind.Rook : ChessKind.Bishop) || away == 1 && kind == ChessKind.King) return true;
                    }
                    break;
                }
            }
            return false;
        }

        public bool IsInCheck => IsAttacked(kings[(int)Turn], Against(Turn));

        /// <summary>Every move that the rules allow now.</summary>
        public List<ChessMove> Moves()
        {
            List<ChessMove> found = new List<ChessMove>(48);
            Collect(found, false);
            int kept = 0;
            for (int i = 0; i < found.Count; i++)
            {
                if (!TryMake(found[i])) continue;
                TakeBack();
                found[kept++] = found[i];
            }
            found.RemoveRange(kept, found.Count - kept);
            return found;
        }

        public bool HasMoves
        {
            get
            {
                List<ChessMove> found = new List<ChessMove>(48);
                Collect(found, false);
                foreach (ChessMove move in found)
                    if (TryMake(move)) { TakeBack(); return true; }
                return false;
            }
        }

        /// <summary>How each piece moves, without looking yet at whether its own king is left in danger.</summary>
        internal void Collect(List<ChessMove> found, bool onlyTaking)
        {
            int side = (int)Turn << 3;
            for (int square = 0; square < ChessSquare.Numbers; square++)
            {
                if (!ChessSquare.IsInside(square)) { square += 7; continue; }
                int piece = pieces[square];
                if (piece == 0 || (piece & 8) != side) continue;
                switch ((ChessKind)(piece & 7))
                {
                    case ChessKind.Pawn: CollectPawn(found, square, onlyTaking); break;
                    case ChessKind.Knight: CollectSteps(found, square, KnightSteps, side, false, onlyTaking); break;
                    case ChessKind.Bishop: CollectSteps(found, square, Slanted, side, true, onlyTaking); break;
                    case ChessKind.Rook: CollectSteps(found, square, Straight, side, true, onlyTaking); break;
                    case ChessKind.Queen: CollectSteps(found, square, Around, side, true, onlyTaking); break;
                    case ChessKind.King:
                        CollectSteps(found, square, Around, side, false, onlyTaking);
                        if (!onlyTaking) CollectCastling(found, square);
                        break;
                }
            }
        }

        private void CollectSteps(List<ChessMove> found, int from, int[] steps, int side, bool slides, bool onlyTaking)
        {
            foreach (int step in steps)
                for (int to = from + step; ChessSquare.IsInside(to); to += step)
                {
                    int piece = pieces[to];
                    if (piece != 0)
                    {
                        if ((piece & 8) != side) found.Add(new ChessMove(from, to));
                        break;
                    }
                    if (!onlyTaking) found.Add(new ChessMove(from, to));
                    if (!slides) break;
                }
        }

        private void CollectPawn(List<ChessMove> found, int from, bool onlyTaking)
        {
            bool light = Turn == ChessSide.Light;
            int ahead = light ? 16 : -16, last = light ? 7 : 0, to = from + ahead;
            if (ChessSquare.IsInside(to) && pieces[to] == 0)
            {
                if (ChessSquare.Rank(to) == last) Promote(found, from, to);
                else if (!onlyTaking)
                {
                    found.Add(new ChessMove(from, to));
                    if (ChessSquare.Rank(from) == (light ? 1 : 6) && pieces[to + ahead] == 0) found.Add(new ChessMove(from, to + ahead));
                }
            }
            for (int way = -1; way <= 1; way += 2)
            {
                to = from + ahead + way;
                if (!ChessSquare.IsInside(to)) continue;
                bool takes = pieces[to] != 0 && pieces[to] >> 3 != (int)Turn;
                if (!takes && to != passing) continue;
                if (ChessSquare.Rank(to) == last) Promote(found, from, to);
                else found.Add(new ChessMove(from, to));
            }
        }

        private static void Promote(List<ChessMove> found, int from, int to)
        {
            foreach (ChessKind kind in Promotions) found.Add(new ChessMove(from, to, kind));
        }

        private void CollectCastling(List<ChessMove> found, int king)
        {
            int rights = Turn == ChessSide.Light ? castling : castling >> 2;
            if ((rights & 3) == 0) return;
            ChessSide other = Against(Turn);
            if (IsAttacked(king, other)) return;
            // The square where the king ends is looked at like that of any other move.
            if ((rights & 1) != 0 && pieces[king + 1] == 0 && pieces[king + 2] == 0 && !IsAttacked(king + 1, other)) found.Add(new ChessMove(king, king + 2));
            if ((rights & 2) != 0 && pieces[king - 1] == 0 && pieces[king - 2] == 0 && pieces[king - 3] == 0 && !IsAttacked(king - 1, other)) found.Add(new ChessMove(king, king - 2));
        }

        // ---- Making a move and taking it back --------------------------------------------------------

        /// <summary>Makes one of the collected moves. If it leaves its own king in danger nothing changes.</summary>
        internal bool TryMake(ChessMove move)
        {
            Make(move);
            if (!IsAttacked(kings[1 - (int)Turn], Turn)) return true;
            TakeBack();
            return false;
        }

        /// <summary>Makes a move that has already been found to be allowed.</summary>
        public void Make(ChessMove move)
        {
            int from = move.From, to = move.To, piece = pieces[from], taken = pieces[to];
            ChessKind kind = (ChessKind)(piece & 7);
            past.Add(new Before { Move = move, Taken = taken, Castling = castling, Passing = passing, Quiet = quiet, Key = Key });
            ulong key = Key ^ CastlingKeys[castling] ^ (passing >= 0 ? PassingKeys[ChessSquare.File(passing)] : 0) ^ DarkKey;
            if (taken != 0) key ^= Keys[taken][to];
            if (kind == ChessKind.Pawn && to == passing && taken == 0)
            {
                int beside = ChessSquare.At(ChessSquare.File(to), ChessSquare.Rank(from));
                key ^= Keys[pieces[beside]][beside];
                pieces[beside] = 0;
            }
            int put = move.Promotion == ChessKind.None ? piece : CodeOf(Turn, move.Promotion);
            pieces[from] = 0;
            pieces[to] = put;
            key ^= Keys[piece][from] ^ Keys[put][to];
            if (kind == ChessKind.King)
            {
                kings[(int)Turn] = to;
                if (Math.Abs(to - from) == 2)
                {
                    int corner = to > from ? to + 1 : to - 2, beside = (from + to) / 2, rook = pieces[corner];
                    pieces[corner] = 0;
                    pieces[beside] = rook;
                    key ^= Keys[rook][corner] ^ Keys[rook][beside];
                }
            }
            castling &= Keeps[from] & Keeps[to];
            passing = kind == ChessKind.Pawn && Math.Abs(to - from) == 32 && IsPawnBeside(to) ? (from + to) / 2 : ChessSquare.None;
            quiet = kind == ChessKind.Pawn || taken != 0 ? 0 : quiet + 1;
            if (Turn == ChessSide.Dark) number++;
            Turn = Against(Turn);
            Key = key ^ CastlingKeys[castling] ^ (passing >= 0 ? PassingKeys[ChessSquare.File(passing)] : 0);
        }

        /// <summary>Taking in passing only makes a position different when there is somebody who could do it.</summary>
        private bool IsPawnBeside(int square)
        {
            int enemy = CodeOf(Against(Turn), ChessKind.Pawn);
            return ChessSquare.IsInside(square + 1) && pieces[square + 1] == enemy || ChessSquare.IsInside(square - 1) && pieces[square - 1] == enemy;
        }

        public void TakeBack()
        {
            Before before = past[past.Count - 1];
            past.RemoveAt(past.Count - 1);
            int from = before.Move.From, to = before.Move.To;
            Turn = Against(Turn);
            if (Turn == ChessSide.Dark) number--;
            int piece = before.Move.Promotion == ChessKind.None ? pieces[to] : CodeOf(Turn, ChessKind.Pawn);
            pieces[from] = piece;
            pieces[to] = before.Taken;
            ChessKind kind = (ChessKind)(piece & 7);
            if (kind == ChessKind.King)
            {
                kings[(int)Turn] = from;
                if (Math.Abs(to - from) == 2)
                {
                    int corner = to > from ? to + 1 : to - 2, beside = (from + to) / 2;
                    pieces[corner] = pieces[beside];
                    pieces[beside] = 0;
                }
            }
            else if (kind == ChessKind.Pawn && to == before.Passing && before.Taken == 0)
                pieces[ChessSquare.At(ChessSquare.File(to), ChessSquare.Rank(from))] = CodeOf(Against(Turn), ChessKind.Pawn);
            castling = before.Castling;
            passing = before.Passing;
            quiet = before.Quiet;
            Key = before.Key;
        }

        /// <summary>Passes the turn without moving. Only to think: nobody may do it in a game.</summary>
        internal void Pass()
        {
            past.Add(new Before { Castling = castling, Passing = passing, Quiet = quiet, Key = Key });
            Key ^= DarkKey ^ (passing >= 0 ? PassingKeys[ChessSquare.File(passing)] : 0);
            passing = ChessSquare.None;
            Turn = Against(Turn);
        }

        internal void Unpass()
        {
            Before before = past[past.Count - 1];
            past.RemoveAt(past.Count - 1);
            Turn = Against(Turn);
            passing = before.Passing;
            Key = before.Key;
        }

        // ---- When nobody can win ---------------------------------------------------------------------

        /// <summary>Times that this position has been on the board, this one included.</summary>
        public int Repeats
        {
            get
            {
                int times = 1;
                // Nothing before a piece was taken or a pawn moved can come back.
                for (int i = past.Count - 2; i >= 0 && i >= past.Count - quiet; i -= 2) if (past[i].Key == Key) times++;
                return times;
            }
        }

        /// <summary>Fifty moves of each one without taking anything or moving a pawn.</summary>
        public bool IsExhausted => quiet >= 100;

        /// <summary>Whether what is left on the board could still end in checkmate.</summary>
        public bool CanBeWon
        {
            get
            {
                int knights = 0, pale = 0, dark = 0;
                for (int square = 0; square < ChessSquare.Numbers; square++)
                {
                    if (!ChessSquare.IsInside(square)) { square += 7; continue; }
                    switch (KindAt(square))
                    {
                        case ChessKind.None: case ChessKind.King: break;
                        case ChessKind.Knight: knights++; break;
                        case ChessKind.Bishop: if (ChessSquare.IsPale(square)) pale++; else dark++; break;
                        default: return true;
                    }
                }
                // A lone knight, or bishops that all walk on the same colour, never get there.
                return knights > 1 || knights == 1 && pale + dark > 0 || pale > 0 && dark > 0;
            }
        }
    }
}
