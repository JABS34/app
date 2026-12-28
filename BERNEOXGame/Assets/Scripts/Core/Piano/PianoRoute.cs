using System;
using System.Collections.Generic;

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
    /// Where each landscape begins in a song. The way follows the music: a new one always comes with the first beat of a bar,
    /// and with every star, because the end of a time round is also the end of a landscape.
    /// </summary>
    public sealed class PianoRoute
    {
        public const int Places = 8;
        /// <summary>A landscape lasts at least this at the tempo of the song: enough to look at it, and not to get used to it.</summary>
        public const double LeastSeconds = 11;

        private readonly List<double> starts = new List<double>();
        private readonly double length;
        private readonly PianoSong song;

        public PianoRoute(PianoSong song)
        {
            this.song = song;
            length = song.Length;
            int parts = Math.Max(1, (int)(song.Length / song.Tempo / LeastSeconds));
            starts.Add(0);
            for (int part = 1; part < parts; part++)
            {
                double wanted = song.Length * part / parts, best = 0;
                // The last start is where the piece begins again.
                for (int bar = 1; bar < song.BarStarts.Count - 1; bar++)
                    if (Math.Abs(song.BarStarts[bar] - wanted) < Math.Abs(best - wanted)) best = song.BarStarts[bar];
                if (best > starts[starts.Count - 1]) starts.Add(best);
            }
        }

        /// <summary>Landscapes in each time round of the piece.</summary>
        public int PerRound => starts.Count;

        /// <summary>How many landscapes have been left behind at a place of the music.</summary>
        public int IndexAt(double place)
        {
            if (place <= 0) return 0;
            int round = (int)Math.Floor(place / length), part = starts.Count - 1;
            double inside = place - round * length;
            while (part > 0 && starts[part] > inside) part--;
            return round * starts.Count + part;
        }

        /// <summary>The place of the music where the landscape of that number begins.</summary>
        public double StartOf(int index) => index <= 0 ? 0 : index / starts.Count * length + starts[index % starts.Count];

        /// <summary>Keys of its time round that come before a landscape begins.</summary>
        public int KeysBefore(int index)
        {
            double start = starts[index % starts.Count];
            int keys = 0;
            foreach (PianoStep step in song.Melody)
                if (step.Start < start - 0.001) keys++;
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
