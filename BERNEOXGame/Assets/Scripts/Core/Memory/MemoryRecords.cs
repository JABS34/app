using System;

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
    public sealed class MemoryModeRecords
    {
        public int highestLevel;
        public MemorySizeRecord[] sizes = CreateSizes();

        /// <summary>Level to play next: one more than the highest solved.</summary>
        public int NextLevel => highestLevel + 1;

        /// <summary>Stores a solved level and reports the bests it beat. The first time only sets the baseline.</summary>
        public MemoryRecordKind Register(MemoryResult game)
        {
            if (!game.won) return MemoryRecordKind.None;
            MemoryRecordKind beaten = MemoryRecordKind.None;
            MemorySizeRecord best = sizes[MemoryLevels.SizeIndex(game.level)];
            bool first = best.timesSolved == 0;
            if (first || game.milliseconds < best.bestMilliseconds)
            {
                best.bestMilliseconds = game.milliseconds;
                if (!first) beaten |= MemoryRecordKind.Time;
            }
            if (first || game.mistakes < best.fewestMistakes)
            {
                best.fewestMistakes = game.mistakes;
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

        private static MemorySizeRecord[] CreateSizes()
        {
            MemorySizeRecord[] created = new MemorySizeRecord[MemoryLevels.Sizes.Length];
            for (int i = 0; i < created.Length; i++) created[i] = new MemorySizeRecord();
            return created;
        }
    }

    /// <summary>Personal bests on this device, apart for playing with and without a time limit.</summary>
    [Serializable]
    public sealed class MemoryRecords
    {
        public MemoryModeRecords timed = new MemoryModeRecords();
        public MemoryModeRecords relaxed = new MemoryModeRecords();

        public MemoryModeRecords For(bool withLimit) => withLimit ? timed : relaxed;
        public MemoryRecordKind Register(MemoryResult game) => For(game.timed).Register(game);
    }
}
