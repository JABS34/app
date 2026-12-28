using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;

namespace Berneox.Piano
{
    /// <summary>Outcome of one game. The score is a local figure: it never grants COINS.</summary>
    [Serializable]
    public struct PianoResult
    {
        public string song;
        public PianoMode mode;
        public int score;
        public int keys;
        public int perfects;
        public int bestStreak;
        /// <summary>Times that the piece was played to the end.</summary>
        public int rounds;
        public int keysOfRound;
        /// <summary>Fevers lit, and those kept to the end.</summary>
        public int fevers, wholeFevers;
        /// <summary>Golden keys touched right on the line, and all those that came.</summary>
        public int golden, goldenSeen;
        /// <summary>How near to a fever the line got, from 0 to 100.</summary>
        public int nearest;
        /// <summary>Landscapes that the road went through, the first one included.</summary>
        public int landscapes;
        /// <summary>How far the road got.</summary>
        public int metres;

        /// <summary>Three stars, and after them three crowns that only the normal pace gives.</summary>
        public int Stars => Math.Min(mode == PianoMode.Calm ? PianoGame.StarRounds : PianoGame.MaximumStars, rounds);
        /// <summary>Perfect touches over all of them, from 0 to 100.</summary>
        public int Precision => keys == 0 ? 0 : (int)Math.Round(100.0 * perfects / keys);
    }

    [Flags]
    public enum PianoRecordKind
    {
        None = 0,
        Score = 1,
        Stars = 2,
        Streak = 4,
        Fever = 8,
        Golden = 16,
        Distance = 32
    }

    [Serializable]
    public sealed class PianoSongRecord
    {
        public string id;
        public int plays;
        public int bestScore;
        public int bestCalmScore;
        /// <summary>From 0 to 6: three stars and three crowns.</summary>
        public int stars;
        /// <summary>Most fevers, and most golden keys, in a single game.</summary>
        public int bestFevers, bestGolden;
        /// <summary>The farthest point of the road, in metres. A flag stands there in the next games.</summary>
        public int farthest, calmFarthest;

        /// <summary>Hours of road: nobody gets there.</summary>
        public const int MostMetres = 999999;

        public int Farthest(PianoMode mode) => mode == PianoMode.Calm ? calmFarthest : farthest;
        public int BestScore(PianoMode mode) => mode == PianoMode.Calm ? bestCalmScore : bestScore;
        public int PlainStars => Math.Min(PianoGame.StarRounds, stars);
        public int Crowns => Math.Max(0, stars - PianoGame.StarRounds);
    }

    /// <summary>
    /// Personal bests on this device, for each song. What is saved is the score that was seen, with what the fevers doubled:
    /// they and the golden keys follow the same rules in every game, so any two scores of a song can be compared.
    /// Stars and crowns only count times round, and no fever brings one nearer.
    /// </summary>
    [Serializable]
    public sealed class PianoRecords : ISaved
    {
        /// <summary>More than anybody can light or catch in a game: a fever takes some ten seconds of clean playing.</summary>
        public const int MostFevers = 999, MostGolden = 9999;

        public int gamesPlayed;
        public int totalKeys;
        public int bestStreak;
        /// <summary>Landscapes seen in any game. They always come in the same order, so their number says which ones.</summary>
        public int landscapes;
        public List<PianoSongRecord> songs = new List<PianoSongRecord>();

        /// <summary>Crowns do not count: songs open with stars, that both paces give.</summary>
        public int Stars => songs.Sum(s => s.PlainStars);
        public int Crowns => songs.Sum(s => s.Crowns);
        public int BestScore => songs.Count == 0 ? 0 : songs.Max(s => Math.Max(s.bestScore, s.bestCalmScore));
        public int SongsWithStars => songs.Count(s => s.stars > 0);
        public int SongsComplete => songs.Count(s => s.stars >= PianoGame.StarRounds);

        public bool IsOpen(PianoSong song) => Stars >= song.StarsToOpen;

        /// <summary>What is known of a song: a blank record when it has not been played.</summary>
        public PianoSongRecord Of(string song) => songs.FirstOrDefault(s => s.id == song) ?? new PianoSongRecord { id = song };

        /// <summary>Stores a finished game and reports the bests it beat. The first game only sets the baseline.</summary>
        public PianoRecordKind Register(PianoResult game)
        {
            PianoSongRecord song = Of(game.song);
            if (!songs.Contains(song)) songs.Add(song);
            PianoRecordKind beaten = PianoRecordKind.None;
            if (Improve(ref (game.mode == PianoMode.Calm ? ref song.bestCalmScore : ref song.bestScore), game.score)) beaten |= PianoRecordKind.Score;
            if (Improve(ref bestStreak, game.bestStreak)) beaten |= PianoRecordKind.Streak;
            if (Improve(ref song.bestFevers, game.fevers)) beaten |= PianoRecordKind.Fever;
            if (Improve(ref song.bestGolden, game.golden)) beaten |= PianoRecordKind.Golden;
            if (Improve(ref (game.mode == PianoMode.Calm ? ref song.calmFarthest : ref song.farthest), game.metres)) beaten |= PianoRecordKind.Distance;
            if (game.Stars > song.stars)
            {
                song.stars = game.Stars;
                beaten |= PianoRecordKind.Stars;
            }
            landscapes = Math.Max(landscapes, Math.Min(PianoRoute.Places, game.landscapes));
            song.plays++;
            gamesPlayed++;
            totalKeys += game.keys;
            return beaten;
        }

        public void Check()
        {
            gamesPlayed = Saved.Count(gamesPlayed);
            totalKeys = Saved.Count(totalKeys);
            bestStreak = Saved.Count(bestStreak);
            landscapes = Saved.Count(landscapes, PianoRoute.Places);
            songs = (songs ?? new List<PianoSongRecord>()).Where(s => s != null && PianoSongs.Find(s.id) != null).GroupBy(s => s.id).Select(g => g.First()).ToList();
            foreach (PianoSongRecord song in songs)
            {
                song.plays = Saved.Count(song.plays);
                song.bestScore = Saved.Count(song.bestScore);
                song.bestCalmScore = Saved.Count(song.bestCalmScore);
                song.stars = Saved.Count(song.stars, PianoGame.MaximumStars);
                song.bestFevers = Saved.Count(song.bestFevers, MostFevers);
                song.bestGolden = Saved.Count(song.bestGolden, MostGolden);
                song.farthest = Saved.Count(song.farthest, PianoSongRecord.MostMetres);
                song.calmFarthest = Saved.Count(song.calmFarthest, PianoSongRecord.MostMetres);
            }
        }

        private static bool Improve(ref int best, int value)
        {
            if (value <= best) return false;
            bool hadBaseline = best > 0;
            best = value;
            return hadBaseline;
        }
    }
}
