using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;
using Berneox.Memory;
using Berneox.Pass;
using Berneox.Piano;
using Berneox.Progress;
using Berneox.Survival;
using Berneox.Wallet;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    /// <summary>
    /// Thousands of players who do things at random, against a much simpler account of what each one deserves.
    /// They find what nobody thought of: a billete that comes back, a prize that is given twice.
    /// </summary>
    public sealed class RandomPlayTests
    {
        private const int Players = 1500;

        private static void Play(PlayerRecords records, Random random)
        {
            if (records.Story.done < StoryBook.Count && random.Next(30) == 0) records.Story.done++;
            switch (random.Next(4))
            {
                case 0: records.Survival.Register(new RunResult { round = 3, hordesCleared = 2, zombiesDefeated = random.Next(60), secondsSurvived = random.Next(480), resourcesGathered = random.Next(60) }); break;
                case 1: records.Piano.Register(new PianoResult { song = "alegria", keys = random.Next(300), rounds = random.Next(4) }); break;
                case 2: records.Memory.Register(new MemoryResult { level = 1 + random.Next(12), timed = random.Next(2) == 0, won = random.Next(4) > 0, milliseconds = 9000 }); break;
                default: records.Chess.movesMade += random.Next(40); records.Chess.matesSolved += random.Next(6); break;
            }
        }

        [Test]
        public void EveryPointOfThePassIsForSomethingPlayed()
        {
            for (int seed = 0; seed < Players; seed++)
            {
                Random random = new Random(seed);
                PassState pass = new PassState();
                PlayerRecords records = new PlayerRecords();
                DailyState daily = new DailyState();
                int deserved = 0;
                int[] counted = new int[PassSources.All.Count];
                for (int step = 0; step < 40; step++)
                {
                    if (random.Next(10) == 0)
                    {
                        // The records are deleted in Ajustes, and the pass looks at them at once.
                        records = new PlayerRecords();
                        counted = new int[counted.Length];
                        // The days and the missions done are not deleted with them.
                        counted[0] = daily.completed;
                        counted[PassSources.All.ToList().IndexOf(PassSources.OfAMission)] = daily.missions;
                    }
                    else
                    {
                        Play(records, random);
                        if (random.Next(5) == 0) daily.completed++;
                        if (random.Next(2) == 0) daily.missions++;
                    }
                    for (int i = 0; i < counted.Length; i++)
                    {
                        PassSource source = PassSources.All[i];
                        int times = (source.Total(records, daily) - counted[i]) / source.Every;
                        counted[i] += times * source.Every;
                        deserved += times * source.Points;
                    }
                    pass.Gain(records, daily);
                    Assert.That(pass.Gain(records, daily), Is.Zero, "nothing is counted twice");
                }
                Assert.That(pass.points, Is.EqualTo(deserved), "player " + seed);
            }
        }

        [Test]
        public void EveryPrizeOfThePassIsGivenOnce()
        {
            for (int seed = 0; seed < Players; seed++)
            {
                Random random = new Random(seed);
                PassState pass = new PassState();
                TicketWallet wallet = new TicketWallet();
                Wardrobe wardrobe = new Wardrobe();
                HashSet<string> given = new HashSet<string>();
                int tickets = 0;
                for (int step = 0; step < 60; step++)
                {
                    bool last = step == 59;
                    if (last) pass.points = SeasonPass.PointsFor(SeasonPass.Levels);
                    else if (random.Next(3) > 0) pass.points += random.Next(500);
                    if (last || random.Next(8) == 0) wallet.Settle("a", 0, 0, new[] { SeasonPass.Id });
                    else if (random.Next(8) == 0) wallet.Settle("b", 0, 0);
                    foreach (PassReward reward in pass.Pending(wallet.OwnsPass))
                    {
                        if (!last && random.Next(3) == 0) continue;
                        Assert.That(pass.TryCollect(reward, wallet, wardrobe) && given.Add(reward.Key), "player " + seed + ", " + reward.Key);
                        Assert.That(pass.TryCollect(reward, wallet, wardrobe), Is.False);
                        tickets += reward.Tickets;
                    }
                    Assert.That(wallet.gifts, Is.EqualTo(tickets), "player " + seed);
                }
                Assert.That(given.Count, Is.EqualTo(SeasonPass.Rewards(false).Concat(SeasonPass.Rewards(true)).Count()));
                Assert.That(Looks.All.Where(l => DayTrail.StepOf(l) == 0).All(wardrobe.Has));
            }
        }

        /// <summary>What the server does with the billetes, as in server/src/tickets.js.</summary>
        private sealed class Server
        {
            private sealed class Account { public string Id; public int Bought, Spent; }
            private readonly Dictionary<string, Account> accounts = new Dictionary<string, Account>();
            private int made;

            public void Buy(string player, int tickets)
            {
                if (!accounts.ContainsKey(player)) accounts[player] = new Account { Id = "id" + ++made };
                accounts[player].Bought += tickets;
            }

            public void Forget(string player) => accounts.Remove(player);

            /// <summary>The phone says which account it has used billetes of, and how many.</summary>
            public (string account, int bought, int spent) Settle(string player, string account, int spent)
            {
                if (!accounts.TryGetValue(player, out Account own)) return (player, 0, 0);
                if (account == own.Id) own.Spent = Math.Min(own.Bought, Math.Max(own.Spent, spent));
                return (own.Id, own.Bought, own.Spent);
            }
        }

        [Test]
        public void NobodyLosesABilleteNorUsesItTwiceOnAPhoneOfSeveral()
        {
            string[] players = { "ana", "luis", "sol" };
            for (int seed = 0; seed < Players; seed++)
            {
                Random random = new Random(seed);
                Server server = new Server();
                TicketWallet phone = new TicketWallet();
                Dictionary<string, int> paid = players.ToDictionary(p => p, _ => 0), used = players.ToDictionary(p => p, _ => 0);
                string at = players[0];
                int gifts = 0;
                Open();
                for (int step = 0; step < 80; step++)
                {
                    switch (random.Next(8))
                    {
                        case 0: at = players[random.Next(players.Length)]; Open(); break;
                        case 1: int pack = new[] { 5, 15, 40 }[random.Next(3)]; server.Buy(at, pack); paid[at] += pack; Open(); break;
                        case 2: phone.Give(1); gifts++; break;
                        case 3: phone.Check(); break;
                        case 4: phone.Told(phone.owner, server.Settle(at, phone.owner, phone.spent).spent); Assert.That(phone.HasNews, Is.False); break;
                        case 5:
                            if (random.Next(4) > 0) break;
                            server.Forget(at); phone.Forget(); paid[at] = used[at] = 0; Open();
                            break;
                        default:
                            int free = Math.Min(gifts, 1);
                            if (!phone.TrySpend(1)) break;
                            gifts -= free;
                            used[at] += 1 - free;
                            break;
                    }
                    Assert.That(phone.Balance, Is.EqualTo(gifts + paid[at] - used[at]), "phone " + seed + ", step " + step + ", " + at);
                }

                void Open()
                {
                    (string account, int bought, int spent) = server.Settle(at, phone.owner, phone.spent);
                    phone.Settle(account, bought, spent);
                }
            }
        }
    }
}
