using System;

namespace Berneox.Chess
{
    /// <summary>
    /// What a finger points at on the board. Its measures are squares: the board is centred at zero, the files go along X and
    /// the ranks along Z, with the light side at the lowest Z, and Y goes up from the wood.
    /// </summary>
    public static class ChessReach
    {
        private const double Slim = 0.3, Wide = 0.42, Low = 0.6;
        private static readonly double[] Heights = { 0, 0.92, 1.2, 1.22, 1.06, 1.35, 1.55 };

        public static double HeightOf(ChessKind kind) => Heights[(int)kind];
        public static double X(int square) => ChessSquare.File(square) - 3.5;
        public static double Z(int square) => ChessSquare.Rank(square) - 3.5;

        public static int SquareAt(double x, double z)
        {
            int file = (int)Math.Floor(x + 4), rank = (int)Math.Floor(z + 4);
            return file < 0 || file > 7 || rank < 0 || rank > 7 ? ChessSquare.None : ChessSquare.At(file, rank);
        }

        /// <summary>
        /// The square that a ray wants. Pieces stand in front of the squares behind them, so what would be of use now goes first:
        /// the body of a piece, then the wood behind it, then whatever is touched, even if only by its head.
        /// </summary>
        /// <param name="useful">Whether something would happen in a square.</param>
        /// <param name="chosen">The piece that waits to be told where to go: it does not hide the squares behind it.</param>
        /// <returns>A square, or none when the ray misses the board.</returns>
        public static int Find(ChessBoard board, double x, double y, double z, double dx, double dy, double dz, Func<int, bool> useful, int chosen = ChessSquare.None)
        {
            int body = Piece(board, x, y, z, dx, dy, dz, Slim, Low, s => s != chosen && useful(s));
            if (body != ChessSquare.None) return body;
            int wood = dy < -1e-6 ? SquareAt(x - dx * y / dy, z - dz * y / dy) : ChessSquare.None;
            if (wood != ChessSquare.None && useful(wood)) return wood;
            int whole = Piece(board, x, y, z, dx, dy, dz, Wide, 1, useful);
            if (whole != ChessSquare.None) return whole;
            return wood != ChessSquare.None ? wood : Piece(board, x, y, z, dx, dy, dz, Wide, 1, _ => true);
        }

        /// <summary>The nearest piece that the ray goes through, each one taken as a post.</summary>
        private static int Piece(ChessBoard board, double x, double y, double z, double dx, double dy, double dz, double radius, double tall, Func<int, bool> useful)
        {
            int found = ChessSquare.None;
            double nearest = double.MaxValue, a = dx * dx + dz * dz;
            for (int square = 0; square < ChessSquare.Numbers; square++)
            {
                if (!ChessSquare.IsInside(square) || board.IsEmpty(square) || !useful(square)) continue;
                double ox = x - X(square), oz = z - Z(square), from = 0, to = double.MaxValue;
                if (a > 1e-9)
                {
                    double b = ox * dx + oz * dz, root = b * b - a * (ox * ox + oz * oz - radius * radius);
                    if (root < 0) continue;
                    from = (-b - Math.Sqrt(root)) / a;
                    to = (-b + Math.Sqrt(root)) / a;
                }
                else if (ox * ox + oz * oz > radius * radius) continue;
                double top = Heights[(int)board.KindAt(square)] * tall;
                if (Math.Abs(dy) > 1e-9)
                {
                    double one = -y / dy, other = (top - y) / dy;
                    from = Math.Max(from, Math.Min(one, other));
                    to = Math.Min(to, Math.Max(one, other));
                }
                else if (y < 0 || y > top) continue;
                if (from > to || to < 0 || from >= nearest) continue;
                nearest = from;
                found = square;
            }
            return found;
        }
    }
}
