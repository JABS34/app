using System;

namespace Berneox.Wallet
{
    /// <summary>
    /// Going on after losing, in one game. It is always a choice: with an advertisement once, with billetes at
    /// a price that never goes up, or not at all. Starting again is free, always, and has no waiting.
    /// </summary>
    public sealed class SecondChance
    {
        public const int MostPerGame = 3;
        public const int MostAds = 1;
        public const int Price = 1;

        /// <summary>Times that this game has gone on.</summary>
        public int Used { get; private set; }
        public int AdsSeen { get; private set; }

        public bool CanGoOn => Used < MostPerGame;
        public bool OffersAd => CanGoOn && AdsSeen < MostAds;
        public int Left => MostPerGame - Used;

        /// <summary>Whether there is something to offer. Without it the results come at once.</summary>
        public bool HasOffer(bool adReady, int tickets) => CanGoOn && (OffersAd && adReady || tickets >= Price);

        /// <summary>Call only when the advertisement has been seen to the end.</summary>
        public bool TakeAd()
        {
            if (!OffersAd) return false;
            AdsSeen++;
            Used++;
            return true;
        }

        /// <summary>Takes the billetes only when the game really goes on.</summary>
        public bool TakeTicket(TicketWallet wallet)
        {
            if (wallet == null || !CanGoOn || !wallet.TrySpend(Price)) return false;
            Used++;
            return true;
        }
    }
}
