using System;
using System.Collections.Generic;
using Berneox.Chess;

namespace Berneox.Duels
{
    /// <summary>What has happened since the last time that somebody looked.</summary>
    [Flags]
    public enum ChessNews
    {
        None = 0,
        /// <summary>The other one has moved.</summary>
        Moved = 1,
        /// <summary>The move that had just been made here does not count: the game had ended before.</summary>
        Undone = 2,
        /// <summary>The other one offers a draw.</summary>
        Offered = 4,
        /// <summary>The other one prefers to go on.</summary>
        Declined = 8,
        Ended = 16,
        /// <summary>The other one wants to play again.</summary>
        AskedAgain = 32,
        /// <summary>Both want: there is a new board, with the sides changed.</summary>
        Began = 64
    }

    /// <summary>
    /// Games of chess between two phones, one after the other in the same room. The room keeps one list with all that both
    /// say, and each phone reads it from the beginning with the same rules: that is why both have the same board, and why
    /// what makes no sense in its place is skipped by both. The move of this player is seen at once, before it gets there.
    /// </summary>
    public sealed class ChessMatch
    {
        private const string Resigns = "resign", Offers = "draw", Accepts = "accept", Declines = "decline", Again = "again";
        /// <summary>The room does not keep more than 1200 things, and a new game needs room for a long one.</summary>
        private const int MostToBegin = 700;
        private const int Nobody = -1;

        private readonly Queue<string> toSay = new Queue<string>();
        private readonly bool[] wants = new bool[2];
        /// <summary>The number of moves when each one offered their last draw, so that nobody insists without moving.</summary>
        private readonly int[] offeredAt = new int[2];
        private readonly int[] wins = new int[2];
        private int read, offer;
        /// <summary>The move of this player that the room has not taken yet.</summary>
        private ChessMove ahead;

        public ChessMatch(DuelRoom room)
        {
            Room = room;
            Deal();
        }

        public DuelRoom Room { get; }
        public ChessGame Game { get; private set; }
        /// <summary>Games that have begun before this one.</summary>
        public int Round { get; private set; }
        public int MyWins => wins[Room.Seat];
        public int TheirWins => wins[1 - Room.Seat];
        /// <summary>Everything that is seen here is also in the room.</summary>
        public bool IsSettled => ahead.IsNone;
        public bool TheyOffer => offer == 1 - Room.Seat && IsSettled && !Game.IsOver;
        public bool IOffer => offer == Room.Seat && !Game.IsOver;
        public bool TheyWantAgain => wants[1 - Room.Seat];
        public bool IWantAgain => wants[Room.Seat] || toSay.Contains(Again) || Room.Saying == Again;
        public bool CanPlayAgain => Game.IsOver && !Room.TheyLeft && Room.Phase != DuelPhase.Lost && Room.Said.Count < MostToBegin;
        /// <summary>A draw is offered once in each turn, and never on top of the one that the other offers.</summary>
        public bool CanOffer => !Game.IsOver && offer == Nobody && CanOfferNow(Room.Seat) && Room.Saying != Offers && !toSay.Contains(Offers);

        /// <summary>Who has the light side: it comes out of the number of the room, and changes in each game.</summary>
        public static ChessSide SideOf(int seat, int seed, int round) => (seat + seed + round) % 2 == 0 ? ChessSide.Light : ChessSide.Dark;

        private ChessSide SideOf(int seat) => SideOf(seat, Room.Game.Seed, Round);

        private void Deal()
        {
            Game = ChessGame.Far(SideOf(Room.Seat));
            offer = Nobody;
            offeredAt[0] = offeredAt[1] = -2;
            wants[0] = wants[1] = false;
            Room.IsListening = !Game.IsMyTurn;
        }

        // ---- What this player does -------------------------------------------------------------

        public bool TryPlay(ChessMove move)
        {
            if (!Game.IsMyTurn || !IsSettled || !Game.TryPlay(move)) return false;
            ahead = move;
            Tell(move.ToString());
            return true;
        }

        public void Resign() => Tell(Resigns);
        public void OfferDraw()
        {
            if (CanOffer) Tell(Offers);
        }
        public void AnswerDraw(bool accepts)
        {
            if (TheyOffer) Tell(accepts ? Accepts : Declines);
        }
        public void AskAgain()
        {
            if (CanPlayAgain && !IWantAgain) Tell(Again);
        }

        private void Tell(string word)
        {
            if (Room.Saying.Length == 0 && toSay.Count == 0) Room.Say(word);
            else toSay.Enqueue(word);
        }

        // ---- What the room says ----------------------------------------------------------------

        /// <summary>Reads what is new. It is called all the time, also when the game has ended.</summary>
        public ChessNews Listen()
        {
            ChessNews news = ChessNews.None;
            while (read < Room.Said.Count) news |= Read(Room.Said[read++]);
            if (Room.TheyLeft && !Game.IsOver)
            {
                ahead = default;
                Room.Unsay();
                Game.WinAlone();
                wins[Room.Seat]++;
                news |= ChessNews.Ended;
            }
            if (Room.Saying.Length == 0 && toSay.Count > 0) Room.Say(toSay.Dequeue());
            Room.IsListening = !Game.IsMyTurn;
            return news;
        }

        private ChessNews Read(string entry)
        {
            int seat = entry[0] - '0';
            string word = entry.Substring(1);
            if (seat != 0 && seat != 1) return ChessNews.None;
            if (IsSettled) return Apply(seat, word);
            if (seat == Room.Seat && word == ahead.ToString())
            {
                ahead = default;
                return AfterMove(seat);
            }
            // This was said before the move of this player got there, so it goes before it.
            ChessMove move = ahead;
            ahead = default;
            Game.Unplay();
            ChessNews news = Apply(seat, word);
            if (!Game.IsOver && Game.TryPlay(move))
            {
                ahead = move;
                return news;
            }
            Room.Unsay();
            return news | ChessNews.Undone;
        }

        private ChessNews Apply(int seat, string word)
        {
            bool mine = seat == Room.Seat;
            if (Game.IsOver)
            {
                if (word != Again) return ChessNews.None;
                wants[seat] = true;
                if (!wants[1 - seat]) return mine ? ChessNews.None : ChessNews.AskedAgain;
                Round++;
                toSay.Clear();
                Deal();
                return ChessNews.Began;
            }
            switch (word)
            {
                case Resigns:
                    Game.GiveUp(SideOf(seat));
                    return End();
                case Offers:
                    if (offer != Nobody || !CanOfferNow(seat)) return ChessNews.None;
                    offer = seat;
                    offeredAt[seat] = Game.Played.Count;
                    return mine ? ChessNews.None : ChessNews.Offered;
                case Accepts:
                    if (offer != 1 - seat) return ChessNews.None;
                    Game.Agree();
                    return End();
                case Declines:
                    if (offer != 1 - seat) return ChessNews.None;
                    offer = Nobody;
                    return mine ? ChessNews.None : ChessNews.Declined;
            }
            if (Game.Board.Turn != SideOf(seat) || !TryRead(word, out ChessMove move) || !Game.TryPlay(move)) return ChessNews.None;
            return AfterMove(seat) | (mine ? ChessNews.None : ChessNews.Moved);
        }

        private bool CanOfferNow(int seat) => Game.Played.Count >= offeredAt[seat] + 2;

        /// <summary>Whoever moves without answering prefers to go on.</summary>
        private ChessNews AfterMove(int seat)
        {
            ChessNews news = Game.IsOver ? End() : ChessNews.None;
            if (offer != 1 - seat) return news;
            offer = Nobody;
            return seat == Room.Seat || Game.IsOver ? news : news | ChessNews.Declined;
        }

        private ChessNews End()
        {
            offer = Nobody;
            toSay.Clear();
            if (Game.Winner.HasValue) wins[Game.Winner.Value == SideOf(0) ? 0 : 1]++;
            return ChessNews.Ended;
        }

        private static bool TryRead(string word, out ChessMove move)
        {
            move = default;
            if (word.Length < 4 || word.Length > 5) return false;
            for (int i = 0; i < 4; i++) if (i % 2 == 0 ? word[i] < 'a' || word[i] > 'h' : word[i] < '1' || word[i] > '8') return false;
            if (word.Length == 5 && "qrbn".IndexOf(word[4]) < 0) return false;
            move = ChessMove.Parse(word);
            return true;
        }
    }
}
