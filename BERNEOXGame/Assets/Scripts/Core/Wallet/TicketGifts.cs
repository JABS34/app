using System;
using System.Collections.Generic;
using Berneox.Progress;

namespace Berneox.Wallet
{
    /// <summary>Billetes for something that the player has done.</summary>
    public sealed class TicketGift
    {
        public readonly string Id;
        public readonly string Icon;
        public readonly string Title;
        public readonly int Tickets;
        /// <summary>Which day with all its missions done it pays, counted from the first one, or zero.</summary>
        public readonly int Challenge;

        public TicketGift(string id, string icon, string title, int tickets, int challenge = 0)
        {
            Challenge = challenge;
            Id = id;
            Icon = icon;
            Title = title;
            Tickets = tickets;
        }
    }

    /// <summary>
    /// What earns billetes without paying. Everything here is known beforehand: there are no draws and no
    /// boxes with surprises, and missing a day never takes anything away.
    /// </summary>
    public static class TicketGifts
    {
        public const int Welcome = 3;
        public const int Daily = 1;
        /// <summary>Every so many days with their missions done the card is full and the last one is worth more.</summary>
        public const int CardSize = 5;
        public const int FullCard = 3;
        public const int ForMedal = 1;

        /// <summary>Squares of the card already stamped, from 0 to one less than its size.</summary>
        public static int Stamps(int challengesCompleted) => Math.Max(0, challengesCompleted) % CardSize;

        /// <summary>What a challenge pays, counted from the first one that was completed.</summary>
        public static int Worth(int challenge) => challenge % CardSize == 0 ? FullCard : Daily;

        /// <summary>Everything that has been earned and not collected yet.</summary>
        public static List<TicketGift> Pending(TicketWallet wallet, PlayerRecords records, DailyState daily)
        {
            List<TicketGift> gifts = new List<TicketGift>();
            Add(new TicketGift("welcome", "pic_ticket", "Bienvenida a BERNEOX", Welcome));
            if (daily != null)
            {
                // Whoever deletes the records begins a new card.
                wallet.challenges = Math.Min(wallet.challenges, daily.completed);
                for (int i = wallet.challenges + 1; i <= daily.completed; i++)
                    Add(new TicketGift("challenge", "pic_flame", i % CardSize == 0 ? "Cartón de " + CardSize + " días completo" : "Las tres misiones del día", Worth(i), i));
            }
            if (records != null)
                foreach (Medal medal in Medals.All)
                    if (medal.IsWon(records)) Add(new TicketGift("medal-" + medal.Game + "-" + medal.Icon, medal.Icon, "Medalla: " + medal.Title, ForMedal));
            return gifts;

            void Add(TicketGift gift)
            {
                if (!wallet.HasCollected(gift)) gifts.Add(gift);
            }
        }
    }
}
