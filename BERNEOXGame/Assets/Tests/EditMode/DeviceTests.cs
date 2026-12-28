using System.Collections.Generic;
using System.Linq;
using Berneox.Choices;
using Berneox.Device;
using Berneox.Memory;
using Berneox.Piano;
using Berneox.Progress;
using Berneox.Trivia;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class DeviceTests
    {
        private const float Target = 1f / 60f;

        private static void Play(PictureScale scale, float seconds, float frame, float drawing = 0f, float ceiling = 1f)
        {
            for (float t = 0f; t < seconds; t += frame) scale.Measure(frame, drawing, Target, ceiling);
        }

        [Test]
        public void AFastPhoneKeepsTheWholePicture()
        {
            var scale = new PictureScale();
            Play(scale, 60f, Target);
            Assert.That(scale.Value, Is.EqualTo(1f));
        }

        [Test]
        public void ASlowPhoneGetsASmallerPictureButNeverTooSmall()
        {
            var scale = new PictureScale();
            Play(scale, PictureScale.Window + 0.1f, 0.03f);
            Assert.That(scale.Value, Is.EqualTo(1f - PictureScale.Step).Within(0.0001f));
            Play(scale, 60f, 0.03f);
            Assert.That(scale.Value, Is.EqualTo(PictureScale.Lowest).Within(0.0001f));
        }

        [TestCase(1900, 8, 45, PictureDetail.Light)]
        [TestCase(3700, 8, 45, PictureDetail.Medium)]
        [TestCase(7400, 4, 45, PictureDetail.Medium)]
        [TestCase(7400, 8, 35, PictureDetail.Medium)]
        [TestCase(7400, 8, 30, PictureDetail.Light)]
        [TestCase(5600, 8, 45, PictureDetail.Full)]
        public void APhoneBeginsWithTheDetailThatItsPartsPromise(int memory, int cores, int shaders, PictureDetail expected) =>
            Assert.That(PictureLevel.For(memory, cores, shaders), Is.EqualTo(expected));

        [Test]
        public void WhatThePhoneReallyDoesHasTheLastWordUnlessThePlayerChooses()
        {
            Assert.That(PictureLevel.Begin(null, null, PictureDetail.Full), Is.EqualTo(PictureDetail.Full));
            Assert.That(PictureLevel.Begin(null, PictureDetail.Medium, PictureDetail.Full), Is.EqualTo(PictureDetail.Medium));
            Assert.That(PictureLevel.Begin(null, PictureDetail.Full, PictureDetail.Light), Is.EqualTo(PictureDetail.Light), "having kept up before does not make a phone better");
            Assert.That(PictureLevel.Begin(PictureDetail.Full, PictureDetail.Light, PictureDetail.Light), Is.EqualTo(PictureDetail.Full));
            Assert.That(PictureLevel.Lower(PictureDetail.Full), Is.EqualTo(PictureDetail.Medium));
            Assert.That(PictureLevel.Lower(PictureDetail.Medium), Is.EqualTo(PictureDetail.Light));
            Assert.That(PictureLevel.Lower(PictureDetail.Light), Is.Null);
        }

        [Test]
        public void ADamagedDetailIsAsIfThereWereNone()
        {
            foreach (int odd in new[] { -1, 3, 99, int.MinValue }) Assert.That(PictureLevel.Read(odd), Is.Null);
            for (int i = 0; i < 3; i++) Assert.That(PictureLevel.Read(i), Is.EqualTo((PictureDetail)i));
            Assert.That(new[] { 0, 1, 2 }.Select(i => PictureLevel.NameOf((PictureDetail)i)), Is.Unique);
        }

        [Test]
        public void ASmallerPictureIsNotTheAnswerWhenTheGraphicsChipHasTimeToSpare()
        {
            var scale = new PictureScale();
            Play(scale, 20f, 0.03f, 0.006f);
            Assert.That(scale.Value, Is.EqualTo(1f));
            Play(scale, 20f, 0.03f, 0.028f);
            Assert.That(scale.Value, Is.LessThan(1f));
        }

        [Test]
        public void OneLongFrameOrAStrangeOneSaysNothing()
        {
            var scale = new PictureScale();
            foreach (float odd in new[] { 3f, 0f, -1f, float.NaN, float.PositiveInfinity }) Assert.That(scale.Measure(odd, 0f, Target), Is.False);
            Play(scale, 10f, Target);
            Assert.That(scale.Value, Is.EqualTo(1f));
        }

        [Test]
        public void ItComesBackSlowlyAndWaitsLongerAfterEveryMistake()
        {
            var scale = new PictureScale();
            // This phone can only manage a little less than the whole picture.
            float Frame() => scale.Value > 0.95f ? 0.022f : Target;
            int changes = 0;
            for (float t = 0f; t < 1800f;)
            {
                float frame = Frame();
                if (scale.Measure(frame, 0f, Target)) changes++;
                t += frame;
            }
            Assert.That(changes, Is.InRange(3, 20), "half an hour without going up and down all the time");
        }

        [Test]
        public void HeatPutsALowerCeiling()
        {
            var scale = new PictureScale();
            Play(scale, 1f, Target, 0f, 0.85f);
            Assert.That(scale.Value, Is.EqualTo(0.85f));
            Play(scale, 120f, Target, 0f, 0.85f);
            Assert.That(scale.Value, Is.EqualTo(0.85f));
            Play(scale, 120f, Target);
            Assert.That(scale.Value, Is.EqualTo(1f));
        }

        [Test]
        public void DamagedRecordsAreRepairedAndStillWork()
        {
            var memory = new MemoryRecords { timed = null, relaxed = new MemoryModeRecords { highestLevel = -40, sizes = new[] { null, new MemorySizeRecord { timesSolved = -3, bestMilliseconds = 900 } } } };
            memory.Check();
            Assert.That(memory.relaxed.NextLevel, Is.EqualTo(1));
            Assert.That(memory.relaxed.sizes.Length, Is.EqualTo(MemoryLevels.Sizes.Length));
            Assert.That(memory.relaxed.sizes[1].bestMilliseconds, Is.EqualTo(900), "what makes sense is kept");
            memory.Register(new MemoryResult { level = 3, timed = true, won = true, milliseconds = 1000 });
            Assert.That(MemoryLevels.SizeOf(new MemoryModeRecords { highestLevel = 9999 }.NextLevel, true), Is.Not.Null);

            var trivia = new TriviaRecords { hits = new[] { 9 }, asked = new[] { 4, 2, 1, 1, 1, 1, 1, 1, 50 }, recent = new List<string> { "a", null, "a", "", "b" }, bestStreak = int.MaxValue };
            trivia.Check();
            Assert.That(trivia.hits, Is.EqualTo(new[] { 4, 0, 0, 0, 0, 0, 0 }));
            Assert.That(trivia.recent, Is.EqualTo(new[] { "a", "b" }));
            Assert.That(trivia.bestStreak, Is.EqualTo(TriviaDraw.QuestionsPerGame));

            var choices = new ChoicesRecords { completed = null, seen = null, last = null, rounds = -1 };
            choices.Check();
            choices.StartRound();
            Assert.That(choices.completed.Length, Is.EqualTo(DilemmaCategories.Count));

            var piano = new PianoRecords { gamesPlayed = -4, songs = new List<PianoSongRecord> { null, new PianoSongRecord { id = "otra" }, new PianoSongRecord { id = "elisa", stars = 900, bestScore = -1 }, new PianoSongRecord { id = "elisa", stars = 1 } } };
            piano.Check();
            Assert.That(piano.gamesPlayed, Is.Zero);
            Assert.That(piano.songs.Select(s => s.id), Is.EqualTo(new[] { "elisa" }));
            Assert.That(piano.Of("elisa").stars, Is.EqualTo(PianoGame.MaximumStars));
            piano = new PianoRecords { songs = null };
            piano.Check();
            piano.Register(new PianoResult { song = "elisa", rounds = 1 });

            var run = new RunRecords { totalSeconds = int.MaxValue, bestRound = -2 };
            run.Check();
            run.Register(new RunResult { round = 5, hordesCleared = 900, zombiesDefeated = int.MaxValue, secondsSurvived = int.MinValue }.Checked());
            Assert.That(run.totalSeconds, Is.GreaterThan(0));
            Assert.That(run.bestScore, Is.InRange(0, Saved.Most));
            Assert.That(run.bestHordesCleared, Is.LessThanOrEqualTo(5));

            var daily = new DailyState { challenge = null, baseline = -9, completed = -1 };
            daily.Check();
            Assert.That(daily.Refresh(100, new PlayerRecords(), g => true), Is.False);
            Assert.That(daily.completed, Is.Zero);
        }

        [Test]
        public void AnIncompleteQuestionOrDecisionIsNotShown()
        {
            var question = new TriviaQuestion { id = "x", category = "ciencia", question = "¿?", answers = new[] { "a", "b", "c", "d" } };
            Assert.That(question.IsComplete, Is.True);
            question.answers[3] = "a";
            Assert.That(question.IsComplete, Is.False, "two equal answers");
            question.answers = new[] { "a", "b", "c" };
            Assert.That(question.IsComplete, Is.False);
            question.answers = null;
            Assert.That(question.IsComplete, Is.False);
            Assert.That(new Dilemma { id = "y", category = "viajes", first = "Mar", second = "Mar" }.IsComplete, Is.False);
            Assert.That(new Dilemma { id = "y", category = "nada", first = "Mar", second = "Tierra" }.IsComplete, Is.False);
            Assert.That(new Dilemma { id = "y", category = "viajes", first = "Mar", second = "Tierra" }.IsComplete, Is.True);
        }
    }
}
