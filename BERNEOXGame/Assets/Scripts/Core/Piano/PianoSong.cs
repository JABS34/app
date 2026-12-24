using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Berneox.Piano
{
    /// <summary>One sound of the piano: when it starts, counted in keys, and which one, as a MIDI number.</summary>
    public readonly struct PianoNote
    {
        public readonly double At;
        public readonly int Pitch;

        public PianoNote(double at, int pitch)
        {
            At = at;
            Pitch = pitch;
        }
    }

    /// <summary>One key of the melody: where it starts, how long it is, and the notes that a touch plays, counted from its start.</summary>
    public sealed class PianoStep
    {
        public readonly double Start;
        public readonly double Length;
        public readonly PianoNote[] Notes;

        public PianoStep(double start, double length, PianoNote[] notes)
        {
            Start = start;
            Length = length;
            Notes = notes;
        }
    }

    /// <summary>How the left hand plays the chords.</summary>
    public enum PianoHand
    {
        /// <summary>The low note on the first beat and the chord on the others.</summary>
        March,
        /// <summary>One note after another, up and down.</summary>
        Broken,
        /// <summary>Three notes that rise at the start of each chord.</summary>
        Rise,
        /// <summary>Two low notes, held.</summary>
        Hold,
        /// <summary>One, two, three: the low note and twice the chord.</summary>
        Waltz,
        /// <summary>Low note and chord by turns, four times in a bar.</summary>
        Stride,
        /// <summary>The rhythm of a habanera: long, short, and two equal ones.</summary>
        Tango
    }

    /// <summary>The groups in which the songs are shown.</summary>
    public enum PianoAlbum
    {
        Start,
        World,
        Dance,
        Christmas,
        Classics,
        Stage,
        Night
    }

    /// <summary>
    /// A piece written as text. Lengths are counted in keys: 1 is a key of the usual height.
    /// Bars are separated by "|", so that the tests can tell when one does not add up.
    /// <code>
    /// C5          one key                    C5:2     a key twice as long
    /// C5,D5:1     two notes in one key       C5*3,D5:2  the first lasts three times what the second does
    /// -:1         silence
    /// </code>
    /// The length stays only for its own key. Chords are written in the same bars: "Am", "G", or "Am E" for half and half.
    /// </summary>
    public sealed class PianoSong
    {
        public readonly PianoAlbum Album;
        public readonly string Id;
        public readonly string Title;
        public readonly string Author;
        /// <summary>Year in which the author died, or 0 when the piece is traditional.</summary>
        public readonly int AuthorDied;
        /// <summary>Stars that the player must have won, with any song, to open this one.</summary>
        public readonly int StarsToOpen;
        /// <summary>Keys per second the first time round.</summary>
        public readonly double Tempo;
        /// <summary>Keys in a bar.</summary>
        public readonly int Bar;
        /// <summary>Length of the whole piece, in keys.</summary>
        public readonly double Length;
        /// <summary>The part of the first bar that is missing when the melody starts before the beat.</summary>
        public readonly double Pickup;
        /// <summary>Where each bar starts, and at the end where the piece does.</summary>
        public readonly IReadOnlyList<double> BarStarts;
        public readonly int BarsWithChords;
        public readonly IReadOnlyList<PianoStep> Melody;
        public readonly IReadOnlyList<PianoNote> Backing;

        public PianoSong(PianoAlbum album, string id, string title, string author, int authorDied, int starsToOpen, double tempo, int bar, PianoHand hand, string melody, string chords)
        {
            Album = album;
            Id = id;
            Title = title;
            Author = author;
            AuthorDied = authorDied;
            StarsToOpen = starsToOpen;
            Tempo = tempo;
            Bar = bar;

            string[] bars = Bars(melody);
            var steps = new List<PianoStep>();
            var starts = new List<double>();
            double at = 0;
            foreach (string each in bars)
            {
                starts.Add(at);
                foreach (string word in Words(each))
                {
                    double length = LengthOf(word, out string notes);
                    if (notes != "-") steps.Add(new PianoStep(at, length, Split(notes, length)));
                    at += length;
                }
            }
            starts.Add(at);
            Length = at;
            BarStarts = starts;
            Melody = steps;
            Pickup = bars.Length > 1 && starts[1] < bar ? starts[1] : 0;
            string[] harmony = Bars(chords);
            BarsWithChords = harmony.Length;
            Backing = Accompany(harmony, starts, hand);
        }

        /// <summary>
        /// A run up the chord that the left hand has at a place of the piece, from the middle of the piano: whatever happens
        /// in the game can sound with it without going out of tune.
        /// </summary>
        /// <param name="run">The notes are left here, and what is returned is how many there are.</param>
        public int Run(double place, int[] run)
        {
            place %= Length;
            int chord = 0, kinds = 0;
            foreach (PianoNote note in Backing)
            {
                if (note.At < place - 0.001) continue;
                if (note.At > place + (kinds < 2 ? Bar : Bar * 0.5) - 0.001) break;
                int kind = 1 << note.Pitch % 12;
                if ((chord & kind) == 0) kinds++;
                chord |= kind;
            }
            // Where the left hand is silent, the melody lends its own note.
            for (int i = 0; chord == 0; i++) if (i == Melody.Count - 1 || Melody[i].Start >= place - 0.001) chord = 1 << Melody[i].Notes[0].Pitch % 12;
            int count = 0;
            for (int pitch = 60; pitch <= 88 && count < run.Length; pitch++) if ((chord >> pitch % 12 & 1) != 0) run[count++] = pitch;
            return count;
        }

        public static string[] Bars(string text) => text.Split('|').Select(b => b.Trim()).Where(b => b.Length > 0).ToArray();
        public static string[] Words(string bar) => bar.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        public static double LengthOf(string word, out string notes)
        {
            int colon = word.IndexOf(':');
            notes = colon < 0 ? word : word.Substring(0, colon);
            return colon < 0 ? 1 : double.Parse(word.Substring(colon + 1), CultureInfo.InvariantCulture);
        }

        /// <summary>MIDI number of a note like C5 or F#4: the middle C is C4, 60.</summary>
        public static int PitchOf(string name)
        {
            int step = "C D EF G A B".IndexOf(name[0]);
            if (step < 0) throw new FormatException("Nota desconocida: " + name);
            int sharp = name.Length > 2 && name[1] == '#' ? 1 : 0;
            return 12 * (name[name.Length - 1] - '0' + 1) + step + sharp;
        }

        /// <summary>The notes of one key share its length by their weight.</summary>
        private static PianoNote[] Split(string text, double length)
        {
            string[] parts = text.Split(',');
            double[] weights = parts.Select(p => p.IndexOf('*') < 0 ? 1.0 : double.Parse(p.Substring(p.IndexOf('*') + 1), CultureInfo.InvariantCulture)).ToArray();
            double whole = weights.Sum(), at = 0;
            var notes = new PianoNote[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                notes[i] = new PianoNote(at, PitchOf(parts[i].Split('*')[0]));
                at += length * weights[i] / whole;
            }
            return notes;
        }

        private static List<PianoNote> Accompany(string[] bars, List<double> starts, PianoHand hand)
        {
            var notes = new List<PianoNote>();
            for (int i = 0; i < bars.Length && i + 1 < starts.Count; i++)
            {
                string[] names = Words(bars[i]);
                double length = (starts[i + 1] - starts[i]) / names.Length;
                for (int n = 0; n < names.Length; n++)
                    if (names[n] != "-") Play(notes, Chord(names[n]), starts[i] + n * length, length, hand);
            }
            return notes.OrderBy(n => n.At).ToList();
        }

        /// <summary>Root, third and fifth, with the root under the middle of the piano.</summary>
        public static int[] Chord(string name)
        {
            bool minor = name[name.Length - 1] == 'm';
            int root = PitchOf((minor ? name.Substring(0, name.Length - 1) : name) + "3");
            // From F# to F, so that no low note is lost on the speaker of a phone.
            if (root > 53) root -= 12;
            return new[] { root, root + (minor ? 3 : 4), root + 7 };
        }

        private static void Play(List<PianoNote> notes, int[] chord, double at, double length, PianoHand hand)
        {
            void Add(double after, params int[] pitches)
            {
                if (after < length - 0.01) foreach (int pitch in pitches) notes.Add(new PianoNote(at + after, pitch));
            }
            switch (hand)
            {
                case PianoHand.March:
                    Add(0, chord[0]);
                    for (int beat = 1; beat < length; beat++) if (beat % 2 == 1) Add(beat, chord[1], chord[2]); else Add(beat, chord[2] - 12);
                    break;
                case PianoHand.Broken:
                    int[] order = { chord[0], chord[2], chord[1] + 12, chord[2] };
                    for (int beat = 0; beat < length; beat++) Add(beat, order[beat % order.Length]);
                    break;
                case PianoHand.Rise:
                    Add(0, chord[0]);
                    Add(1, chord[2]);
                    Add(2, chord[0] + 12);
                    break;
                case PianoHand.Waltz:
                    Add(0, chord[0]);
                    Add(length / 3, chord[1], chord[2]);
                    Add(length * 2 / 3, chord[1], chord[2]);
                    break;
                case PianoHand.Stride:
                    double step = Math.Max(1, Math.Min(2, length / 2));
                    for (int beat = 0; beat * step < length; beat++)
                        if (beat % 2 == 1) Add(beat * step, chord[1], chord[2]); else Add(beat * step, beat % 4 == 0 ? chord[0] : chord[2] - 12);
                    break;
                case PianoHand.Tango:
                    Add(0, chord[0]);
                    Add(length * 0.375, chord[2]);
                    Add(length * 0.5, chord[0] + 12);
                    Add(length * 0.75, chord[1], chord[2]);
                    break;
                default:
                    Add(0, chord[0], chord[2]);
                    break;
            }
        }
    }
}
