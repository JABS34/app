using System;
using System.Collections.Generic;

namespace Berneox.Piano
{
    /// <summary>Where a point of the road is between two landscapes.</summary>
    public readonly struct PianoSpot
    {
        /// <summary>Numbers of the landscape that is left and of the one that comes. In the middle of one, both are the same.</summary>
        public readonly int From, To;
        /// <summary>0 when the first one is still whole, 1 when the second one already is.</summary>
        public readonly double Share;

        public PianoSpot(int from, int to, double share)
        {
            From = from;
            To = to;
            Share = share;
        }

        public bool IsBetween => From != To;
        public PianoPlace Left => PianoRoute.PlaceOf(From);
        public PianoPlace Right => PianoRoute.PlaceOf(To);
    }

    /// <summary>What stands on one side of a stretch of road.</summary>
    public readonly struct PianoPiece
    {
        public readonly PianoPlace Place;
        /// <summary>It has something of its landscape and something of the next one.</summary>
        public readonly bool IsBetween;
        public readonly int Kind;
        public readonly bool IsFlipped;
        /// <summary>How tall it stands: the last houses of a city are lower than those of its middle.</summary>
        public readonly double Height;

        public PianoPiece(PianoPlace place, bool between, int kind, bool flipped, double height)
        {
            Place = place;
            IsBetween = between;
            Kind = kind;
            IsFlipped = flipped;
            Height = height;
        }
    }

    /// <summary>
    /// The one map that the road crosses. A landscape does not end at a door: over a long stretch the houses thin out into
    /// gardens and the gardens into trees, the ground goes down to a beach, the snow melts into the first flowers or the sea
    /// comes up over the road. Everything here depends only on the place, so the same metre always looks the same, and the
    /// ground is a surface without steps. Metres are counted along the road from the first key, and across from its edge.
    /// </summary>
    public sealed class PianoLand
    {
        /// <summary>Metres of a stretch of road, that carries a piece on each side.</summary>
        public const double Long = 18;
        /// <summary>Different pieces that a landscape has for its sides, and those that lead to the next one.</summary>
        public const int Kinds = 3, BridgeKinds = 2, BetweenKinds = 1;
        /// <summary>From this height down there is nothing to stand on: the road needs a bridge or goes through the air.</summary>
        public const double Firm = -1.1;
        /// <summary>Between the pieces and here the ground is what the pieces expect; farther out it makes its own hills.</summary>
        public const double Near = 13;

        /// <summary>Part of a landscape that already belongs to the way in, or still to the way out, and the metres it may take.</summary>
        private const double Edge = 0.36, MostEdge = 54;
        private const double Level = -0.06;

        // City, forest, bridge, snow, guayacanes, desert, reef and stars.
        private static readonly double[] Ground = { 0, 0, -9, 0, 0, 0, 0, -50 };
        private static readonly double[] Sea = { -14, -5, -5, -5, -14, -14, 12, -30 };
        private static readonly double[] Hills = { 0, 5, 0, 13, 6, 6, 4, 0 };

        private readonly PianoRoute route;
        /// <summary>Where the landscapes begin, kept because every frame asks for them.</summary>
        private readonly List<double> starts = new List<double>(PianoRoute.Places * 2);

        public PianoLand(PianoRoute route) => this.route = route;

        public double StartOf(int index)
        {
            if (index <= 0) return 0;
            while (starts.Count <= index) starts.Add(route.StartOf(starts.Count) * PianoLens.KeyMetres);
            return starts[index];
        }

        public int IndexAt(double metres)
        {
            int index = (int)Math.Max(0, metres / (route.Size * PianoLens.KeyMetres));
            while (index > 0 && StartOf(index) > metres) index--;
            while (StartOf(index + 1) <= metres) index++;
            return index;
        }

        /// <summary>Metres before and after the beginning of a landscape in which it mixes with the one before.</summary>
        public double EdgeOf(int index)
        {
            double start = StartOf(index);
            return Math.Min(MostEdge, Edge * Math.Min(start - StartOf(index - 1), StartOf(index + 1) - start));
        }

        public PianoSpot At(double metres)
        {
            int here = IndexAt(metres);
            if (here > 0)
            {
                double edge = EdgeOf(here), gone = metres - StartOf(here);
                if (gone < edge) return new PianoSpot(here - 1, here, 0.5 + 0.5 * gone / edge);
            }
            double next = EdgeOf(here + 1), left = StartOf(here + 1) - metres;
            return left < next ? new PianoSpot(here, here + 1, 0.5 - 0.5 * left / next) : new PianoSpot(here, here, 0);
        }

        /// <summary>How high the ground is under the road, without its hills.</summary>
        public static double GroundAt(in PianoSpot spot)
        {
            double a = Ground[(int)spot.Left], b = Ground[(int)spot.Right];
            if (a == b) return a;
            // The land goes down to the sea once its own pieces are over, and is firm again before those of the next one.
            if (spot.Left == PianoPlace.Forest) return Lerp(a, b, Smooth(0.36, 0.74, spot.Share));
            if (spot.Left == PianoPlace.Bridge) return Lerp(a, b, Smooth(0.26, 0.64, spot.Share));
            if (spot.Left == PianoPlace.Reef) return Lerp(a, b, Smooth(0.44, 1, spot.Share));
            return Lerp(a, b, Smooth(0, 0.7, spot.Share));
        }

        /// <summary>How high the sea is. Under the ground most of the time, and over the head of whoever plays in the reef.</summary>
        public static double SeaAt(in PianoSpot spot) =>
            Lerp(Sea[(int)spot.Left], Sea[(int)spot.Right], Smooth(spot.Left == PianoPlace.Reef ? 0.2 : 0.05, 1, spot.Share));

        /// <summary>
        /// How much the sea steps aside on the way down to the reef and up from it: 0 is a whole sea, and at 1 the road runs
        /// dry between two walls of water, before the waves close over it.
        /// </summary>
        public static double PartingAt(in PianoSpot spot)
        {
            if (spot.Left != PianoPlace.Reef && spot.Right != PianoPlace.Reef) return 0;
            double level = SeaAt(spot);
            return Smooth(-5, -1, level) * (1 - Smooth(8.4, 11.3, level));
        }

        /// <summary>How much of those walls hangs down to the ground. Once under the sea they are drawn up like a curtain.</summary>
        public static double CurtainAt(in PianoSpot spot) => 1 - Smooth(8.4, 11.6, SeaAt(spot));

        /// <summary>
        /// How high the ground is at a point, in metres from the road. Near it, the relief is the one that the pieces were
        /// modelled over (see art/blender/road.py); far away each landscape has its own hills.
        /// </summary>
        /// <param name="across">Metres from the edge of the road.</param>
        /// <param name="side">-1 to the left and 1 to the right.</param>
        public double HeightAt(in PianoSpot spot, double metres, double across, int side)
        {
            double height = GroundAt(spot) + Level;
            if (across <= 0) return height;
            double inside = metres / Long - Math.Floor(metres / Long);
            height += ReliefAt(across, (inside - 0.5) * Long) * (1 - Math.Min(1, Math.Max(0, across - Near) / 6)) * Rough(spot);
            if (across <= Near) return height;
            double hills = Lerp(Hills[(int)spot.Left], Hills[(int)spot.Right], Smooth(0, 1, spot.Share));
            double x = side * (across + 7), wave = Noise(x / 31, metres / 37), fold = Noise(x / 11 + 40, metres / 13);
            // A ridge where two waves meet: dunes and hills, never a wall next to the road.
            double ridge = 1 - Math.Abs(wave * 2 - 1);
            return height + hills * Smooth(Near, 58, across) * (0.75 * ridge * ridge + 0.4 * wave + 0.2 * fold);
        }

        /// <summary>The relief that the pieces of every landscape share. It fits with itself at both ends, also when a piece is turned round.</summary>
        /// <param name="along">Metres from the middle of the stretch.</param>
        public static double ReliefAt(double across, double along) =>
            0.5 * Smooth(3, 8, across) * (0.5 + 0.5 * Math.Cos(along * Math.PI * 2 / 9) * Math.Sin(across * 0.9 + 0.7));

        private static double Rough(in PianoSpot spot) => 1 - (spot.Left == PianoPlace.City ? 1 - spot.Share : 0) - (spot.IsBetween && spot.Right == PianoPlace.City ? spot.Share : 0);

        /// <summary>
        /// How much of the next landscape has already come at a point: the border goes in and out as that of a wood or a
        /// beach, and never straight across the road.
        /// </summary>
        public static double ShareAt(in PianoSpot spot, double metres, double across, int side)
        {
            if (!spot.IsBetween) return 0;
            double loose = spot.Share * (1 - spot.Share) * 4;
            double wave = Noise(side * (across + 9) / 17 + 80, metres / 12) - 0.5, fold = Noise(side * (across + 3) / 4.5, metres / 4 + 60) - 0.5;
            return Smooth(0.18, 0.82, spot.Share + loose * (wave * 0.55 + fold * 0.3));
        }

        /// <summary>What stands on a side of a stretch of road, counting from the start.</summary>
        /// <param name="side">0 to the left and 1 to the right.</param>
        public PianoPiece PieceAt(int stretch, int side)
        {
            PianoSpot spot = At((stretch + 0.5) * Long);
            // The two sides of a bridge are one thing. Elsewhere each one changes when it likes.
            bool both = spot.IsBetween && (spot.Left == PianoPlace.Forest || spot.Left == PianoPlace.Bridge);
            double share = !spot.IsBetween ? 0 : both ? spot.Share : Math.Min(1, Math.Max(0, spot.Share + (Chance(stretch, side) - 0.5) * 0.16));
            Limits(spot.Left, out double own, out double next);
            PianoPlace place = share < next ? spot.Left : spot.Right;
            bool between = spot.IsBetween && share >= own && share < next;
            int turn = stretch < 0 ? -stretch : stretch;
            if (place == PianoPlace.Bridge && !between) return new PianoPiece(place, false, turn % BridgeKinds, false, 1);
            int kinds = between ? BetweenKinds : Kinds;
            double height = 1;
            if (spot.IsBetween && !between && place == PianoPlace.City) height = 1 - 0.5 * (spot.Left == PianoPlace.City ? share : 1 - share);
            return new PianoPiece(place, between, (turn + side * 2) % kinds, Chance(stretch, side + 2) < 0.5, height);
        }

        /// <summary>Until where the pieces of a landscape go, and from where those of the next one do.</summary>
        private static void Limits(PianoPlace from, out double own, out double next)
        {
            switch (from)
            {
                case PianoPlace.Forest: own = 0.12; next = 0.42; break;
                // On the other side the deck ends where the ground is firm again.
                case PianoPlace.Bridge: own = 0.58; next = 0.88; break;
                // The palms stay on the dry side of the beach.
                case PianoPlace.Desert: own = 0.2; next = 0.55; break;
                case PianoPlace.Reef: own = 0.2; next = 0.46; break;
                case PianoPlace.Stars: own = 0.5; next = 0.8; break;
                default: own = 0.24; next = 0.76; break;
            }
        }

        /// <summary>A number from 0 to 1 that is always the same for a stretch and a use.</summary>
        public static double Chance(int stretch, int use)
        {
            unchecked
            {
                uint mixed = (uint)stretch * 374761393u + (uint)use * 668265263u + 1274126177u;
                mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
                return ((mixed ^ (mixed >> 16)) & 0xFFFFFF) / (double)0x1000000;
            }
        }

        /// <summary>A soft surface between 0 and 1 that never repeats in sight.</summary>
        public static double Noise(double x, double y)
        {
            int left = (int)Math.Floor(x), low = (int)Math.Floor(y);
            double u = x - left, v = y - low;
            u *= u * (3 - 2 * u);
            v *= v * (3 - 2 * v);
            return Lerp(Lerp(Corner(left, low), Corner(left + 1, low), u), Lerp(Corner(left, low + 1), Corner(left + 1, low + 1), u), v);
        }

        private static double Corner(int x, int y) => Chance(x, y + 7919);

        private static double Lerp(double a, double b, double share) => a + (b - a) * share;

        public static double Smooth(double from, double to, double at)
        {
            double t = Math.Min(1, Math.Max(0, (at - from) / (to - from)));
            return t * t * (3 - 2 * t);
        }
    }
}
