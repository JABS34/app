using System;
using System.Diagnostics;
using Berneox.Chess;
using Berneox.Duels;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

namespace Berneox.Playtest
{
    /// <summary>
    /// Chess with a friend who has their own phone, against the real rooms of the server on this machine. The other phone runs
    /// the same rules as this one, without a screen.
    /// </summary>
    public static partial class Program
    {
        private sealed class OtherPhone
        {
            public DuelRoom Room;
            public ChessMatch Match;
            /// <summary>Its calls do not get anywhere.</summary>
            public bool IsAway;
            public ChessNews News;

            public OtherPhone(string code) => Room = DuelRoom.Join(code, new string('f', 32), BerneoxDuels.Editions());
            public OtherPhone(Challenge game) => Room = DuelRoom.Open(game, new string('f', 32));

            public void Tick(float seconds)
            {
                Room.Tick(seconds);
                DuelCall call = IsAway ? null : Room.Next();
                if (call != null)
                {
                    (int _, string body) = UnityWebRequest.Post(JsonUtility.ToJson(call));
                    Room.Hear(JsonUtility.FromJson<DuelAnswer>(body));
                }
                if (Room.Phase == DuelPhase.Meeting) Room.GetReady();
                if (Room.Phase == DuelPhase.Playing && Match == null) Match = new ChessMatch(Room);
                if (Match != null) News |= Match.Listen();
            }

            public void Leave() => UnityWebRequest.Post(JsonUtility.ToJson(Room.Leave()));
        }

        private static OtherPhone friend;

        /// <summary>Time goes by for the two phones, until something happens.</summary>
        private static void Both(Func<bool> until, string what, float most = 12f)
        {
            for (float t = 0f; t < most; t += 0.1f)
            {
                player.Wait(0.1f);
                friend.Tick(0.1f);
                if (until()) return;
            }
            Shoot("linea_error");
            Expect(false, what);
        }

        private static void Both(float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.1f) { player.Wait(0.1f); friend.Tick(0.1f); }
        }

        private static ChessGame Here => ChessHand.Game;
        private static bool IsSame => Here.Board.Write() == friend.Match.Game.Board.Write();

        /// <summary>A move of whoever has the turn, until both phones have it.</summary>
        private static void Exchange(params string[] moves)
        {
            foreach (string each in moves)
            {
                int before = Here.Played.Count;
                if (Here.IsMyTurn) ChessHand.Move(player, ChessMove.Parse(each));
                else Expect(friend.Match.TryPlay(ChessMove.Parse(each)), "el amigo juega " + each);
                Both(() => Here.Played.Count == before + 1 && IsSame && !ChessHand.Table.IsMoving && ChessHand.Get<ChessMatch>("match").IsSettled, "la jugada " + each + " llega al otro teléfono");
            }
        }

        private static void ChessOnline(int seed)
        {
            using (Process rooms = OpenServer())
            {
                try
                {
                    Host();
                    Guest();
                }
                finally { rooms.StandardInput.Close(); }
            }
        }

        private static void Host()
        {
            Arrive();
            player.Tap("Ajedrez"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f);
            player.Tap("Con un amigo"); player.Wait(0.8f); Shoot("linea_0_telefono");
            player.Tap("En línea"); player.Wait(0.8f); Shoot("linea_1_en_linea");
            Expect(Player.Shows("Crear sala") && Player.Shows("Escribir un código") && !Player.Shows("Empezar"), "en línea se crea una sala o se escribe un código");
            player.Tap("Crear sala"); player.Wait(0.8f); Shoot("linea_2_sala");
            Expect(Player.Reads("Código de la sala") && Player.Reads("Ajedrez, una partida entera"), "la sala dice a qué se juega y enseña su código");
            GUIUtility.systemCopyBuffer = string.Empty;
            player.Tap("Enviar a un amigo"); player.Wait(0.1f);
            Expect(ChallengeCode.Find(GUIUtility.systemCopyBuffer, out string code) == CodeKind.Room && GUIUtility.systemCopyBuffer.Contains("¿Jugamos al ajedrez"), "la invitación invita a una partida: " + GUIUtility.systemCopyBuffer.Replace('\n', ' '));
            Fingers.PressBack(); player.Wait(0.5f);
            Expect(!DuelPage.IsOpen && Player.Shows("Crear sala") && DuelLink.Room == null, "atrás cierra la sala y vuelve al ajedrez");
            player.Tap("Crear sala"); player.Wait(0.8f);
            player.Tap("Enviar a un amigo"); player.Wait(0.1f);
            ChallengeCode.Find(GUIUtility.systemCopyBuffer, out code);

            // The host has gone to another app to send it: the friend comes in all the same.
            Time.Slept(70f);
            friend = new OtherPhone(code);
            Both(() => Player.Reads("A la vez"), "al entrar el amigo se pasa a la mesa");
            Both(0.8f); Shoot("linea_3_espera");
            bool begins = Player.Reads("Te tocan las claras.");
            Expect(begins || Player.Reads("Te tocan las oscuras."), "antes de empezar se sabe con qué piezas se juega");
            Both(() => Says("Empieza en"), "los dos listos: cuenta atrás");
            Shoot("linea_4_cuenta");
            Both(() => ChessHand.Screen != null && ChessHand.Get<ChessMatch>("match") != null && friend.Match != null, "y empieza");
            Both(1.5f); Shoot("linea_5_mesa");
            Expect((Here.Mine == ChessSide.Light) == begins && friend.Match.Game.Mine != Here.Mine, "cada uno tiene su lado, el que se dijo");
            Expect(Says(Here.IsMyTurn ? "Tu turno" : "Juega tu amigo"), "se dice a quién le toca");
            Expect(Player.Shows("Ofrecer tablas") && Player.Shows("Rendirse") && !Player.Shows("Pista") && !Player.Shows("Deshacer"), "sin pistas ni deshacer: tablas o rendirse");

            Exchange("e2e4", "e7e5", "g1f3"); Shoot("linea_6_jugadas");
            Exchange("b8c6");

            // A draw that is offered, and one that is not wanted.
            friend.Match.OfferDraw();
            Both(() => Player.Shows("Aceptar tablas"), "si el amigo ofrece tablas, se puede aceptar");
            Both(0.4f); Shoot("linea_7_tablas");
            player.Tap("Seguir jugando");
            Both(() => friend.News.HasFlag(ChessNews.Declined), "decir que no le llega");
            Both(0.5f);
            Expect(Player.Shows("Ofrecer tablas") && !Here.IsOver, "y la partida sigue");

            // A tunnel in the middle of a move.
            if (!Here.IsMyTurn) Exchange(Here.Mine == ChessSide.Dark ? "f1c4" : "d7d6");
            UnityWebRequest.IsCut = true;
            int count = Here.Played.Count;
            ChessMove mine = Here.Mine == ChessSide.Light ? ChessMove.Parse("f1c4") : ChessMove.Parse("d7d6");
            ChessHand.Move(player, mine);
            Both(25f); Shoot("linea_8_tunel");
            Expect(Here.Played.Count == count + 1 && friend.Match.Game.Played.Count == count && Says("Sin conexión"), "sin conexión la jugada se ve aquí y se dice que todavía no llega");
            UnityWebRequest.IsCut = false;
            Both(() => IsSame, "al volver, la jugada llega sola");
            Both(1f);
            Expect(!Says("Sin conexión"), "y el aviso se va");

            // The menu does not stop anything.
            player.Tap("Pause"); Both(0.4f); Shoot("linea_9_menu");
            Expect(Player.Reads("La partida sigue") && !Player.Shows("Empezar de nuevo"), "el menú no para la partida, y lo dice");
            if (!Here.IsMyTurn)
            {
                count = Here.Played.Count;
                friend.Match.TryPlay(friend.Match.Game.Allowed[0]);
                Both(() => Here.Played.Count == count + 1, "con el menú abierto también llegan sus jugadas");
            }
            player.Tap("Continuar"); Both(0.6f);

            // The friend gives up, and wants another one.
            friend.Match.Resign();
            Both(() => Here.IsOver, "si el amigo se rinde, la partida acaba");
            Both(4f); Shoot("linea_10_gana");
            Expect(Player.Reads("¡Ganaste!") && Player.Reads("Tu amigo se rindió") && ChessScreen.LoadRecords().gamesWon == 1, "y cuenta como una victoria");
            friend.Match.AskAgain();
            Both(() => Player.Reads("¡Tu amigo quiere la revancha!"), "se ve que quiere la revancha");
            Both(0.4f); Shoot("linea_11_revancha");
            ChessSide side = Here.Mine;
            player.Tap("Revancha");
            Both(() => !Here.IsOver && !friend.Match.Game.IsOver, "y empieza otra");
            Both(1.5f); Shoot("linea_12_otra");
            Expect(Here.Mine != side && Here.Played.Count == 0, "con los lados cambiados");

            // The fastest checkmate, up to the page of the results in both.
            Exchange("f2f3", "e7e5", "g2g4");
            if (Here.IsMyTurn) ChessHand.Move(player, ChessMove.Parse("d8h4")); else friend.Match.TryPlay(ChessMove.Parse("d8h4"));
            Both(() => friend.Match.Game.IsOver && Here.IsOver, "el jaque mate acaba en los dos");
            Both(1.2f); Shoot("linea_13_mate"); Both(3.4f); Shoot("linea_14_resultado");
            Expect(friend.Match.Game.End == ChessEnd.Checkmate && friend.Match.MyWins + friend.Match.TheirWins == 2, "y el marcador va por dos partidas");

            // The friend goes away.
            friend.Leave();
            Both(() => Player.Reads("Tu amigo ya se fue."), "si se va, se dice y no se espera");
            Both(0.3f); Shoot("linea_15_se_fue");
            player.Tap("Revancha"); player.Wait(1f);
            Expect(Player.Shows("Crear sala"), "y se puede crear otra sala");
            Fingers.PressBack(); player.Wait(2f); CollectGifts(false);
        }

        /// <summary>The other way round: the code comes from the friend, and this player leaves halfway.</summary>
        private static void Guest()
        {
            friend = new OtherPhone(BerneoxDuels.NewTogether(DuelGame.Chess));
            for (int i = 0; i < 20 && friend.Room.Code.Length == 0; i++) friend.Tick(0.1f);
            // It is written from the page of another game, and leads to the board.
            player.Tap("Piano"); player.Wait(1f); player.Tap("Retos"); player.Wait(0.5f); player.Tap("Escribir un código"); player.Wait(0.4f);
            GUIUtility.systemCopyBuffer = DuelWords.InviteToRoom(friend.Room.Code, friend.Room.Game);
            player.Tap("Pegar"); player.Wait(0.2f); player.Tap("Empezar");
            Both(() => World.SceneName == "Chess", "el código de una sala de ajedrez lleva al tablero", 20f);
            Both(() => friend.Match != null && ChessHand.Screen != null && ChessHand.Get<ChessMatch>("match") != null, "y empieza", 20f);
            Both(1f);
            Exchange("d2d4", "d7d5", "c1f4");
            if (Here.Mine == ChessSide.Dark) Exchange("g8f6");
            player.Tap("Rendirse"); Both(0.4f); Shoot("linea_16_rendirse");
            Expect(Player.Reads("¿Rendirte?") && Player.Shows("Cancelar"), "rendirse se pregunta");
            player.Tap("Cancelar"); Both(0.3f);
            player.Tap("Pause"); Both(0.3f); player.Tap("Salir al inicio"); Both(0.4f); Shoot("linea_17_salir");
            Expect(Says("Si sales, tu amigo gana esta partida."), "salir es perderla, y se dice");
            player.Tap("Aceptar");
            Both(() => friend.Match.Game.IsOver, "y al otro teléfono le llega");
            Expect(friend.Match.Game.End == ChessEnd.Left && friend.Match.Game.HasWon, "gana el que se queda");
            player.Wait(2f);
            Expect(World.SceneName == "BERNEOXHub", "se vuelve al inicio");
        }
    }
}
