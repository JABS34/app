using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Choices
{
    public enum Choice { None, Upper, Lower, Skipped }

    /// <summary>One dilemma of a round, with its options in the order of this round.</summary>
    public sealed class ChoicesTurn
    {
        public ChoicesTurn(Dilemma dilemma, bool swapped)
        {
            Dilemma = dilemma;
            Upper = swapped ? dilemma.second : dilemma.first;
            Lower = swapped ? dilemma.first : dilemma.second;
        }

        public Dilemma Dilemma { get; }
        public string Upper { get; }
        public string Lower { get; }
        public Choice Choice { get; internal set; }
        /// <summary>How long it took to choose, without the pauses.</summary>
        public double Seconds { get; internal set; }
        /// <summary>The chosen option, or null when it was skipped.</summary>
        public string Chosen => Choice == Choice.Upper ? Upper : Choice == Choice.Lower ? Lower : null;
        /// <summary>The option left behind, or null when it was skipped.</summary>
        public string Rejected => Choice == Choice.Upper ? Lower : Choice == Choice.Lower ? Upper : null;
    }

    /// <summary>A round of ¿Qué prefieres? There is no score: only what was chosen.</summary>
    public sealed class ChoicesGame
    {
        private readonly List<ChoicesTurn> turns;

        public ChoicesGame(IEnumerable<Dilemma> dilemmas, int seed)
        {
            Random random = new Random(seed);
            turns = dilemmas.Select(d => new ChoicesTurn(d, random.Next(2) == 0)).ToList();
        }

        public IReadOnlyList<ChoicesTurn> Turns => turns;
        /// <summary>Position of the current dilemma, from 0.</summary>
        public int Index { get; private set; }
        public int Count => turns.Count;
        public ChoicesTurn Current => turns[Index];
        public bool IsFinished { get; private set; }
        public int Chosen => turns.Count(t => t.Chosen != null);
        /// <summary>How many must be chosen for the round to count: half of them.</summary>
        public int Needed => (Count + 1) / 2;
        /// <summary>Skipping is always fine, but whoever skips almost all of them has not played a round.</summary>
        public bool IsPlayed => Chosen >= Needed;

        /// <summary>Settles the current dilemma once. Returns false when it was already settled.</summary>
        /// <param name="seconds">How long it took, without the pauses.</param>
        public bool Choose(Choice choice, double seconds = 0.0)
        {
            if (IsFinished || choice == Choice.None || Current.Choice != Choice.None) return false;
            Current.Choice = choice;
            Current.Seconds = seconds > 0.0 ? seconds : 0.0;
            return true;
        }

        /// <summary>Goes to the next dilemma once the current one is settled.</summary>
        public void Next()
        {
            if (Current.Choice == Choice.None) return;
            if (Index + 1 == Count) IsFinished = true;
            else Index++;
        }
    }
}
