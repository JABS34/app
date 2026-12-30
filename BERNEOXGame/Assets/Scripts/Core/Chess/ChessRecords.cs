using System;
using System.Linq;
using Berneox.Device;

namespace Berneox.Chess
{
    [Flags]
    public enum ChessRecordKind
    {
        None = 0,
        /// <summary>The first victory against somebody.</summary>
        Rival = 1,
        /// <summary>The first victory against somebody without hints and without taking anything back.</summary>
        Crown = 2,
        Score = 4,
        Streak = 8
    }

    /// <summary>What this device remembers about how somebody plays chess. Nothing here grants COINS.</summary>
    [Serializable]
    public sealed class ChessRecords : ISaved
    {
        public int gamesPlayed;
        public int gamesWon;
        /// <summary>Victories against each rival, and those without any help.</summary>
        public int[] wins = new int[ChessRivals.All.Count];
        public int[] crowns = new int[ChessRivals.All.Count];
        /// <summary>The fewest moves in which each rival has been beaten, or 0.</summary>
        public int[] shortest = new int[ChessRivals.All.Count];
        public int movesMade;
        public int piecesTaken;
        public int runsPlayed;
        public int matesSolved;
        public int bestRun;
        public int bestStreak;

        public void Check()
        {
            gamesPlayed = Saved.Count(gamesPlayed);
            gamesWon = Math.Min(gamesPlayed, Saved.Count(gamesWon));
            wins = Saved.Counts(wins, ChessRivals.All.Count);
            crowns = Saved.Counts(crowns, ChessRivals.All.Count);
            shortest = Saved.Counts(shortest, ChessRivals.All.Count);
            for (int i = 0; i < wins.Length; i++) crowns[i] = Math.Min(crowns[i], wins[i]);
            movesMade = Saved.Count(movesMade);
            piecesTaken = Saved.Count(piecesTaken);
            runsPlayed = Saved.Count(runsPlayed);
            matesSolved = Saved.Count(matesSolved);
            bestRun = Saved.Count(bestRun);
            bestStreak = Saved.Count(bestStreak, MateRun.Order.Count);
        }

        /// <summary>Rivals that have been beaten at least once.</summary>
        public int RivalsBeaten => wins.Count(w => w > 0);
        public int Crowns => crowns.Count(c => c > 0);
        /// <summary>The place of the easiest rival that has not been beaten yet, or that of the last one.</summary>
        public int NextRival
        {
            get
            {
                int next = Array.FindIndex(wins, w => w == 0);
                return next < 0 ? wins.Length - 1 : next;
            }
        }

        /// <summary>A game that has ended, or that has been left: what was moved and taken in it counts the same.</summary>
        public ChessRecordKind Register(ChessGame game)
        {
            foreach (ChessPlayed each in game.Played)
            {
                if (!game.IsFriendly && each.Side != game.Mine) continue;
                movesMade++;
                if (each.Taken != ChessKind.None) piecesTaken++;
            }
            // Whoever leaves halfway has not played it, but whoever stayed has won it.
            if (!game.IsOver || game.End == ChessEnd.GivenUp && !game.HasWon) return ChessRecordKind.None;
            gamesPlayed++;
            if (!game.HasWon) return ChessRecordKind.None;
            gamesWon++;
            int rival = ChessRivals.All.ToList().IndexOf(game.Rival), turns = (game.Played.Count + 1) / 2;
            if (rival < 0) return ChessRecordKind.None;
            ChessRecordKind beaten = wins[rival] == 0 ? ChessRecordKind.Rival : ChessRecordKind.None;
            wins[rival]++;
            if (shortest[rival] == 0 || turns < shortest[rival]) shortest[rival] = turns;
            if (!game.IsAlone) return beaten;
            if (crowns[rival] == 0) beaten |= ChessRecordKind.Crown;
            crowns[rival]++;
            return beaten;
        }

        /// <summary>The five checkmates, finished.</summary>
        public ChessRecordKind Register(MateRun run)
        {
            ChessRecordKind beaten = ChessRecordKind.None;
            // The first one only sets the mark.
            if (bestRun > 0 && run.Score > bestRun) beaten |= ChessRecordKind.Score;
            if (runsPlayed > 0 && run.BestStreak > bestStreak) beaten |= ChessRecordKind.Streak;
            runsPlayed++;
            matesSolved += run.Solved;
            bestRun = Math.Max(bestRun, run.Score);
            bestStreak = Math.Max(bestStreak, run.BestStreak);
            return beaten;
        }
    }
}
