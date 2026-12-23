using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Memory;
using Berneox.Progress;
using Berneox.Piano;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class ProgressTests
    {
        private static bool Everything(string game) => true;
        private static bool Reviewed(string game) => game != "trivia" && game != "choices";

        [Test]
        public void EveryGameHasFiveMedalsWithDifferentNames()
        {
            foreach (IGrouping<string, Medal> game in Medals.All.GroupBy(m => m.Game))
                Assert.That(game.Count(), Is.EqualTo(Medals.PerGame), game.Key);
            Assert.That(Medals.All.Select(m => m.Title).Distinct().Count(), Is.EqualTo(Medals.All.Count));
        }

        [Test]
        public void MedalsStartEmptyAndNeverPassTheirTarget()
        {
            var records = new PlayerRecords();
            foreach (Medal medal in Medals.All) Assert.That(medal.Progress(records), Is.EqualTo(0), medal.Title);

            records.Survival.Register(new RunResult { round = 4, hordesCleared = 3, zombiesDefeated = 250, secondsSurvived = 1000, resourcesGathered = 120 });
            Assert.That(Medal("Primera noche").IsWon(records), Is.True);
            Assert.That(Medal("Refugio firme").IsWon(records), Is.True, "three hordes cleared before falling in the fourth");
            Assert.That(Medal("Guardia nocturna").Progress(records), Is.EqualTo(100));
            Assert.That(Medal("Manos ocupadas").Progress(records), Is.EqualTo(120));
            Assert.That(Medal("Cae el Coloso").IsWon(records), Is.False);
            Assert.That(Medals.Won(records), Is.EqualTo(3));
            Assert.That(Medals.Won(records, "piano"), Is.EqualTo(0));
        }

        [Test]
        public void PianoMedalsTakeWhatEverySongGives()
        {
            var records = new PlayerRecords();
            records.Piano.Register(new PianoResult { song = "alegria", mode = PianoMode.Calm, keys = 90, bestStreak = 31, rounds = 2 });
            Assert.That(Medal("Primeras notas").IsWon(records), Is.True);
            Assert.That(Medal("Oído fino").IsWon(records), Is.True);
            Assert.That(Medal("Bis, bis").IsWon(records), Is.False);
            records.Piano.Register(new PianoResult { song = "elisa", keys = 400, rounds = 6 });
            Assert.That(Medal("Bis, bis").IsWon(records), Is.True);
            Assert.That(Medal("Repertorio").Progress(records), Is.EqualTo(2));
            Assert.That(Medal("Virtuoso").Progress(records), Is.EqualTo(3));
        }

        [Test]
        public void ACleanBoardOnlyCountsWhenItIsBigEnough()
        {
            var records = new PlayerRecords();
            records.Memory.relaxed.Register(new MemoryResult { level = 1, won = true, milliseconds = 5000 });
            Assert.That(Medal("Primeras parejas").IsWon(records), Is.True);
            Assert.That(Medal("Ni un fallo").IsWon(records), Is.False);
            records.Memory.relaxed.sizes[2].timesSolved = 1;
            Assert.That(Medal("Ni un fallo").IsWon(records), Is.True);
        }

        [Test]
        public void TheChallengeOfADayIsTheSameForEverybodyAndChangesGameTheNextDay()
        {
            string before = null;
            var games = new HashSet<string>();
            for (int day = 0; day < 60; day++)
            {
                DailyChallenge today = DailyChallenges.For(day, Everything);
                Assert.That(DailyChallenges.For(day, Everything), Is.SameAs(today));
                Assert.That(today.Game, Is.Not.EqualTo(before));
                games.Add(before = today.Game);
            }
            Assert.That(games.Count, Is.EqualTo(5));
            Assert.That(Enumerable.Range(0, 60).Select(d => DailyChallenges.For(d, Everything).Id).Distinct().Count(), Is.EqualTo(DailyChallenges.All.Count), "every challenge appears");
        }

        [Test]
        public void ChallengesOnlyAskForGamesThatCanBePlayed()
        {
            for (int day = 0; day < 30; day++) Assert.That(Reviewed(DailyChallenges.For(day, Reviewed).Game), Is.True);
            Assert.That(DailyChallenges.For(3, _ => false), Is.Null);
            var state = new DailyState();
            Assert.That(state.Refresh(3, new PlayerRecords(), _ => false), Is.False);
            Assert.That(state.Current, Is.Null);
            Assert.That(state.Progress(new PlayerRecords()), Is.EqualTo(0));
        }

        [Test]
        public void OnlyWhatIsPlayedSinceTheDayBeganCounts()
        {
            var records = new PlayerRecords();
            records.Survival.totalZombies = 500;
            var state = new DailyState();
            int day = DayOf("zombies");
            Assert.That(state.Refresh(day, records, Everything), Is.False);
            Assert.That(state.Progress(records), Is.EqualTo(0));
            records.Survival.totalZombies += 12;
            Assert.That(state.Refresh(day, records, Everything), Is.False);
            Assert.That(state.Progress(records), Is.EqualTo(12));
            records.Survival.totalZombies += 30;
            Assert.That(state.Refresh(day, records, Everything), Is.True);
            Assert.That(state.Progress(records), Is.EqualTo(20));
            Assert.That(state.Refresh(day, records, Everything), Is.False, "it is completed only once");
            Assert.That(state.completed, Is.EqualTo(1));
        }

        [Test]
        public void ANewDayBringsAnotherChallengeAndMissingOneTakesNothingAway()
        {
            var records = new PlayerRecords();
            var state = new DailyState();
            int day = DayOf("zombies");
            state.Refresh(day, records, Everything);
            records.Survival.totalZombies = 20;
            Assert.That(state.Refresh(day + 1, records, Everything), Is.True, "what was played late still counts");
            Assert.That(state.completed, Is.EqualTo(1));
            Assert.That(state.done, Is.False);
            Assert.That(state.Current.Game, Is.Not.EqualTo("zombie"));
            state.Refresh(day + 9, records, Everything);
            Assert.That(state.completed, Is.EqualTo(1));
        }

        [Test]
        public void DeletingTheRecordsDoesNotFreezeTheChallenge()
        {
            var records = new PlayerRecords();
            records.Survival.totalZombies = 500;
            var state = new DailyState();
            int day = DayOf("zombies");
            state.Refresh(day, records, Everything);
            records = new PlayerRecords();
            state.Refresh(day, records, Everything);
            records.Survival.totalZombies = 5;
            Assert.That(state.Progress(records), Is.EqualTo(5));
        }

        [Test]
        public void SettingTheClockBackDoesNotPayTheSameDayAgain()
        {
            PlayerRecords records = new PlayerRecords();
            DailyState daily = new DailyState();
            daily.Refresh(2548, records, g => g == "choices");
            for (int i = 0; i < 10; i++)
            {
                records.Choices.rounds += 2;
                daily.Refresh(2548, records, g => g == "choices");
                daily.Refresh(2548 - i % 8, records, g => g == "choices");
            }
            Assert.That((daily.completed, daily.day), Is.EqualTo((1, 2548)));
            daily.Refresh(2549, records, g => g == "choices");
            Assert.That(daily.done, Is.False, "tomorrow there is another one");
            // It had been set years ahead by mistake: nobody waits for years.
            daily.Refresh(9000, records, g => g == "choices");
            daily.Refresh(2550, records, g => g == "choices");
            Assert.That(daily.day, Is.EqualTo(2550));
        }

        [Test]
        public void ADamagedCountOfChallengesDoesNotFillTheStartScreen()
        {
            DailyState daily = new DailyState { completed = int.MaxValue };
            daily.Check();
            Assert.That(daily.completed, Is.EqualTo(10_000));
        }

        [Test]
        public void DaysAreCountedFromTheCalendar()
        {
            Assert.That(DailyChallenges.DayNumber(new DateTime(2020, 1, 1, 23, 59, 0)), Is.EqualTo(0));
            Assert.That(DailyChallenges.DayNumber(new DateTime(2020, 3, 1, 0, 1, 0)), Is.EqualTo(60));
        }

        private static Medal Medal(string title) => Medals.All.Single(m => m.Title == title);

        private static int DayOf(string challenge)
        {
            int day = 0;
            while (DailyChallenges.For(day, Everything).Id != challenge) day++;
            return day;
        }

        [Test]
        public void AStreakIsAnsweredAtItsMarksAndNowhereElse()
        {
            foreach (int[] marks in new[] { Streaks.Piano, Streaks.Memory, Streaks.Trivia })
            {
                Assert.That(marks, Is.Ordered.Ascending);
                Assert.That(Streaks.Level(0, marks), Is.Zero);
                Assert.That(Streaks.IsMark(0, marks), Is.False);
                for (int i = 0; i < marks.Length; i++)
                {
                    Assert.That(Streaks.IsMark(marks[i], marks), Is.True);
                    Assert.That(Streaks.Level(marks[i], marks), Is.EqualTo(i + 1));
                    Assert.That(Streaks.Level(marks[i] - 1, marks), Is.EqualTo(i));
                    Assert.That(Streaks.Word(i + 1), Is.Not.Empty);
                }
                int last = marks[marks.Length - 1];
                Assert.That(Streaks.IsMark(last + 1, marks), Is.False);
                Assert.That(Streaks.IsMark(last * 2, marks), Is.True);
                Assert.That(Streaks.Level(last * 3, marks), Is.EqualTo(marks.Length));
            }
            Assert.That(Streaks.Word(0), Is.Empty);
        }
    }
}
