using System;
using System.Collections.Generic;

namespace Berneox.Chess
{
    /// <summary>Somebody of the forest who plays chess, better or worse. They all follow the same rules and see the same board.</summary>
    public sealed class ChessRival
    {
        public readonly string Id, Name, Detail;
        /// <summary>Moves ahead, positions looked at, and hundredths of a pawn of doubt.</summary>
        public readonly int Depth, Positions, Doubt;
        /// <summary>In how many of a hundred moves it does not look at the board.</summary>
        public readonly int Slips;

        public ChessRival(string id, string name, string detail, int depth, int positions, int doubt, int slips)
        {
            Id = id;
            Name = name;
            Detail = detail;
            Depth = depth;
            Positions = positions;
            Doubt = doubt;
            Slips = slips;
        }

        /// <summary>The move that it makes. With the same luck it always makes the same one.</summary>
        public ChessMove Choose(ChessBoard board, ChessThinker thinker, int luck, Func<bool> cancelled = null)
        {
            // Each position has its own luck: taking a move back and making it again brings the same answer.
            Random random = new Random(unchecked(luck * 31 + (int)(board.Key ^ board.Key >> 32)));
            if (random.Next(100) < Slips)
            {
                List<ChessMove> moves = board.Moves();
                if (moves.Count > 0) return moves[random.Next(moves.Count)];
            }
            return thinker.Think(board, Depth, Positions, Doubt, random, cancelled).Move;
        }
    }

    public static class ChessRivals
    {
        /// <summary>From the easiest to the hardest. Their place is saved with the records: new ones go at the end.</summary>
        public static readonly IReadOnlyList<ChessRival> All = new[]
        {
            new ChessRival("rabbit", "Conejo", "Para aprender. Se distrae mucho.", 1, 4000, 160, 34),
            new ChessRival("crow", "Cuervo", "Se lanza a por todo lo que brilla.", 1, 8000, 90, 12),
            new ChessRival("fox", "Zorro", "Pone trampas sencillas.", 2, 20000, 55, 4),
            new ChessRival("deer", "Ciervo", "Tranquilo. Castiga los descuidos.", 3, 45000, 30, 0),
            new ChessRival("owl", "Búho", "Ha leído todos los libros.", 5, 90000, 12, 0),
            new ChessRival("colossus", "Coloso", "Sin piedad, pero con paciencia.", 12, 220000, 4, 0)
        };

        public static int Count => All.Count;
        /// <summary>Who thinks for the player when they ask for a hint.</summary>
        public static readonly ChessRival Adviser = new ChessRival("adviser", "Pista", string.Empty, 6, 90000, 0, 0);
    }
}
