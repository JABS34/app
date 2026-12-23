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
                Assert.That(song.Tempo * PianoGame.Pace(PianoMode.Normal, 99), Is.LessThan(9.1), song.Id);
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
            game.Tick(1);
            Assert.That(game.Place, Is.EqualTo(game.Speed).Within(0.001));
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

        [TestCase(PianoMode.Normal, 0.7, 1.0, 2.2)]
        [TestCase(PianoMode.Calm, 0.55, 0.75, 1.11)]
        public void ItBeginsSlowlyAndNeverStopsGettingFasterNorJumps(PianoMode mode, double first, double song, double last)
        {
            Assert.That(PianoGame.Pace(mode, 0), Is.EqualTo(first).Within(0.0001));
            Assert.That(PianoGame.Pace(mode, 1), Is.EqualTo(song).Within(0.0001), "the first time round ends at the pace of the song");
            Assert.That(PianoGame.Pace(mode, 99), Is.EqualTo(last).Within(0.0001));
            for (double place = 0.01; place < 9; place += 0.01)
            {
                double more = PianoGame.Pace(mode, place) - PianoGame.Pace(mode, place - 0.01);
                Assert.That(more, Is.GreaterThanOrEqualTo(0).And.LessThan(0.005), "at " + place);
            }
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

        // ---- Records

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
