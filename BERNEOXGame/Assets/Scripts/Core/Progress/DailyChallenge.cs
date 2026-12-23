using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;

namespace Berneox.Progress
{
    /// <summary>Something to do today in one of the games.</summary>
    public sealed class DailyChallenge
    {
        private readonly Func<PlayerRecords, int> total;

        public readonly string Id;
        public readonly string Game;
        public readonly string Text;
        public readonly int Target;

        public DailyChallenge(string id, string game, string text, int target, Func<PlayerRecords, int> total)
        {
            Id = id;
            Game = game;
            Text = text;
            Target = target;
            this.total = total;
        }

        /// <summary>A total that only grows while playing; the challenge counts from its value when the day began.</summary>
        public int Total(PlayerRecords records) => total(records);
    }

    public static class DailyChallenges
    {
        public static readonly IReadOnlyList<DailyChallenge> All = new[]
        {
            new DailyChallenge("zombies", "zombie", "Derrota a 20 zombis", 20, r => r.Survival.totalZombies),
            new DailyChallenge("resources", "zombie", "Reúne 40 recursos en el bosque", 40, r => r.Survival.totalResources),
            new DailyChallenge("minutes", "zombie", "Sobrevive 8 minutos en el bosque", 8, r => r.Survival.totalSeconds / 60),
            new DailyChallenge("piano", "piano", "Toca 250 teclas en el piano", 250, r => r.Piano.totalKeys),
            new DailyChallenge("boards", "memory", "Resuelve 4 tableros de Memory", 4, r => r.BoardsSolved),
            new DailyChallenge("answers", "trivia", "Acierta 12 preguntas de Trivia", 12, r => r.RightAnswers),
            new DailyChallenge("rounds", "choices", "Termina 2 rondas de decisiones", 2, r => r.Choices.rounds)
        };

        /// <summary>The same for everybody on the same day. The game changes every day while there is more than one.</summary>
        public static DailyChallenge For(int day, Func<string, bool> isPlayable)
        {
            List<string> games = All.Select(c => c.Game).Distinct().Where(isPlayable).ToList();
            if (games.Count == 0) return null;
            int turn = Math.Abs(day);
            List<DailyChallenge> options = All.Where(c => c.Game == games[turn % games.Count]).ToList();
            return options[turn / games.Count % options.Count];
        }

        public static int DayNumber(DateTime date) => (int)(date.Date - new DateTime(2020, 1, 1)).TotalDays;
    }

    /// <summary>
    /// How today's challenge is going. It works without a connection and gives no COINS. Missing a day
    /// takes nothing away: only the challenges that were completed are counted.
    /// </summary>
    [Serializable]
    public sealed class DailyState : ISaved
    {
        /// <summary>One a day for more than 25 years. It only keeps a damaged figure from filling the start screen.</summary>
        private const int MostCompleted = 10_000;
        /// <summary>A clock set back by less than this does not bring a challenge that was already paid.</summary>
        private const int DaysBack = 7;

        public int day = -1;
        public string challenge = string.Empty;
        public int baseline;
        public bool done;
        public int completed;

        public void Check()
        {
            challenge = challenge ?? string.Empty;
            baseline = Saved.Count(baseline);
            completed = Saved.Count(completed, MostCompleted);
        }

        /// <summary>Call when the start screen appears.</summary>
        /// <returns>True when the challenge has just been completed.</returns>
        public bool Refresh(int today, PlayerRecords records, Func<string, bool> isPlayable)
        {
            // What was played late yesterday still counts for yesterday.
            bool late = Measure(records);
            DailyChallenge current = Current;
            if (today <= day && day - today <= DaysBack && current != null && isPlayable(current.Game)) return late;
            DailyChallenge next = DailyChallenges.For(today, isPlayable);
            day = today;
            challenge = next == null ? string.Empty : next.Id;
            baseline = next == null ? 0 : next.Total(records);
            done = false;
            return late;
        }

        public DailyChallenge Current => DailyChallenges.All.FirstOrDefault(c => c.Id == challenge);

        public int Progress(PlayerRecords records)
        {
            DailyChallenge current = Current;
            if (current == null) return 0;
            return done ? current.Target : Math.Max(0, Math.Min(current.Target, current.Total(records) - baseline));
        }

        private bool Measure(PlayerRecords records)
        {
            DailyChallenge current = Current;
            if (current == null || done) return false;
            // The records may have been deleted since the day began.
            baseline = Math.Min(baseline, current.Total(records));
            if (Progress(records) < current.Target) return false;
            done = true;
            completed = Math.Min(MostCompleted, completed + 1);
            return true;
        }
    }
}
