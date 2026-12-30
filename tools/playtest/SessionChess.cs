using System.Collections.Generic;
using System.Linq;
using Berneox.Chess;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    public static partial class Program
    {
        /// <summary>The rivals, a game that is left halfway and goes on, and the first victory.</summary>
        private static void ChessWon()
        {
            Arrive();
            player.Tap("Ajedrez"); player.Wait(2f); Shoot("ajedrez_0_inicio");
            for (int i = 1; i <= 4; i++) { player.Wait(1.7f); Shoot("ajedrez_0_inicio_" + i); }
            player.Tap("Jugar"); player.Wait(3.4f);
            Expect(World.SceneName == "Chess", "Jugar abre Ajedrez");
            Shoot("ajedrez_1_portada");
            Expect(Player.Reads("Conejo") && Player.Shows("Siguiente rival") && !Player.Shows("Anterior"), "empieza por el rival más fácil");
            for (int i = 1; i < ChessRivals.Count; i++) { player.Tap("Siguiente rival"); player.Wait(1.2f); Shoot("ajedrez_1_rival_" + i); }
            Expect(Player.Reads("Coloso") && !Player.Shows("Siguiente rival"), "y termina por el Coloso");
            player.Tap(ChessRivals.All[0].Name); player.Wait(0.8f);

            // Against the Rabbit, with the advice of the game itself.
            player.Tap("Jugar"); player.Wait(1.2f);
            ChessGame game = ChessHand.Game;
            Expect(game.IsMyTurn && game.Mine == ChessSide.Light, "con las claras se empieza");
            Shoot("ajedrez_2_tablero");
            ChessHand.Touch(player, ChessSquare.Parse("e2")); player.Wait(0.3f); Shoot("ajedrez_3_elegida");
            Expect(ChessHand.Get<List<int>>("targets").Count == 2, "un peón puede avanzar una o dos casillas, y se ve");
            ChessHand.Touch(player, ChessSquare.Parse("a5"));
            Expect(ChessHand.Get<int>("chosen") == ChessSquare.None && game.Played.Count == 0, "tocar donde no puede ir la suelta");
            ChessHand.Move(player, ChessMove.Parse("e2e4"), true); player.Wait(0.6f); Shoot("ajedrez_4_piensa");
            Expect(game.Played.Count >= 1 && game.Played[0].Move.To == ChessSquare.Parse("e4"), "también se arrastra con el dedo");
            ChessHand.Settle(player); Shoot("ajedrez_5_responde");
            Expect(game.Played.Count == 2, "el rival contesta");
            player.Tap("Pista"); ChessHand.Settle(player); player.Wait(0.3f); Shoot("ajedrez_6_pista");
            Expect(game.HintsLeft == ChessGame.MostHints - 1 && Says("Prueba con"), "una pista señala una jugada y se gasta");
            player.Tap("Deshacer"); player.Wait(0.8f);
            Expect(game.Played.Count == 0 && game.IsMyTurn, "deshacer quita mi jugada y la suya");

            // It is left halfway and goes on another day.
            ChessHand.Move(player, ChessMove.Parse("d2d4")); ChessHand.Settle(player);
            string before = ChessHand.Board.Write();
            player.Tap("Pause"); player.Wait(0.3f); player.Tap("Salir al inicio"); player.Wait(0.3f); Shoot("ajedrez_7_salir");
            Expect(Says("La partida se guarda"), "salir no la pierde, y se dice");
            player.Tap("Aceptar"); player.Wait(2.2f); CollectGifts(false);
            player.Tap("Jugar"); player.Wait(3f); Shoot("ajedrez_8_seguir");
            player.Tap("Seguir la partida"); player.Wait(1.2f);
            game = ChessHand.Game;
            Expect(ChessHand.Board.Write() == before && game.HintsLeft == ChessGame.MostHints - 1, "la partida sigue donde estaba, con las mismas pistas");

            // Up to the end.
            ChessThinker thinker = new ChessThinker();
            int shots = 0;
            while (!game.IsOver)
            {
                ChessMove best = thinker.Think(new ChessBoard(game.Board), 3, 20000, 0, null).Move;
                int made = game.Played.Count;
                ChessHand.Move(player, best, made % 6 == 0);
                if (game.Played.Count == made) { Shoot("ajedrez_error"); Expect(false, "que " + best + " se juegue en " + game.Board.Write()); }
                if (!game.IsOver) ChessHand.Settle(player);
                if (game.Played.Count % 12 == 0 && shots < 4) Shoot("ajedrez_9_medio_" + shots++);
            }
            player.Wait(1.2f); Shoot("ajedrez_10_mate"); player.Wait(1f); Shoot("ajedrez_10b_mate"); player.Wait(1.6f); Shoot("ajedrez_11_resultado");
            Expect(game.HasWon, "se gana al Conejo en " + game.Played.Count + " jugadas de los dos");
            ChessRecords records = ChessScreen.LoadRecords();
            Expect(records.wins[0] == 1 && records.crowns[0] == 0 && records.gamesPlayed == 1, "la victoria cuenta, sin corona porque hubo ayuda");
            Expect(Player.Shows("Jugar contra el Cuervo") && Player.Reads("¡Ganaste!"), "el siguiente rival queda a un toque");

            player.Tap("Elegir rival"); player.Wait(0.8f); Shoot("ajedrez_11b_siguiente");
            Expect(Player.Reads("Conejo") && Player.Reads("1 victoria"), "y en la portada queda apuntada");
        }

        /// <summary>With the dark ones against the Colossus, moving as badly as possible: a defeat, a second chance and another defeat.</summary>
        private static void ChessLost()
        {
            Arrive(); BerneoxWallet.Current.gifts = 5;
            player.Tap("Ajedrez"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); player.Tap(ChessRivals.All[ChessRivals.Count - 1].Name); player.Wait(0.4f); player.Tap("Oscuras"); player.Wait(1f); Shoot("ajedrez_12_oscuras");
            player.Tap("Jugar"); ChessHand.Settle(player); player.Wait(1f); Shoot("ajedrez_13_oscuras_tablero");
            ChessGame game = ChessHand.Game;
            Expect(game.Mine == ChessSide.Dark && game.Played.Count == 1, "con las oscuras empieza el rival");
            while (!game.IsOver && game.Played.Count < 160)
            {
                ChessHand.Move(player, ChessHand.Blunder(game.Board));
                if (!game.IsOver) ChessHand.Settle(player);
            }
            player.Wait(3.4f); Shoot("ajedrez_14_perdida");
            Expect(game.End == ChessEnd.Checkmate && !game.HasWon && Player.Shows("No, gracias"), "el Coloso da mate, y seguir es una oferta con su «No, gracias»");
            if (Player.Shows("Usar 1 billete"))
            {
                int played = game.Played.Count;
                player.Tap("Usar 1 billete"); player.Wait(2.2f); Shoot("ajedrez_15_sigue");
                if (!game.IsOver)
                {
                    Expect(game.Played.Count < played && game.IsMyTurn, "se vuelve a cuando todavía se podía");
                    while (!game.IsOver && game.Played.Count < 200)
                    {
                        ChessHand.Move(player, ChessHand.Blunder(game.Board));
                        if (!game.IsOver) ChessHand.Settle(player);
                    }
                    player.Wait(3.4f);
                }
            }
            if (Player.Shows("No, gracias")) player.Tap("No, gracias");
            player.Wait(1.2f); Shoot("ajedrez_16_resultado");
            Expect(ChessScreen.LoadRecords().gamesPlayed == 1, "una partida se apunta una sola vez, aunque siga");

        }

        /// <summary>Five checkmates with a hint, a mistake and one that is not found; two people with one phone; and a pawn that gets to the end.</summary>
        private static void ChessMates()
        {
            Arrive();
            player.Tap("Ajedrez"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); player.Tap("Mates"); player.Wait(1f); Shoot("ajedrez_17_mates");
            player.Tap("Empezar"); player.Wait(1f); Shoot("ajedrez_18_mate_en_1");
            MateRun run = ChessHand.Run;
            ChessHand.Move(player, run.Way()); ChessHand.Settle(player); player.Wait(0.6f); Shoot("ajedrez_19_resuelto");
            Expect(run.Phase == MatePhase.Solved && run.Score > 0 && Player.Shows("Siguiente"), "un mate resuelto da sus puntos");
            ChessHand.Next(player);
            for (int tries = 0; tries < MateRun.Tries; tries++)
            {
                ChessHand.Settle(player);
                ChessMove right = run.Way();
                ChessHand.Move(player, run.Board.Moves().First(m => !m.Equals(right) && m.Promotion == ChessKind.None));
                player.Wait(0.4f);
                if (tries == 0) Shoot("ajedrez_20_fallo");
            }
            ChessHand.Settle(player, 40f); player.Wait(0.4f); Shoot("ajedrez_21_se_ensena");
            Expect(run.Phase == MatePhase.Shown && !run.Board.HasMoves, "tras tres fallos se enseña cómo era");
            ChessHand.Next(player);
            player.Tap("Pista"); ChessHand.Settle(player); player.Wait(0.3f); Shoot("ajedrez_22_pista");
            Expect(run.HasHint, "la pista de un mate se puede pedir");
            ChessHand.FinishMates(player);
            player.Wait(1.4f); Shoot("ajedrez_23_mates_resultado");
            Expect(run.Solved == 4 && ChessScreen.LoadRecords().matesSolved == 4 && ChessScreen.LoadRecords().bestRun == run.Score, "cuatro de cinco, apuntados");

            // Two people: the fastest checkmate there is.
            Fingers.PressBack(); player.Wait(0.5f); player.Tap("Con un amigo"); player.Wait(0.8f); Shoot("ajedrez_24_dos");
            Expect(Player.Shows("En este teléfono") && Player.Shows("En línea") && Player.Shows("Empezar"), "con un amigo se juega en este teléfono o en línea, y se empieza por este");
            player.Tap("Empezar"); player.Wait(1f);
            ChessGame game = ChessHand.Game;
            foreach (string each in new[] { "f2f3", "e7e5", "g2g4" }) { ChessHand.Move(player, ChessMove.Parse(each)); ChessHand.Settle(player); player.Wait(0.2f); }
            Shoot("ajedrez_25_gira");
            ChessHand.Move(player, ChessMove.Parse("d8h4")); player.Wait(4.5f); Shoot("ajedrez_26_dos_resultado");
            Expect(game.End == ChessEnd.Checkmate && Player.Reads("Ganan las oscuras"), "entre dos personas también hay jaque mate");

            // A pawn that gets to the end.
            player.Tap("Otra partida"); player.Wait(1f);
            foreach (string each in new[] { "a2a4", "b7b5", "a4b5", "a7a6", "b5a6", "c8b7", "a6b7", "h7h6" }) { ChessHand.Move(player, ChessMove.Parse(each)); ChessHand.Settle(player); }
            ChessHand.Touch(player, ChessSquare.Parse("b7")); ChessHand.Touch(player, ChessSquare.Parse("a8")); player.Wait(0.5f); Shoot("ajedrez_27_corona");
            Expect(Player.Shows("Dama") && Player.Shows("Caballo") && Player.Shows("Torre") && Player.Shows("Alfil"), "al llegar al final se elige en qué se convierte");
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(!Player.Shows("Dama") && ChessHand.Game.Played.Count == 8, "y se puede cambiar de idea");
            ChessHand.Touch(player, ChessSquare.Parse("b7")); ChessHand.Touch(player, ChessSquare.Parse("a8")); player.Wait(0.3f); player.Tap("Dama"); ChessHand.Settle(player); player.Wait(0.4f); Shoot("ajedrez_28_dama");
            Expect(ChessHand.Board.KindAt(ChessSquare.Parse("a8")) == ChessKind.Queen, "el peón ya es una dama");
            player.Tap("Deshacer"); ChessHand.Settle(player);
            Expect(ChessHand.Board.KindAt(ChessSquare.Parse("b7")) == ChessKind.Pawn, "y al deshacerlo vuelve a ser un peón");
            player.Tap("Pause"); player.Wait(0.3f); player.Tap("Salir al inicio"); player.Wait(0.3f); player.Tap("Aceptar"); player.Wait(2f); CollectGifts(false);

            player.Tap("Perfil"); player.Wait(1.2f); Shoot("ajedrez_29_perfil");
            player.Tap("Ajustes"); player.Tap("Más opciones"); player.Slide("Scroll", 900f); player.Tap("Borrar mis récords"); player.Tap("Toca otra vez para borrarlos");
            Expect(ChessScreen.LoadRecords().movesMade == 0, "borrar los récords incluye Ajedrez");
        }
    }
}
