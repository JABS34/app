using System;
using System.Linq;
using Berneox.Choices;
using Berneox.Device;
using Berneox.Memory;
using Berneox.Piano;
using Berneox.Survival;
using Berneox.Trivia;

namespace Berneox.Progress
{
    /// <summary>Everything that this device remembers about its player, to measure medals and challenges.</summary>
    public sealed class PlayerRecords
    {
        public RunRecords Survival = new RunRecords();
        public PianoRecords Piano = new PianoRecords();
        public MemoryRecords Memory = new MemoryRecords();
        public TriviaRecords Trivia = new TriviaRecords();
        public ChoicesRecords Choices = new ChoicesRecords();

        public int BoardsSolved => Memory.timed.sizes.Concat(Memory.relaxed.sizes).Sum(s => s.timesSolved);
        /// <summary>Those of the boards that were solved, not the ones found in a board that was left.</summary>
        public int PairsSolved => (int)Math.Min(Saved.Most, Pairs(Memory.timed) + Pairs(Memory.relaxed));
        public int RightAnswers => Trivia.hits.Sum();
        public int TopicsCompleted => Choices.completed.Count(times => times > 0);

        private static long Pairs(MemoryModeRecords mode) => mode.sizes.Select((size, i) => (long)size.timesSolved * MemoryLevels.Sizes[i].Pairs).Sum();

        /// <summary>Whether a board of at least that size was solved without a single mistake.</summary>
        public bool SolvedCleanly(int smallestSize) =>
            Memory.timed.sizes.Skip(smallestSize).Concat(Memory.relaxed.sizes.Skip(smallestSize)).Any(s => s.timesSolved > 0 && s.fewestMistakes == 0);
    }
}
