using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Chess;
using NUnit.Framework;

namespace Berneox.Duels.Tests
{
    /// <summary>A game of chess between two phones that only know what the room tells them.</summary>
    public sealed class ChessMatchTests
    {
        private const int Seed = 900;

        /// <summary>The room, the two phones and the time that goes by for all of them.</summary>
        private sealed class Table
        {
            public readonly DuelRoomTests.Server Server = new DuelRoomTests.Server();
            public readonly DuelRoom[] Rooms;
            public readonly ChessMatch[] Players = new ChessMatch[2];
            /// <summary>Whether a call, or its answer, does not arrive.</summary>
            public Func<bool> LosesCall = () => false, LosesAnswer = () => false;
            public readonly ChessNews[] News = new ChessNews[2];

            public Table(int seed = Seed)
            {
                Rooms = new[] { DuelRoom.Open(Challenge.OfChessGame(seed, 4), new string('a', 32)), DuelRoom.Join("K7RM3X", new string('b', 32), new[] { 0, 0, 0, 4 }) };
                foreach (DuelRoom room in Rooms) room.GetReady();
                Run(12);
                for (int i = 0; i < 2; i++)
                {
                    Assert.AreEqual(DuelPhase.Playing, Rooms[i].Phase);
                    Players[i] = new ChessMatch(Rooms[i]);
                }
            }

            public ChessMatch Light => Players.Single(p => p.Game.Mine == ChessSide.Light);
            public ChessMatch Dark => Players.Single(p => p.Game.Mine == ChessSide.Dark);

            public void Run(double seconds, params int[] who)
            {
                for (int t = 0; t < seconds * 10; t++)
                {
                    Server.Now += 0.1;
                    foreach (int i in who.Length == 0 ? new[] { 0, 1 } : who)
                    {
                        Rooms[i].Tick(0.1);
                        DuelCall call = Rooms[i].Next();
                        if (call != null)
                        {
                            if (LosesCall()) Rooms[i].Miss();
                            else
                            {
                                DuelAnswer answer = Server.Answer(call);
                                if (LosesAnswer()) Rooms[i].Miss();
                                else Rooms[i].Hear(answer);
                            }
                        }
                        if (Players[i] != null) News[i] |= Players[i].Listen();
                    }
                }
            }

            public ChessNews NewsOf(ChessMatch player)
            {
                int i = Array.IndexOf(Players, player);
                ChessNews news = News[i];
                News[i] = ChessNews.None;
                return news;
            }

            public void Play(params string[] moves)
            {
                foreach (string each in moves)
                {
                    ChessMatch player = Light.Game.Board.Turn == ChessSide.Light ? Light : Dark;
                    Assert.IsTrue(player.TryPlay(ChessMove.Parse(each)), each);
                    Run(3);
                    Assert.AreEqual(Light.Game.Board.Write(), Dark.Game.Board.Write(), each);
                }
            }
        }

        [Test]
        public void BothSeeTheSameGameUpToTheCheckmate()
        {
            Table table = new Table();
            Assert.AreNotEqual(table.Players[0].Game.Mine, table.Players[1].Game.Mine);
            ChessMatch light = table.Light, dark = table.Dark;
            Assert.IsFalse(dark.TryPlay(ChessMove.Parse("e7e5")), "it is not their turn");
            Assert.IsFalse(light.TryPlay(ChessMove.Parse("e2e5")), "a pawn does not go that far");
            table.Play("f2f3");
            Assert.AreEqual(ChessNews.Moved, table.NewsOf(dark));
            Assert.AreEqual(ChessNews.None, table.NewsOf(light));
            Assert.IsFalse(light.Game.CanRegret || light.Game.TakeHint() || light.Game.IsFriendly);
            table.Play("e7e5", "g2g4", "d8h4");
            Assert.AreEqual(ChessEnd.Checkmate, light.Game.End);
            Assert.IsTrue(dark.Game.HasWon && !light.Game.HasWon);
            Assert.IsTrue(table.NewsOf(light).HasFlag(ChessNews.Ended) && table.NewsOf(dark).HasFlag(ChessNews.Ended));
            Assert.AreEqual((1, 0), (dark.MyWins, dark.TheirWins));
            Assert.AreEqual((0, 1), (light.MyWins, light.TheirWins));

            // Again, with the sides changed.
            light.AskAgain();
            Assert.IsTrue(light.IWantAgain);
            table.Run(3);
            Assert.IsTrue(dark.TheyWantAgain && table.NewsOf(dark) == ChessNews.AskedAgain);
            Assert.IsTrue(light.Game.IsOver, "nobody begins alone");
            dark.AskAgain();
            table.Run(3);
            Assert.AreEqual(ChessNews.Began, table.NewsOf(light));
            Assert.AreEqual(ChessNews.Began, table.NewsOf(dark));
            Assert.AreEqual((1, 1), (light.Round, dark.Round));
            Assert.AreSame(dark, table.Light, "whoever had the dark ones now begins");
            table.Play("e2e4", "e7e5");
        }

        [Test]
        public void AMoveIsSeenAtOnceAndArrivesOnce()
        {
            Table table = new Table();
            Random random = new Random(3);
            table.LosesAnswer = () => random.Next(2) == 0;
            table.LosesCall = () => random.Next(3) == 0;
            ChessMatch light = table.Light, dark = table.Dark;
            Assert.IsTrue(light.TryPlay(ChessMove.Parse("e2e4")));
            Assert.AreEqual(1, light.Game.Played.Count);
            Assert.IsFalse(light.IsSettled);
            table.Run(60);
            Assert.IsTrue(light.IsSettled);
            Assert.AreEqual(1, table.Server.Said.Count);
            Assert.AreEqual(light.Game.Board.Write(), dark.Game.Board.Write());
            Assert.IsTrue(dark.Game.IsMyTurn);
        }

        [Test]
        public void ADrawIsOfferedAcceptedOrLeftBehind()
        {
            Table table = new Table();
            table.Play("e2e4");
            ChessMatch light = table.Light, dark = table.Dark;
            table.NewsOf(dark);
            Assert.IsTrue(light.CanOffer);
            light.OfferDraw();
            Assert.IsFalse(light.CanOffer);
            table.Run(3);
            Assert.IsTrue(light.IOffer && dark.TheyOffer && !dark.CanOffer);
            Assert.AreEqual(ChessNews.Offered, table.NewsOf(dark));
            dark.AnswerDraw(false);
            table.Run(4);
            Assert.AreEqual(ChessNews.Declined, table.NewsOf(light));
            Assert.IsFalse(light.IOffer || light.CanOffer, "nobody insists without having moved");
            table.Play("e7e5", "g1f3");
            light.OfferDraw();
            table.Run(3);
            Assert.IsTrue(dark.TheyOffer);
            // To move is also to say no.
            table.Play("b8c6");
            Assert.IsFalse(light.IOffer || dark.TheyOffer);
            Assert.IsTrue(table.NewsOf(light).HasFlag(ChessNews.Declined));
            dark.OfferDraw();
            table.Run(4);
            light.AnswerDraw(true);
            table.Run(4);
            Assert.AreEqual(ChessEnd.Agreed, light.Game.End);
            Assert.AreEqual(ChessEnd.Agreed, dark.Game.End);
            Assert.IsNull(dark.Game.Winner);
            Assert.AreEqual(0, light.MyWins + light.TheirWins);
        }

        [Test]
        public void GivingUpAndLeavingEndTheGame()
        {
            Table table = new Table();
            table.Play("e2e4");
            // Also in the turn of the other one, that was moving at that very moment.
            Assert.IsTrue(table.Dark.TryPlay(ChessMove.Parse("e7e5")));
            table.Server.Said.Add((table.Players[0] == table.Light ? "0" : "1") + "resign");
            ChessMatch light = table.Light, dark = table.Dark;
            table.Run(4);
            Assert.AreEqual(ChessEnd.GivenUp, light.Game.End);
            Assert.IsTrue(dark.Game.HasWon && !light.Game.HasWon);
            Assert.IsTrue(table.NewsOf(dark).HasFlag(ChessNews.Undone | ChessNews.Ended));
            Assert.AreEqual(1, dark.Game.Played.Count, "that move did not get there in time");
            Assert.AreEqual(light.Game.Board.Write(), dark.Game.Board.Write());
            Assert.IsTrue(light.CanPlayAgain);

            Table left = new Table(Seed + 1);
            Assert.AreNotEqual(table.Players[0] == light ? ChessSide.Light : ChessSide.Dark, left.Players[0].Game.Mine, "the number of the room says who begins");
            left.Play("d2d4", "d7d5");
            left.Server.Answer(left.Rooms[1].Leave());
            left.Run(5, 0);
            Assert.AreEqual(ChessEnd.Left, left.Players[0].Game.End);
            Assert.IsTrue(left.Players[0].Game.HasWon && !left.Players[0].CanPlayAgain);
            Assert.AreEqual(1, left.Players[0].MyWins);
        }

        [Test]
        public void WhatMakesNoSenseIsSkippedByBoth()
        {
            Table table = new Table();
            table.Server.Said.AddRange(new[] { "0e7e5", "1e2e5", "0accept", "1decline", "9e2e4", "0zzzz", "1e9e1", "0again", "1x", "0e2e4k" });
            table.Run(5);
            foreach (ChessMatch each in table.Players) Assert.IsTrue(each.Game.Played.Count == 0 && !each.Game.IsOver && !each.TheyOffer);
            table.Play("e2e4", "e7e5");
        }

        /// <summary>Two phones that move, offer, give up and ask again whenever they feel like it, with a connection that fails.</summary>
        [Test]
        public void WhateverHappensBothEndUpWithTheSame()
        {
            int games = 0, undone = 0;
            HashSet<ChessEnd> ends = new HashSet<ChessEnd>();
            for (int seed = 0; seed < 24; seed++)
            {
                Random random = new Random(seed);
                Table table = new Table(seed);
                table.LosesCall = () => random.Next(12) == 0;
                table.LosesAnswer = () => random.Next(12) == 0;
                for (int i = 0; i < 260; i++)
                {
                    ChessMatch player = table.Players[random.Next(2)];
                    int what = random.Next(100);
                    if (what < 8) player.OfferDraw();
                    else if (what < 14) player.AnswerDraw(random.Next(3) == 0);
                    else if (what < 15) player.Resign();
                    else if (player.Game.IsOver) player.AskAgain();
                    else if (player.Game.IsMyTurn) player.TryPlay(player.Game.Allowed[random.Next(player.Game.Allowed.Count)]);
                    table.Run(random.Next(8) * 0.1);
                    foreach (ChessMatch each in table.Players)
                    {
                        ChessNews news = table.NewsOf(each);
                        if (news.HasFlag(ChessNews.Undone)) undone++;
                        if (!news.HasFlag(ChessNews.Ended)) continue;
                        games++;
                        ends.Add(each.Game.End);
                    }
                }
                table.LosesCall = table.LosesAnswer = () => false;
                table.Run(20);
                ChessMatch a = table.Players[0], b = table.Players[1];
                Assert.AreEqual(a.Game.Board.Write(), b.Game.Board.Write(), "seed " + seed);
                Assert.AreEqual((a.Round, a.Game.End, a.Game.Winner, a.Game.Played.Count), (b.Round, b.Game.End, b.Game.Winner, b.Game.Played.Count), "seed " + seed);
                Assert.AreEqual((a.MyWins, a.TheirWins, a.IOffer, a.TheyOffer), (b.TheirWins, b.MyWins, b.TheyOffer, b.IOffer), "seed " + seed);
                Assert.IsTrue(a.IsSettled && b.IsSettled, "seed " + seed);
                Assert.IsTrue(a.Game.IsOver || a.Game.IsMyTurn != b.Game.IsMyTurn, "seed " + seed);
            }
            Assert.Greater(games, 60);
            Assert.Greater(undone, 0);
            Assert.IsTrue(ends.Contains(ChessEnd.GivenUp) && ends.Contains(ChessEnd.Agreed));
        }
    }
}
