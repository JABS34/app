using System.Collections.Generic;
using System.Linq;
using Berneox.Account;
using Berneox.Progress;
using Berneox.Wallet;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class WalletTests
    {
        private static TicketWallet With(int gifts, int bought = 0) => new TicketWallet { gifts = gifts, bought = bought, owner = bought > 0 ? "a" : string.Empty };

        [Test]
        public void GiftsAreUsedBeforeWhatWasPaid()
        {
            TicketWallet wallet = With(2, 5);
            Assert.That(wallet.Balance, Is.EqualTo(7));
            Assert.That(wallet.TrySpend(3), Is.True);
            Assert.That((wallet.gifts, wallet.spent, wallet.Balance), Is.EqualTo((0, 1, 4)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(8)]
        public void ImpossibleAmountsChangeNothing(int amount)
        {
            TicketWallet wallet = With(2, 5);
            Assert.That(wallet.TrySpend(amount), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(7));
        }

        [Test]
        public void TheSamePurchaseNeverCountsTwice()
        {
            TicketWallet wallet = With(1);
            Assert.That(wallet.Settle("a", 15, 0), Is.EqualTo(15));
            Assert.That(wallet.Settle("a", 15, 0), Is.EqualTo(0));
            Assert.That(wallet.Balance, Is.EqualTo(16));
        }

        [Test]
        public void AnOldAnswerDoesNotGiveBackWhatWasUsed()
        {
            TicketWallet wallet = With(0);
            wallet.Settle("a", 5, 0);
            Assert.That(wallet.TrySpend(3), Is.True);
            wallet.Settle("a", 5, 0);
            Assert.That(wallet.Balance, Is.EqualTo(2));
            // What another phone of the same account has used counts too.
            wallet.Settle("a", 5, 4);
            Assert.That(wallet.Balance, Is.EqualTo(1));
        }

        [Test]
        public void EachAccountHasItsOwn()
        {
            TicketWallet wallet = With(2);
            wallet.Settle("a", 5, 1);
            wallet.Settle("b", 0, 0);
            Assert.That(wallet.Balance, Is.EqualTo(2), "only the gifts stay on the phone");
            wallet.Settle("a", 5, 1);
            Assert.That(wallet.Balance, Is.EqualTo(6));
        }

        [Test]
        public void WhatAnAccountUsedWaitsForItWhileAnotherOnePlays()
        {
            TicketWallet wallet = With(0);
            wallet.Settle("ana", 40, 0);
            Assert.That(wallet.TrySpend(30), Is.True);
            Assert.That(wallet.HasNews, "the server has not heard of it");
            Assert.That(wallet.Settle("luis", 15, 0), Is.EqualTo(5), "ten of the first one go, fifteen of the second come");
            Assert.That((wallet.Balance, wallet.spent, wallet.HasNews), Is.EqualTo((15, 0, false)));
            wallet.Settle("ana", 40, 0);
            Assert.That((wallet.Balance, wallet.HasNews, wallet.left.Count), Is.EqualTo((10, true, 0)));
            wallet.Told("luis", 30);
            Assert.That(wallet.HasNews, "that was about another account");
            wallet.Told("ana", 30);
            Assert.That(wallet.HasNews, Is.False);
        }

        [Test]
        public void ADeletedAccountLeavesNothingBehind()
        {
            TicketWallet wallet = With(0);
            wallet.Settle("ana", 40, 0);
            wallet.TrySpend(30);
            wallet.Settle("luis", 15, 0);
            wallet.TrySpend(1);
            wallet.Settle("ana", 40, 30);
            wallet.Forget();
            Assert.That(wallet.left, Is.EqualTo(new[] { "luis=1" }));
            wallet.left = new List<string> { null, "", "luis", "luis=no", "luis=-4", "luis=2", "luisa=9" };
            wallet.Check();
            wallet.Settle("luis", 15, 0);
            Assert.That((wallet.spent, wallet.left.Contains("luisa=9")), Is.EqualTo((2, true)));
        }

        [Test]
        public void AnAnswerThatMakesNoSenseIsIgnored()
        {
            TicketWallet wallet = With(0, 5);
            wallet.Settle(string.Empty, 90, 0);
            wallet.Settle("a", -1, 0);
            wallet.Settle("a", 5, -1);
            Assert.That(wallet.Balance, Is.EqualTo(5));
        }

        [Test]
        public void AWalletEditedByHandIsRepaired()
        {
            TicketWallet wallet = new TicketWallet { gifts = -4, bought = 3, spent = 90, owner = null, collected = null, challenges = -1 };
            wallet.Check();
            Assert.That((wallet.Balance, wallet.spent, wallet.owner, wallet.collected.Count, wallet.challenges), Is.EqualTo((0, 3, string.Empty, 0, 0)));
            wallet.gifts = int.MaxValue;
            wallet.bought = int.MaxValue;
            wallet.Check();
            Assert.That(wallet.Balance, Is.EqualTo(TicketWallet.Most));
        }

        [Test]
        public void EverythingIsGivenOnce()
        {
            TicketWallet wallet = new TicketWallet();
            PlayerRecords records = new PlayerRecords();
            DailyState daily = new DailyState();
            Collect(wallet, records, daily, TicketGifts.Welcome);
            Collect(wallet, records, daily, 0);

            records.Survival.runsPlayed = 1;
            daily.completed = 1;
            Collect(wallet, records, daily, TicketGifts.ForMedal + TicketGifts.Daily);
            Collect(wallet, records, daily, 0);
        }

        private static void Collect(TicketWallet wallet, PlayerRecords records, DailyState daily, int expected)
        {
            int before = wallet.Balance;
            List<TicketGift> gifts = TicketGifts.Pending(wallet, records, daily);
            foreach (TicketGift gift in gifts) Assert.That(wallet.TryCollect(gift), Is.True);
            foreach (TicketGift gift in gifts) Assert.That(wallet.TryCollect(gift), Is.False);
            Assert.That(wallet.Balance - before, Is.EqualTo(expected));
        }

        [Test]
        public void EveryFifthChallengeFillsTheCard()
        {
            Assert.That(Enumerable.Range(1, 10).Select(TicketGifts.Worth), Is.EqualTo(new[] { 1, 1, 1, 1, 3, 1, 1, 1, 1, 3 }));
            Assert.That(new[] { 0, 1, 4, 5, 6 }.Select(TicketGifts.Stamps), Is.EqualTo(new[] { 0, 1, 4, 0, 1 }));

            // Years of challenges do not bring the welcome back.
            TicketWallet wallet = new TicketWallet();
            PlayerRecords records = new PlayerRecords();
            DailyState daily = new DailyState();
            for (daily.completed = 0; daily.completed < 1000; daily.completed++)
            {
                foreach (TicketGift gift in TicketGifts.Pending(wallet, records, daily)) wallet.TryCollect(gift);
                wallet.Check();
            }
            Assert.That(wallet.Balance, Is.EqualTo(TicketGifts.Welcome + 999 + 199 * 2));
        }

        [Test]
        public void DeletingTheRecordsDoesNotPayTheMedalsAgain()
        {
            TicketWallet wallet = new TicketWallet();
            PlayerRecords records = new PlayerRecords();
            records.Survival.runsPlayed = 1;
            DailyState daily = new DailyState { completed = 7 };
            foreach (TicketGift gift in TicketGifts.Pending(wallet, records, daily)) wallet.TryCollect(gift);
            daily = new DailyState();
            Assert.That(TicketGifts.Pending(wallet, records, daily), Is.Empty);
            daily.completed = 1;
            Assert.That(TicketGifts.Pending(wallet, records, daily).Sum(g => g.Tickets), Is.EqualTo(TicketGifts.Daily));
        }

        [Test]
        public void NoTwoGiftsShareAName()
        {
            string[] names = Medals.All.Select(m => m.Game + "-" + m.Icon).ToArray();
            Assert.That(names.Distinct().Count(), Is.EqualTo(names.Length));
        }

        [Test]
        public void OneAdvertisementAndThreeTimesAtMost()
        {
            TicketWallet wallet = With(9);
            SecondChance chance = new SecondChance();
            Assert.That(chance.TakeAd(), Is.True);
            Assert.That(chance.TakeAd(), Is.False, "a second advertisement is never offered");
            Assert.That(chance.HasOffer(true, 0), Is.False);
            Assert.That(chance.TakeTicket(wallet) && chance.TakeTicket(wallet), Is.True);
            Assert.That(chance.TakeTicket(wallet), Is.False);
            Assert.That(chance.HasOffer(true, 9), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(9 - 2 * SecondChance.Price), "it always costs the same, and a refusal costs nothing");
        }

        [Test]
        public void WithNothingToOfferNobodyIsAsked()
        {
            SecondChance chance = new SecondChance();
            Assert.That(chance.HasOffer(false, 0), Is.False);
            Assert.That(chance.HasOffer(true, 0) && chance.HasOffer(false, 1), Is.True);
            Assert.That(chance.TakeTicket(new TicketWallet()), Is.False);
            Assert.That(chance.Used, Is.EqualTo(0));
        }

        [Test]
        public void ABiggerPackNeverCostsMoreForEachOne()
        {
            Assert.That(TicketPacks.All.Select(p => p.Id).Distinct().Count(), Is.EqualTo(TicketPacks.All.Count));
            for (int i = 1; i < TicketPacks.All.Count; i++)
                Assert.That(TicketPacks.All[i].SuggestedCents / (double)TicketPacks.All[i].Tickets, Is.LessThan(TicketPacks.All[i - 1].SuggestedCents / (double)TicketPacks.All[i - 1].Tickets));
            Assert.That(TicketPacks.Find("billetes_5").Tickets, Is.EqualTo(5));
            Assert.That(TicketPacks.Find("otra cosa"), Is.Null);
        }

        [Test]
        public void TheKeysOfTheShopAreChecked()
        {
            StoreKeys keys = new StoreKeys { adMobApplication = StoreKeys.TestApplication, rewardedAd = StoreKeys.TestRewarded };
            Assert.That(keys.HasAds && keys.IsTest && !keys.HasServer, Is.True);
            keys.adMobApplication = StoreKeys.TestRewarded;
            Assert.That(keys.HasAds, Is.False, "the two identifiers were swapped");
            Assert.That(new StoreKeys().HasAds || new StoreKeys().HasServer || new StoreKeys().HasDuels, Is.False);
            StoreKeys duels = new StoreKeys { duels = "https://ejemplo.com/salas" };
            Assert.That(duels.HasDuels && !duels.HasServer && !duels.HasAds, Is.True);
            duels.duelsKey = "sb_publishable_AbC-123_x";
            Assert.That(duels.HasDuels, Is.True);
            foreach (string wrong in new[] { "sb_secret_AbC-123_x", "eyJhbGciOiJIUzI1NiJ9.e30.x", "sb_publishable_a b" })
            {
                duels.duelsKey = wrong;
                Assert.That(duels.HasDuels, Is.False, "a key that opens more than the rooms");
            }
            Assert.That(StoreKeys.IsAdMob("ca-app-pub-39402560999425x4/5224354917", '/'), Is.False);
        }

        [TestCase("https://europe-west1-berneox.cloudfunctions.net/billetes", true)]
        [TestCase("http://berneox.example/billetes", false)]
        [TestCase("https://user:pass@berneox.example", false)]
        [TestCase("https://berneox.example/?key=1", false)]
        [TestCase("https://localhost/billetes", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void OnlyAnEncryptedServerIsAccepted(string address, bool valid) => Assert.That(StoreKeys.IsServer(address), Is.EqualTo(valid));

        [Test]
        public void DeletingTheAccountTakesOnlyThePaidOnes()
        {
            TicketWallet wallet = new TicketWallet { gifts = 3 };
            wallet.Settle("a", 15, 2);
            wallet.Forget();
            Assert.That(wallet.Balance, Is.EqualTo(3));
            Assert.That(wallet.Settle("b", 5, 0), Is.EqualTo(5));
        }

        [Test]
        public void OnlyWhoHasAnAccountAndAServerCanBuy()
        {
            Assert.That(Purchases.GateFor(PlayerAccount.Guest(), true), Is.EqualTo(PurchaseGate.NeedsAccount));
            Assert.That(Purchases.GateFor(PlayerAccount.Google("Ana"), false), Is.EqualTo(PurchaseGate.NeedsServer));
            Assert.That(Purchases.GateFor(PlayerAccount.Google("Ana"), true), Is.EqualTo(PurchaseGate.Open));
        }
    }
}
