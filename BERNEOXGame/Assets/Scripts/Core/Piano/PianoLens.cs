using System;

namespace Berneox.Piano
{
    /// <summary>
    /// How the road of the piano is seen. The camera of the landscape and the drawing of the keys use the same figures, so a
    /// finger that comes down on a key that is seen far away touches that key. Screen places go from 0 to 1, and heights
    /// from the lower edge up. The road is measured in metres: across from its middle, and along from the line where the keys land.
    /// </summary>
    public readonly struct PianoLens
    {
        /// <summary>Height of the line and of the horizon on the screen, and how open the view is from top to bottom, in degrees.</summary>
        public const double Line = 0.23, Horizon = 0.73, Angle = 60;
        /// <summary>Metres of road that a key of the usual height takes, and metres from the ground to the camera.</summary>
        public const double KeyMetres = 3.5, Height = 6.4;
        /// <summary>Part of the width of the screen that the four lanes take at the line.</summary>
        private const double Cover = 0.98;

        private static readonly double Slope = Math.Tan(Angle * Math.PI / 360);
        private static readonly double Down = Math.Atan((Horizon * 2 - 1) * Slope);
        private static readonly double Sin = Math.Sin(Down), Cos = Math.Cos(Down);

        /// <param name="aspect">Width of the screen over its height.</param>
        public PianoLens(double aspect)
        {
            Aspect = aspect;
            HalfRoad = Cover * Slope * aspect * DepthOf(0, 0);
        }

        public double Aspect { get; }
        /// <summary>From the middle of the road to its edge, so that the lanes fill a phone and a tablet alike.</summary>
        public double HalfRoad { get; }
        public double Lane => HalfRoad * 2 / PianoGame.Lanes;
        /// <summary>How much the camera looks down, in degrees.</summary>
        public static double Pitch => Down * 180 / Math.PI;
        /// <summary>From the camera to the line, along the ground.</summary>
        public static double Back { get; } = Ground(Line);

        /// <summary>Metres from the camera, straight ahead, of something at that place of the road.</summary>
        public static double DepthOf(double along, double up) => (Height - up) * Sin + (Back + along) * Cos;

        /// <summary>Where a point of the road is seen.</summary>
        /// <param name="up">Metres above the ground.</param>
        public void Project(double across, double along, double up, out double x, out double y)
        {
            double depth = DepthOf(along, up);
            x = 0.5 + across / (depth * Slope * Aspect) * 0.5;
            y = 0.5 + ((up - Height) * Cos + (Back + along) * Sin) / (depth * Slope) * 0.5;
        }

        /// <summary>The point of the road under a finger. False when it is on the sky, or so far that nobody could mean it.</summary>
        public bool Touch(double x, double y, out double across, out double along)
        {
            across = along = 0;
            if (y >= Horizon - 0.01) return false;
            along = Ground(y) - Back;
            across = (x - 0.5) * 2 * DepthOf(along, 0) * Slope * Aspect;
            return true;
        }

        public int LaneAt(double across) => Math.Max(0, Math.Min(PianoGame.Lanes - 1, (int)Math.Floor((across + HalfRoad) / Lane)));

        /// <summary>Metres along the ground from under the camera to what is seen at a height of the screen.</summary>
        private static double Ground(double y)
        {
            double rise = (y * 2 - 1) * Slope;
            return Height * (Cos + rise * Sin) / (Sin - rise * Cos);
        }
    }
}
