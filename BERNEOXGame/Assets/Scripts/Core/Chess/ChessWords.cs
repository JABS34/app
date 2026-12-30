using System.Collections.Generic;

namespace Berneox.Chess
{
    /// <summary>How the pieces, the moves and the end of a game are said.</summary>
    public static class ChessWords
    {
        private static readonly string[] Names = { string.Empty, "peón", "caballo", "alfil", "torre", "dama", "rey" };
        /// <summary>In Spanish each piece has its own letter; the pawn has none.</summary>
        private static readonly string[] Letters = { string.Empty, string.Empty, "C", "A", "T", "D", "R" };

        public static string Name(ChessKind kind) => Names[(int)kind];
        /// <summary>With its article: «la torre».</summary>
        public static string TheName(ChessKind kind) => (kind == ChessKind.Rook || kind == ChessKind.Queen ? "la " : "el ") + Name(kind);
        public static string SideName(ChessSide side) => side == ChessSide.Light ? "claras" : "oscuras";

        /// <summary>What there is to remember of a move, before it is made.</summary>
        public static ChessPlayed Record(ChessBoard board, ChessMove move, IReadOnlyList<ChessMove> allowed)
        {
            ChessKind piece = board.KindAt(move.From), taken = board.KindAt(move.To);
            int takenAt = move.To;
            bool castles = piece == ChessKind.King && System.Math.Abs(move.To - move.From) == 2;
            if (piece == ChessKind.Pawn && taken == ChessKind.None && ChessSquare.File(move.From) != ChessSquare.File(move.To))
            {
                taken = ChessKind.Pawn;
                takenAt = ChessSquare.At(ChessSquare.File(move.To), ChessSquare.Rank(move.From));
            }
            string text = castles ? move.To > move.From ? "O-O" : "O-O-O" : Letters[(int)piece] + Which(board, move, allowed) + (taken == ChessKind.None ? string.Empty : "x") + ChessSquare.Name(move.To);
            if (move.Promotion != ChessKind.None) text += "=" + Letters[(int)move.Promotion];
            ChessSide side = board.Turn;
            board.Make(move);
            if (board.IsInCheck) text += board.HasMoves ? "+" : "#";
            board.TakeBack();
            return new ChessPlayed(move, side, piece, taken, taken == ChessKind.None ? ChessSquare.None : takenAt, castles, text);
        }

        /// <summary>When two equal pieces could go there, which one it was.</summary>
        private static string Which(ChessBoard board, ChessMove move, IReadOnlyList<ChessMove> allowed)
        {
            ChessKind piece = board.KindAt(move.From);
            if (piece == ChessKind.Pawn) return board.KindAt(move.To) == ChessKind.None && ChessSquare.File(move.From) == ChessSquare.File(move.To) ? string.Empty : ChessSquare.Name(move.From).Substring(0, 1);
            bool others = false, sameFile = false, sameRank = false;
            foreach (ChessMove each in allowed)
            {
                if (each.To != move.To || each.From == move.From || board.KindAt(each.From) != piece) continue;
                others = true;
                sameFile |= ChessSquare.File(each.From) == ChessSquare.File(move.From);
                sameRank |= ChessSquare.Rank(each.From) == ChessSquare.Rank(move.From);
            }
            string name = ChessSquare.Name(move.From);
            return !others ? string.Empty : !sameFile ? name.Substring(0, 1) : !sameRank ? name.Substring(1) : name;
        }

        /// <summary>A move in whole words, for whoever does not read the letters: «El caballo come en f7».</summary>
        public static string Tell(ChessPlayed played)
        {
            if (played.IsCastling) return "Enroque";
            string name = TheName(played.Piece), end = ChessSquare.Name(played.Move.To);
            name = char.ToUpperInvariant(name[0]) + name.Substring(1);
            if (played.Move.Promotion != ChessKind.None) return "El peón llega a " + end + " y ya es " + Name(played.Move.Promotion);
            return played.Taken == ChessKind.None ? name + " va a " + end : name + " come " + TheName(played.Taken) + " en " + end;
        }

        /// <summary>Why it has ended, in a line.</summary>
        public static string Why(ChessEnd end)
        {
            switch (end)
            {
                case ChessEnd.Checkmate: return "Jaque mate";
                case ChessEnd.Stalemate: return "Rey ahogado: sin jaque y sin jugadas";
                case ChessEnd.Repetition: return "La misma posición, tres veces";
                case ChessEnd.FiftyMoves: return "Cincuenta jugadas sin comer ni mover un peón";
                case ChessEnd.NothingLeft: return "Con estas piezas nadie puede dar mate";
                case ChessEnd.GivenUp: return "Partida abandonada";
                case ChessEnd.Agreed: return "Tablas de común acuerdo";
                case ChessEnd.Left: return "Tu amigo salió de la partida";
                default: return string.Empty;
            }
        }
    }
}
