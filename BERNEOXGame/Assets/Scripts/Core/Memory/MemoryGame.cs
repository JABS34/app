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
        /// <summary>The eye is open: every card shows its face. Neither touches nor the clock have any effect.</summary>
        Peeking,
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
        private readonly MemoryPouch pouch;
        private int fails;
        private int solved;
        private int first = -1;
        private int second = -1;
        /// <summary>What is left to look at the cards that are shown for a moment.</summary>
        private double lookLeft;

        /// <param name="pouch">Powers that the player brings, where those of this level are also kept.</param>
        public MemoryGame(int level, bool timed, int seed, MemoryPouch pouch = null)
        {
            this.pouch = pouch ?? new MemoryPouch();
            Level = level;
            Timed = timed;
            Size = MemoryLevels.SizeOf(level, timed);
            Limit = MemoryLevels.LimitOf(level, timed);
            random = new Random(seed);
            drawings = Deal(Size.Pairs, MemoryLevels.HasJokers(level), random);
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
        /// <summary>A joker counts as half of a pair, so that the board always ends with all of them.</summary>
        public int PairsFound => solved / 2;
        /// <summary>Failed pairs that could have been avoided by remembering a card already seen.</summary>
        public int Mistakes { get; private set; }
        /// <summary>Pairs found one after the other, without turning two cards that were not equal.</summary>
        public int Streak { get; private set; }
        public int PowersUsed { get; private set; }
        /// <summary>The power that waits for the cards on show to be covered.</summary>
        public MemoryPower? Waiting { get; private set; }
        public bool IsOver => Phase == MemoryPhase.Won || Phase == MemoryPhase.TimeUp;

        public MemoryCard this[int card] => cards[card];
        public int DrawingOf(int card) => drawings[card];
        public bool IsJoker(int card) => drawings[card] == MemoryLevels.Joker;
        public bool Has(MemoryPower power) => pouch.Has(power);

        /// <summary>Raised for each card that changes, once the whole change is done.</summary>
        public event Action<int> CardChanged;
        /// <summary>Raised when a second card is shown, with whether it completed a pair.</summary>
        public event Action<bool> PairTried;
        /// <summary>Raised when two cards that are face down have changed places.</summary>
        public event Action<int, int> CardsMoved;
        /// <summary>Raised after a joker has joined two cards: first the joker, and then both.</summary>
        public event Action<int, int, int> JokerJoined;
        /// <summary>Raised when the bolt has solved two cards.</summary>
        public event Action<int, int> Struck;
        /// <summary>Raised after everything else that a pair changes.</summary>
        public event Action<MemoryPower> PowerWon;
        /// <summary>Raised when a power takes effect, before the cards change.</summary>
        public event Action<MemoryPower> PowerUsed;

        public MemoryResult Result => new MemoryResult
        {
            level = Level,
            timed = Timed,
            won = Phase == MemoryPhase.Won,
            milliseconds = (int)Math.Round(Elapsed * 1000.0),
            mistakes = Mistakes,
            powers = PowersUsed
        };

        /// <summary>Call once per frame with the time played since the last one; nothing during a pause.</summary>
        public void Tick(double seconds)
        {
            if (IsOver || !HasStarted) return;
            if (Phase == MemoryPhase.Peeking)
            {
                // The eye gives a look and not a hurry: the time of the level waits.
                lookLeft -= seconds;
                if (lookLeft <= 0.0) CloseEye();
                return;
            }
            Elapsed += seconds;
            // Nobody loses a level, nor is asked for anything to go on, with more time still in hand.
            if (Limit.HasValue && Elapsed >= Limit.Value && !(Use(MemoryPower.Clock) && Elapsed < Limit.Value))
            {
                Elapsed = Limit.Value;
                Phase = MemoryPhase.TimeUp;
                // It has not been used, so it is still in hand.
                Waiting = null;
                return;
            }
            if (Phase != MemoryPhase.Comparing) return;
            lookLeft -= seconds;
            if (lookLeft > 0.0) return;
            int a = first, b = second;
            first = second = -1;
            cards[a] = cards[b] = MemoryCard.Down;
            Phase = MemoryPhase.Playing;
            CardChanged?.Invoke(a);
            CardChanged?.Invoke(b);
            int every = MemoryLevels.MovesEvery(Level);
            if (every > 0 && ++fails % every == 0) MoveTwo();
            UseWaiting();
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
            lookLeft = MemoryLevels.LookOf(Level);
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
            bool same = drawings[opened] == drawings[card], pair = same || IsJoker(opened) || IsJoker(card);
            int partner = -1, alone = -1;
            if (pair)
            {
                // A joker brings by itself the partner of the card that it joins, so nobody is ever left without one.
                if (!same) partner = PartnerOf(IsJoker(opened) ? card : opened);
                Solve(opened);
                Solve(card);
                if (partner >= 0) Solve(partner);
                first = -1;
                Streak++;
                alone = SolveLastJoker();
            }
            else
            {
                Streak = 0;
                if (seen[card] || seen[PartnerOf(opened)]) Mistakes++;
                cards[card] = MemoryCard.Up;
                second = card;
                lookLeft = MemoryLevels.LookOf(Level);
                Phase = MemoryPhase.Comparing;
            }
            seen[opened] = seen[card] = true;
            MemoryPower? won = pair ? MemoryPowers.WonBy(Streak, Limit.HasValue) : null;
            if (won.HasValue && !pouch.Add(won.Value)) won = null;

            CardChanged?.Invoke(opened);
            CardChanged?.Invoke(card);
            if (partner >= 0) CardChanged?.Invoke(partner);
            if (alone >= 0) CardChanged?.Invoke(alone);
            if (partner >= 0) JokerJoined?.Invoke(IsJoker(opened) ? opened : card, IsJoker(opened) ? card : opened, partner);
            PairTried?.Invoke(pair);
            if (won.HasValue) PowerWon?.Invoke(won.Value);
            return true;
        }

        // ---- Powers ----------------------------------------------------------------------

        /// <summary>
        /// Uses a power that is in hand. While there are cards on show it waits until they are covered, and it is only
        /// spent then. Returns false when it cannot be used.
        /// </summary>
        public bool Use(MemoryPower power)
        {
            if (IsOver || !pouch.Has(power) || !MemoryPowers.IsFor(power, Limit.HasValue)) return false;
            // More time touches no card, so it never has to wait.
            if (power != MemoryPower.Clock && Phase != MemoryPhase.Playing)
            {
                Waiting = power;
                return true;
            }
            pouch.Take(power);
            PowersUsed++;
            // Looking at the board is already playing.
            HasStarted = true;
            PowerUsed?.Invoke(power);
            if (power == MemoryPower.Eye) OpenEye();
            else if (power == MemoryPower.Bolt) Strike();
            else Limit += MemoryPowers.MoreSeconds;
            return true;
        }

        private void UseWaiting()
        {
            if (!Waiting.HasValue || Phase != MemoryPhase.Playing) return;
            MemoryPower power = Waiting.Value;
            Waiting = null;
            Use(power);
        }

        /// <summary>What is seen this way is not held against anybody: forgetting it is not a mistake.</summary>
        private void OpenEye()
        {
            for (int i = 0; i < cards.Length; i++) if (cards[i] == MemoryCard.Down) cards[i] = MemoryCard.Up;
            lookLeft = MemoryPowers.EyeSeconds(Level);
            Phase = MemoryPhase.Peeking;
            for (int i = 0; i < cards.Length; i++) if (cards[i] == MemoryCard.Up && i != first) CardChanged?.Invoke(i);
        }

        private void CloseEye()
        {
            // The card that the player had turned before stays as it was.
            for (int i = 0; i < cards.Length; i++) if (cards[i] == MemoryCard.Up && i != first) cards[i] = MemoryCard.Down;
            Phase = MemoryPhase.Playing;
            for (int i = 0; i < cards.Length; i++) if (cards[i] == MemoryCard.Down) CardChanged?.Invoke(i);
            UseWaiting();
        }

        /// <summary>It is not a pair that the player has found: the streak neither grows nor ends.</summary>
        private void Strike()
        {
            int a = first >= 0 && !IsJoker(first) ? first : LeastKnown();
            // Only the two jokers are left, and one of them is the card that is turned.
            if (a < 0) a = first;
            int b = PartnerOf(a);
            Solve(a);
            Solve(b);
            if (a == first) first = -1;
            int alone = SolveLastJoker();
            CardChanged?.Invoke(a);
            CardChanged?.Invoke(b);
            if (alone >= 0) CardChanged?.Invoke(alone);
            Struck?.Invoke(a, b);
        }

        /// <summary>
        /// One card of the pair that the player has seen least. The jokers are left for the end, because they are
        /// worth more in the hands of the player.
        /// </summary>
        private int LeastKnown()
        {
            int least = int.MaxValue, count = 0, chosen = -1;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != MemoryCard.Down) continue;
                int partner = PartnerOf(i);
                if (partner < i || cards[partner] != MemoryCard.Down) continue;
                int known = (seen[i] ? 1 : 0) + (seen[partner] ? 1 : 0) + (IsJoker(i) ? 3 : 0);
                if (known > least) continue;
                if (known < least) { least = known; count = 0; }
                if (random.Next(++count) == 0) chosen = i;
            }
            return chosen;
        }

        // ---- Cards -----------------------------------------------------------------------

        private void Solve(int card)
        {
            cards[card] = MemoryCard.Solved;
            if (++solved == cards.Length)
            {
                Phase = MemoryPhase.Won;
                Waiting = null;
            }
        }

        /// <summary>A joker without anything left to join is solved by itself. Returns which one, or -1.</summary>
        private int SolveLastJoker()
        {
            if (solved != cards.Length - 1) return -1;
            int last = Array.FindIndex(cards, card => card != MemoryCard.Solved);
            Solve(last);
            if (last == first) first = -1;
            return last;
        }

        private int PartnerOf(int card)
        {
            for (int i = 0; i < drawings.Length; i++)
                if (i != card && drawings[i] == drawings[card]) return i;
            throw new InvalidOperationException("Carta sin pareja");
        }

        private static int[] Deal(int pairs, bool jokers, Random random)
        {
            int[] all = new int[MemoryLevels.Joker];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            Shuffle(all, random);
            if (jokers) all[0] = MemoryLevels.Joker;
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
