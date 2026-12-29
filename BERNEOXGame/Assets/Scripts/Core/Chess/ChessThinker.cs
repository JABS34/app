using System;
using System.Collections.Generic;

namespace Berneox.Chess
{
    /// <summary>What has been thought of a position: the move, what it is worth and how much it took.</summary>
    public readonly struct ChessThought
    {
        public readonly ChessMove Move;
        /// <summary>Hundredths of a pawn, from the side that moves.</summary>
        public readonly int Value;
        public readonly int Depth, Nodes;

        public ChessThought(ChessMove move, int value, int depth, int nodes)
        {
            Move = move;
            Value = value;
            Depth = depth;
            Nodes = nodes;
        }

        /// <summary>Whether it ends in checkmate, whoever gives it.</summary>
        public bool IsMate => Math.Abs(Value) > ChessThinker.Mate - 1000;
    }

    /// <summary>
    /// The one that plays against the player. It looks ahead some moves, always with the same result for the same position,
    /// the same numbers and the same luck: its limit is how many positions it looks at, and never a clock. It can run apart
    /// from the screen: it keeps nothing outside and thinks on a board of its own.
    /// </summary>
    public sealed class ChessThinker
    {
        public const int Mate = 30000;
        private const int Endless = 32000, DeepestPly = 60, TableSize = 1 << 16;

        private struct Entry
        {
            public ulong Key;
            public int Move;
            public short Value;
            public sbyte Depth;
            /// <summary>0 when nothing is known; exact, at least, or at most.</summary>
            public byte Kind;
        }

        private readonly Entry[] table = new Entry[TableSize];
        private readonly List<ChessMove>[] lists = new List<ChessMove>[DeepestPly + 4];
        private readonly int[][] orders = new int[DeepestPly + 4][];
        private readonly ChessMove[,] killers = new ChessMove[DeepestPly + 4, 2];
        private readonly int[,] history = new int[16, ChessSquare.Numbers];
        private readonly int[] pawns = new int[48];
        private ChessBoard board;
        private Func<bool> isCancelled;
        private int nodes, most;
        private bool stopped;

        public ChessThinker()
        {
            for (int i = 0; i < lists.Length; i++)
            {
                lists[i] = new List<ChessMove>(64);
                orders[i] = new int[256];
            }
        }

        /// <param name="depth">Moves that it looks ahead, of both sides together.</param>
        /// <param name="positions">Positions that it may look at. The first look ahead is always finished.</param>
        /// <param name="doubt">Hundredths of a pawn that it may be wrong about each move: the more, the worse it plays.</param>
        /// <param name="luck">Where the doubts come from.</param>
        /// <param name="cancelled">Asked now and then; when it says yes, what has been thought so far is given back.</param>
        /// <returns>A thought without a move when there is none to make.</returns>
        public ChessThought Think(ChessBoard position, int depth, int positions, int doubt = 0, Random luck = null, Func<bool> cancelled = null)
        {
            board = new ChessBoard(position);
            isCancelled = cancelled;
            nodes = 0;
            most = positions;
            stopped = false;
            Array.Clear(killers, 0, killers.Length);
            Array.Clear(history, 0, history.Length);
            List<ChessMove> moves = board.Moves();
            if (moves.Count == 0) return default;
            int[] doubts = new int[moves.Count], values = new int[moves.Count], order = new int[moves.Count];
            for (int i = 0; i < moves.Count; i++)
            {
                order[i] = i;
                if (doubt > 0 && luck != null) doubts[i] = luck.Next(doubt + 1);
            }
            ChessThought best = new ChessThought(moves[0], 0, 0, 0);
            for (int deep = 1; deep <= Math.Min(depth, DeepestPly / 2) && !stopped; deep++)
            {
                int top = -Endless, chosen = -1;
                for (int k = 0; k < order.Length; k++)
                {
                    int i = order[k];
                    board.Make(moves[i]);
                    // With doubts, a move that is only a little worse than the best may still be the one it makes.
                    int floor = chosen < 0 ? -Endless : top - doubt - 1, value = -Search(deep - 1, 1, -Endless, -floor, true);
                    board.TakeBack();
                    if (stopped && deep > 1) break;
                    values[i] = value;
                    // A checkmate is never doubted, whether it is given or received.
                    int seemed = Math.Abs(value) > Mate - 1000 ? value : value + doubts[i];
                    if (chosen >= 0 && seemed <= top) continue;
                    top = seemed;
                    chosen = i;
                }
                if (stopped && deep > 1) break;
                best = new ChessThought(moves[chosen], values[chosen], deep, nodes);
                // Next time it looks first at what seems best now, and discards the others sooner.
                Array.Sort(order, (a, b) => a == chosen ? b == chosen ? 0 : -1 : b == chosen ? 1 : values[a] != values[b] ? values[b].CompareTo(values[a]) : a.CompareTo(b));
                if (Math.Abs(best.Value) > Mate - 1000 && Mate - Math.Abs(best.Value) <= deep) break;
            }
            return new ChessThought(best.Move, best.Value, best.Depth, nodes);
        }

        private bool IsOver()
        {
            nodes++;
            if (nodes >= most || (nodes & 1023) == 0 && isCancelled != null && isCancelled()) stopped = true;
            return stopped;
        }

        private int Search(int depth, int ply, int low, int high, bool mayPass)
        {
            if (board.IsExhausted || board.Repeats > 1) return 0;
            bool check = board.IsInCheck;
            if (check) depth++;
            if (depth <= 0 || ply >= DeepestPly) return Settle(ply, low, high);
            if (IsOver()) return 0;
            // No line from here is better than the checkmate that is already known.
            low = Math.Max(low, ply - Mate);
            high = Math.Min(high, Mate - ply - 1);
            if (low >= high) return low;

            ref Entry entry = ref table[board.Key & (TableSize - 1)];
            int first = 0;
            if (entry.Key == board.Key && entry.Kind != 0)
            {
                first = entry.Move;
                if (entry.Depth >= depth)
                {
                    int known = entry.Value > Mate - 1000 ? entry.Value - ply : entry.Value < 1000 - Mate ? entry.Value + ply : entry.Value;
                    if (entry.Kind == 1 || entry.Kind == 2 && known >= high || entry.Kind == 3 && known <= low) return known;
                }
            }
            // If it is winning so much that it could even pass, the other side will not let it get here.
            if (mayPass && !check && depth >= 3 && high < Mate - 1000 && HasPieces() && ChessValue.Of(board, pawns) >= high)
            {
                board.Pass();
                int given = -Search(depth - 3, ply + 1, -high, 1 - high, false);
                board.Unpass();
                if (stopped) return 0;
                if (given >= high) return high;
            }

            List<ChessMove> moves = lists[ply];
            moves.Clear();
            board.Collect(moves, false);
            Order(moves, ply, first);
            int best = -Endless, start = low, tried = 0;
            ChessMove chosen = default;
            for (int i = 0; i < moves.Count; i++)
            {
                ChessMove move = Next(moves, ply, i);
                bool quiet = board.IsEmpty(move.To) && move.Promotion == ChessKind.None;
                if (!board.TryMake(move)) continue;
                tried++;
                int value;
                if (tried == 1) value = -Search(depth - 1, ply + 1, -high, -low, true);
                else
                {
                    // What comes late in the list is almost never the best: a quick look is enough to discard it.
                    int less = quiet && depth >= 3 && tried > 4 && !check ? 1 : 0;
                    value = -Search(depth - 1 - less, ply + 1, -low - 1, -low, true);
                    if (value > low && (less > 0 || value < high)) value = -Search(depth - 1, ply + 1, -high, -low, true);
                }
                board.TakeBack();
                if (stopped) return 0;
                if (value > best)
                {
                    best = value;
                    chosen = move;
                }
                if (best > low) low = best;
                if (low < high) continue;
                if (quiet)
                {
                    if (killers[ply, 0] != move)
                    {
                        killers[ply, 1] = killers[ply, 0];
                        killers[ply, 0] = move;
                    }
                    history[board.CodeAt(move.From), move.To] += depth * depth;
                }
                break;
            }
            if (tried == 0) return check ? ply - Mate : 0;
            entry = ref table[board.Key & (TableSize - 1)];
            entry.Key = board.Key;
            entry.Move = chosen.Code;
            entry.Depth = (sbyte)depth;
            entry.Value = (short)(best > Mate - 1000 ? best + ply : best < 1000 - Mate ? best - ply : best);
            entry.Kind = (byte)(best >= high ? 2 : best > start ? 1 : 3);
            return best;
        }

        /// <summary>It does not stop to value a position in the middle of an exchange: first it sees how the taking ends.</summary>
        private int Settle(int ply, int low, int high)
        {
            if (IsOver()) return 0;
            int stands = ChessValue.Of(board, pawns);
            if (stands >= high || ply >= DeepestPly + 2) return stands;
            int best = stands;
            if (stands > low) low = stands;
            List<ChessMove> moves = lists[ply];
            moves.Clear();
            board.Collect(moves, true);
            Order(moves, ply, 0);
            for (int i = 0; i < moves.Count; i++)
            {
                ChessMove move = Next(moves, ply, i);
                // Not even for free would it be enough.
                if (stands + ChessValue.Full[(int)board.KindAt(move.To)] + (move.Promotion == ChessKind.Queen ? 900 : 0) + 180 < low) continue;
                if (move.Promotion != ChessKind.None && move.Promotion != ChessKind.Queen) continue;
                if (!board.TryMake(move)) continue;
                int value = -Settle(ply + 1, -high, -low);
                board.TakeBack();
                if (stopped) return 0;
                if (value > best) best = value;
                if (best > low) low = best;
                if (low >= high) break;
            }
            return best;
        }

        private bool HasPieces()
        {
            for (int square = 0; square < ChessSquare.Numbers; square++)
            {
                if (!ChessSquare.IsInside(square)) { square += 7; continue; }
                if (!board.IsEmpty(square) && board.SideAt(square) == board.Turn && board.KindAt(square) > ChessKind.Pawn && board.KindAt(square) < ChessKind.King) return true;
            }
            return false;
        }

        private void Order(List<ChessMove> moves, int ply, int first)
        {
            int[] order = orders[ply];
            for (int i = 0; i < moves.Count; i++)
            {
                ChessMove move = moves[i];
                int taken = (int)board.KindAt(move.To), piece = (int)board.KindAt(move.From);
                order[i] = move.Code == first ? int.MaxValue
                    : taken != 0 ? 1000000 + taken * 100 - piece
                    : move.Promotion == ChessKind.Queen ? 900000
                    : move == killers[ply, 0] ? 800000
                    : move == killers[ply, 1] ? 799999
                    : Math.Min(700000, history[board.CodeAt(move.From), move.To]);
            }
        }

        /// <summary>Brings the most promising of those that are left. Sorting them all would be wasted most of the times.</summary>
        private ChessMove Next(List<ChessMove> moves, int ply, int from)
        {
            int[] order = orders[ply];
            int best = from;
            for (int i = from + 1; i < moves.Count; i++) if (order[i] > order[best]) best = i;
            ChessMove move = moves[best];
            if (best == from) return move;
            moves[best] = moves[from];
            moves[from] = move;
            (order[from], order[best]) = (order[best], order[from]);
            return move;
        }
    }
}
