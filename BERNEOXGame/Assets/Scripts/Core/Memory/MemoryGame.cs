using System;

namespace Berneox.Memory
{
    public enum MemoryCard
    {
        Down,
        Up,
        Solved
    }

    public enum MemoryPhase
    {
        Playing,
        /// <summary>Two different cards are shown for a moment. Touches have no effect.</summary>
        Comparing,
        Won,
        TimeUp
    }

    /// <summary>One level of Memory: find every pair, before the time ends when there is a limit.</summary>
    public sealed class MemoryGame
    {
        /// <summary>What going on gives: a part of the limit, and never too little to be of use.</summary>
        public const double MoreTimeShare = 0.4;
        public const double LeastMoreTime = 20;

        private readonly int[] drawings;
        private readonly MemoryCard[] cards;
        private readonly bool[] seen;
        private readonly Random random;
        private int fails;
        private int first = -1;
        private int second = -1;
        private double compareLeft;

        public MemoryGame(int level, bool timed, int seed)
        {
            Level = level;
            Timed = timed;
            Size = MemoryLevels.SizeOf(level, timed);
            Limit = MemoryLevels.LimitOf(level, timed);
            random = new Random(seed);
            drawings = Deal(Size.Pairs, random);
            cards = new MemoryCard[drawings.Length];
            seen = new bool[drawings.Length];
        }

        public int Level { get; }
        public bool Timed { get; }
        public MemorySize Size { get; }
        public double? Limit { get; private set; }
        /// <summary>Seconds that going on would add.</summary>
        public double MoreTime => Math.Ceiling(Math.Max(LeastMoreTime, (MemoryLevels.LimitOf(Level, Timed) ?? 0) * MoreTimeShare));
        public MemoryPhase Phase { get; private set; } = MemoryPhase.Playing;
        /// <summary>Seconds since the first card was touched.</summary>
        public double Elapsed { get; private set; }
        public bool HasStarted { get; private set; }
        public int PairsFound { get; private set; }
        /// <summary>Failed pairs that could have been avoided by remembering a card already seen.</summary>
        public int Mistakes { get; private set; }
        /// <summary>Pairs found one after the other, without turning two cards that were not equal.</summary>
        public int Streak { get; private set; }
        public bool IsOver => Phase == MemoryPhase.Won || Phase == MemoryPhase.TimeUp;

        public MemoryCard this[int card] => cards[card];
        public int DrawingOf(int card) => drawings[card];

        /// <summary>Raised for each card that changes, once the whole change is done.</summary>
        public event Action<int> CardChanged;
        /// <summary>Raised when a second card is shown, with whether it completed a pair.</summary>
        public event Action<bool> PairTried;
        /// <summary>Raised when two cards that are face down have changed places.</summary>
        public event Action<int, int> CardsMoved;

        public MemoryResult Result => new MemoryResult
        {
            level = Level,
            timed = Timed,
            won = Phase == MemoryPhase.Won,
            milliseconds = (int)Math.Round(Elapsed * 1000.0),
            mistakes = Mistakes
        };

        /// <summary>Call once per frame with the time played since the last one; nothing during a pause.</summary>
        public void Tick(double seconds)
        {
            if (IsOver || !HasStarted) return;
            Elapsed += seconds;
            if (Limit.HasValue && Elapsed >= Limit.Value)
            {
                Elapsed = Limit.Value;
                Phase = MemoryPhase.TimeUp;
                return;
            }
            if (Phase != MemoryPhase.Comparing) return;
            compareLeft -= seconds;
            if (compareLeft > 0.0) return;
            int a = first, b = second;
            first = second = -1;
            cards[a] = cards[b] = MemoryCard.Down;
            Phase = MemoryPhase.Playing;
            CardChanged?.Invoke(a);
            CardChanged?.Invoke(b);
            int every = MemoryLevels.MovesEvery(Level);
            if (every > 0 && ++fails % every == 0) MoveTwo();
        }

        /// <summary>Two different cards that nobody has found yet change places. What was known of them goes with them.</summary>
        private void MoveTwo()
        {
            int a = AnyDown(-1), b = AnyDown(a);
            if (a < 0 || b < 0) return;
            (drawings[a], drawings[b]) = (drawings[b], drawings[a]);
            (seen[a], seen[b]) = (seen[b], seen[a]);
            CardsMoved?.Invoke(a, b);
        }

        private int AnyDown(int other)
        {
            int count = 0;
            for (int i = 0; i < cards.Length; i++) if (CanMove(i)) count++;
            if (count == 0) return -1;
            int turn = random.Next(count);
            for (int i = 0; i < cards.Length; i++) if (CanMove(i) && turn-- == 0) return i;
            return -1;

            bool CanMove(int card) => cards[card] == MemoryCard.Down && card != other && (other < 0 || drawings[card] != drawings[other]);
        }

        /// <summary>The same board goes on with more time. The cards stay as they were.</summary>
        public bool GoOn()
        {
            if (Phase != MemoryPhase.TimeUp) return false;
            Limit += MoreTime;
            // Two cards that were being compared are shown for a moment again.
            compareLeft = MemoryLevels.LookOf(Level);
            Phase = second >= 0 ? MemoryPhase.Comparing : MemoryPhase.Playing;
            return true;
        }

        /// <summary>Turns a card. Returns false when the touch has no effect.</summary>
        public bool Touch(int card)
        {
            if (Phase != MemoryPhase.Playing || cards[card] != MemoryCard.Down) return false;
            HasStarted = true;
            if (first < 0)
            {
                first = card;
                cards[card] = MemoryCard.Up;
                CardChanged?.Invoke(card);
                return true;
            }

            int opened = first;
            bool pair = drawings[opened] == drawings[card];
            if (pair)
            {
                cards[opened] = cards[card] = MemoryCard.Solved;
                first = -1;
                PairsFound++;
                Streak++;
                if (PairsFound == Size.Pairs) Phase = MemoryPhase.Won;
            }
            else
            {
                Streak = 0;
                if (seen[card] || seen[PartnerOf(opened)]) Mistakes++;
                cards[card] = MemoryCard.Up;
                second = card;
                compareLeft = MemoryLevels.LookOf(Level);
                Phase = MemoryPhase.Comparing;
            }
            seen[opened] = seen[card] = true;
            CardChanged?.Invoke(opened);
            CardChanged?.Invoke(card);
            PairTried?.Invoke(pair);
            return true;
        }

        private int PartnerOf(int card)
        {
            for (int i = 0; i < drawings.Length; i++)
                if (i != card && drawings[i] == drawings[card]) return i;
            throw new InvalidOperationException("Carta sin pareja");
        }

        private static int[] Deal(int pairs, Random random)
        {
            int[] all = new int[MemoryLevels.Drawings];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            Shuffle(all, random);
            int[] dealt = new int[pairs * 2];
            for (int i = 0; i < dealt.Length; i++) dealt[i] = all[i / 2];
            Shuffle(dealt, random);
            return dealt;
        }

        private static void Shuffle(int[] items, Random random)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (items[i], items[other]) = (items[other], items[i]);
            }
        }
    }
}
