using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Pass;

namespace Berneox.Wallet
{
    /// <summary>Something that is sold for real money. The price is not here: Google Play has the last word on it.</summary>
    public sealed class TicketPack
    {
        /// <summary>The same as in Google Play and in the server. Once published it cannot be used for something else.</summary>
        public readonly string Id;
        public readonly int Tickets;
        /// <summary>What to write in Google Play to begin with, in cents of a dollar. Only whoever develops sees it.</summary>
        public readonly int SuggestedCents;

        /// <summary>The suggested price, marked as an example.</summary>
        public string Example => "$" + SuggestedCents / 100 + "," + (SuggestedCents % 100).ToString("00") + " (ej.)";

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

        /// <summary>The golden way of the pass. It is bought in the same way and gives no billetes by itself.</summary>
        public static readonly TicketPack Pass = new TicketPack(SeasonPass.Id, 0, SeasonPass.SuggestedCents);

        /// <summary>Everything that is sold.</summary>
        public static IEnumerable<TicketPack> OnSale => All.Concat(new[] { Pass });
        public static TicketPack Find(string id) => OnSale.FirstOrDefault(p => p.Id == id);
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
        /// <summary>The address of the rooms where two people play at the same time. It works without a shop.</summary>
        public string duels = string.Empty;
        /// <summary>The public key of Supabase that goes with it. It is made to travel in the app, and only opens the rooms.</summary>
        public string duelsKey = string.Empty;

        public bool HasAds => IsAdMob(adMobApplication, '~') && IsAdMob(rewardedAd, '/');
        public bool IsTest => adMobApplication == TestApplication || rewardedAd == TestRewarded;
        public bool HasServer => IsServer(server);
        public bool HasDuels => IsServer(duels) && (string.IsNullOrEmpty(duelsKey) || IsPublic(duelsKey));

        /// <summary>The keys that open everything begin in another way, and must never be in the app.</summary>
        public static bool IsPublic(string key) => key != null && key.StartsWith("sb_publishable_", StringComparison.Ordinal) && key.All(c => c > ' ' && c < 127);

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
