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

        // ---- The missions of each day

        private const int SomeDays = 400;

        /// <summary>Minutes that each one takes somebody who plays calmly. They are estimates, made with the paces that the pass uses.</summary>
        private static readonly Dictionary<string, double> Minutes = new Dictionary<string, double>
        {
            ["zombies"] = 5, ["resources"] = 5, ["minutes"] = 6, ["hunt"] = 7, ["piano"] = 2, ["songs"] = 4, ["concert"] = 3.5,
            ["boards"] = 4, ["timed"] = 3.5, ["relaxed"] = 3.5, ["pairs"] = 2.5, ["marathon"] = 4, ["answers"] = 4, ["quizzes"] = 4, ["rounds"] = 2, ["dilemmas"] = 3
        };

        [Test]
        public void TheMissionsOfADayAreTheSameForEverybody()
        {
            for (int day = 0; day < SomeDays; day++)
                foreach (Func<string, bool> playable in new Func<string, bool>[] { Everything, Reviewed })
                {
                    List<Mission> today = Missions.For(day, playable);
                    Assert.That(Missions.For(day, playable), Is.EqualTo(today));
                    Assert.That(today.Count, Is.EqualTo(Missions.PerDay));
                    Assert.That(today.Select(m => m.Game), Is.Unique, "three games each day");
                }
        }

        [Test]
        public void TheMissionsChangeFromOneDayToTheNext()
        {
            foreach (Func<string, bool> playable in new Func<string, bool>[] { Everything, Reviewed })
            {
                HashSet<string> seen = new HashSet<string>();
                for (int day = 0; day < SomeDays; day++)
                {
                    List<Mission> today = Missions.For(day, playable);
                    foreach (Mission each in today) seen.Add(each.Id);
                    Assert.That(today.Intersect(Missions.For(day + 1, playable)), Is.Empty, "day " + day);
                }
                Assert.That(seen, Is.EquivalentTo(Missions.All.Where(m => playable(m.Game)).Select(m => m.Id)), "every one of them comes up");
            }
            // With the three games of the shops, two months go by before the same three meet again.
            List<string> days = Enumerable.Range(0, 60).Select(d => string.Join(",", Missions.For(d, Reviewed).Select(m => m.Id).OrderBy(id => id, StringComparer.Ordinal))).ToList();
            Assert.That(days, Is.Unique);
            // Nor is the first one always of the same game.
            Assert.That(Enumerable.Range(0, 3).Select(d => Missions.For(d, Reviewed)[0].Game), Is.Unique);
        }

        [Test]
        public void TheThreeOfADayFitInAQuarterOfAnHour()
        {
            Assert.That(Minutes.Keys, Is.EquivalentTo(Missions.All.Select(m => m.Id)));
            for (int day = 0; day < SomeDays; day++)
            {
                Assert.That(Missions.For(day, Everything).Sum(m => Minutes[m.Id]), Is.InRange(5, 15.5), "day " + day);
                Assert.That(Missions.For(day, Reviewed).Sum(m => Minutes[m.Id]), Is.InRange(5, 15.5), "day " + day);
            }
        }

        [Test]
        public void EveryMissionCanBeDoneByWhoeverStartsAndByWhoeverHasDoneItAll()
        {
            foreach (Mission mission in Missions.All)
            {
                Assert.That(mission.Text.Length, Is.LessThanOrEqualTo(32), "it is read in one line: " + mission.Text);
                foreach (PlayerRecords records in new[] { new PlayerRecords(), Veteran() })
                {
                    int before = mission.Total(records), games = 0;
                    while (mission.Total(records) - before < mission.Target && games < 60) PlayOnce(mission.Game, records, games++);
                    Assert.That(mission.Total(records) - before, Is.GreaterThanOrEqualTo(mission.Target), mission.Text);
                }
            }
        }

        [Test]
        public void WithFewGamesTheMissionsAreStillDifferent()
        {
            foreach (string only in Missions.All.Select(m => m.Game).Distinct())
                for (int day = 0; day < 40; day++)
                {
                    List<Mission> today = Missions.For(day, g => g == only);
                    Assert.That(today, Is.Unique);
                    Assert.That(today.Count, Is.EqualTo(Math.Min(Missions.PerDay, Missions.All.Count(m => m.Game == only))));
                    Assert.That(Missions.For(day, g => g == only || g == "piano").Select(m => m.Id), Is.Unique);
                }
            Assert.That(Missions.For(3, _ => false), Is.Empty);
            DailyState none = new DailyState();
            Assert.That(none.Refresh(3, new PlayerRecords(), _ => false), Is.False);
            Assert.That((none.marks.Count, none.IsDone, none.completed, none.Next(new PlayerRecords())), Is.EqualTo((0, false, 0, (MissionMark)null)));
        }

        [Test]
        public void OnlyWhatIsPlayedSinceTheDayBeganCounts()
        {
            PlayerRecords records = Veteran();
            DailyState state = new DailyState();
            int day = DayOf("zombies");
            Assert.That(state.Refresh(day, records, Everything), Is.False);
            MissionMark mark = state.marks.Single(m => m.id == "zombies");
            Assert.That(state.marks.All(m => m.Progress(records) == 0));
            records.Survival.totalZombies += 12;
            Assert.That(state.Refresh(day, records, Everything), Is.False);
            Assert.That((mark.Progress(records), mark.Share(records), state.Next(records)), Is.EqualTo((12, 0.6f, mark)));
            records.Survival.totalZombies += 30;
            Assert.That(state.Refresh(day, records, Everything), Is.True);
            Assert.That((mark.done, mark.Progress(records)), Is.EqualTo((true, 20)));
            Assert.That(state.Refresh(day, records, Everything), Is.False, "it is done only once");
            Assert.That((state.missions, state.completed), Is.EqualTo((1, 0)), "the day still asks for two more");
            Assert.That(state.Next(records), Is.Not.EqualTo(mark));
        }

        [Test]
        public void TheDayIsDoneWithTheThreeAndCountsOnce()
        {
            PlayerRecords records = new PlayerRecords();
            DailyState state = new DailyState();
            state.Refresh(50, records, Everything);
            for (int i = 0; i < Missions.PerDay; i++)
            {
                Assert.That((state.missions, state.completed, state.IsDone), Is.EqualTo((i, 0, false)));
                Do(state.marks[i], records);
                Assert.That(state.Refresh(50, records, Everything), Is.True);
            }
            Assert.That((state.missions, state.completed, state.IsDone), Is.EqualTo((3, 1, true)));
            for (int i = 0; i < 5; i++)
            {
                foreach (MissionMark mark in state.marks) Do(mark, records);
                Assert.That(state.Refresh(50, records, Everything), Is.False);
            }
            Assert.That((state.missions, state.completed), Is.EqualTo((3, 1)));
        }

        [Test]
        public void MissingADayTakesNothingAwayAndWhatIsPlayedLateCounts()
        {
            PlayerRecords records = new PlayerRecords();
            DailyState state = new DailyState();
            state.Refresh(80, records, Everything);
            foreach (MissionMark mark in state.marks) Do(mark, records);
            Assert.That(state.Refresh(81, records, Everything), Is.True, "it was played yesterday, before midnight");
            Assert.That((state.missions, state.completed), Is.EqualTo((3, 1)));
            Assert.That(state.marks.Any(m => m.done), Is.False, "today there are three new ones");
            Assert.That(state.marks.All(m => m.Progress(records) == 0));
            state.Refresh(200, records, Everything);
            Assert.That((state.missions, state.completed), Is.EqualTo((3, 1)), "after months it is still there");
        }

        [Test]
        public void DeletingTheRecordsDoesNotFreezeTheMissions()
        {
            PlayerRecords records = Veteran();
            DailyState state = new DailyState();
            int day = DayOf("zombies");
            state.Refresh(day, records, Everything);
            records = new PlayerRecords();
            state.Refresh(day, records, Everything);
            records.Survival.totalZombies = 5;
            Assert.That(state.marks.Single(m => m.id == "zombies").Progress(records), Is.EqualTo(5));
        }

        [Test]
        public void SettingTheClockBackDoesNotPayTheSameDayAgain()
        {
            PlayerRecords records = new PlayerRecords();
            DailyState daily = new DailyState();
            daily.Refresh(2548, records, Reviewed);
            for (int i = 0; i < 10; i++)
            {
                foreach (MissionMark mark in daily.marks) Do(mark, records);
                daily.Refresh(2548, records, Reviewed);
                daily.Refresh(2548 - i % 8, records, Reviewed);
            }
            Assert.That((daily.completed, daily.missions, daily.day), Is.EqualTo((1, 3, 2548)));
            daily.Refresh(2549, records, Reviewed);
            Assert.That(daily.IsDone, Is.False, "tomorrow there are others");
            // Going forward a year in one afternoon gives no more than what is really played.
            for (int day = 2550; day < 2900; day++) daily.Refresh(day, records, Reviewed);
            Assert.That((daily.completed, daily.missions), Is.EqualTo((1, 3)));
            // It had been set years ahead by mistake: nobody waits for years.
            daily.Refresh(9000, records, Reviewed);
            daily.Refresh(2550, records, Reviewed);
            Assert.That(daily.day, Is.EqualTo(2550));
        }

        [Test]
        public void AMissionThatDoesNotSuitIsChangedOnceADay()
        {
            for (int day = 0; day < 120; day++)
                foreach (Func<string, bool> playable in new Func<string, bool>[] { Everything, Reviewed })
                    for (int which = 0; which < Missions.PerDay; which++)
                    {
                        PlayerRecords records = Veteran();
                        DailyState state = new DailyState();
                        state.Refresh(day, records, playable);
                        MissionMark old = state.marks[which];
                        records.Survival.totalZombies += 3;
                        Assert.That(state.CanChange(old, playable) && state.Change(old, records, playable), Is.True);
                        MissionMark now = state.marks[which];
                        Assert.That(playable(now.Mission.Game) && now.Mission.Game != old.Mission.Game, "of another game: " + old.id + ", " + now.id);
                        Assert.That(now.Progress(records), Is.Zero, "it counts from now on");
                        Assert.That(state.marks.SelectMany(a => state.marks.Where(b => a != b && a.Mission.IsLike(b.Mission))), Is.Empty, "no two that count the same");
                        Assert.That(state.CanChange(state.marks[0], playable) || state.Change(state.marks[1], records, playable), Is.False, "one a day");
                        Assert.That(state.Refresh(day, records, playable), Is.False);
                        Assert.That(state.marks[which], Is.SameAs(now), "it stays");
                        state.Refresh(day + 1, records, playable);
                        Assert.That(state.CanChange(state.marks[0], playable), Is.True, "tomorrow there is another change");
                    }
        }

        [Test]
        public void WhatIsDoneIsNotChangedAndChangingPaysNothingMore()
        {
            PlayerRecords records = new PlayerRecords();
            DailyState state = new DailyState();
            state.Refresh(10, records, Reviewed);
            Do(state.marks[0], records);
            state.Refresh(10, records, Reviewed);
            Assert.That(state.Change(state.marks[0], records, Reviewed), Is.False);
            Assert.That(state.Change(null, records, Reviewed), Is.False);
            Assert.That(state.Change(new MissionMark { id = "piano" }, records, Reviewed), Is.False);
            Assert.That(state.changed, Is.False);
            Assert.That(state.Change(state.marks[1], records, Reviewed), Is.True);
            foreach (MissionMark mark in state.marks) Do(mark, records);
            state.Refresh(10, records, Reviewed);
            Assert.That((state.missions, state.completed), Is.EqualTo((3, 1)));
        }

        [Test]
        public void AGameThatIsNoLongerOfferedLeavesNoImpossibleMission()
        {
            PlayerRecords records = new PlayerRecords();
            DailyState state = new DailyState();
            int day = DayOf("answers");
            state.Refresh(day, records, Everything);
            Assert.That(state.marks.Any(m => m.Mission.Game == "trivia"));
            state.Refresh(day, records, Reviewed);
            Assert.That(state.marks.Count, Is.EqualTo(Missions.PerDay));
            Assert.That(state.marks.All(m => Reviewed(m.Mission.Game)));
            Assert.That(state.marks.Select(m => m.id), Is.Unique);
        }

        // ---- What was saved before

        [Test]
        public void TheChallengeOfAnOlderVersionGoesOnAsTheFirstMission()
        {
            PlayerRecords records = Veteran();
            DailyState old = new DailyState { day = 90, challenge = "zombies", baseline = records.Survival.totalZombies - 15, completed = 7, marks = null };
            old.Check();
            Assert.That(old.Refresh(90, records, Everything), Is.False);
            Assert.That((old.marks.Count, old.marks[0].id, old.marks[0].Progress(records)), Is.EqualTo((3, "zombies", 15)));
            Assert.That((old.completed, old.missions), Is.EqualTo((7, 0)), "nothing is given for the past");
            Assert.That(old.marks.Select(m => m.id), Is.Unique);

            DailyState done = new DailyState { day = 90, challenge = "zombies", done = true, completed = 7 };
            done.Check();
            done.Refresh(90, records, Everything);
            Assert.That((done.marks.Count, done.IsDone, done.completed, done.missions), Is.EqualTo((1, true, 7, 0)), "that day was already paid");
            done.Check();
            done.Refresh(91, records, Everything);
            Assert.That((done.marks.Count, done.IsDone, done.completed), Is.EqualTo((3, false, 7)));
        }

        [Test]
        public void WhatIsKeptOfTheMissionsIsPutBackInOrder()
        {
            DailyState daily = new DailyState
            {
                day = int.MinValue, completed = int.MaxValue, missions = -3,
                marks = new List<MissionMark> { null, new MissionMark { id = "no_existe" }, new MissionMark { id = "piano", from = -8 }, new MissionMark { id = "piano" }, new MissionMark { id = null }, new MissionMark { id = "songs" }, new MissionMark { id = "boards" }, new MissionMark { id = "pairs" } }
            };
            daily.Check();
            Assert.That((daily.completed, daily.missions), Is.EqualTo((10_000, 0)), "a damaged count does not fill the start screen");
            Assert.That(daily.marks.Select(m => m.id), Is.EqualTo(new[] { "piano", "songs", "boards" }));
            Assert.That(daily.marks[0].from, Is.Zero);
            Assert.That(daily.Refresh(100, new PlayerRecords(), Everything), Is.False);
            Assert.That((daily.day, daily.marks.Count), Is.EqualTo((100, 3)));
            daily = new DailyState { day = int.MaxValue, challenge = null };
            daily.Check();
            daily.Refresh(100, new PlayerRecords(), Everything);
            Assert.That(daily.day, Is.EqualTo(100));
        }

        [Test]
        public void DaysAreCountedFromTheCalendar()
        {
            Assert.That(Missions.DayNumber(new DateTime(2020, 1, 1, 23, 59, 0)), Is.EqualTo(0));
            Assert.That(Missions.DayNumber(new DateTime(2020, 3, 1, 0, 1, 0)), Is.EqualTo(60));
        }

        private static int DayOf(string mission)
        {
            int day = 0;
            while (Missions.For(day, Everything).All(m => m.Id != mission)) day++;
            return day;
        }

        private static PlayerRecords Veteran()
        {
            PlayerRecords records = new PlayerRecords();
            for (int game = 0; game < 40; game++)
                foreach (string each in Missions.All.Select(m => m.Game).Distinct()) PlayOnce(each, records, game);
            return records;
        }

        /// <summary>Plays the game of a mission until it is done.</summary>
        private static void Do(MissionMark mark, PlayerRecords records)
        {
            int goal = mark.Mission.Total(records) + mark.Mission.Target;
            for (int game = 0; mark.Mission.Total(records) < goal; game++) PlayOnce(mark.Mission.Game, records, game);
        }

        /// <summary>A game that goes neither well nor badly.</summary>
        private static void PlayOnce(string game, PlayerRecords records, int turn)
        {
            if (game == "zombie") records.Survival.Register(new RunResult { round = 2, hordesCleared = 1, zombiesDefeated = 9, secondsSurvived = 150, resourcesGathered = 14 });
            else if (game == "piano") records.Piano.Register(new PianoResult { song = "elisa", keys = 90, rounds = 1 });
            else if (game == "memory") (turn % 2 == 0 ? records.Memory.timed : records.Memory.relaxed).Register(new MemoryResult { level = turn + 1, won = true, milliseconds = 30000, mistakes = 4 });
            else if (game == "choices") records.Choices.rounds++;
            else
            {
                records.Trivia.gamesPlayed++;
                records.Trivia.hits[turn % records.Trivia.hits.Length] += 5;
            }
        }

        private static Medal Medal(string title) => Medals.All.Single(m => m.Title == title);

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
