using System;

namespace Berneox.Piano
{
    /// <summary>The landscapes that the road of the piano crosses, always in this order. After the last one it goes back to the city.</summary>
    public enum PianoPlace
    {
        City,
        Forest,
        Bridge,
        Snow,
        Bloom,
        Desert,
        Reef,
        Stars
    }

    /// <summary>
    /// Where each landscape begins. It is one road without an end that the music travels: the landscapes are measured along
    /// it and not by the times round of the piece, and each one begins with the first beat of a bar.
    /// </summary>
    public sealed class PianoRoute
    {
        public const int Places = 8;
        /// <summary>
        /// Seconds that a landscape lasts at the tempo of the song: half of a time round, unless that is too short to look
        /// at it or so long that the eyes get used to it.
        /// </summary>
        public const double LeastSeconds = 12, MostSeconds = 22;

        private readonly double length;
        private readonly PianoSong song;

        public PianoRoute(PianoSong song)
        {
            this.song = song;
            length = song.Length;
            Size = song.Tempo * Math.Max(LeastSeconds, Math.Min(MostSeconds, song.Length / song.Tempo * 0.5));
        }

        /// <summary>Keys of the music in a landscape, before it is adjusted to its bar.</summary>
        public double Size { get; }

        /// <summary>
        /// How far a place of the music is, in landscapes and with the part of the last one. The game takes its speed from
        /// it, so that it goes up with every metre and never all at once.
        /// </summary>
        public double DistanceAt(double place) => Math.Max(0, place) / Size;

        /// <summary>How many landscapes have been left behind at a place of the music.</summary>
        public int IndexAt(double place)
        {
            if (place <= 0) return 0;
            int index = (int)(place / Size);
            // The bar where a landscape begins may be a little before or after its measure.
            while (index > 0 && StartOf(index) > place) index--;
            while (StartOf(index + 1) <= place) index++;
            return index;
        }

        /// <summary>The place of the music where the landscape of that number begins: the bar nearest to its measure.</summary>
        public double StartOf(int index)
        {
            if (index <= 0) return 0;
            double wanted = index * Size, best = 0;
            double before = Math.Floor(wanted / length) * length;
            for (int bar = 0; bar < song.BarStarts.Count; bar++)
            {
                double start = before + song.BarStarts[bar];
                if (bar == 0 || Math.Abs(start - wanted) < Math.Abs(best - wanted)) best = start;
            }
            return best;
        }

        /// <summary>Keys of the melody that come before a landscape begins, since the start of the game.</summary>
        public int KeysBefore(int index)
        {
            double start = StartOf(index);
            int round = (int)Math.Floor(start / length + 0.0001), keys = round * song.Melody.Count;
            foreach (PianoStep step in song.Melody)
                if (step.Start < start - round * length - 0.001) keys++;
            return keys;
        }

        public static PianoPlace PlaceOf(int index) => (PianoPlace)(Math.Max(0, index) % Places);

        public static string NameOf(PianoPlace place)
        {
            switch (place)
            {
                case PianoPlace.City: return "La ciudad";
                case PianoPlace.Forest: return "El bosque";
                case PianoPlace.Bridge: return "El puente del mar";
                case PianoPlace.Snow: return "Las montañas nevadas";
                case PianoPlace.Bloom: return "Los guayacanes en flor";
                case PianoPlace.Desert: return "El cañón rojo";
                case PianoPlace.Reef: return "El fondo del mar";
                default: return "El camino de estrellas";
            }
        }

        /// <summary>The same name in the middle of a phrase, after «hasta» or «ver».</summary>
        public static string InPhrase(PianoPlace place)
        {
            string name = NameOf(place);
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
