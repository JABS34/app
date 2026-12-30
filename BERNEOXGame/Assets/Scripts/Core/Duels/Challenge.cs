using System;
using System.Collections.Generic;
using Berneox.Piano;

namespace Berneox.Duels
{
    /// <summary>The games in which a friend can be challenged. The number travels in the codes: new ones go at the end.</summary>
    public enum DuelGame { Zombie, Piano, Memory, Chess }

    /// <summary>
    /// A game that two people play from the same beginning, and what one of them did in it. It fits in a code that
    /// can be read aloud: no server is needed, and it says nothing about who plays.
    /// </summary>
    public readonly struct Challenge : IEquatable<Challenge>
    {
        public const int Games = 4, MostVariant = 255, MostSeed = 65535, MostEdition = 15;
        /// <summary>The mark of whoever did not finish the board. It loses against any other.</summary>
        public const int Unfinished = 131071;
        public const int MostMark = Unfinished - 1;

        public readonly DuelGame Game;
        /// <summary>The song and its way, the level and its clock… Each game knows its own.</summary>
        public readonly int Variant;
        /// <summary>With the same one the cards, the checkmates or the keys come out the same.</summary>
        public readonly int Seed;
        /// <summary>The contents of the version. With other checkmates it would not be the same game.</summary>
        public readonly int Edition;
        /// <summary>Points or tenths of a second.</summary>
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
        public static Challenge OfChess(int seed, int edition, int points = 0) => new Challenge(DuelGame.Chess, 0, seed, edition, Fit(points, MostMark));

        /// <summary>A whole game of chess between the two, move by move. It only makes sense at the same time.</summary>
        public static Challenge OfChessGame(int seed, int edition) => new Challenge(DuelGame.Chess, 1, seed, edition);

        /// <summary>The same game, with what somebody did in it.</summary>
        public Challenge With(int mark) => new Challenge(Game, Variant, Seed, Edition, mark);

        /// <summary>Whether both play on the same board, and not each one their own game.</summary>
        public bool IsMatch => Game == DuelGame.Chess && Variant == 1;
        public int Hordes => Variant;
        public PianoSong Song => PianoSongs.All[Variant / 2];
        public PianoMode Mode => Variant % 2 == 1 ? PianoMode.Calm : PianoMode.Normal;
        public int Level => Variant / 2;
        public bool Timed => Variant % 2 == 1;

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
                    case DuelGame.Chess: return Variant <= 1;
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
}
