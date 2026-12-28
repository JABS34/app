using System;
using System.Collections.Generic;

namespace Berneox.Piano
{
    public enum PianoMode
    {
        /// <summary>One slip ends the piece, and it never stops getting faster.</summary>
        Normal,
        /// <summary>Slower, with three lives and one key at a time.</summary>
        Calm
    }

    public enum PianoPhase
    {
        /// <summary>The music holds its breath until the next key is touched.</summary>
        Waiting,
        Playing,
        Finished
    }

    public enum PianoTouch
    {
        /// <summary>It neither helps nor harms: a finger that bounced, or one that went ahead of itself.</summary>
        Ignored,
        Good,
        /// <summary>Right on the line.</summary>
        Perfect,
        Wrong
    }

    /// <summary>A key on its way down.</summary>
    public sealed class FallingKey
    {
        public readonly int Lane;
        public readonly double Start;
        public readonly double Length;
        /// <summary>Which time round the piece it belongs to.</summary>
        public readonly int Round;
        public readonly PianoNote[] Notes;
        /// <summary>It gives its gold to whoever touches it right on the line. The song says which ones are.</summary>
        public readonly bool IsGolden;
        /// <summary>It falls on the first beat of a bar.</summary>
        public readonly bool IsStrong;

        public FallingKey(int lane, double start, double length, int round, PianoNote[] notes, bool golden = false, bool strong = false)
        {
            IsGolden = golden;
            IsStrong = strong;
            Lane = lane;
            Start = start;
            Length = length;
            Round = round;
            Notes = notes;
        }

        public double End => Start + Length;
        public bool IsLong => Length >= PianoGame.LongKey;
        public PianoTouch Touch { get; internal set; } = PianoTouch.Ignored;
        public bool IsTouched => Touch == PianoTouch.Good || Touch == PianoTouch.Perfect;
        /// <summary>Place of the music when it was touched.</summary>
        public double TouchedAt { get; internal set; }
        /// <summary>How far a finger that stays on it has got, in the places of the music.</summary>
        public double HeldTo { get; internal set; }
        public bool IsHeld { get; internal set; }
        /// <summary>The line is full and this one will set the board on fire.</summary>
        public bool IsSpark { get; internal set; }
        /// <summary>It was touched during a fever, and all that it gives counts twice.</summary>
        public bool IsHot { get; internal set; }
        /// <summary>It was golden and it was touched right on the line.</summary>
        public bool IsCaught => IsGolden && Touch == PianoTouch.Perfect;
        /// <summary>It is the one that ended the piece or cost a life.</summary>
        public bool IsMissed { get; internal set; }
        /// <summary>Where the finger was, counted from the line.</summary>
        internal double Reach;
    }

    /// <summary>
    /// Rules of Piano: keys come down four lanes with the music and each one is touched when it gets to
    /// the line. The melody is in the fingers of the player; the left hand follows the beat by itself.
    /// Places and lengths are counted in keys; seconds come from the caller, so the rules can be tested without a clock.
    /// </summary>
    public sealed class PianoGame
    {
        public const int Lanes = 4;
        public const int CalmLives = 3;
        public const double LongKey = 2;
        /// <summary>Room above and below the line, in keys. The screen draws with the same measures.</summary>
        public const double Above = 3.4;
        public const double Below = 1.15;
        /// <summary>From here down a key has left the screen.</summary>
        public const double LastChance = 1.4;
        /// <summary>Seconds around the line in which a touch is perfect.</summary>
        public const double PerfectSeconds = 0.11;
        public const int StarRounds = 3;
        public const int MaximumStars = StarRounds * 2;
        public const int KeyPoints = 10;
        public const int PerfectPoints = 10;
        public const int MaximumStreakPoints = 10;
        public const int HoldPoints = 5;

        // It begins well below the tempo of the song, and every landscape adds the same to it. There is no fastest pace.
        private const double FirstPace = 0.6, CalmFirstPace = 0.5;
        /// <summary>What a landscape adds: a part of the tempo of the song, and some keys per second that are the same for all.</summary>
        private const double MorePace = 0.05, CalmMorePace = 0.015;
        private const double MoreKeys = 0.27, CalmMoreKeys = 0.09;
        /// <summary>Around a key a finger may be off by this much without it being a slip.</summary>
        private const double Margin = 0.3;
        /// <summary>The end of a long key forgives whoever lifts a little early.</summary>
        private const double Release = 0.35;
        private const double Tiny = 0.0001;
        /// <summary>The key that begins a fever is chosen at least this far, so that everybody sees it come.</summary>
        private const double SparkAhead = 2;

        private readonly List<FallingKey> keys = new List<FallingKey>();
        private readonly List<PianoNote> ringing = new List<PianoNote>();
        private readonly Random random;
        private readonly bool[] golden;
        private int nextStep, nextRound;
        private int lastLane = -1, lastPitch, taken;
        private int backing, backingRound;

        /// <summary>A note to play now, and whether it belongs to the melody.</summary>
        public event Action<int, bool> Played;
        public event Action<FallingKey> Touched;
        /// <summary>A long key was held to the end.</summary>
        public event Action<FallingKey> Held;
        /// <summary>An empty place was touched (no key), or a key got away.</summary>
        public event Action<FallingKey, int> Slipped;
        /// <summary>The piece has been played once more.</summary>
        public event Action<int> RoundEnded;
        /// <summary>The road has come into another landscape, with its number.</summary>
        public event Action<int> Arrived;
        /// <summary>The key that set the board on fire has just been touched.</summary>
        public event Action<FallingKey> FeverStarted;
        /// <summary>The fever has gone out: whether by itself, or because of a slip that it has forgiven.</summary>
        public event Action<bool> FeverEnded;

        public PianoGame(PianoSong song, PianoMode mode, int seed)
        {
            Song = song;
            Mode = mode;
            random = new Random(seed);
            golden = PianoGold.Of(song);
            Fever = new PianoFever(song.Bar);
            Route = new PianoRoute(song);
            Lives = mode == PianoMode.Calm ? CalmLives : 1;
            Extend();
        }

        public PianoSong Song { get; }
        public PianoMode Mode { get; }
        public PianoPhase Phase { get; private set; }
        /// <summary>Place of the music that is now on the line.</summary>
        public double Place { get; private set; }
        public int Lives { get; private set; }
        public int Score { get; private set; }
        public int Keys { get; private set; }
        public int Perfects { get; private set; }
        /// <summary>Perfect touches in a row.</summary>
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public int Rounds { get; private set; }
        /// <summary>Keys of the melody touched since the current time round began.</summary>
        public int KeysOfRound { get; private set; }
        public IReadOnlyList<FallingKey> Falling => keys;
        public PianoFever Fever { get; }
        public PianoRoute Route { get; }
        /// <summary>Landscapes left behind. A slip never takes anybody back to the one before.</summary>
        public int Landscape { get; private set; }
        /// <summary>Road left behind.</summary>
        public int Metres => (int)(Math.Max(0, Place) * PianoLens.KeyMetres);
        /// <summary>Golden keys touched right on the line, and all those that have been touched.</summary>
        public int Golden { get; private set; }
        public int GoldenSeen { get; private set; }

        /// <summary>Part of the current time round already played, from 0 to 1.</summary>
        public double Progress => (double)KeysOfRound / Song.Melody.Count;
        /// <summary>Keys per second.</summary>
        public double Speed => Song.Tempo * Pace(Mode, Song.Tempo, Route.DistanceAt(Place));

        /// <summary>
        /// How fast the music goes, compared with the song. It begins slowly and goes up with every metre of the road, never
        /// all at once: whoever plays notices it in the hands before than in the eyes. It never stops going up, so sooner or
        /// later the road is too fast for anybody. A slow song gains more on its own tempo than a quick one, and after the
        /// same landscapes they ask much the same of the hands.
        /// </summary>
        /// <param name="distance">Landscapes since the start, with the part of the current one.</param>
        public static double Pace(PianoMode mode, double tempo, double distance)
        {
            bool calm = mode == PianoMode.Calm;
            return (calm ? CalmFirstPace : FirstPace) + ((calm ? CalmMorePace : MorePace) + (calm ? CalmMoreKeys : MoreKeys) / tempo) * Math.Max(0, distance);
        }

        public PianoResult Result => new PianoResult
        {
            song = Song.Id, mode = Mode, score = Score, keys = Keys, perfects = Perfects, bestStreak = BestStreak, rounds = Rounds, keysOfRound = KeysOfRound,
            fevers = Fever.Count, wholeFevers = Fever.Whole, golden = Golden, goldenSeen = GoldenSeen, nearest = (int)(Fever.Nearest * 100), landscapes = Landscape + 1, metres = Metres
        };

        /// <summary>The first keys that nobody has touched yet: one, or two that come together.</summary>
        public FallingKey Next(int lane = -1)
        {
            double due = double.NaN;
            foreach (FallingKey key in keys)
            {
                if (key.IsTouched) continue;
                if (double.IsNaN(due)) due = key.Start;
                if (key.Start > due + Tiny) return null;
                if (lane < 0 || key.Lane == lane) return key;
            }
            return null;
        }

        /// <param name="height">Where the finger is, in keys from the line. Above it is positive.</param>
        public PianoTouch Touch(int lane, double height)
        {
            if (Phase == PianoPhase.Finished) return PianoTouch.Ignored;
            FallingKey next = Next(lane);
            if (next != null && next.Start - Place <= Above) return Strike(next, height);
            // While the music waits nothing can go wrong.
            if (Phase == PianoPhase.Waiting) return PianoTouch.Ignored;
            double at = Place + height;
            foreach (FallingKey key in keys)
                if (key.Lane == lane && at >= key.Start - Margin * 2 && at <= key.End + Margin) return PianoTouch.Ignored;
            Slip(null, lane);
            return PianoTouch.Wrong;
        }

        /// <summary>The finger leaves a lane.</summary>
        public void Lift(int lane)
        {
            foreach (FallingKey key in keys) if (key.IsHeld && key.Lane == lane) EndHold(key);
        }

        public void Tick(double seconds)
        {
            if (Phase != PianoPhase.Playing) return;
            Place += Math.Max(0, seconds) * Speed;
            for (int i = ringing.Count - 1; i >= 0; i--)
            {
                if (ringing[i].At > Place) continue;
                PianoNote note = ringing[i];
                ringing.RemoveAt(i);
                Played?.Invoke(note.Pitch, true);
            }
            Accompany();
            int landscape = Route.IndexAt(Place);
            if (landscape > Landscape)
            {
                Landscape = landscape;
                Arrived?.Invoke(landscape);
            }
            foreach (FallingKey key in keys)
            {
                if (!key.IsHeld) continue;
                key.HeldTo = Math.Min(key.End, Place + key.Reach);
                if (Math.Max(key.HeldTo, Place) < key.End - Release) continue;
                key.HeldTo = key.End;
                EndHold(key);
                Fever.Add(PianoFever.PerHold);
                ChooseSpark();
                Held?.Invoke(key);
            }
            for (int i = keys.Count - 1; i >= 0; i--) if (keys[i].IsTouched && keys[i].End < Place - Below - 1) keys.RemoveAt(i);
            Extend();
            FallingKey next = Next();
            // The last key of the fever is still of the fever while it can be touched.
            if (Fever.IsOn && Place >= Fever.End && next.Start >= Fever.End - Tiny) EndFever(true);
            if (Place > next.Start + LastChance) Slip(next, next.Lane);
        }

        /// <summary>The music stops until the next key is touched: for a pause, or after a slip that costs a life.</summary>
        public void Suspend()
        {
            if (Phase != PianoPhase.Playing) return;
            Phase = PianoPhase.Waiting;
            for (int lane = 0; lane < Lanes; lane++) Lift(lane);
            ringing.Clear();
            Place = Next().Start;
            Seek();
        }

        /// <summary>The piece goes on after it had ended, from the key where it stopped, and waits for the finger.</summary>
        public bool GoOn()
        {
            if (Phase != PianoPhase.Finished) return false;
            Lives = Mode == PianoMode.Calm ? CalmLives : 1;
            foreach (FallingKey key in keys) key.IsMissed = false;
            Phase = PianoPhase.Playing;
            Suspend();
            return true;
        }

        private PianoTouch Strike(FallingKey key, double height)
        {
            if (Phase == PianoPhase.Waiting) Phase = PianoPhase.Playing;
            bool perfect = Math.Abs(Place - key.Start) <= PerfectSeconds * Speed;
            key.Touch = perfect ? PianoTouch.Perfect : PianoTouch.Good;
            key.TouchedAt = Place;
            // The first key beyond the fever is played without it, however early the finger comes.
            if (Fever.IsOn && key.Start >= Fever.End - Tiny) EndFever(true);
            Keys++;
            bool begins = key.IsSpark && Fever.IsFull;
            if (begins) Fever.Begin(key.Start);
            key.IsHot = Fever.IsOn;
            int points = KeyPoints;
            if (perfect)
            {
                Perfects++;
                Streak++;
                BestStreak = Math.Max(BestStreak, Streak);
                points += PerfectPoints + Math.Min(MaximumStreakPoints, Streak / 2);
            }
            else Streak = 0;
            if (key.IsGolden) GoldenSeen++;
            if (key.IsCaught)
            {
                Golden++;
                points += PianoGold.Points;
                Fever.Feed(key.Start);
            }
            Score += key.IsHot ? points * PianoFever.Times : points;
            Fever.Add(key.IsCaught ? PianoFever.PerGolden : perfect ? PianoFever.PerPerfect : PianoFever.PerKey);
            ChooseSpark();
            if (key.IsLong)
            {
                key.IsHeld = true;
                key.Reach = Math.Max(key.Start - Place, Math.Min(height, key.End - Release - Place));
                key.HeldTo = Place + key.Reach;
            }
            for (int i = 0; i < key.Notes.Length; i++)
            {
                if (i == 0) Played?.Invoke(key.Notes[0].Pitch, true);
                else ringing.Add(new PianoNote(Place + key.Notes[i].At, key.Notes[i].Pitch));
            }
            Touched?.Invoke(key);
            if (begins) FeverStarted?.Invoke(key);

            FallingKey next = Next();
            if (next.Start <= key.Start + Tiny) return key.Touch;
            KeysOfRound++;
            if (next.Round > Rounds)
            {
                Rounds = next.Round;
                KeysOfRound = 0;
                RoundEnded?.Invoke(Rounds);
            }
            return key.Touch;
        }

        private void EndHold(FallingKey key)
        {
            key.IsHeld = false;
            int points = (int)(HoldPoints * Math.Max(0, key.HeldTo - key.Start));
            Score += key.IsHot ? points * PianoFever.Times : points;
        }

        /// <summary>
        /// With the line full, the first strong beat that is still far enough begins the fever. The hands go on playing as
        /// they were: there is no button to look for, and the fire comes in with the music.
        /// </summary>
        private void ChooseSpark()
        {
            if (!Fever.IsFull) return;
            FallingKey any = null;
            foreach (FallingKey key in keys)
            {
                if (key.IsSpark && !key.IsTouched) return;
                if (key.IsTouched || key.IsGolden || key.Start < Place + SparkAhead) continue;
                any ??= key;
                if (!key.IsStrong) continue;
                key.IsSpark = true;
                return;
            }
            // Some bars begin in silence. Nobody waits for another one.
            if (any != null) any.IsSpark = true;
        }

        private void EndFever(bool whole)
        {
            Fever.Finish(whole);
            if (whole) Score += PianoFever.WholePoints;
            FeverEnded?.Invoke(whole);
        }

        private void Slip(FallingKey key, int lane)
        {
            Streak = 0;
            if (key != null) key.IsMissed = true;
            if (Fever.IsOn)
            {
                // The fire takes the blow, and the music waits for the finger as after losing a life.
                Suspend();
                EndFever(false);
                return;
            }
            Lives--;
            Fever.Empty();
            foreach (FallingKey each in keys) if (!each.IsTouched) each.IsSpark = false;
            if (Lives > 0) Suspend();
            else
            {
                for (int each = 0; each < Lanes; each++) Lift(each);
                Phase = PianoPhase.Finished;
            }
            Slipped?.Invoke(key, lane);
        }

        // ---- The left hand -------------------------------------------------------------------

        private void Accompany()
        {
            while (Song.Backing.Count > 0)
            {
                PianoNote note = Song.Backing[backing];
                if (backingRound * Song.Length + note.At > Place + Tiny) return;
                Played?.Invoke(note.Pitch, false);
                Advance();
            }
        }

        private void Advance()
        {
            if (++backing < Song.Backing.Count) return;
            backing = 0;
            backingRound++;
        }

        /// <summary>The left hand goes to where the music is now.</summary>
        private void Seek()
        {
            if (Song.Backing.Count == 0) return;
            backingRound = (int)Math.Floor((Place + Tiny) / Song.Length);
            backing = 0;
            while (backingRound * Song.Length + Song.Backing[backing].At < Place - Tiny)
            {
                Advance();
                if (backing == 0) break;
            }
        }

        // ---- The keys to come ----------------------------------------------------------------

        /// <summary>Always more keys than the screen shows.</summary>
        private void Extend()
        {
            while (keys.Count == 0 || keys[keys.Count - 1].Start < Place + Above + 6)
            {
                PianoStep step = Song.Melody[nextStep];
                double start = nextRound * Song.Length + step.Start;
                int pitch = step.Notes[0].Pitch, before = taken, lane = Lane(pitch, before);
                keys.Add(new FallingKey(lane, start, step.Length, nextRound, step.Notes, golden[nextStep], IsStrong(step)));
                taken = 1 << lane;
                if (ComesInPairs(step))
                {
                    // The same note an octave lower, for the other thumb.
                    int second = Free(before | taken);
                    keys.Add(new FallingKey(second, start, step.Length, nextRound, new[] { new PianoNote(0, pitch - 12) }));
                    taken |= 1 << second;
                }
                lastLane = lane;
                lastPitch = pitch;
                if (++nextStep < Song.Melody.Count) continue;
                nextStep = 0;
                nextRound++;
            }
        }

        private bool IsStrong(PianoStep step)
        {
            double beat = step.Start - Song.Pickup;
            return beat >= 0 && beat % Song.Bar <= Tiny;
        }

        /// <summary>From the second time round, some strong beats need two fingers, and more each time.</summary>
        private bool ComesInPairs(PianoStep step)
        {
            if (Mode == PianoMode.Calm || nextRound == 0 || !IsStrong(step)) return false;
            return random.NextDouble() < Math.Min(0.6, 0.15 + 0.15 * nextRound);
        }

        /// <summary>The lanes go up and down with the melody, never twice in the same place and never twice the same way.</summary>
        private int Lane(int pitch, int busy)
        {
            if (lastLane < 0 || random.NextDouble() < 0.25) return Free(busy);
            int jump = pitch - lastPitch, way = jump == 0 ? (random.Next(2) == 0 ? 1 : -1) : Math.Sign(jump);
            int lane = lastLane + way * (Math.Abs(jump) >= 5 ? 2 : 1);
            if (lane < 0 || lane >= Lanes) lane = lastLane - way;
            return (busy >> lane & 1) == 0 ? lane : Free(busy);
        }

        private int Free(int busy)
        {
            int free = 0;
            for (int lane = 0; lane < Lanes; lane++) if ((busy >> lane & 1) == 0) free++;
            int turn = random.Next(free);
            for (int lane = 0; lane < Lanes; lane++) if ((busy >> lane & 1) == 0 && turn-- == 0) return lane;
            return 0;
        }
    }
}
