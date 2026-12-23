using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;
using Berneox.Pass;

namespace Berneox.Wallet
{
    /// <summary>
    /// The billetes of this player. They only keep a game going after losing it: they cannot be sold, given
    /// away nor changed for money, and they are not COINS. The ones that were gifts live on the phone. The ones
    /// that were paid for live in the account: the server says how many were bought and the phone says how many
    /// have been used, so both can count without a connection and agree later.
    /// </summary>
    [Serializable]
    public sealed class TicketWallet : ISaved
    {
        /// <summary>More than anybody can win or buy in years.</summary>
        public const int Most = 100_000;
        private const int MostNames = 500;
        private const int MostPasses = 50;
        private const int MostAccounts = 50;

        /// <summary>Gifts that have not been used.</summary>
        public int gifts;
        /// <summary>Paid ones, since the account exists. Only an answer of the server changes it.</summary>
        public int bought;
        /// <summary>How many of the paid ones have been used.</summary>
        public int spent;
        /// <summary>Passes bought by the account. As with the paid billetes, only the server changes it.</summary>
        public List<string> passes = new List<string>();
        /// <summary>Which account the paid ones belong to, as the server names it. It is not a name nor a mail.</summary>
        public string owner = string.Empty;
        /// <summary>How many used ones the server knows of.</summary>
        public int told;
        /// <summary>What other accounts had used on this phone when another one came, as "account=30".</summary>
        public List<string> left = new List<string>();
        /// <summary>Gifts already collected, so that none is given twice.</summary>
        public List<string> collected = new List<string>();
        /// <summary>Challenges of the day already paid. They are counted, because there is one more every day.</summary>
        public int challenges;

        /// <summary>Some of the paid ones have been used and the server has not heard of it.</summary>
        public bool HasNews => owner.Length > 0 && spent > told;
        /// <summary>The golden way of the current pass is theirs.</summary>
        public bool OwnsPass => passes.Contains(SeasonPass.Id);
        public int Balance => Math.Min(Most, gifts + Math.Max(0, bought - spent));

        public void Check()
        {
            gifts = Saved.Count(gifts, Most);
            bought = Saved.Count(bought, Most);
            spent = Saved.Count(spent, bought);
            told = Saved.Count(told, bought);
            owner = owner ?? string.Empty;
            passes = Saved.Names(passes, MostPasses);
            left = Saved.Names(left, MostAccounts);
            collected = Saved.Names(collected, MostNames);
            challenges = Saved.Count(challenges);
        }

        /// <summary>Uses some. Gifts go first, because nobody paid for them.</summary>
        public bool TrySpend(int amount)
        {
            if (amount <= 0 || amount > Balance) return false;
            int free = Math.Min(gifts, amount);
            gifts -= free;
            spent += amount - free;
            return true;
        }

        public bool HasCollected(TicketGift gift) => gift.Challenge > 0 ? gift.Challenge <= challenges : collected.Contains(gift.Id);

        /// <summary>Gives a gift once. Returns false when it had already been given.</summary>
        public bool TryCollect(TicketGift gift)
        {
            if (gift == null || gift.Tickets <= 0 || HasCollected(gift)) return false;
            if (gift.Challenge > 0) challenges = gift.Challenge;
            else collected.Add(gift.Id);
            Give(gift.Tickets);
            return true;
        }

        /// <summary>Some that were won and that somebody else has already written down.</summary>
        public void Give(int tickets) => gifts = Math.Min(Most, gifts + Math.Max(0, tickets));

        /// <summary>
        /// What the server says about the paid ones. The same answer twice changes nothing, and an old one never
        /// takes away what was used since. Another account brings its own billetes and its own passes, and what
        /// each one has used here is kept until it comes back.
        /// </summary>
        /// <returns>How many more can be used now.</returns>
        public int Settle(string account, int boughtSoFar, int spentSoFar, IEnumerable<string> boughtPasses = null)
        {
            if (string.IsNullOrEmpty(account) || boughtSoFar < 0 || spentSoFar < 0) return 0;
            int before = Balance;
            if (owner != account)
            {
                if (spent > 0) left.Add(NameIn(owner) + spent);
                spent = TakeLeft(account);
            }
            owner = account;
            bought = boughtSoFar;
            told = spentSoFar;
            spent = Math.Max(spent, spentSoFar);
            passes = boughtPasses == null ? new List<string>() : boughtPasses.ToList();
            Check();
            return Balance - before;
        }

        /// <summary>The server has written down how many this account has used.</summary>
        public void Told(string account, int spentSoFar)
        {
            if (account == owner) told = Saved.Count(Math.Max(told, spentSoFar), bought);
        }

        /// <summary>The account was deleted, and the paid ones went with it. Those earned by playing stay.</summary>
        public void Forget()
        {
            TakeLeft(owner);
            owner = string.Empty;
            bought = spent = told = 0;
            passes.Clear();
        }

        private static string NameIn(string account) => account + "=";

        /// <summary>What an account had used here before another one came, which is no longer written apart.</summary>
        private int TakeLeft(string account)
        {
            string name = NameIn(account);
            int used = 0;
            foreach (string each in left)
                if (each.StartsWith(name, StringComparison.Ordinal) && int.TryParse(each.Substring(name.Length), out int here)) used = Math.Max(used, here);
            left.RemoveAll(each => each.StartsWith(name, StringComparison.Ordinal));
            return used;
        }
    }
}
