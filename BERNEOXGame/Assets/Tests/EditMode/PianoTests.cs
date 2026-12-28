using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Berneox.Piano.Tests
{
    public sealed class PianoTests
    {
        private const double Frame = 1.0 / 60.0;

        private static PianoGame Start(PianoMode mode = PianoMode.Normal, int seed = 1, string song = "alegria") => new PianoGame(PianoSongs.Find(song), mode, seed);

        /// <summary>Touches every key when it gets to the line, until the piece has been played that many times.</summary>
        private static void Play(PianoGame game, int rounds, double late = 0)
        {
            for (int guard = 0; game.Rounds < rounds && game.Phase != PianoPhase.Finished; guard++)
            {
                Assert.That(guard, Is.LessThan(200000));
                PlayFrame(game, late);
            }
        }

        private static void PlayFrame(PianoGame game, double late = 0)
        {
            for (FallingKey key; (key = game.Next()) != null && (game.Phase == PianoPhase.Waiting || game.Place >= key.Start + late * game.Speed);) game.Touch(key.Lane, 0);
            game.Tick(Frame);
        }

        private static int EmptyLane(PianoGame game) => Enumerable.Range(0, PianoGame.Lanes).First(lane => !game.Falling.Any(k => k.Lane == lane && k.Start < game.Place + 1.5 && k.End > game.Place - 1));

        // ---- The repertoire

        [Test]
        public void EveryBarOfEverySongAddsUp()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                int bars = song.BarStarts.Count - 1;
                Assert.That(song.BarsWithChords, Is.EqualTo(bars), song.Id + ": every bar has its chord or its silence");
                for (int bar = 0; bar < bars; bar++)
                {
                    double length = song.BarStarts[bar + 1] - song.BarStarts[bar];
                    // A song that starts before the beat leaves that room at the end, so that it comes round in time.
                    double whole = bar == 0 && song.Pickup > 0 ? song.Pickup : bar == bars - 1 && song.Pickup > 0 ? song.Bar - song.Pickup : song.Bar;
                    Assert.That(length, Is.EqualTo(whole).Within(0.001), song.Id + ": bar " + bar);
                }
                for (int i = 1; i < song.Melody.Count; i++)
                    Assert.That(song.Melody[i].Start, Is.GreaterThanOrEqualTo(song.Melody[i - 1].Start + song.Melody[i - 1].Length - 0.001), song.Id + ": two keys at once");
            }
        }

        [Test]
        public void KeysAreNeverCloserThanAFingerCanFollow()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                Assert.That(song.Melody.All(s => s.Length >= 1), song.Id);
                Assert.That(song.Melody.Count, Is.InRange(36, 100), song.Id);
                double seconds = song.Length / song.Tempo;
                Assert.That(seconds, Is.InRange(16, 43), song.Id + " lasts " + seconds + ", and a star should not take longer");
                // Everybody can begin, and nobody is asked for more than ten keys a second before the second lap of the road.
                Assert.That(song.Tempo * PianoGame.Pace(PianoMode.Normal, song.Tempo, 0), Is.LessThan(2.6), song.Id);
                Assert.That(song.Tempo * PianoGame.Pace(PianoMode.Normal, song.Tempo, PianoRoute.Places), Is.InRange(3.5, 6.6), song.Id);
            }
        }

        [Test]
        public void ThePianoHasEveryNote()
        {
            // The recorded strings go from 36 to 87, and one more on each side sounds the same.
            foreach (PianoSong song in PianoSongs.All)
            {
                Assert.That(song.Melody.SelectMany(s => s.Notes).All(n => n.Pitch >= 48 && n.Pitch <= 88), song.Id + ": melody");
                Assert.That(song.Backing.All(n => n.Pitch >= 35 && n.Pitch <= 72), song.Id + ": left hand");
            }
        }

        [Test]
        public void TheLeftHandAgreesWithTheMelody()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                Assert.That(song.Backing.Count, Is.GreaterThan(20), song.Id);
                Assert.That(song.Backing.All(n => n.At >= 0 && n.At < song.Length), song.Id);
                int clashes = 0, strong = 0;
                foreach (PianoStep step in song.Melody.Where(s => Math.Abs((s.Start - song.Pickup) % (song.Bar / 2.0)) < 0.001))
                {
                    int[] low = song.Backing.Where(n => n.At >= step.Start - 0.001 && n.At < step.Start + 2).Select(n => n.Pitch % 12).ToArray();
                    if (low.Length == 0) continue;
                    strong++;
                    int note = step.Notes[0].Pitch % 12;
                    if (low.Any(p => (note - p + 12) % 12 == 1 || (note - p + 12) % 12 == 6)) clashes++;
                }
                Assert.That(clashes, Is.LessThanOrEqualTo(strong / 5), song.Id + ": " + clashes + " of " + strong + " strong beats clash");
            }
        }

        [Test]
        public void ThereAreAlwaysEnoughStarsToOpenTheNextSong()
        {
            Assert.That(PianoSongs.All.Select(s => s.Id).Distinct().Count(), Is.EqualTo(PianoSongs.All.Count));
            foreach (PianoSong song in PianoSongs.All)
                Assert.That(song.StarsToOpen, Is.LessThanOrEqualTo(PianoSongs.All.Count(s => s.StarsToOpen < song.StarsToOpen) * PianoGame.StarRounds), song.Id);
            foreach (PianoAlbum album in PianoSongs.Albums)
            {
                Assert.That(PianoSongs.Of(album).Select(s => s.StarsToOpen), Is.Ordered, album.ToString());
                Assert.That(PianoSongs.Of(album).First().StarsToOpen, Is.Zero, "every album has something to play on the first day: " + album);
            }
        }

        [Test]
        public void NobodyCanClaimAnySong()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                Assert.That(song.Author, Is.Not.Empty, song.Id);
                if (song.AuthorDied == 0) Assert.That(song.Author, Does.StartWith("Tradicional"), song.Id);
                else Assert.That(song.AuthorDied, Is.InRange(1500, PianoSongs.LastYear), song.Id);
            }
        }

        [Test]
        public void SongsThatWereOpenStayOpen()
        {
            // What each one asked for when there were only twelve.
            var before = new Dictionary<string, int>
            {
                ["alegria"] = 0, ["elisa"] = 0, ["cascabeles"] = 0, ["minueto"] = 2, ["greensleeves"] = 4, ["gruta"] = 6,
                ["cisnes"] = 9, ["preludio"] = 12, ["primavera"] = 15, ["cancan"] = 18, ["canon"] = 21, ["turca"] = 24
            };
            foreach (var song in before) Assert.That(PianoSongs.Find(song.Key).StarsToOpen, Is.LessThanOrEqualTo(song.Value), song.Key);
        }

        [Test]
        public void NotesAreReadAsTheyAreWritten()
        {
            Assert.That(PianoSong.PitchOf("C4"), Is.EqualTo(60));
            Assert.That(PianoSong.PitchOf("A4"), Is.EqualTo(69));
            Assert.That(PianoSong.PitchOf("F#5"), Is.EqualTo(78));
            Assert.That(PianoSong.Chord("Am"), Is.EqualTo(new[] { 45, 48, 52 }));
            Assert.That(PianoSong.Chord("F#m")[2] - PianoSong.Chord("F#m")[0], Is.EqualTo(7));
            var song = new PianoSong(PianoAlbum.Start, "x", "", "", 0, 0, 2, 4, PianoHand.Hold, "C5*3,D5:2 -:1 E5", "C");
            Assert.That(song.Melody.Count, Is.EqualTo(2));
            Assert.That(song.Melody[0].Notes[1].At, Is.EqualTo(1.5));
            Assert.That(song.Melody[1].Start, Is.EqualTo(3));
        }

        // ---- The game

        [Test]
        public void TheMusicWaitsForTheFirstTouch()
        {
            PianoGame game = Start();
            game.Tick(5);
            Assert.That(game.Place, Is.Zero);
            Assert.That(game.Touch(EmptyLane(game), 0), Is.EqualTo(PianoTouch.Ignored), "nothing can go wrong before it starts");
            Assert.That(game.Touch(game.Next().Lane, 0), Is.EqualTo(PianoTouch.Perfect));
            double speed = game.Speed;
            game.Tick(1);
            Assert.That(game.Place, Is.EqualTo(speed).Within(0.001));
        }

        [Test]
        public void WhoeverFollowsTheMusicPlaysOnAndOnAndFaster()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                PianoGame game = new PianoGame(song, PianoMode.Normal, 7);
                double slow = game.Speed;
                int ended = 0;
                game.RoundEnded += round => Assert.That(round, Is.EqualTo(++ended));
                Play(game, 5);
                Assert.That(game.Rounds, Is.EqualTo(5), song.Id);
                Assert.That(ended, Is.EqualTo(5));
                Assert.That(game.Speed, Is.GreaterThan(slow * 1.5));
                Assert.That(game.Perfects, Is.EqualTo(game.Keys), song.Id);
                Assert.That(game.Result.Stars, Is.EqualTo(5));
            }
        }

        [TestCase(PianoMode.Normal, 0.6, 0.27)]
        [TestCase(PianoMode.Calm, 0.5, 0.09)]
        public void ItBeginsSlowlyAndNeverStopsGettingFasterNorJumps(PianoMode mode, double first, double keys)
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                double tempo = song.Tempo;
                Assert.That(PianoGame.Pace(mode, tempo, 0), Is.EqualTo(first).Within(0.0001));
                for (double distance = 0.05; distance < 80; distance += 0.05)
                {
                    double more = tempo * (PianoGame.Pace(mode, tempo, distance) - PianoGame.Pace(mode, tempo, distance - 0.05));
                    // The same is added in the first landscape and in the last one: there is no point where it stops growing.
                    Assert.That(more, Is.GreaterThan(keys * 0.05).And.LessThan(0.05 * (keys + 0.21)), song.Id + " at " + distance);
                }
            }
        }

        [Test]
        public void SoonerOrLaterTheRoadIsTooFastForAnyHand()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                double fast = song.Tempo * PianoGame.Pace(PianoMode.Normal, song.Tempo, PianoRoute.Places * 3);
                Assert.That(fast, Is.GreaterThan(9.5), song.Id + ": three laps");
                Assert.That(song.Tempo * PianoGame.Pace(PianoMode.Calm, song.Tempo, PianoRoute.Places), Is.LessThan(3.4), song.Id + ": a whole lap can be walked calmly");
            }
        }

        [Test]
        public void TheSpeedComesFromHowFarTheRoadHasGone()
        {
            PianoGame game = Start();
            Play(game, 4);
            Assert.That(game.Speed, Is.EqualTo(game.Song.Tempo * PianoGame.Pace(PianoMode.Normal, game.Song.Tempo, game.Route.DistanceAt(game.Place))).Within(0.0001));
            Assert.That(game.Result.metres, Is.EqualTo((int)(game.Place * PianoLens.KeyMetres)));
            // Going on after the end neither forgives the speed nor adds to it.
            while (game.Phase != PianoPhase.Finished) game.Tick(Frame);
            double speed = game.Speed;
            game.GoOn();
            Assert.That(game.Speed, Is.EqualTo(speed).Within(0.05));
        }

        [Test]
        public void EveryKeyOfTheFirstTimeRoundIsALittleFaster()
        {
            PianoGame game = Start();
            double speed = game.Speed;
            for (int keys = 1; keys < game.Song.Melody.Count; keys++)
            {
                while (game.Keys < keys) PlayFrame(game);
                Assert.That(game.Speed, Is.GreaterThan(speed));
                speed = game.Speed;
            }
        }

        [Test]
        public void EveryNoteOfTheMelodyAndOfTheLeftHandSoundsOnce()
        {
            PianoGame game = Start(PianoMode.Calm, 3, "canon");
            int melody = 0, left = 0;
            game.Played += (pitch, own) => { if (own) melody++; else left++; };
            Play(game, 1);
            for (double end = game.Song.Length + 0.05; game.Place < end;) PlayFrame(game);
            int written = game.Song.Melody.Sum(s => s.Notes.Length);
            Assert.That(melody, Is.EqualTo(written + 1), "and the first note of the second time round");
            Assert.That(left, Is.EqualTo(game.Song.Backing.Count + game.Song.Backing.Count(n => n.At == 0)));
        }

        [Test]
        public void TwoKeysInARowNeverShareALane()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                PianoGame game = Start(PianoMode.Normal, seed, "elisa");
                var seen = new List<FallingKey>();
                game.Touched += seen.Add;
                Play(game, 3);
                for (int i = 1; i < seen.Count; i++) Assert.That(seen[i].Lane, Is.Not.EqualTo(seen[i - 1].Lane));
                Assert.That(seen.Select(k => k.Lane).Distinct().Count(), Is.EqualTo(PianoGame.Lanes));
            }
        }

        [Test]
        public void PairsOnlyComeFromTheSecondTimeRoundAndNeedBothFingers()
        {
            PianoGame game = Start(PianoMode.Normal, 5, "cisnes");
            Play(game, 3);
            FallingKey first = null, second = null;
            for (int guard = 0; second == null && guard < 100000; guard++)
            {
                first = game.Next();
                second = game.Falling.FirstOrDefault(k => k != first && Math.Abs(k.Start - first.Start) < 0.001);
                if (second == null) { if (game.Place >= first.Start) game.Touch(first.Lane, 0); game.Tick(Frame); }
            }
            Assert.That(second, Is.Not.Null);
            Assert.That(second.Lane, Is.Not.EqualTo(first.Lane));
            while (game.Place < first.Start) game.Tick(Frame);
            game.Touch(second.Lane, 0);
            Assert.That(game.Next(), Is.SameAs(first), "the other one is still to be touched");
            game.Touch(first.Lane, 0);
            Assert.That(game.Next().Start, Is.GreaterThan(first.Start));

            foreach (PianoMode mode in new[] { PianoMode.Normal, PianoMode.Calm })
            {
                PianoGame early = Start(mode, 5, "cisnes");
                Assert.That(early.Falling.GroupBy(k => k.Start).All(g => g.Count() == 1));
            }
        }

        [Test]
        public void AnEmptyPlaceEndsThePieceButABounceDoesNot()
        {
            PianoGame game = Start();
            FallingKey key = game.Next();
            game.Touch(key.Lane, 0);
            game.Tick(Frame);
            Assert.That(game.Touch(key.Lane, 0.1), Is.EqualTo(PianoTouch.Ignored), "the finger bounced");
            FallingKey later = game.Falling.First(k => !k.IsTouched && k != game.Next() && k.Lane != game.Next().Lane);
            Assert.That(game.Touch(later.Lane, later.Start - game.Place + 0.5), Is.EqualTo(PianoTouch.Ignored), "it went ahead of itself");
            int slips = 0;
            game.Slipped += (missed, lane) => { slips++; Assert.That(missed, Is.Null); };
            Assert.That(game.Touch(EmptyLane(game), 0), Is.EqualTo(PianoTouch.Wrong));
            Assert.That(game.Phase, Is.EqualTo(PianoPhase.Finished));
            Assert.That(slips, Is.EqualTo(1));
            Assert.That(game.Touch(game.Next().Lane, 0), Is.EqualTo(PianoTouch.Ignored));
        }

        [Test]
        public void AKeyThatGetsAwayEndsThePiece()
        {
            PianoGame game = Start();
            game.Touch(game.Next().Lane, 0);
            FallingKey next = game.Next();
            for (int i = 0; i < 600; i++) game.Tick(Frame);
            Assert.That(game.Phase, Is.EqualTo(PianoPhase.Finished));
            Assert.That(next.IsMissed, Is.True);
            Assert.That(game.Place, Is.EqualTo(next.Start + PianoGame.LastChance).Within(0.1));
        }

        [Test]
        public void InTheCalmPaceASlipCostsALifeAndTheMusicWaits()
        {
            PianoGame game = Start(PianoMode.Calm);
            Assert.That(game.Speed, Is.LessThan(Start().Speed));
            for (int life = 2; life >= 0; life--)
            {
                game.Touch(game.Next().Lane, 0);
                FallingKey due = game.Next();
                game.Tick(Frame);
                game.Touch(EmptyLane(game), 0);
                Assert.That(game.Lives, Is.EqualTo(life));
                if (life == 0) break;
                Assert.That(game.Phase, Is.EqualTo(PianoPhase.Waiting));
                Assert.That(game.Place, Is.EqualTo(due.Start), "the key that was due is on the line");
                Assert.That(game.Next(), Is.SameAs(due));
            }
            Assert.That(game.Phase, Is.EqualTo(PianoPhase.Finished));
        }

        [Test]
        public void APauseStopsTheMusicUntilTheNextTouch()
        {
            PianoGame game = Start();
            for (int i = 0; i < 300; i++) PlayFrame(game);
            int left = 0;
            game.Suspend();
            double place = game.Place;
            game.Played += (pitch, own) => { if (!own) left++; };
            for (int i = 0; i < 300; i++) game.Tick(Frame);
            Assert.That(game.Place, Is.EqualTo(place));
            Assert.That(left, Is.Zero);
            Assert.That(game.Lives, Is.EqualTo(1));
            Play(game, 1);
            Assert.That(game.Rounds, Is.EqualTo(1));
        }

        [Test]
        public void TouchingOnTheLineIsWorthMore()
        {
            PianoGame exact = Start(), late = Start();
            Play(exact, 1);
            Play(late, 1, 0.2);
            Assert.That(late.Phase, Is.Not.EqualTo(PianoPhase.Finished));
            Assert.That(exact.Score, Is.GreaterThan(late.Score * 3 / 2));
            Assert.That(late.BestStreak, Is.LessThanOrEqualTo(1));
            Assert.That(exact.Result.Precision, Is.EqualTo(100));
        }

        [Test]
        public void HoldingALongKeyGivesPointsAndLettingGoStopsThem()
        {
            PianoGame game = Start(PianoMode.Normal, 2, "cancan");
            FallingKey first = game.Next();
            Assert.That(first.IsLong, Is.True);
            int held = 0;
            game.Held += key => held++;
            game.Touch(first.Lane, 0);
            int before = game.Score;
            while (game.Place < 3.8) game.Tick(Frame);
            Assert.That(held, Is.EqualTo(1));
            Assert.That(game.Score - before, Is.EqualTo(4 * PianoGame.HoldPoints));

            PianoGame let = Start(PianoMode.Normal, 2, "cancan");
            let.Touch(let.Next().Lane, 0);
            before = let.Score;
            while (let.Place < 2) let.Tick(Frame);
            let.Lift(0); let.Lift(1); let.Lift(2); let.Lift(3);
            Assert.That(let.Score - before, Is.EqualTo(2 * PianoGame.HoldPoints).Within(2));
        }

        // ---- The fever

        private static void PlayUntil(PianoGame game, Func<bool> until, double late = 0)
        {
            for (int guard = 0; !until(); guard++)
            {
                Assert.That(guard < 200000 && game.Phase != PianoPhase.Finished, "it never came");
                PlayFrame(game, late);
            }
        }

        [Test]
        public void TheLineFillsWithEveryKeyAndMoreWithThoseOnTheLine()
        {
            PianoGame exact = Start(), late = Start();
            PlayUntil(exact, () => exact.Keys == 3);
            PlayUntil(late, () => late.Keys == 1);
            late.Tick(0.2);
            PlayUntil(late, () => late.Keys == 3, 0.2);
            Assert.That(exact.Fever.Charge, Is.EqualTo(3 * PianoFever.PerPerfect).Within(0.001));
            Assert.That(late.Fever.Charge, Is.EqualTo(PianoFever.PerPerfect + 2 * PianoFever.PerKey).Within(0.001), "the first one is always on the line");
            Assert.That(exact.Fever.Level(exact.Place), Is.EqualTo(3 * PianoFever.PerPerfect / PianoFever.First).Within(0.001));
        }

        [Test]
        public void ALongKeyHeldToItsEndFillsTheLineAsWell()
        {
            PianoGame held = Start(PianoMode.Normal, 2, "cancan"), let = Start(PianoMode.Normal, 2, "cancan");
            held.Touch(held.Next().Lane, 0);
            let.Touch(let.Next().Lane, 0);
            for (int lane = 0; lane < PianoGame.Lanes; lane++) let.Lift(lane);
            while (held.Place < 3.8) { held.Tick(Frame); let.Tick(Frame); }
            Assert.That(held.Fever.Charge - let.Fever.Charge, Is.EqualTo(PianoFever.PerHold).Within(0.001));
        }

        [Test]
        public void WithTheLineFullTheNextStrongBeatBringsTheFever()
        {
            foreach (PianoSong song in PianoSongs.All)
                for (int seed = 0; seed < 4; seed++)
                {
                    PianoGame game = new PianoGame(song, PianoMode.Normal, seed);
                    FallingKey begun = null;
                    game.FeverStarted += key => begun = key;
                    PlayUntil(game, () => game.Fever.IsFull);
                    FallingKey spark = game.Falling.Single(k => k.IsSpark);
                    Assert.That(spark.IsTouched || spark.IsGolden, Is.False, song.Id);
                    Assert.That(spark.Start - game.Place, Is.GreaterThan(1.5), song.Id + ": it is seen in time");
                    PlayUntil(game, () => game.Fever.IsOn);
                    Assert.That(begun, Is.SameAs(spark), song.Id + ": it begins with that key and no other");
                    Assert.That(begun.IsHot, Is.True, "and it already counts twice");
                    Assert.That(game.Fever.Count, Is.EqualTo(1));
                    Assert.That(game.Fever.Charge, Is.Zero);
                    Assert.That(game.Fever.End, Is.EqualTo(spark.Start + game.Fever.Length).Within(0.001));
                }
        }

        [Test]
        public void TheFeverComesInTheFirstTimeRoundAndNeverStays()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                PianoGame game = new PianoGame(song, PianoMode.Normal, 3);
                double seconds = 0, first = 0, hot = 0, since = 0, longest = 0;
                game.FeverStarted += _ => { since = seconds; if (first == 0) first = seconds; };
                game.FeverEnded += _ => longest = Math.Max(longest, seconds - since);
                while (game.Rounds < 6)
                {
                    PlayFrame(game);
                    seconds += Frame;
                    if (game.Fever.IsOn) hot += Frame;
                }
                Assert.That(first, Is.InRange(7, 25), song.Id);
                Assert.That(longest, Is.LessThan(14), song.Id + ": the gold makes it longer, but not for ever");
                Assert.That(hot / seconds, Is.LessThan(0.5), song.Id);
                Assert.That(game.Fever.Count, Is.GreaterThanOrEqualTo(5), song.Id);
                Assert.That(game.Fever.Whole, Is.GreaterThanOrEqualTo(game.Fever.Count - 1), song.Id);
            }
        }

        [Test]
        public void EachFeverAsksForALittleMoreUpToALimit()
        {
            PianoGame game = Start(PianoMode.Normal, 4, "elisa");
            Assert.That(game.Fever.Need, Is.EqualTo(PianoFever.First));
            for (int fevers = 1; fevers <= 7; fevers++)
            {
                PlayUntil(game, () => game.Fever.Count == fevers);
                Assert.That(game.Fever.Need, Is.EqualTo(Math.Min(PianoFever.Most, PianoFever.First + fevers * PianoFever.More)));
            }
        }

        [Test]
        public void EverythingCountsTwiceDuringTheFeverAndOnlyThen()
        {
            PianoGame game = Start(PianoMode.Normal, 5, "elisa");
            int hot = 0, cold = 0, before = 0;
            // What a key gives is added before it is told.
            game.Touched += key =>
            {
                int streak = Math.Min(PianoGame.MaximumStreakPoints, game.Streak / 2), plain = PianoGame.KeyPoints + PianoGame.PerfectPoints + streak + (key.IsGolden ? PianoGold.Points : 0);
                if (key.Touch != PianoTouch.Perfect) return;
                Assert.That(game.Score - before, Is.EqualTo(key.IsHot ? plain * PianoFever.Times : plain), "key " + game.Keys);
                Assert.That(key.IsHot, Is.EqualTo(game.Fever.IsOn));
                if (key.IsHot) hot++; else cold++;
            };
            while (game.Rounds < 3)
            {
                game.Tick(Frame);
                for (FallingKey key; (key = game.Next()) != null && (game.Phase == PianoPhase.Waiting || game.Place >= key.Start);)
                {
                    // The last of the fever may be paid with the first key beyond it.
                    if (game.Fever.IsOn && key.Start >= game.Fever.End - 0.001) game.Tick(0);
                    before = game.Score;
                    game.Touch(key.Lane, 0);
                }
            }
            Assert.That(hot, Is.GreaterThan(30));
            Assert.That(cold, Is.GreaterThan(hot));
        }

        [Test]
        public void ALongKeyIsWorthWhatItWasWhenItWasTouched()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                PianoGame game = Start(PianoMode.Normal, seed, "cancan");
                PlayUntil(game, () => game.Falling.Any(k => k.IsHeld && k.IsHot));
                FallingKey key = game.Falling.First(k => k.IsHeld && k.IsHot);
                int before = game.Score, whole = game.Fever.Whole;
                for (int lane = 0; lane < PianoGame.Lanes; lane++) game.Lift(lane);
                Assert.That(game.Score - before, Is.EqualTo(PianoFever.Times * (int)(PianoGame.HoldPoints * Math.Max(0, key.HeldTo - key.Start))));
                Assert.That(game.Fever.Whole, Is.EqualTo(whole));
            }
        }

        [TestCase(PianoMode.Normal, true)]
        [TestCase(PianoMode.Normal, false)]
        [TestCase(PianoMode.Calm, true)]
        [TestCase(PianoMode.Calm, false)]
        public void ASlipPutsOutTheFeverAndNotThePiece(PianoMode mode, bool escaped)
        {
            PianoGame game = Start(mode, 6);
            int lives = game.Lives, lost = 0, slips = 0;
            game.FeverEnded += whole => { if (!whole) lost++; };
            game.Slipped += (key, lane) => slips++;
            PlayUntil(game, () => game.Fever.IsOn && game.Next().Start > game.Place + 0.5);
            FallingKey next = game.Next();
            int keys = game.Keys, score = game.Score;
            if (escaped) for (int i = 0; i < 300; i++) game.Tick(Frame);
            else Assert.That(game.Touch(EmptyLane(game), 0), Is.EqualTo(PianoTouch.Wrong));

            Assert.That((game.Phase, game.Lives, game.Keys), Is.EqualTo((PianoPhase.Waiting, lives, keys)), "nothing is lost but the fever");
            Assert.That((lost, slips), Is.EqualTo((1, 0)));
            Assert.That((game.Fever.IsOn, game.Fever.Charge, game.Fever.Whole, game.Streak), Is.EqualTo((false, 0.0, 0, 0)));
            Assert.That(game.Score, Is.InRange(score, score + 40), "what was held is paid, and nothing is taken away");
            Assert.That(game.Next(), Is.SameAs(next), "the same key waits for the finger");
            Assert.That(game.Place, Is.EqualTo(next.Start));

            // The next one is no longer forgiven.
            game.Touch(next.Lane, 0);
            Assert.That(next.IsHot, Is.False);
            game.Tick(Frame);
            game.Touch(EmptyLane(game), 0);
            Assert.That(slips, Is.EqualTo(1));
            Assert.That(game.Lives, Is.EqualTo(lives - 1));
        }

        [Test]
        public void TheLastKeyOfTheFeverIsStillForgiven()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                PianoGame game = Start(PianoMode.Normal, seed, "elisa");
                PlayUntil(game, () => game.Fever.IsOn);
                PlayUntil(game, () => game.Falling.Where(k => !k.IsTouched).Skip(1).First().Start >= game.Fever.End - 0.001);
                bool? whole = null;
                game.FeverEnded += w => whole = w;
                double end = game.Fever.End;
                while (whole == null) game.Tick(Frame);
                Assert.That(whole, Is.False);
                Assert.That(game.Phase, Is.EqualTo(PianoPhase.Waiting));
                Assert.That(game.Next().Start, Is.LessThan(end));
            }
        }

        [Test]
        public void AFeverKeptToTheEndPaysAndGoesOutOnTheBeat()
        {
            foreach (string id in new[] { "alegria", "elisa", "danubio", "claro", "valquirias" })
            {
                PianoGame game = Start(PianoMode.Normal, 2, id);
                Assert.That(game.Fever.Length, Is.InRange(16, 24));
                Assert.That(game.Fever.Length % game.Song.Bar, Is.Zero, "whole bars");
                PlayUntil(game, () => game.Fever.IsOn);
                Assert.That((game.Fever.End - game.Song.Pickup) % game.Song.Bar, Is.EqualTo(0).Within(0.001), id);
                int before = 0, paid = 0;
                game.FeverEnded += whole => { Assert.That(whole, Is.True); paid = game.Score - before; };
                while (game.Fever.IsOn)
                {
                    before = game.Score;
                    game.Tick(Frame);
                    if (!game.Fever.IsOn) break;
                    before = game.Score;
                    PlayFrame(game);
                }
                Assert.That(game.Fever.Whole, Is.EqualTo(1));
                Assert.That(paid, Is.InRange(PianoFever.WholePoints, PianoFever.WholePoints + 140), id);
            }
        }

        [Test]
        public void APauseNeitherSpendsNorStretchesTheFever()
        {
            PianoGame game = Start(PianoMode.Normal, 6);
            PlayUntil(game, () => game.Fever.IsOn);
            for (int i = 0; i < 40; i++) PlayFrame(game);
            double end = game.Fever.End;
            game.Suspend();
            for (int i = 0; i < 600; i++) game.Tick(Frame);
            Assert.That((game.Fever.IsOn, game.Fever.End), Is.EqualTo((true, end)));
            PlayUntil(game, () => !game.Fever.IsOn);
            Assert.That(game.Fever.Whole, Is.EqualTo(1));
        }

        [Test]
        public void ASlipLeavesTheLineDarkAndGoingOnDoesNotGiveItBack()
        {
            PianoGame game = Start(PianoMode.Calm, 1);
            PlayUntil(game, () => game.Fever.IsFull);
            Assert.That(game.Falling.Count(k => k.IsSpark), Is.EqualTo(1));
            game.Touch(EmptyLane(game), 0);
            Assert.That(game.Lives, Is.EqualTo(2), "waiting for the fever is not having it");
            Assert.That(game.Fever.Charge, Is.Zero);
            Assert.That(game.Falling.Any(k => k.IsSpark && !k.IsTouched), Is.False);
            Assert.That(game.Fever.Nearest, Is.EqualTo(1));

            PianoGame hard = Start();
            PlayUntil(hard, () => hard.Keys == 14);
            for (int i = 0; i < 600; i++) hard.Tick(Frame);
            Assert.That(hard.GoOn(), Is.True);
            Assert.That(hard.Fever.Charge, Is.Zero, "a fever cannot be bought");
            Assert.That(hard.Result.nearest, Is.InRange(30, 80), "but it is known how near it was");
        }

        // ---- The gold

        [Test]
        public void EverySongHasItsGoldAndAlwaysInTheSamePlaces()
        {
            foreach (PianoSong song in PianoSongs.All)
            {
                bool[] golden = PianoGold.Of(song);
                Assert.That(golden, Is.EqualTo(PianoGold.Of(song)), song.Id);
                double[] places = song.Melody.Where((s, i) => golden[i]).Select(s => s.Start).ToArray();
                Assert.That(places.Length, Is.InRange(3, 8), song.Id);
                Assert.That(places[0], Is.GreaterThanOrEqualTo(PianoGold.Quiet), song.Id);
                for (int i = 1; i < places.Length; i++) Assert.That(places[i] - places[i - 1], Is.GreaterThanOrEqualTo(PianoGold.Apart).And.GreaterThan(song.Bar), song.Id + ": more often would keep a fever for ever");
            }
        }

        [Test]
        public void TheGoldDoesNotDependOnLuckNorOnThePaceNorOnTheTimeRound()
        {
            foreach (string id in new[] { "elisa", "cancan", "nocturno" })
            {
                PianoSong song = PianoSongs.Find(id);
                double[] wanted = song.Melody.Where((s, i) => PianoGold.Of(song)[i]).Select(s => s.Start).ToArray();
                foreach (PianoMode mode in new[] { PianoMode.Normal, PianoMode.Calm })
                    for (int seed = 0; seed < 5; seed++)
                    {
                        PianoGame game = new PianoGame(song, mode, seed);
                        var gold = new List<FallingKey>();
                        game.Touched += key => { if (key.IsGolden) gold.Add(key); };
                        Play(game, 3);
                        for (int round = 0; round < 3; round++)
                            Assert.That(gold.Where(k => k.Round == round).Select(k => k.Start - round * song.Length).ToArray(), Is.EqualTo(wanted).Within(0.001), id);
                        Assert.That((game.Golden, game.GoldenSeen), Is.EqualTo((gold.Count, gold.Count)));
                    }
            }
        }

        [Test]
        public void TheGoldIsOnTheHighestNoteOfItsStretch()
        {
            // Read by hand in the first song: the second A of the first line is the first one that is not too early.
            PianoSong song = PianoSongs.Find("alegria");
            int first = Array.IndexOf(PianoGold.Of(song), true);
            Assert.That(song.Melody[first].Start, Is.EqualTo(4));
            Assert.That(song.Melody[first].Notes[0].Pitch, Is.EqualTo(PianoSong.PitchOf("A4")));
        }

        [Test]
        public void AGoldenKeyOnlyGivesItsGoldRightOnTheLine()
        {
            foreach (bool exact in new[] { true, false })
            {
                PianoGame game = Start();
                PlayUntil(game, () => game.Next().IsGolden);
                FallingKey key = game.Next();
                while (game.Place < key.Start + (exact ? 0 : 0.2 * game.Speed)) game.Tick(Frame);
                double charge = game.Fever.Charge;
                int score = game.Score;
                game.Touch(key.Lane, 0);
                Assert.That(key.IsCaught, Is.EqualTo(exact));
                Assert.That((game.Golden, game.GoldenSeen), Is.EqualTo((exact ? 1 : 0, 1)));
                Assert.That(game.Fever.Charge - charge, Is.EqualTo(exact ? PianoFever.PerGolden : PianoFever.PerKey).Within(0.001));
                Assert.That(game.Score - score, exact ? Is.GreaterThan(PianoGold.Points + PianoGame.KeyPoints) : Is.EqualTo(PianoGame.KeyPoints));
            }
        }

        [Test]
        public void GoldKeepsTheFeverBurningButNeverForLongerThanANewOne()
        {
            int fed = 0;
            foreach (PianoSong song in PianoSongs.All)
            {
                PianoGame game = new PianoGame(song, PianoMode.Normal, 8);
                double end = 0;
                game.FeverStarted += _ => end = game.Fever.End;
                game.Touched += key =>
                {
                    if (!game.Fever.IsOn || game.Fever.End == end || !key.IsHot || end == 0) return;
                    if (key.IsSpark) return;
                    Assert.That(key.IsCaught, Is.True);
                    Assert.That(game.Fever.End - end, Is.EqualTo(song.Bar).Within(0.001), song.Id);
                    end = game.Fever.End;
                    fed++;
                };
                while (game.Rounds < 3)
                {
                    PlayFrame(game);
                    Assert.That(game.Fever.Level(game.Place), Is.InRange(0, 1));
                    if (game.Fever.IsOn) Assert.That(game.Fever.End - game.Place, Is.LessThanOrEqualTo(game.Fever.Length + 0.2), song.Id);
                }
            }
            Assert.That(fed, Is.GreaterThan(PianoSongs.All.Count));
        }

        [Test]
        public void TheRunOfTheFeverIsInTuneWithTheSong()
        {
            var run = new int[10];
            foreach (PianoSong song in PianoSongs.All)
                foreach (double start in song.BarStarts)
                {
                    int count = song.Run(start + song.Length, run);
                    Assert.That(count, Is.GreaterThan(1), song.Id);
                    for (int i = 0; i < count; i++)
                    {
                        Assert.That(run[i], Is.InRange(60, 88));
                        if (i > 0) Assert.That(run[i], Is.GreaterThan(run[i - 1]));
                    }
                    int[] kinds = run.Take(count).Select(p => p % 12).Distinct().ToArray(), near = song.Backing.Where(n => n.At >= start % song.Length - 0.01 && n.At < start % song.Length + song.Bar).Select(n => n.Pitch % 12).ToArray();
                    if (near.Length > 0) Assert.That(kinds, Is.SubsetOf(near), song.Id + ": at " + start);
                }
        }

        [Test]
        public void NothingIsLeftForTheCollectorBetweenOneKeyAndTheNext()
        {
            PianoGame game = Start(PianoMode.Normal, 6);
            PlayUntil(game, () => game.Fever.IsOn);
            for (int i = 0; i < 10; i++) game.Tick(0.00001);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++) { game.Tick(0.00001); game.Fever.Level(game.Place); game.Next(); }
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        // ---- Records

        [Test]
        public void TheRecordIsTheScoreThatWasSeenAndStarsNeverComeFromAFever()
        {
            PianoGame game = Start(PianoMode.Normal, 2, "turca");
            Play(game, 1);
            PianoResult result = game.Result;
            Assert.That((result.fevers, result.wholeFevers, result.golden, result.goldenSeen), Is.EqualTo((game.Fever.Count, game.Fever.Whole, game.Golden, game.GoldenSeen)));
            Assert.That(result.fevers, Is.GreaterThan(0));
            Assert.That(result.Stars, Is.EqualTo(1), "one for each time round, whatever the points");
            var records = new PianoRecords();
            records.Register(result);
            Assert.That(records.Of("turca").bestScore, Is.EqualTo(game.Score));
            Assert.That((records.Of("turca").bestFevers, records.Of("turca").bestGolden), Is.EqualTo((result.fevers, result.golden)));
            result.fevers++;
            result.golden++;
            Assert.That(records.Register(result), Is.EqualTo(PianoRecordKind.Fever | PianoRecordKind.Golden));
            result.fevers = result.golden = 0;
            records.Register(result);
            Assert.That(records.Of("turca").bestFevers, Is.EqualTo(game.Fever.Count + 1));
        }

        [Test]
        public void ARecordFromBeforeTheFeverStillCounts()
        {
            // As it was written by the version without fevers: what is new is simply not there.
            var records = new PianoRecords { gamesPlayed = 4, totalKeys = 900, bestStreak = 80 };
            records.songs.Add(new PianoSongRecord { id = "elisa", plays = 4, bestScore = 8025, bestCalmScore = 900, stars = 4 });
            records.Check();
            Assert.That((records.Of("elisa").bestScore, records.Of("elisa").stars, records.Of("elisa").bestFevers, records.Of("elisa").bestGolden), Is.EqualTo((8025, 4, 0, 0)));
            Assert.That(records.Register(new PianoResult { song = "elisa", score = 9000, rounds = 3, fevers = 3, golden = 9, goldenSeen = 10 }), Is.EqualTo(PianoRecordKind.Score), "the first fever has nothing to beat");
            Assert.That(records.Of("elisa").stars, Is.EqualTo(4));
        }

        [Test]
        public void WhatMakesNoSenseInTheSavedFeversIsPutRight()
        {
            var records = new PianoRecords();
            records.songs.Add(new PianoSongRecord { id = "elisa", bestFevers = int.MaxValue, bestGolden = int.MaxValue, bestScore = int.MaxValue });
            records.songs.Add(new PianoSongRecord { id = "canon", bestFevers = -5, bestGolden = -1 });
            records.Check();
            Assert.That((records.Of("elisa").bestFevers, records.Of("elisa").bestGolden), Is.EqualTo((PianoRecords.MostFevers, PianoRecords.MostGolden)));
            Assert.That(records.Of("elisa").bestScore, Is.LessThan(int.MaxValue));
            Assert.That((records.Of("canon").bestFevers, records.Of("canon").bestGolden), Is.EqualTo((0, 0)));
        }

        [Test]
        public void StarsOpenSongsAndCrownsAreOnlyForTheNormalPace()
        {
            var records = new PianoRecords();
            PianoSong closed = PianoSongs.All.First(s => s.StarsToOpen > 0);
            Assert.That(records.IsOpen(closed), Is.False);
            Assert.That(records.Register(new PianoResult { song = "alegria", mode = PianoMode.Calm, rounds = 9, score = 500, keys = 80 }), Is.EqualTo(PianoRecordKind.Stars));
            Assert.That(records.Stars, Is.EqualTo(3));
            Assert.That(records.Crowns, Is.Zero);
            Assert.That(records.IsOpen(closed), Is.True);
            records.Register(new PianoResult { song = "alegria", rounds = 5, score = 900, keys = 200 });
            Assert.That(records.Stars, Is.EqualTo(3));
            Assert.That(records.Crowns, Is.EqualTo(2));
            Assert.That(records.Of("alegria").bestScore, Is.EqualTo(900));
            Assert.That(records.Of("alegria").bestCalmScore, Is.EqualTo(500));
            Assert.That(records.totalKeys, Is.EqualTo(280));
            Assert.That(records.Register(new PianoResult { song = "alegria", score = 901, bestStreak = 3 }), Is.EqualTo(PianoRecordKind.Score));
        }

        // ---- Going on

        [TestCase(PianoMode.Normal, 1)]
        [TestCase(PianoMode.Calm, PianoGame.CalmLives)]
        public void ThePieceGoesOnFromTheKeyWhereItEnded(PianoMode mode, int lives)
        {
            PianoGame game = Start(mode);
            Assert.That(game.GoOn(), Is.False, "only what has ended can go on");
            Play(game, 1);
            int guard = 0;
            for (; game.Phase != PianoPhase.Finished && guard < 100000; guard++)
            {
                if (game.Phase == PianoPhase.Waiting) game.Touch(game.Next().Lane, 0);
                game.Tick(Frame);
            }
            int score = game.Score, keys = game.Keys, rounds = game.Rounds;
            FallingKey next = game.Next();
            Assert.That(next.IsMissed, Is.True);

            Assert.That(game.GoOn(), Is.True);
            Assert.That((game.Phase, game.Lives, game.Score, game.Keys, game.Rounds), Is.EqualTo((PianoPhase.Waiting, lives, score, keys, rounds)));
            Assert.That(game.Next(), Is.SameAs(next));
            Assert.That(next.IsMissed, Is.False);
            game.Tick(5);
            Assert.That(game.Place, Is.EqualTo(next.Start), "the music waits for the finger");
            Play(game, rounds + 1);
            Assert.That(game.Rounds, Is.EqualTo(rounds + 1));
        }
    }
}
