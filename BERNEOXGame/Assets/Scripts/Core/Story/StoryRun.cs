using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>A chapter while it is played: which goal comes now and how much of it is done. The land tells it what happens.</summary>
    public sealed class StoryRun
    {
        private readonly HashSet<PersonId> met = new HashSet<PersonId>();

        public StoryRun(StoryChapter chapter, int goal = 0)
        {
            Chapter = chapter ?? throw new ArgumentNullException(nameof(chapter));
            GoalIndex = Math.Max(0, Math.Min(chapter.Goals.Length - 1, goal));
        }

        public StoryChapter Chapter { get; }
        public int GoalIndex { get; private set; }
        public bool IsFinished => GoalIndex >= Chapter.Goals.Length;
        /// <summary>What there is to do now, or null once the chapter is over.</summary>
        public StoryGoal Goal => IsFinished ? null : Chapter.Goals[GoalIndex];
        /// <summary>How much of a goal that is counted is done.</summary>
        public int Progress { get; private set; }

        /// <summary>A goal is done. The next one is already in its place.</summary>
        public event Action<StoryGoal> GoalDone;
        /// <summary>A goal that is counted has moved forward.</summary>
        public event Action<StoryGoal> Advanced;

        /// <summary>Whoever has been found in this goal and comes along already.</summary>
        public bool IsMet(PersonId who) => met.Contains(who);

        public static bool IsStrange(ZombieKind kind) => kind == ZombieKind.Leaper || kind == ZombieKind.Spitter || kind == ZombieKind.Shielded || kind == ZombieKind.Burrower || kind == ZombieKind.Shade;

        /// <summary>The hordes come one after another by themselves, without waiting for a goal.</summary>
        public bool HasHordes => !IsFinished && (Goal.Kind == GoalKind.Endure || GoalIndex >= Chapter.HordesFrom);

        /// <summary>Hordes taken as fought when the run begins at this goal, so that whoever goes on finds the horde that was coming.</summary>
        public int RoundsBefore
        {
            get
            {
                int rounds = Chapter.RoundsBefore;
                for (int i = 0; i < GoalIndex && i < Chapter.Goals.Length; i++) if (Chapter.Goals[i].Kind == GoalKind.Endure) rounds += Chapter.Goals[i].Amount;
                return rounds;
            }
        }

        /// <summary>What to do, with how much is left when it is counted.</summary>
        public string Title
        {
            get
            {
                StoryGoal goal = Goal;
                if (goal == null) return string.Empty;
                bool counted = goal.Amount > 1 && (goal.Kind == GoalKind.Gather || goal.Kind == GoalKind.Build || goal.Kind == GoalKind.Rescue || goal.Kind == GoalKind.Samples || goal.Kind == GoalKind.Endure);
                return counted ? goal.Title + ": " + Math.Min(Progress, goal.Amount) + " de " + goal.Amount : goal.Title;
            }
        }

        public bool Reached(string place) => Is(GoalKind.Reach) && place != null && Goal.Place == place && Finish();
        public bool Searched(string place) => Is(GoalKind.Search) && place != null && Goal.Place == place && Finish();

        /// <summary>True when that thing is what the goal asks for.</summary>
        public bool Wants(string place, string mark) => Is(GoalKind.Use) && Goal.Place == place && Goal.Mark == mark;
        public bool Used(string place, string mark) => Wants(place, mark) && Finish();

        /// <summary>True when the goal is to speak with that person, and it has not been done.</summary>
        public bool Wants(PersonId who) => (Is(GoalKind.Talk) || Is(GoalKind.Rescue)) && Array.IndexOf(Goal.People, who) >= 0 && !met.Contains(who);

        public bool Talked(PersonId who)
        {
            if (!Wants(who)) return false;
            met.Add(who);
            return Count(met.Count, Goal.People.Length);
        }

        /// <param name="amount">How much of the item of the goal is in the backpack.</param>
        public bool Holds(int amount) => Is(GoalKind.Gather) && Count(amount, Goal.Amount);
        /// <param name="pieces">How many pieces the shelter has.</param>
        public bool Built(int pieces) => Is(GoalKind.Build) && Count(pieces, Goal.Amount);
        public bool Cleared() => Is(GoalKind.Endure) && Count(Progress + 1, Goal.Amount);
        public bool Fell(ZombieKind kind) => Is(GoalKind.Samples) && IsStrange(kind) && Count(Progress + 1, Goal.Amount);

        private bool Is(GoalKind kind) => !IsFinished && Goal.Kind == kind;

        private bool Count(int amount, int wanted)
        {
            if (amount == Progress) return false;
            Progress = amount;
            if (amount >= wanted) return Finish();
            Advanced?.Invoke(Goal);
            return false;
        }

        private bool Finish()
        {
            StoryGoal done = Goal;
            GoalIndex++;
            Progress = 0;
            met.Clear();
            GoalDone?.Invoke(done);
            return true;
        }
    }
}
