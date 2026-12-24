using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;
using Berneox.Memory;

namespace Berneox.Progress
{
    /// <summary>
    /// Something to do today in one of the games. It is measured with what that game already writes down, so
    /// playing as always is enough. Its text must fit in one line of the start screen.
    /// </summary>
    public sealed class Mission
    {
        private readonly Func<PlayerRecords, int> total;

        public readonly string Id;
        public readonly string Game;
        public readonly string Text;
        public readonly int Target;

        public Mission(string id, string game, string text, int target, Func<PlayerRecords, int> total)
        {
            Id = id;
            Game = game;
            Text = text;
            Target = target;
            this.total = total;
        }

        /// <summary>A total that only grows while playing; the mission counts from its value when the day began.</summary>
        public int Total(PlayerRecords records) => total(records);

        /// <summary>It counts the same thing, so that doing one of them would do part of the other.</summary>
        public bool IsLike(Mission other) => total == other.total;
    }

    public static class Missions
    {
        public const int PerDay = 3;

        private static readonly Func<PlayerRecords, int> Zombies = r => r.Survival.totalZombies, Keys = r => r.Piano.totalKeys,
            Pairs = r => r.PairsSolved, Rounds = r => r.Choices.rounds;

        /// <summary>
        /// Whoever has never played and whoever has played for years can do any of them: none asks for a record,
        /// nor for something that runs out. The three of a day fit in a quarter of an hour. Each game has a different
        /// number of them, so that it takes two months for the same three to meet again.
        /// </summary>
        public static readonly IReadOnlyList<Mission> All = new[]
        {
            new Mission("zombies", "zombie", "Derrota a 20 zombis", 20, Zombies),
            new Mission("resources", "zombie", "Reúne 40 recursos en el bosque", 40, r => r.Survival.totalResources),
            new Mission("minutes", "zombie", "Aguanta 6 minutos en el bosque", 6, r => r.Survival.totalSeconds / 60),
            new Mission("hunt", "zombie", "Derrota a 30 zombis", 30, Zombies),
            new Mission("piano", "piano", "Toca 250 teclas en el piano", 250, Keys),
            new Mission("songs", "piano", "Toca 3 canciones en el piano", 3, r => r.Piano.gamesPlayed),
            new Mission("concert", "piano", "Toca 400 teclas en el piano", 400, Keys),
            new Mission("boards", "memory", "Resuelve 4 tableros de Memory", 4, r => r.BoardsSolved),
            new Mission("timed", "memory", "Resuelve 3 tableros con límite", 3, r => Solved(r.Memory.timed)),
            new Mission("relaxed", "memory", "Resuelve 3 tableros sin límite", 3, r => Solved(r.Memory.relaxed)),
            new Mission("pairs", "memory", "Resuelve 24 parejas de Memory", 24, Pairs),
            new Mission("marathon", "memory", "Resuelve 40 parejas de Memory", 40, Pairs),
            new Mission("answers", "trivia", "Acierta 12 preguntas de Trivia", 12, r => r.RightAnswers),
            new Mission("quizzes", "trivia", "Termina 2 partidas de Trivia", 2, r => r.Trivia.gamesPlayed),
            new Mission("rounds", "choices", "Termina 2 rondas de decisiones", 2, Rounds),
            new Mission("dilemmas", "choices", "Termina 3 rondas de decisiones", 3, Rounds)
        };

        private static int Solved(MemoryModeRecords mode) => mode.sizes.Sum(s => s.timesSolved);

        public static Mission Find(string id) => All.FirstOrDefault(m => m.Id == id);

        /// <summary>
        /// The missions of a day, the same for everybody. The games take turns, and each time that one comes back it
        /// brings another mission. With three games or more no day repeats a game.
        /// </summary>
        public static List<Mission> For(int day, Func<string, bool> isPlayable)
        {
            List<string> games = All.Select(m => m.Game).Distinct().Where(isPlayable).ToList();
            List<Mission> found = new List<Mission>();
            if (games.Count == 0) return found;
            int from = Math.Abs(day);
            for (int turn = from * PerDay; found.Count < PerDay && turn < (from + 2) * PerDay; turn++)
            {
                List<Mission> options = Of(games[turn % games.Count]);
                Mission next = options[turn / games.Count % options.Count];
                if (!found.Contains(next)) found.Add(next);
            }
            // The one that is read first is not always of the same game.
            return found.Select((_, i) => found[(i + from) % found.Count]).ToList();
        }

        /// <summary>What takes the place of a mission that does not suit: of a game that has none today, if there is one, and always something else.</summary>
        /// <returns>Null when there is nothing else to play.</returns>
        public static Mission Instead(Mission old, IReadOnlyCollection<string> today, int day, Func<string, bool> isPlayable)
        {
            List<Mission> options = All.Where(m => isPlayable(m.Game) && !today.Any(id => Find(id)?.IsLike(m) == true)).ToList();
            if (options.Count == 0) return null;
            int best = options.Min(Rank);
            options = options.Where(m => Rank(m) == best).ToList();
            return options[Math.Abs(day) % options.Count];

            int Rank(Mission each) => each.Game == old.Game ? 2 : today.Any(id => Find(id)?.Game == each.Game) ? 1 : 0;
        }

        private static List<Mission> Of(string game) => All.Where(m => m.Game == game).ToList();

        public static int DayNumber(DateTime date) => (int)(date.Date - new DateTime(2020, 1, 1)).TotalDays;
    }

    /// <summary>One of today's missions: from where it is counted, and whether it has been done.</summary>
    [Serializable]
    public sealed class MissionMark
    {
        public string id = string.Empty;
        public int from;
        public bool done;

        public Mission Mission => Missions.Find(id);

        public int Progress(PlayerRecords records) =>
            done ? Mission.Target : Math.Max(0, Math.Min(Mission.Target, Mission.Total(records) - from));
        public float Share(PlayerRecords records) => (float)Progress(records) / Mission.Target;
    }

    /// <summary>
    /// How today's missions are going. It works without a connection and gives no COINS. Missing a day takes
    /// nothing away: what was done is counted, and never what was not.
    /// </summary>
    [Serializable]
    public sealed class DailyState : ISaved
    {
        /// <summary>One a day for more than 25 years. It only keeps a damaged figure from filling the start screen.</summary>
        private const int MostCompleted = 10_000;
        /// <summary>A clock set back by less than this does not bring missions that were already paid.</summary>
        private const int DaysBack = 7;

        public int day = -1;
        public List<MissionMark> marks = new List<MissionMark>();
        /// <summary>One of today's has been changed for another. There is one change a day.</summary>
        public bool changed;
        /// <summary>The step of today has already been given.</summary>
        public bool paid;
        /// <summary>Days with all their missions done: the steps of the way. Only this and the next one are paid.</summary>
        public int completed;
        /// <summary>Missions done, one by one.</summary>
        public int missions;

        /// <summary>There was only one challenge a day before. What was being done of it goes on as the first mission of that day.</summary>
        public string challenge = string.Empty;
        public int baseline;
        public bool done;

        /// <summary>All of today's.</summary>
        public bool IsDone => marks.Count > 0 && marks.All(m => m.done);

        public void Check()
        {
            completed = Saved.Count(completed, MostCompleted);
            missions = Saved.Count(missions, MostCompleted * Missions.PerDay);
            List<MissionMark> whole = new List<MissionMark>();
            if (marks != null)
                foreach (MissionMark mark in marks)
                    if (mark?.Mission != null && whole.Count < Missions.PerDay && whole.All(m => m.id != mark.id)) whole.Add(mark);
            if (whole.Count == 0 && Missions.Find(challenge) != null)
            {
                whole.Add(new MissionMark { id = challenge, from = baseline, done = done });
                paid = done;
            }
            foreach (MissionMark mark in whole) mark.from = Saved.Count(mark.from);
            marks = whole;
            challenge = string.Empty;
            baseline = 0;
            done = false;
        }

        /// <summary>Call when the start screen appears.</summary>
        /// <returns>True when a mission has just been done.</returns>
        public bool Refresh(int today, PlayerRecords records, Func<string, bool> isPlayable)
        {
            // What was played late yesterday still counts for yesterday.
            bool more = Measure(records);
            if (today > day || day - today > DaysBack)
            {
                day = today;
                marks.Clear();
                changed = paid = false;
            }
            if (!paid) Fill(records, isPlayable);
            return more;
        }

        /// <summary>The one that is nearest to its end, which is the one to talk about, or null when all are done.</summary>
        public MissionMark Next(PlayerRecords records) =>
            marks.Where(m => !m.done).OrderByDescending(m => m.Share(records)).FirstOrDefault();

        /// <summary>Whether there is still a change today, and something to change this one for.</summary>
        public bool CanChange(MissionMark mark, Func<string, bool> isPlayable) => !changed && Another(mark, isPlayable) != null;

        /// <summary>Puts another mission in the place of one that does not suit. It costs nothing, and it counts from now on.</summary>
        public bool Change(MissionMark mark, PlayerRecords records, Func<string, bool> isPlayable)
        {
            if (!CanChange(mark, isPlayable)) return false;
            marks[marks.IndexOf(mark)] = Begin(Another(mark, isPlayable), records);
            changed = true;
            return true;
        }

        private Mission Another(MissionMark mark, Func<string, bool> isPlayable) =>
            mark == null || mark.done || !marks.Contains(mark) ? null : Missions.Instead(mark.Mission, marks.Select(m => m.id).ToList(), day, isPlayable);

        private static MissionMark Begin(Mission mission, PlayerRecords records) => new MissionMark { id = mission.Id, from = mission.Total(records) };

        /// <summary>The missions of the day, and others for those of a game that is no longer on offer.</summary>
        private void Fill(PlayerRecords records, Func<string, bool> isPlayable)
        {
            marks.RemoveAll(m => !m.done && !isPlayable(m.Mission.Game));
            if (marks.Count == Missions.PerDay) return;
            foreach (Mission each in Missions.For(day, isPlayable))
                if (marks.Count < Missions.PerDay && marks.All(m => m.id != each.Id)) marks.Add(Begin(each, records));
        }

        private bool Measure(PlayerRecords records)
        {
            bool more = false;
            foreach (MissionMark mark in marks)
            {
                if (mark.done) continue;
                int total = mark.Mission.Total(records);
                // The records may have been deleted since the day began.
                mark.from = Math.Min(mark.from, total);
                if (total - mark.from < mark.Mission.Target) continue;
                mark.done = more = true;
                missions = Math.Min(MostCompleted * Missions.PerDay, missions + 1);
            }
            if (paid || !IsDone) return more;
            paid = true;
            completed = Math.Min(MostCompleted, completed + 1);
            return more;
        }
    }
}
