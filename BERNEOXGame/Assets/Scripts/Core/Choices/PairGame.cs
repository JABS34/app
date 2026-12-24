using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Choices
{
    public enum PairStage
    {
        /// <summary>One of them chooses, and the other one does not look.</summary>
        Answer,
        /// <summary>The phone goes from hand to hand with everything covered.</summary>
        Pass,
        /// <summary>The other one says what was chosen.</summary>
        Guess,
        /// <summary>Both choices are in sight.</summary>
        Reveal,
        Finished
    }

    /// <summary>A decision of the game for two whose both choices are already in sight.</summary>
    public sealed class PairResult
    {
        internal PairResult(Dilemma dilemma, int answering, string answer, string guess, bool vowed, double seconds)
        {
            Dilemma = dilemma;
            Answering = answering;
            Answer = answer;
            Guess = guess;
            Vowed = vowed;
            Seconds = seconds;
        }

        public Dilemma Dilemma { get; }
        /// <summary>Who chose for real, 0 or 1.</summary>
        public int Answering { get; }
        public int Guessing => 1 - Answering;
        public string Answer { get; }
        public string Guess { get; }
        public bool IsHit => Answer == Guess;
        /// <summary>Whoever guessed put their hand in the fire for it.</summary>
        public bool Vowed { get; }
        /// <summary>How long the guess took.</summary>
        public double Seconds { get; }
        /// <summary>Hits in a row up to this one, of both together.</summary>
        public int Streak { get; internal set; }
        /// <summary>What is said about it, in big letters and in a sentence.</summary>
        public string Word { get; internal set; }
        public string Line { get; internal set; }
    }

    /// <summary>
    /// «¿Cuánto me conoces?», for two people with one phone. One chooses in secret, the other one guesses it, and
    /// whoever has just guessed chooses the next one: the phone changes hands once for each decision. What was
    /// chosen cannot be read from outside until both choices are uncovered.
    /// </summary>
    public sealed class PairGame
    {
        public const int Players = 2;
        /// <summary>Decisions that can be swapped for another one in a game.</summary>
        public const int Spares = 3;

        private readonly Random random;
        private readonly Queue<Dilemma> left;
        private readonly string[] names;
        private readonly PairLines lines;
        private readonly List<PairResult> results = new List<PairResult>();
        private readonly bool[] vowSpent = new bool[Players];
        private bool swappedToAnswer, swappedToGuess;
        private string secret;

        /// <param name="drawn">The decisions in their order. Those beyond a round are spares.</param>
        public PairGame(IEnumerable<Dilemma> drawn, string first, string second, int seed)
        {
            left = new Queue<Dilemma>(drawn);
            // Both guess the same number of times, or their results could not be compared.
            Count = Math.Min(left.Count, ChoicesDraw.DilemmasPerRound) / Players * Players;
            if (Count == 0) throw new ArgumentException("Faltan decisiones para dos", nameof(drawn));
            SparesLeft = Math.Min(Spares, left.Count - Count);
            random = new Random(seed);
            names = PairNames.Both(first, second);
            lines = new PairLines(random);
            Deal();
        }

        public PairStage Stage { get; private set; }
        /// <summary>Position of the current decision, from 0.</summary>
        public int Index { get; private set; }
        public int Count { get; }
        public int SparesLeft { get; private set; }
        public Dilemma Dilemma { get; private set; }
        /// <summary>Whose choice has to be guessed, 0 or 1. They take turns.</summary>
        public int Answering => Index % Players;
        public int Guessing => 1 - Answering;
        /// <summary>The two options in the order of whoever has the phone. It is drawn again for the guess, so the place of a finger tells nothing.</summary>
        public string Upper => Swapped ? Dilemma.second : Dilemma.first;
        public string Lower => Swapped ? Dilemma.first : Dilemma.second;
        private bool Swapped => Stage == PairStage.Answer ? swappedToAnswer : swappedToGuess;
        /// <summary>Only the decisions whose choices have been uncovered.</summary>
        public IReadOnlyList<PairResult> Results => results;
        /// <summary>The last one uncovered, or null.</summary>
        public PairResult Last => results.Count == 0 ? null : results[results.Count - 1];
        /// <summary>The hand is in the fire for the guess that comes.</summary>
        public bool IsVowed { get; private set; }
        /// <summary>Whoever is guessing still has the hand to put in the fire. Each one has it once in a game.</summary>
        public bool CanVow => Stage == PairStage.Guess && !vowSpent[Guessing];

        public string NameOf(int player) => names[player];

        // ---- Turns ---------------------------------------------------------------------------

        /// <summary>Another decision instead of this one, for whoever does not want to answer it.</summary>
        public bool Swap()
        {
            if (Stage != PairStage.Answer || SparesLeft == 0) return false;
            SparesLeft--;
            Deal();
            return true;
        }

        /// <summary>The secret choice. From here on nothing shows it until <see cref="Guess"/>.</summary>
        public bool Answer(Choice choice)
        {
            if (Stage != PairStage.Answer || !(Option(choice) is string option)) return false;
            secret = option;
            Stage = PairStage.Pass;
            return true;
        }

        /// <summary>The other one says that the phone is in their hands.</summary>
        public bool Take()
        {
            if (Stage != PairStage.Pass) return false;
            Stage = PairStage.Guess;
            return true;
        }

        /// <summary>Puts the hand in the fire for this guess, or takes it out. It changes nothing in the percentage.</summary>
        public bool Vow()
        {
            if (!CanVow) return false;
            IsVowed = !IsVowed;
            return true;
        }

        /// <param name="seconds">How long it took, without the pauses.</param>
        public bool Guess(Choice choice, double seconds = 0.0)
        {
            if (Stage != PairStage.Guess || !(Option(choice) is string option)) return false;
            PairResult result = new PairResult(Dilemma, Answering, secret, option, IsVowed, seconds > 0.0 ? seconds : 0.0);
            result.Streak = !result.IsHit ? 0 : Last == null ? 1 : Last.Streak + 1;
            if (IsVowed) vowSpent[Guessing] = true;
            lines.Tell(result, names[result.Guessing], names[result.Answering]);
            results.Add(result);
            secret = null;
            IsVowed = false;
            Stage = PairStage.Reveal;
            return true;
        }

        /// <summary>Goes to the next decision once both choices have been seen.</summary>
        public void Next()
        {
            if (Stage != PairStage.Reveal) return;
            if (Index + 1 == Count)
            {
                Stage = PairStage.Finished;
                PairResult about = Surprise ?? Hardest;
                Invitation = lines.Invite(names[about.Guessing], names[about.Answering]);
                return;
            }
            Index++;
            Stage = PairStage.Answer;
            Deal();
        }

        private void Deal()
        {
            Dilemma = left.Dequeue();
            swappedToAnswer = random.Next(2) == 0;
            swappedToGuess = random.Next(2) == 0;
        }

        private string Option(Choice choice) => choice == Choice.Upper ? Upper : choice == Choice.Lower ? Lower : null;

        // ---- Results -------------------------------------------------------------------------

        /// <summary>Choices of the other one that this player guessed.</summary>
        public int HitsOf(int player) => results.Count(r => r.Guessing == player && r.IsHit);
        /// <summary>Times that this player has guessed.</summary>
        public int GuessesOf(int player) => results.Count(r => r.Guessing == player);
        public int Hits => results.Count(r => r.IsHit);
        /// <summary>How well they know each other: hits of both out of everything they have guessed, and nothing else.</summary>
        public int Percent => results.Count == 0 ? 0 : (int)Math.Round(100.0 * Hits / results.Count);
        /// <summary>The guess for which this player put the hand in the fire, or null.</summary>
        public PairResult VowOf(int player) => results.FirstOrDefault(r => r.Vowed && r.Guessing == player);

        /// <summary>
        /// Where they differed most: a miss with the hand in the fire or, if there is none, the miss that was said with
        /// the least doubt. Null if they guessed everything.
        /// </summary>
        public PairResult Surprise => results.Where(r => !r.IsHit).OrderByDescending(r => r.Vowed).ThenBy(r => r.Seconds).FirstOrDefault();
        /// <summary>The hit that needed the longest thought, or null.</summary>
        public PairResult Hardest => results.Where(r => r.IsHit).OrderByDescending(r => r.Seconds).FirstOrDefault();
        /// <summary>At the end, something to begin to talk about that decision.</summary>
        public string Invitation { get; private set; }
    }
}
