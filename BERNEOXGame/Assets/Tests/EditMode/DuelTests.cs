using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Chess;
using Berneox.Memory;
using Berneox.Piano;
using NUnit.Framework;

namespace Berneox.Duels.Tests
{
    public sealed class DuelTests
    {
        private static Challenge Any(Random random)
        {
            int seed = random.Next(Challenge.MostSeed + 1), edition = random.Next(Challenge.MostEdition + 1), mark = random.Next(Challenge.MostMark + 1);
            switch (random.Next(Challenge.Games))
            {
                case 0: return Challenge.OfZombie(random.Next(60), seed, edition, mark);
                case 1: return Challenge.OfPiano(PianoSongs.All[random.Next(PianoSongs.All.Count)], random.Next(2) == 0 ? PianoMode.Normal : PianoMode.Calm, seed, edition, mark);
                case 2: return Challenge.OfMemory(1 + random.Next(120), random.Next(2) == 0, seed, edition, mark * 100);
                default: return Challenge.OfChess(seed, edition, mark);
            }
        }

        [Test]
        public void ACodeCarriesTheWholeChallenge()
        {
            Random random = new Random(1);
            for (int i = 0; i < 4000; i++)
            {
                Challenge sent = Any(random);
                string code = ChallengeCode.Write(sent);
                Assert.AreEqual(ChallengeCode.Length, code.Length);
                Assert.IsTrue(ChallengeCode.TryRead(code, out Challenge received), code);
                Assert.IsTrue(sent.Equals(received), code);
            }
            // The largest one still fits.
            Assert.IsTrue(ChallengeCode.TryRead(ChallengeCode.Write(new Challenge(DuelGame.Zombie, 255, 65535, 15, Challenge.MostMark)), out _));
        }

        [Test]
        public void EverySongFitsInACode()
        {
            Assert.Less(PianoSongs.All.Count * 2, Challenge.MostVariant);
            foreach (PianoSong song in PianoSongs.All)
            {
                Assert.IsTrue(ChallengeCode.TryRead(ChallengeCode.Write(Challenge.OfPiano(song, PianoMode.Calm, 7, 3, 900)), out Challenge duel));
                Assert.AreSame(song, duel.Song);
                Assert.AreEqual(PianoMode.Calm, duel.Mode);
            }
        }

        [Test]
        public void AWrongLetterIsNoticed()
        {
            Random random = new Random(2);
            int tried = 0, passed = 0;
            for (int i = 0; i < 300; i++)
            {
                string code = ChallengeCode.Write(Any(random));
                for (int at = 0; at < code.Length; at++)
                {
                    char[] wrong = code.ToCharArray();
                    do wrong[at] = ChallengeCode.Letters[random.Next(ChallengeCode.Letters.Length)]; while (wrong[at] == code[at]);
                    tried++;
                    if (ChallengeCode.TryRead(new string(wrong), out _)) passed++;
                    if (at == 0 || code[at] == code[at - 1]) continue;
                    // Two letters in the other order.
                    char[] swapped = code.ToCharArray();
                    (swapped[at], swapped[at - 1]) = (swapped[at - 1], swapped[at]);
                    tried++;
                    if (ChallengeCode.TryRead(new string(swapped), out _)) passed++;
                }
            }
            Assert.Less(passed, tried * 0.006f, passed + " of " + tried);
        }

        [Test]
        public void NothingThatIsTypedBreaksIt()
        {
            Random random = new Random(3);
            foreach (string typed in new[] { null, "", "   ", "K7RM", "aeiou", "ÑÑÑÑÑÑÑÑÑÑÑÑ", new string('Z', 12), new string('2', 12), new string('Z', 5000), "\0\0", "💀💀💀" })
            {
                Assert.IsFalse(ChallengeCode.TryRead(typed, out _));
                Assert.LessOrEqual(ChallengeCode.Clean(typed).Length, ChallengeCode.Length);
                Assert.AreNotEqual(CodeKind.Challenge, ChallengeCode.Find(typed, out _));
            }
            for (int i = 0; i < 3000; i++)
            {
                string noise = new string(Enumerable.Range(0, random.Next(40)).Select(_ => (char)random.Next(32, 400)).ToArray());
                ChallengeCode.Find(noise, out string code);
                Assert.That(code.Length, Is.EqualTo(0).Or.EqualTo(ChallengeCode.RoomLength).Or.EqualTo(ChallengeCode.Length));
            }
            for (int i = 0; i < 20000; i++)
            {
                string made = new string(Enumerable.Range(0, 12).Select(_ => ChallengeCode.Letters[random.Next(28)]).ToArray());
                if (ChallengeCode.TryRead(made, out Challenge duel)) Assert.IsTrue(duel.IsSane && DuelWords.What(duel).Length > 0 && DuelWords.Goal(duel).Length > 0);
            }
        }

        [Test]
        public void TheCodeIsFoundInTheWholeMessage()
        {
            Random random = new Random(4);
            for (int i = 0; i < 400; i++)
            {
                Challenge duel = Any(random);
                string code = ChallengeCode.Write(duel), sent = DuelWords.Invite(duel);
                foreach (string message in new[] { sent, sent.ToLowerInvariant(), "Mira:\n" + sent + "\nEnviado desde mi teléfono", ChallengeCode.Show(code), ChallengeCode.Show(code).Replace('-', ' '), code })
                {
                    Assert.AreEqual(CodeKind.Challenge, ChallengeCode.Find(message, out string found), message);
                    Assert.AreEqual(code, found);
                }
            }
            string room = DuelWords.InviteToRoom("K7RM3X", Challenge.OfChess(1, 1));
            Assert.AreEqual(CodeKind.Room, ChallengeCode.Find(room, out string seat));
            Assert.AreEqual("K7RM3X", seat);
            Assert.AreEqual(CodeKind.Room, ChallengeCode.Find("k7rm3x", out _));
            Assert.AreEqual(CodeKind.None, ChallengeCode.Find("Te veo a las 235689 en casa", out _));
        }

        [Test]
        public void WithTheSameCodeBothPlayTheSame()
        {
            List<MateProblem> bank = Enumerable.Range(0, 300).Select(i => new MateProblem("mate " + i, 1 + i % 3)).ToList();
            HashSet<string> different = new HashSet<string>();
            for (int seed = 0; seed < 60; seed++)
            {
                string[] Hand() => MateRun.Pick(bank, seed).Select(p => p.Position).ToArray();
                CollectionAssert.AreEqual(Hand(), Hand());
                different.Add(string.Join(",", Hand()));
                MemoryGame one = new MemoryGame(9, true, seed), other = new MemoryGame(9, true, seed);
                CollectionAssert.AreEqual(Enumerable.Range(0, one.Size.Cards).Select(one.DrawingOf), Enumerable.Range(0, one.Size.Cards).Select(other.DrawingOf));
                CollectionAssert.AreEqual(new PianoGame(PianoSongs.All[0], PianoMode.Normal, seed).Falling.Select(k => k.Lane), new PianoGame(PianoSongs.All[0], PianoMode.Normal, seed).Falling.Select(k => k.Lane));
            }
            Assert.AreEqual(60, different.Count);
        }

        [Test]
        public void OtherContentsAreNoticed()
        {
            string[] bank = Enumerable.Range(0, 300).Select(i => "mate_" + i).ToArray();
            int mine = Challenge.EditionOf(bank), equal = 0;
            Assert.AreEqual(mine, Challenge.EditionOf(bank.ToArray()));
            for (int i = 0; i < bank.Length; i++) if (Challenge.EditionOf(bank.Where((_, at) => at != i)) == mine) equal++;
            // One of each sixteen looks the same by chance.
            Assert.Less(equal, 40);
        }

        [Test]
        public void TheBestOneWins()
        {
            Assert.AreEqual(DuelVerdict.Won, DuelWords.Judge(DuelGame.Chess, 1240, 980));
            Assert.AreEqual(DuelVerdict.Lost, DuelWords.Judge(DuelGame.Piano, 10, 20));
            Assert.AreEqual(DuelVerdict.Tied, DuelWords.Judge(DuelGame.Zombie, 7, 7));
            Assert.AreEqual(DuelVerdict.Won, DuelWords.Judge(DuelGame.Memory, 483, 512));
            Assert.AreEqual(DuelVerdict.Lost, DuelWords.Judge(DuelGame.Memory, Challenge.Unfinished, 5120));
            Assert.AreEqual(DuelVerdict.Tied, DuelWords.Judge(DuelGame.Memory, Challenge.Unfinished, Challenge.Unfinished));
            Assert.AreEqual("0:48,3", DuelWords.Mark(DuelGame.Memory, 483));
            Assert.AreEqual("Fuiste 2,9 s más rápido.", DuelWords.Detail(DuelGame.Memory, 483, 512));
            Assert.AreEqual("Te faltó 1 punto.", DuelWords.Detail(DuelGame.Chess, 99, 100));
        }

        [Test]
        public void ACodeOfAGameThatIsNotHereIsNotUnderstood()
        {
            // The last number that fits in a code is larger than the last game there is.
            for (int game = Challenge.Games; game < 8; game++)
                Assert.IsFalse(ChallengeCode.TryRead(ChallengeCode.Write(new Challenge((DuelGame)game, 0, 5, 1, 100)), out _));
            Challenge whole = Challenge.OfChessGame(5, 1);
            Assert.IsTrue(whole.IsSane && whole.IsMatch && !whole.IsSameGame(Challenge.OfChess(5, 1)));
            Assert.IsFalse(ChallengeCode.TryRead(ChallengeCode.Write(whole), out _), "a whole game is only played at the same time");
        }

        [Test]
        public void ARepeatedChallengeDoesNotCount()
        {
            DuelLog log = new DuelLog();
            Challenge duel = Challenge.OfChess(77, 3, 500);
            Assert.IsTrue(log.Begin(duel));
            Assert.IsFalse(log.Begin(duel.With(900)));
            Assert.IsTrue(log.Begin(Challenge.OfChess(78, 3)));
            for (int i = 0; i < 100; i++) log.Begin(Challenge.OfChess(1000 + i, 3));
            Assert.LessOrEqual(log.played.Count, 60);
            log.played = null;
            log.Check();
            Assert.IsEmpty(log.played);
        }
    }

    /// <summary>Two phones and a server that can be cut at any moment, all of them without a network.</summary>
    public sealed class DuelRoomTests
    {
        /// <summary>The same as the rooms of server/supabase, for two phones.</summary>
        internal sealed class Server
        {
            public double Now;
            public Challenge Game;
            public readonly List<string> Said = new List<string>();
            private readonly HashSet<string> left = new HashSet<string>();
            private readonly List<DuelCall> seats = new List<DuelCall>();
            private readonly Dictionary<string, double> heard = new Dictionary<string, double>();
            private double starts = -1.0;

            public DuelAnswer Answer(DuelCall call)
            {
                int at = seats.FindIndex(s => s.key == call.key);
                if (call.action == "open") Game = new Challenge((DuelGame)call.game, call.variant, call.seed, call.edition);
                if (call.action == "join" && at < 0 && call.editions[(int)Game.Game] != Game.Edition) return new DuelAnswer { error = "version" };
                if ((call.action == "open" || call.action == "join") && at < 0)
                {
                    if (seats.Count == 2) return new DuelAnswer { error = "full" };
                    at = seats.Count;
                    seats.Add(call);
                }
                if (at < 0) return new DuelAnswer { error = "room" };
                if (call.action == "tell")
                {
                    seats[at] = call;
                    if (call.say.Length > 0 && call.heard == Said.Count) Said.Add(at + call.say);
                }
                if (call.action == "leave") left.Add(call.key);
                else heard[call.key] = Now;
                if (starts < 0.0 && seats.Count == 2 && seats.All(s => s.ready)) starts = Now + 4.0;
                DuelCall other = seats.Count == 2 ? seats[1 - at] : null;
                return new DuelAnswer
                {
                    room = "K7RM3X", game = (int)Game.Game, variant = Game.Variant, seed = Game.Seed, edition = Game.Edition, startsIn = starts < 0.0 ? -1 : (int)(Math.Max(0.0, starts - Now) * 1000), joined = other != null,
                    step = other?.step ?? 0, mark = other?.mark ?? 0, done = other?.done ?? false, gone = other != null && !other.done && (left.Contains(other.key) || Now - heard[other.key] > 30.0),
                    left = other != null && !other.done && left.Contains(other.key), from = call.heard, said = Said.Skip(call.heard).ToArray()
                };
            }
        }

        private static readonly int[] Editions = { 0, 0, 0, 4, 0 };
        private static DuelRoom Host() => DuelRoom.Open(Challenge.OfChess(900, 4), new string('a', 32));
        private static DuelRoom Guest(int edition = 4) => DuelRoom.Join("K7RM3X", new string('b', 32), new[] { 0, 0, 0, edition, 0 });

        /// <summary>Time goes by for all of them, a tenth of a second at a time.</summary>
        private static void Run(Server server, double seconds, Func<bool> isCut, params DuelRoom[] rooms)
        {
            for (int i = 0; i < seconds * 10; i++)
            {
                server.Now += 0.1;
                foreach (DuelRoom room in rooms)
                {
                    room.Tick(0.1);
                    DuelCall call = room.Next();
                    if (call == null) continue;
                    if (isCut != null && isCut()) room.Miss();
                    else room.Hear(server.Answer(call));
                }
            }
        }

        [Test]
        public void TwoPhonesMeetCountDownPlayAndCompare()
        {
            Server server = new Server();
            DuelRoom host = Host(), guest = Guest();
            Run(server, 3, null, host);
            Assert.AreEqual(DuelPhase.Waiting, host.Phase);
            Assert.AreEqual("K7RM3X", host.Code);
            Run(server, 6, null, host, guest);
            Assert.AreEqual(DuelPhase.Meeting, host.Phase);
            Assert.AreEqual(DuelPhase.Meeting, guest.Phase);
            Assert.IsTrue(guest.Game.IsSameGame(host.Game));
            host.GetReady();
            Run(server, 3, null, host, guest);
            Assert.AreEqual(DuelPhase.Meeting, host.Phase, "nobody starts alone");
            guest.GetReady();
            Run(server, 1.5, null, host, guest);
            Assert.AreEqual(DuelPhase.Counting, guest.Phase);
            Assert.AreEqual(host.StartsIn, guest.StartsIn, 0.25);
            Run(server, 4, null, host, guest);
            Assert.AreEqual(DuelPhase.Playing, host.Phase);
            host.Tell(3, 400);
            guest.Tell(4, 610);
            Run(server, 7, null, host, guest);
            Assert.AreEqual(610, host.TheirMark);
            Assert.AreEqual(4, host.TheirStep);
            host.Finish(1240);
            Run(server, 5, null, host, guest);
            Assert.AreEqual(DuelPhase.Playing, host.Phase, "it waits for the other one");
            Assert.IsTrue(guest.TheyAreDone);
            guest.Finish(980);
            Run(server, 5, null, host, guest);
            Assert.AreEqual(DuelPhase.Over, host.Phase);
            Assert.AreEqual(DuelPhase.Over, guest.Phase);
            Assert.AreEqual(980, host.TheirMark);
            Assert.AreEqual(1240, guest.TheirMark);
            Assert.IsNull(host.Next());
        }

        [Test]
        public void ACutConnectionDoesNotStopTheGame()
        {
            Server server = new Server();
            DuelRoom host = Host(), guest = Guest();
            Random random = new Random(5);
            Run(server, 8, () => random.Next(3) == 0, host, guest);
            host.GetReady();
            guest.GetReady();
            Run(server, 20, () => random.Next(3) == 0, host, guest);
            Assert.AreEqual(DuelPhase.Playing, host.Phase);
            // A minute in a tunnel.
            Run(server, 60, () => true, host);
            Assert.AreEqual(DuelPhase.Playing, host.Phase);
            Assert.IsTrue(host.IsShaky);
            host.Tell(6, 700);
            Run(server, 12, null, host, guest);
            Assert.IsFalse(host.IsShaky);
            Assert.AreEqual(700, guest.TheirMark);
            host.Finish(900);
            Run(server, 60, () => true, host);
            Assert.AreEqual(DuelPhase.Lost, host.Phase);
            StringAssert.Contains("conexión", host.Problem);
        }

        [Test]
        public void NobodyWaitsForWhoeverHasLeft()
        {
            Server server = new Server();
            DuelRoom host = Host(), guest = Guest();
            Run(server, 6, null, host, guest);
            host.GetReady();
            guest.GetReady();
            Run(server, 8, null, host, guest);
            guest.Tell(5, 500);
            Run(server, 4, null, host, guest);
            Run(server, 40, null, host);
            Assert.IsTrue(host.TheyAreGone);
            Assert.AreEqual(DuelPhase.Playing, host.Phase, "the game goes on alone");
            host.Finish(800);
            Run(server, 4, null, host);
            Assert.AreEqual(DuelPhase.Over, host.Phase);
            Assert.AreEqual(500, host.TheirMark);
        }

        [Test]
        public void WhatWillNotChangeIsNotAskedAgain()
        {
            Server server = new Server();
            DuelRoom host = Host(), other = Guest(5), third = DuelRoom.Join("K7RM3X", new string('c', 32), Editions), guest = Guest();
            Run(server, 2, null, host, other);
            Assert.AreEqual(DuelPhase.Lost, other.Phase);
            StringAssert.Contains("versiones", other.Problem);
            Assert.IsNull(other.Next());
            Run(server, 3, null, guest, third);
            Assert.AreEqual(DuelPhase.Lost, third.Phase);
            StringAssert.Contains("dos personas", third.Problem);
            Assert.AreEqual(DuelPhase.Meeting, guest.Phase);
            guest.Hear(new DuelAnswer { room = "K7RM3X", game = 9 });
            Assert.AreEqual(DuelPhase.Lost, guest.Phase, "an answer that makes no sense");
            DuelRoom alone = Host();
            Run(new Server(), 40, () => true, alone);
            Assert.AreEqual(DuelPhase.Lost, alone.Phase);
        }

        [Test]
        public void WhoeverIsSendingTheCodeIsWaitedFor()
        {
            Server server = new Server();
            DuelRoom host = Host(), guest = Guest();
            Run(server, 3, null, host);
            // The host goes to another app: this one sleeps, and the call that it had made is lost.
            host.GetReady();
            guest.GetReady();
            Run(server, 90, null, guest);
            Assert.AreEqual(DuelPhase.Meeting, guest.Phase);
            Assert.IsTrue(guest.TheyAreGone && !guest.TheyLeft);
            host.Tick(90);
            host.Miss();
            Assert.AreEqual(DuelPhase.Waiting, host.Phase, "a phone that slept has not lost the connection");
            Run(server, 9, null, host, guest);
            Assert.AreEqual(DuelPhase.Playing, host.Phase);
            Assert.AreEqual(DuelPhase.Playing, guest.Phase);
            Server other = new Server();
            DuelRoom leaver = Host(), left = Guest();
            Run(other, 3, null, leaver, left);
            other.Answer(leaver.Leave());
            Run(other, 3, null, left);
            Assert.AreEqual(DuelPhase.Lost, left.Phase);
            StringAssert.Contains("se ha ido", left.Problem);
        }

        [Test]
        public void LeavingIsSaidOnce()
        {
            Server server = new Server();
            DuelRoom host = Host();
            Assert.IsNull(Host().Leave(), "there is no room yet");
            Run(server, 3, null, host);
            Assert.AreEqual("leave", host.Leave().action);
            Assert.IsNull(host.Leave());
            Assert.IsNull(host.Next());
        }
    }
}
