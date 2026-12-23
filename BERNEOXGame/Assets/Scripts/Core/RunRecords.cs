using System;
using Berneox.Device;

namespace Berneox.Survival
{
    /// <summary>Outcome of one run. The score is a local figure: it never grants COINS.</summary>
    [Serializable]
    public struct RunResult
    {
        /// <summary>Last horde that started.</summary>
        public int round;
        /// <summary>Hordes beaten. Equal to the round when the run is left between hordes.</summary>
        public int hordesCleared;
        public int zombiesDefeated;
        public int secondsSurvived;
        public int resourcesGathered;

        /// <summary>10 per zombie, 100 per horde beaten, 1 per second.</summary>
        public int Score => 10 * zombiesDefeated + 100 * hordesCleared + secondsSurvived;

        /// <summary>The same run with every figure within what can be played.</summary>
        public RunResult Checked()
        {
            const int most = 500_000;
            int last = Saved.Count(round, most);
            return new RunResult
            {
                round = last,
                hordesCleared = Math.Min(last, Saved.Count(hordesCleared, most)),
                zombiesDefeated = Saved.Count(zombiesDefeated, most),
                secondsSurvived = Saved.Count(secondsSurvived, most),
                resourcesGathered = Saved.Count(resourcesGathered, most)
            };
        }
    }

    [Flags]
    public enum RecordKind
    {
        None = 0,
        Time = 1,
        Round = 2,
        Score = 4,
        Zombies = 8
    }

    /// <summary>
    /// Personal bests kept on this device only. They are not official records: the server
    /// will own those once accounts exist.
    /// </summary>
    [Serializable]
    public sealed class RunRecords : ISaved
    {
        public int runsPlayed;
        public int bestSeconds;
        public int bestRound;
        public int bestHordesCleared;
        public int bestScore;
        public int bestZombies;
        public int totalZombies;
        public int totalSeconds;
        public int totalResources;

        /// <summary>Stores a finished run and reports which bests it beat. The first run only sets the baseline.</summary>
        public RecordKind Register(RunResult run)
        {
            bool hasBaseline = runsPlayed > 0;
            RecordKind beaten = RecordKind.None;
            if (run.secondsSurvived > bestSeconds) { bestSeconds = run.secondsSurvived; beaten |= RecordKind.Time; }
            if (run.round > bestRound) { bestRound = run.round; beaten |= RecordKind.Round; }
            bestHordesCleared = Math.Max(bestHordesCleared, run.hordesCleared);
            if (run.Score > bestScore) { bestScore = run.Score; beaten |= RecordKind.Score; }
            if (run.zombiesDefeated > bestZombies) { bestZombies = run.zombiesDefeated; beaten |= RecordKind.Zombies; }
            runsPlayed++;
            totalZombies += run.zombiesDefeated;
            totalSeconds += run.secondsSurvived;
            totalResources += run.resourcesGathered;
            return hasBaseline ? beaten : RecordKind.None;
        }

        public void Check()
        {
            runsPlayed = Saved.Count(runsPlayed);
            bestSeconds = Saved.Count(bestSeconds);
            bestRound = Saved.Count(bestRound);
            bestHordesCleared = Saved.Count(bestHordesCleared);
            bestScore = Saved.Count(bestScore);
            bestZombies = Saved.Count(bestZombies);
            totalZombies = Saved.Count(totalZombies);
            totalSeconds = Saved.Count(totalSeconds);
            totalResources = Saved.Count(totalResources);
        }
    }
}
