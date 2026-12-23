using System;
using Berneox.Device;

namespace Berneox.Reflex
{
    /// <summary>Outcome of one game. The score is a local figure: it never grants COINS.</summary>
    [Serializable]
    public struct ReflexResult
    {
        public ReflexMode mode;
        public int score;
        public int hits;
        public int mistakes;
        public int bestStreak;
        public int averageReactionMs;

        /// <summary>Hits over everything that was decided, from 0 to 100.</summary>
        public int Accuracy => hits + mistakes == 0 ? 0 : (int)Math.Round(100.0 * hits / (hits + mistakes));
    }

    [Flags]
    public enum ReflexRecordKind
    {
        None = 0,
        Score = 1,
        Reaction = 2,
        Accuracy = 4,
        Streak = 8
    }

    [Serializable]
    public sealed class ReflexModeRecords : ISaved
    {
        /// <summary>Averages need this many hits: two lucky touches are not a record.</summary>
        public const int HitsForAverages = 10;

        public int gamesPlayed;
        public int bestScore;
        /// <summary>0 while no game has reached enough hits.</summary>
        public int bestReactionMs;
        public int bestAccuracy;
        public int bestStreak;

        /// <summary>Stores a finished game and reports the bests it beat. The first game only sets the baseline.</summary>
        public ReflexRecordKind Register(ReflexResult game)
        {
            ReflexRecordKind beaten = ReflexRecordKind.None;
            if (Improve(ref bestScore, game.score)) beaten |= ReflexRecordKind.Score;
            if (Improve(ref bestStreak, game.bestStreak)) beaten |= ReflexRecordKind.Streak;
            if (game.hits >= HitsForAverages)
            {
                if (Improve(ref bestAccuracy, game.Accuracy)) beaten |= ReflexRecordKind.Accuracy;
                if (bestReactionMs == 0 || game.averageReactionMs < bestReactionMs)
                {
                    if (bestReactionMs > 0) beaten |= ReflexRecordKind.Reaction;
                    bestReactionMs = game.averageReactionMs;
                }
            }
            gamesPlayed++;
            return beaten;
        }

        public void Check()
        {
            gamesPlayed = Saved.Count(gamesPlayed);
            bestScore = Saved.Count(bestScore);
            bestReactionMs = Saved.Count(bestReactionMs);
            bestAccuracy = Saved.Count(bestAccuracy, 100);
            bestStreak = Saved.Count(bestStreak);
        }

        private static bool Improve(ref int best, int value)
        {
            if (value <= best) return false;
            bool hadBaseline = best > 0;
            best = value;
            return hadBaseline;
        }
    }

    /// <summary>Personal bests on this device, apart for each mode.</summary>
    [Serializable]
    public sealed class ReflexRecords : ISaved
    {
        public ReflexModeRecords normal = new ReflexModeRecords();
        public ReflexModeRecords calm = new ReflexModeRecords();

        public ReflexModeRecords For(ReflexMode mode) => mode == ReflexMode.Calm ? calm : normal;
        public ReflexRecordKind Register(ReflexResult game) => For(game.mode).Register(game);

        public void Check()
        {
            normal = normal ?? new ReflexModeRecords();
            calm = calm ?? new ReflexModeRecords();
            normal.Check();
            calm.Check();
        }
    }
}
