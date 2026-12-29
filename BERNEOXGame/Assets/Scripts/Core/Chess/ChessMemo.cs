using System;
using System.Linq;
using Berneox.Device;

namespace Berneox.Chess
{
    /// <summary>A game against a rival that was left halfway, to go on another day: what was moved is enough to put it back.</summary>
    [Serializable]
    public sealed class ChessMemo : ISaved
    {
        private const int MostMoves = 600;

        public string rival = string.Empty;
        public int side, luck, hints, regrets;
        public string moves = string.Empty;

        public ChessMemo() { }

        public ChessMemo(ChessGame game)
        {
            rival = game.Rival.Id;
            side = (int)game.Mine;
            luck = game.Luck;
            hints = game.HintsUsed;
            regrets = game.RegretsUsed;
            moves = string.Join(" ", game.Played.Select(p => p.Move.ToString()));
        }

        /// <summary>There is a game to go on with.</summary>
        public bool IsEmpty => string.IsNullOrEmpty(rival) || string.IsNullOrEmpty(moves);

        public void Check()
        {
            rival = rival ?? string.Empty;
            moves = moves ?? string.Empty;
            side = side == 1 ? 1 : 0;
            hints = Saved.Count(hints, ChessGame.MostHints);
            regrets = Saved.Count(regrets, ChessGame.MostRegrets);
        }

        /// <summary>The game as it was left, or null when what was written makes no sense or there is nothing left to play.</summary>
        public ChessGame Open()
        {
            ChessRival known = ChessRivals.All.FirstOrDefault(r => r.Id == rival);
            if (known == null || IsEmpty) return null;
            string[] all = moves.Split(' ');
            if (all.Length > MostMoves) return null;
            ChessGame game = new ChessGame(known, (ChessSide)side, luck);
            foreach (string each in all) if (each.Length < 4 || each.Length > 5 || !game.TryPlay(ChessMove.Parse(each))) return null;
            if (game.IsOver) return null;
            game.Remember(hints, regrets);
            return game;
        }
    }
}
