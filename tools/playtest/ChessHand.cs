using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using Berneox.Chess;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    /// <summary>A hand that plays on the board of chess: it touches the squares where they are seen on the screen.</summary>
    internal static class ChessHand
    {
        private const BindingFlags Inside = BindingFlags.NonPublic | BindingFlags.Instance;
        private const int FingerId = 41;

        public static ChessScreen Screen => UnityEngine.Object.FindAnyObjectByType<ChessScreen>();
        public static T Get<T>(string field) => (T)typeof(ChessScreen).GetField(field, Inside).GetValue(Screen);
        public static ChessGame Game => Get<ChessGame>("game");
        public static MateRun Run => Get<MateRun>("run");
        public static ChessTable Table => Get<ChessTable>("table");
        public static ChessBoard Board => Run != null ? Run.Board : Game.Board;
        private static bool IsThinking => Get<object>("thought") != null;

        public static Vector2 At(int square, float height = 0.05f)
        {
            Transform board = (Transform)typeof(ChessTable).GetField("board", Inside).GetValue(Table);
            return Camera.main.WorldToScreenPoint(board.TransformPoint(new Vector3((float)ChessReach.X(square), 0.42f + height, (float)ChessReach.Z(square))));
        }

        /// <summary>Until nobody thinks and nothing moves. What is thought apart takes real time.</summary>
        public static void Settle(Player player, float most = 20f)
        {
            for (float t = 0f; t < most; t += 0.05f)
            {
                player.Wait(0.05f);
                if (Screen == null) return;
                bool waits = Game != null && Run == null && !Game.IsOver && !Game.IsMyTurn;
                if (!IsThinking && !Table.IsMoving && !waits) return;
                if (IsThinking) Thread.Sleep(2);
            }
            throw new InvalidOperationException("el ajedrez no deja de pensar");
        }

        public static void Touch(Player player, int square)
        {
            string hit = Fingers.Press(FingerId, At(square));
            if (hit != "Board") throw new InvalidOperationException("Al tocar " + ChessSquare.Name(square) + " en " + At(square) + " el dedo cae en " + (hit ?? "el mundo"));
            player.Wait(0.05f);
            Fingers.Lift(FingerId);
            player.Wait(0.05f);
        }

        /// <summary>A move with two touches, or taking the piece with the finger.</summary>
        public static void Move(Player player, ChessMove move, bool drags = false)
        {
            if (drags)
            {
                Vector2 from = At(move.From), to = At(move.To);
                Fingers.Press(FingerId, from);
                player.Wait(0.05f);
                for (int i = 1; i <= 6; i++) { Fingers.Move(FingerId, Vector2.Lerp(from, to, i / 6f)); player.Wait(0.03f); }
                Fingers.Lift(FingerId);
                player.Wait(0.05f);
            }
            else
            {
                Touch(player, move.From);
                Touch(player, move.To);
            }
            if (move.Promotion == ChessKind.None) return;
            player.Wait(0.3f);
            string name = ChessWords.Name(move.Promotion);
            player.Tap(char.ToUpperInvariant(name[0]) + name.Substring(1));
            player.Wait(0.05f);
        }

        /// <summary>One checkmate after another, all of them right but those that are asked to go wrong.</summary>
        public static void FinishMates(Player player, Func<int, bool> fails = null)
        {
            string before = null;
            while (Run != null && Run.Phase != MatePhase.Finished)
            {
                Settle(player);
                string now = Run.Index + " " + Run.Phase + " " + Run.TriesLeft + " " + Run.MovesLeft + " " + Run.Board.Write();
                if (now == before) throw new InvalidOperationException("el mate no avanza: " + now + ", había que jugar " + (Run.Phase == MatePhase.Solving ? Run.Way().ToString() : "nada"));
                before = now;
                if (Run.Phase == MatePhase.Solving)
                {
                    int index = Run.Index;
                    ChessMove right = Run.Way();
                    bool wrong = fails != null && fails(index);
                    Move(player, wrong ? Run.Board.Moves().First(m => !m.Equals(right) && !MateSolver.Holds(new ChessBoard(Run.Board), m, Run.MovesLeft)) : right);
                    Settle(player);
                }
                else Next(player);
            }
        }

        public static void Next(Player player)
        {
            Settle(player);
            player.Wait(0.2f);
            player.Tap(Run.Index + 1 == Run.Count ? "Ver resultado" : "Siguiente");
            player.Wait(0.4f);
        }

        /// <summary>A move of somebody who does not know how to play: the one that is best for the other.</summary>
        public static ChessMove Blunder(ChessBoard board)
        {
            ChessMove worst = default;
            int least = int.MaxValue;
            ChessThinker thinker = new ChessThinker();
            foreach (ChessMove each in board.Moves())
            {
                ChessBoard next = new ChessBoard(board);
                next.Make(each);
                if (!next.HasMoves) continue;
                int value = -thinker.Think(next, 1, 400, 0, null).Value;
                if (value >= least) continue;
                least = value;
                worst = each;
            }
            return worst.IsNone ? board.Moves()[0] : worst;
        }
    }
}
