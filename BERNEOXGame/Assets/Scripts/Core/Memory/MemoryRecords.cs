using System;
using Berneox.Device;

namespace Berneox.Memory
{
    /// <summary>Outcome of one level. It is a local figure: it never grants COINS.</summary>
    [Serializable]
    public struct MemoryResult
    {
        public int level;
        public bool timed;
        public bool won;
        public int milliseconds;
        public int mistakes;
        /// <summary>Powers used in the level.</summary>
        public int powers;

        /// <summary>
        /// What is compared with the bests. Each power has its price in time and mistakes, so a board solved with help
        /// can be a record, but only by being better than one without it.
        /// </summary>
        public int RecordMilliseconds => milliseconds + powers * MemoryPowers.RecordMilliseconds;
        public int RecordMistakes => mistakes + powers * MemoryPowers.RecordMistakes;
    }

    [Flags]
    public enum MemoryRecordKind
    {
        None = 0,
        Time = 1,
        Mistakes = 2,
        Level = 4
    }

    [Serializable]
    public sealed class MemorySizeRecord
    {
        public int timesSolved;
        public int bestMilliseconds;
        public int fewestMistakes;
    }

    [Serializable]
    public sealed class MemoryModeRecords : ISaved
    {
        /// <summary>Nobody gets this far. It only keeps a damaged figure from breaking the next level.</summary>
        private const int LastLevel = 9999;

        public int highestLevel;
        public MemorySizeRecord[] sizes = CreateSizes();

        /// <summary>Level to play next: one more than the highest solved.</summary>
        public int NextLevel => highestLevel + 1;

        /// <summary>Stores a solved level and reports the bests it beat. The first time only sets the baseline.</summary>
        public MemoryRecordKind Register(MemoryResult game)
        {
            if (!game.won) return MemoryRecordKind.None;
            MemoryRecordKind beaten = MemoryRecordKind.None;
            MemorySizeRecord best = sizes[MemoryLevels.SizeIndex(game.level, game.timed)];
            bool first = best.timesSolved == 0;
            if (first || game.RecordMilliseconds < best.bestMilliseconds)
            {
                best.bestMilliseconds = game.RecordMilliseconds;
                if (!first) beaten |= MemoryRecordKind.Time;
            }
            if (first || game.RecordMistakes < best.fewestMistakes)
            {
                best.fewestMistakes = game.RecordMistakes;
                if (!first) beaten |= MemoryRecordKind.Mistakes;
            }
            best.timesSolved++;
            if (game.level > highestLevel)
            {
                highestLevel = game.level;
                beaten |= MemoryRecordKind.Level;
            }
            return beaten;
        }

        public void Check()
        {
            highestLevel = Saved.Count(highestLevel, LastLevel);
            MemorySizeRecord[] whole = CreateSizes();
            for (int i = 0; i < whole.Length && sizes != null && i < sizes.Length; i++)
            {
                if (sizes[i] == null) continue;
                whole[i].timesSolved = Saved.Count(sizes[i].timesSolved);
                whole[i].bestMilliseconds = Saved.Count(sizes[i].bestMilliseconds);
                whole[i].fewestMistakes = Saved.Count(sizes[i].fewestMistakes);
            }
            sizes = whole;
        }

        private static MemorySizeRecord[] CreateSizes()
        {
            MemorySizeRecord[] created = new MemorySizeRecord[MemoryLevels.Sizes.Length];
            for (int i = 0; i < created.Length; i++) created[i] = new MemorySizeRecord();
            return created;
        }
    }

    /// <summary>Personal bests on this device, apart for playing with and without a time limit.</summary>
    [Serializable]
    public sealed class MemoryRecords : ISaved
    {
        public MemoryModeRecords timed = new MemoryModeRecords();
        public MemoryModeRecords relaxed = new MemoryModeRecords();
        /// <summary>The powers in hand. Whoever comes from an older version simply has none yet.</summary>
        public MemoryPouch pouch = new MemoryPouch();

        public MemoryModeRecords For(bool withLimit) => withLimit ? timed : relaxed;
        public MemoryRecordKind Register(MemoryResult game) => For(game.timed).Register(game);

        public void Check()
        {
            timed = timed ?? new MemoryModeRecords();
            relaxed = relaxed ?? new MemoryModeRecords();
            pouch = pouch ?? new MemoryPouch();
            timed.Check();
            relaxed.Check();
            pouch.Check();
        }
    }
}
