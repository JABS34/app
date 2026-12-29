using System;
using System.Collections.Generic;
using Berneox.Choices;
using Berneox.Piano;

namespace Berneox.Duels
{
    /// <summary>The games in which a friend can be challenged. The number travels in the codes: new ones go at the end.</summary>
    public enum DuelGame { Zombie, Piano, Memory, Trivia, Choices }

    /// <summary>
    /// A game that two people play from the same beginning, and what one of them did in it. It fits in a code that
    /// can be read aloud: no server is needed, and it says nothing about who plays.
    /// </summary>
    public readonly struct Challenge : IEquatable<Challenge>
    {
        public const int Games = 5, MostVariant = 255, MostSeed = 65535, MostEdition = 15;
        /// <summary>The mark of whoever did not finish the board. It loses against any other.</summary>
        public const int Unfinished = 131071;
        public const int MostMark = Unfinished - 1;

        public readonly DuelGame Game;
        /// <summary>The song and its way, the level and its clock, the category… Each game knows its own.</summary>
        public readonly int Variant;
        /// <summary>With the same one the cards, the questions or the keys come out the same.</summary>
        public readonly int Seed;
        /// <summary>The contents of the version. With other questions it would not be the same game.</summary>
        public readonly int Edition;
        /// <summary>Points, tenths of a second or answers.</summary>
        public readonly int Mark;

        public Challenge(DuelGame game, int variant, int seed, int edition, int mark = 0)
        {
            Game = game;
            Variant = variant;
            Seed = seed & MostSeed;
            Edition = edition & MostEdition;
            Mark = mark;
        }

        public static Challenge OfZombie(int hordes, int seed, int edition, int points = 0) => new Challenge(DuelGame.Zombie, Fit(hordes, MostVariant), seed, edition, Fit(points, MostMark));
        public static Challenge OfPiano(PianoSong song, PianoMode mode, int seed, int edition, int points = 0) =>
            new Challenge(DuelGame.Piano, IndexOf(song) * 2 + (mode == PianoMode.Calm ? 1 : 0), seed, edition, Fit(points, MostMark));
        public static Challenge OfMemory(int level, bool timed, int seed, int edition, int milliseconds = 0) =>
            new Challenge(DuelGame.Memory, Fit(level, MostVariant / 2) * 2 + (timed ? 1 : 0), seed, edition, Fit(milliseconds / 100, MostMark));
        public static Challenge OfTrivia(bool timed, int seed, int edition, int points = 0) => new Challenge(DuelGame.Trivia, timed ? 1 : 0, seed, edition, Fit(points, MostMark));
        public static Challenge OfChoices(int category, int seed, int edition, int answers = 0) => new Challenge(DuelGame.Choices, category - DilemmaCategories.All, seed, edition, answers);

        /// <summary>The same game, with what somebody did in it.</summary>
        public Challenge With(int mark) => new Challenge(Game, Variant, Seed, Edition, mark);

        public int Hordes => Variant;
        public PianoSong Song => PianoSongs.All[Variant / 2];
        public PianoMode Mode => Variant % 2 == 1 ? PianoMode.Calm : PianoMode.Normal;
        public int Level => Variant / 2;
        public bool Timed => Variant % 2 == 1;
        public int Category => Variant + DilemmaCategories.All;

        /// <summary>Whether it is something that this version can play.</summary>
        public bool IsSane
        {
            get
            {
                if (Variant < 0 || Variant > MostVariant || Mark < 0 || Mark > MostMark) return false;
                switch (Game)
                {
                    case DuelGame.Zombie: return true;
                    case DuelGame.Piano: return Variant / 2 < PianoSongs.All.Count;
                    case DuelGame.Memory: return Level >= 1;
                    case DuelGame.Trivia: return Variant <= 1;
                    case DuelGame.Choices: return Variant <= DilemmaCategories.Count && Mark < DuelAnswers.All;
                    default: return false;
                }
            }
        }

        /// <summary>Whether both begin the same game, whatever each one did.</summary>
        public bool IsSameGame(Challenge other) => Game == other.Game && Seed == other.Seed && Edition == other.Edition && (Variant == other.Variant || Game == DuelGame.Zombie);

        public bool Equals(Challenge other) => Game == other.Game && Variant == other.Variant && Seed == other.Seed && Edition == other.Edition && Mark == other.Mark;
        public override bool Equals(object other) => other is Challenge challenge && Equals(challenge);
        public override int GetHashCode() => ((int)Game * 397 ^ Variant) * 397 ^ Seed ^ Mark << 8;

        /// <summary>The number of some contents: the same for whoever has the same ones in the same order.</summary>
        public static int EditionOf(IEnumerable<string> ids)
        {
            uint sum = 2166136261;
            foreach (string id in ids)
            {
                foreach (char sign in id) sum = (sum ^ sign) * 16777619;
                sum = (sum ^ '\n') * 16777619;
            }
            return (int)((sum ^ sum >> 13 ^ sum >> 24) & MostEdition);
        }

        private static int Fit(int value, int most) => value < 0 ? 0 : value > most ? most : value;

        private static int IndexOf(PianoSong song)
        {
            for (int i = 0; i < PianoSongs.All.Count; i++) if (PianoSongs.All[i] == song) return i;
            throw new ArgumentException("Nobody knows this song", nameof(song));
        }
    }

    /// <summary>The ten answers of ¿Qué prefieres? in one number, to know in how many two people agree.</summary>
    public static class DuelAnswers
    {
        /// <summary>Three things can happen with each one of the ten: the first option, the second, or none.</summary>
        public const int All = 59049;

        public static int Write(IReadOnlyList<ChoicesTurn> turns)
        {
            if (turns.Count != ChoicesDraw.DilemmasPerRound) throw new ArgumentException("It takes a whole round", nameof(turns));
            int whole = 0;
            for (int i = turns.Count - 1; i >= 0; i--) whole = whole * 3 + (turns[i].Choice == Choice.Upper ? 1 : turns[i].Choice == Choice.Lower ? 2 : 0);
            return whole;
        }

        public static Choice[] Read(int mark)
        {
            Choice[] answers = new Choice[ChoicesDraw.DilemmasPerRound];
            for (int i = 0; i < answers.Length; i++, mark /= 3) answers[i] = mark % 3 == 1 ? Choice.Upper : mark % 3 == 2 ? Choice.Lower : Choice.Skipped;
            return answers;
        }

        /// <summary>Those that both answered, and those in which they chose the same.</summary>
        public static int Agreed(int mine, int theirs, out int both)
        {
            Choice[] one = Read(mine), other = Read(theirs);
            int same = both = 0;
            for (int i = 0; i < one.Length; i++)
            {
                if (one[i] == Choice.Skipped || other[i] == Choice.Skipped) continue;
                both++;
                if (one[i] == other[i]) same++;
            }
            return same;
        }
    }
}
