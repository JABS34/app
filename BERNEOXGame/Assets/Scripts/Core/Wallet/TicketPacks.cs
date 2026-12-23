using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Wallet
{
    /// <summary>Something that is sold for real money. The price is not here: Google Play has the last word on it.</summary>
    public sealed class TicketPack
    {
        /// <summary>The same as in Google Play and in the server. Once published it cannot be used for something else.</summary>
        public readonly string Id;
        public readonly int Tickets;
        /// <summary>What to write in Google Play to begin with, in cents of euro. Only whoever develops sees it.</summary>
        public readonly int SuggestedCents;

        public TicketPack(string id, int tickets, int suggestedCents)
        {
            Id = id;
            Tickets = tickets;
            SuggestedCents = suggestedCents;
        }
    }

    public static class TicketPacks
    {
        public static readonly IReadOnlyList<TicketPack> All = new[]
        {
            new TicketPack("billetes_5", 5, 99),
            new TicketPack("billetes_15", 15, 249),
            new TicketPack("billetes_40", 40, 499)
        };

        public static TicketPack Find(string id) => All.FirstOrDefault(p => p.Id == id);
    }

    /// <summary>
    /// The identifiers of the owner in AdMob and the address of the server that checks what was paid. None of
    /// them is a secret. Whatever is missing or makes no sense leaves its part of the shop closed.
    /// </summary>
    [Serializable]
    public sealed class StoreKeys
    {
        private const string Application = "ca-app-pub-";
        /// <summary>The ones that Google gives to try things out. They pay nothing and must never be published.</summary>
        public const string TestApplication = "ca-app-pub-3940256099942544~3347511713";
        public const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";

        public string adMobApplication = string.Empty;
        public string rewardedAd = string.Empty;
        public string server = string.Empty;

        public bool HasAds => IsAdMob(adMobApplication, '~') && IsAdMob(rewardedAd, '/');
        public bool IsTest => adMobApplication == TestApplication || rewardedAd == TestRewarded;
        public bool HasServer => IsServer(server);

        /// <summary>Sixteen digits of the publisher, a mark and ten digits.</summary>
        public static bool IsAdMob(string id, char mark)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith(Application, StringComparison.Ordinal)) return false;
            string[] parts = id.Substring(Application.Length).Split(mark);
            return parts.Length == 2 && parts[0].Length == 16 && parts[1].Length == 10 && parts.All(p => p.All(c => c >= '0' && c <= '9'));
        }

        /// <summary>An address with encryption and with nothing hidden in it.</summary>
        public static bool IsServer(string address) =>
            Uri.TryCreate(address, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0
            && uri.Query.Length == 0 && uri.Fragment.Length == 0 && uri.Host.IndexOf('.') > 0;
    }
}
