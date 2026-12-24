using System;
using System.Collections.Generic;

namespace Berneox.Piano
{
    /// <summary>
    /// The fever: the line fills with light with every key, and once full the next strong beat sets the board on fire.
    /// While it lasts the keys are worth double, and a slip puts it out instead of ending the piece.
    /// It is counted in the places of the music, so a pause neither spends it nor makes it longer.
    /// </summary>
    public sealed class PianoFever
    {
        /// <summary>What a key touched during the fever is worth, compared with any other.</summary>
        public const int Times = 2;
        /// <summary>For keeping it to the end.</summary>
        public const int WholePoints = 100;
        public const double PerKey = 2, PerPerfect = 3, PerHold = 3, PerGolden = 22;
        /// <summary>What the line asks for: each fever makes the next one a little harder to get, up to a limit.</summary>
        public const double First = 100, More = 20, Most = 200;
        /// <summary>It lasts whole bars, at least these places of the music.</summary>
        private const double Least = 16;

        private readonly double bar;

        public PianoFever(int bar)
        {
            this.bar = bar;
            Length = LengthOf(bar);
        }

        /// <summary>Places of the music that it lasts when it begins. It is also the longest that it can still have ahead.</summary>
        public double Length { get; }
        public double Charge { get; private set; }
        public double Need => Math.Min(Most, First + More * Count);
        public bool IsOn { get; private set; }
        /// <summary>The line is full and waits for the strong beat.</summary>
        public bool IsFull => !IsOn && Charge >= Need;
        /// <summary>Place of the music where it goes out by itself, always at the beginning of a bar.</summary>
        public double End { get; private set; }
        public int Count { get; private set; }
        /// <summary>Those that were kept to the end.</summary>
        public int Whole { get; private set; }
        /// <summary>How near to a fever the line has ever been, from 0 to 1.</summary>
        public double Nearest { get; private set; }

        public static double LengthOf(int bar) => bar * Math.Ceiling(Least / bar);

        /// <summary>From 0 to 1: how full the line is, or how much of the fever is left.</summary>
        public double Level(double place) => IsOn ? Math.Max(0, Math.Min(1, (End - place) / Length)) : Math.Min(1, Charge / Need);

        internal void Add(double amount)
        {
            // What the fever gives cannot feed the next one, or it would never end.
            if (IsOn || amount <= 0) return;
            Charge = Math.Min(Need, Charge + amount);
            Nearest = Math.Max(Nearest, Charge / Need);
        }

        internal void Begin(double place)
        {
            IsOn = true;
            Charge = 0;
            Count++;
            End = place + Length;
        }

        /// <summary>A golden key keeps it burning for one more bar, but never for longer than a new one.</summary>
        internal void Feed(double place)
        {
            if (IsOn && End + bar <= place + Length + 0.001) End += bar;
        }

        internal void Finish(bool whole)
        {
            if (whole) Whole++;
            IsOn = false;
        }

        /// <summary>A slip leaves the line dark.</summary>
        internal void Empty() => Charge = 0;
    }

    /// <summary>
    /// Where the golden keys of a song are. Each stretch of the melody has one, on its highest note: the place where the
    /// voice would open. Nobody draws lots for them, so whoever learns a song also learns where its gold is.
    /// </summary>
    public static class PianoGold
    {
        public const int Points = 30;
        /// <summary>Places of the music before the first one, and between two of them.</summary>
        public const double Quiet = 4, Apart = 8;

        /// <summary>For each key of the melody, whether it is golden.</summary>
        public static bool[] Of(PianoSong song)
        {
            IReadOnlyList<PianoStep> melody = song.Melody;
            var golden = new bool[melody.Count];
            double stretch = PianoFever.LengthOf(song.Bar), apart = Math.Max(Apart, song.Bar + 1), last = -apart;
            for (int first = 0, end; first < melody.Count; first = end)
            {
                double limit = (Math.Floor((melody[first].Start - song.Pickup) / stretch) + 1) * stretch + song.Pickup;
                int best = -1;
                for (end = first; end < melody.Count && (end == first || melody[end].Start < limit - 0.001); end++)
                    if (melody[end].Start >= Quiet && melody[end].Start >= last + apart && (best < 0 || Shines(melody[end], melody[best]))) best = end;
                if (best < 0) continue;
                golden[best] = true;
                last = melody[best].Start;
            }
            return golden;
        }

        /// <summary>The higher note, and between two equal ones the longer.</summary>
        private static bool Shines(PianoStep step, PianoStep than)
        {
            int rise = step.Notes[0].Pitch - than.Notes[0].Pitch;
            return rise > 0 || rise == 0 && step.Length > than.Length + 0.001;
        }
    }
}
