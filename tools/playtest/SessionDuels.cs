using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Berneox.Choices;
using Berneox.Duels;
using Berneox.Memory;
using Berneox.Piano;
using Berneox.Survival;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

namespace Berneox.Playtest
{
    /// <summary>
    /// The challenges: a mark that is left and its code, the same game with that code, and two at the same time against the
    /// real rooms of the server, that run on this machine. The other phone is a script that only knows how to call.
    /// </summary>
    public static partial class Program
    {
        private static void Challenges(int seed)
        {
            System.Random hand = new System.Random(seed);
            Arrive();
            Expect(Player.Shows("Retos") && Player.Shows("Jugar"), "los retos están junto al botón de jugar");
            Shoot("retos_0_inicio");
            player.Tap("Retos"); player.Wait(0.8f); Shoot("retos_1_pagina");
            Expect(Player.Shows("Escribir un código") && Player.Shows("Dejar mi marca"), "la página ofrece escribir un código y dejar una marca");
            Expect(!UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b => b.name == "Jugar los dos a la vez").interactable, "sin servidor, jugar a la vez no se puede tocar, y en desarrollo se dice");
            Codes();

            // Without a server a player does not even see it.
            UnityEngine.Debug.isDebugBuild = false;
            Fingers.PressBack(); player.Wait(0.4f); player.Tap("Retos"); player.Wait(0.5f);
            Expect(!Player.Shows("Jugar los dos a la vez"), "en la versión para jugadores, sin servidor no se ofrece jugar en línea");
            UnityEngine.Debug.isDebugBuild = true;
            Fingers.PressBack(); player.Wait(0.4f);
            Expect(!DuelPage.IsOpen, "atrás cierra los retos");
            player.ChoosesBoons = false;

            ChallengePiano(hand);
            ChallengeMemory();
            ChallengeTrivia();
            ChallengeChoices();
            ChallengeZombie();
            using (Process rooms = OpenServer())
            {
                try { Together(hand); }
                finally { rooms.StandardInput.Close(); }
            }
        }

        /// <summary>The letters of a code: what is wrong is said, a whole message is understood, and nothing begins by itself.</summary>
        private static void Codes()
        {
            player.Tap("Escribir un código"); player.Wait(0.5f); Shoot("retos_2_teclado");
            GUIUtility.systemCopyBuffer = "Hola, ¿qué tal?";
            player.Tap("Pegar"); player.Wait(0.2f);
            Expect(Player.Reads("No hay ningún código copiado."), "un mensaje sin código no hace nada raro");
            string good = ChallengeCode.Write(Challenge.OfTrivia(true, 77, TriviaScreen.Edition, 900));
            string bad = good.Substring(0, 11) + (good[11] == '2' ? '3' : '2');
            foreach (char letter in bad) player.Tap(letter.ToString());
            Expect(Player.Reads("Ese código no existe"), "una letra equivocada se nota");
            Shoot("retos_2b_equivocado");
            player.Tap("Borrar"); player.Tap(good[11].ToString()); player.Wait(0.1f);
            Expect(Player.Reads("Trivia con tiempo") && Player.Reads("Supera 900 puntos."), "con el código se ve qué se juega y qué hay que superar");
            Shoot("retos_2c_trivia");
            string old = ChallengeCode.Write(Challenge.OfTrivia(true, 77, TriviaScreen.Edition + 1, 900));
            GUIUtility.systemCopyBuffer = "Te reto en BERNEOX.\nCódigo: " + ChallengeCode.Show(old);
            player.Tap("Pegar"); player.Wait(0.1f);
            Expect(Says("Ese reto es de otra versión"), "con otras preguntas no se puede jugar el mismo reto, y se dice");
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(DuelPage.IsOpen && Player.Shows("Escribir un código"), "atrás vuelve a la página de los retos");
        }

        /// <summary>From the start screen, with the game chosen among the round pictures.</summary>
        private static void Make(string game)
        {
            player.Tap("Retos"); player.Wait(0.5f);
            player.Tap(game); player.Wait(0.2f);
            player.Tap("Dejar mi marca");
            player.Wait(3f);
        }

        /// <summary>Copies the message, as somebody who has received it would, and goes into its game.</summary>
        private static Challenge Accept(string message)
        {
            Expect(ChallengeCode.Find(message, out string code) == CodeKind.Challenge && ChallengeCode.TryRead(code, out _), "el mensaje lleva un código que se entiende: " + message.Replace('\n', ' '));
            ChallengeCode.TryRead(code, out Challenge duel);
            // It is the phone of the friend, that has not seen this game yet.
            BerneoxDuels.DeleteLog();
            GUIUtility.systemCopyBuffer = message;
            player.Tap("Retos"); player.Wait(0.4f);
            player.Tap("Escribir un código"); player.Wait(0.4f);
            player.Tap("Pegar"); player.Wait(0.1f);
            Expect(Player.Reads(DuelWords.What(duel)), "se ve qué se va a jugar: " + DuelWords.What(duel));
            player.Tap("Empezar"); player.Wait(3f);
            return duel;
        }

        private static string Sent()
        {
            GUIUtility.systemCopyBuffer = string.Empty;
            player.Tap(Player.Shows("Enviar a un amigo") ? "Enviar a un amigo" : "Devolver el reto"); player.Wait(0.2f);
            Expect(Player.Reads("Copiado. Pégalo en un mensaje"), "donde no hay lista para compartir, se copia y se dice");
            return GUIUtility.systemCopyBuffer;
        }

        private static void GoHome()
        {
            if (!Player.Shows("Volver al inicio")) { Fingers.PressBack(); player.Wait(0.5f); }
            player.Tap(Player.Shows("Volver al inicio") ? "Volver al inicio" : "Volver"); player.Wait(1.8f);
            Expect(World.SceneName == "BERNEOXHub", "se vuelve al inicio");
            CollectGifts(false);
        }

        private static void ChallengePiano(System.Random hand)
        {
            Make("Piano");
            Expect(World.SceneName == "Piano" && Player.Reads("Tu reto"), "dejar una marca abre el juego en su página");
            Shoot("retos_3_piano");
            player.Tap("Empezar"); player.Wait(0.6f);
            PianoGame game = Rules<PianoScreen, PianoGame>();
            List<(int, double)> keys = new List<(int, double)>();
            game.Touched += key => { if (keys.Count < 30) keys.Add((key.Lane, key.Start)); };
            Perform(game, hand, () => game.Keys >= 30);
            Slip(game, hand);
            Expect(game.Phase == PianoPhase.Finished, "la partida acaba");
            player.Wait(2.2f);
            Expect(!Player.Shows("No, gracias") && Player.Reads("Tu reto está listo"), "en un reto no se ofrece seguir, y al acabar está el código");
            Shoot("retos_4_listo");
            string message = Sent();
            int mark = game.Score;
            Expect(message.Contains(mark + " puntos"), "el mensaje dice la marca: " + mark);
            player.Tap("Ver mi partida"); player.Wait(0.8f); Shoot("retos_5_partida");
            Expect(Player.Shows("Retar a un amigo"), "también se puede retar desde los resultados");
            player.Tap("Retar a un amigo"); player.Wait(0.5f); Shoot("retos_5b_tarjeta");
            Expect(Player.Reads("Reta a un amigo"), "la tarjeta enseña el código");
            Fingers.PressBack(); player.Wait(0.3f);
            GoHome();

            // The friend, with less luck, and then with more.
            Accept(message);
            Shoot("retos_6_te_retan");
            player.Tap("Empezar"); player.Wait(0.5f);
            PianoGame theirs = Rules<PianoScreen, PianoGame>();
            List<(int, double)> same = new List<(int, double)>();
            theirs.Touched += key => { if (same.Count < 30) same.Add((key.Lane, key.Start)); };
            Perform(theirs, hand, () => theirs.Keys >= 12);
            Shoot("retos_7_carrera");
            player.Tap("Pause"); player.Wait(0.3f);
            Expect(!Player.Shows("Empezar de nuevo"), "en un reto no se empieza de nuevo a medias");
            player.Tap("Continuar"); player.Wait(0.3f);
            Slip(theirs, hand);
            player.Wait(2.2f);
            Expect(Player.Reads("Esta vez no") && Player.Reads(DuelWords.Mark(DuelGame.Piano, mark)), "se ve quién ganó y con cuánto");
            Shoot("retos_8_perdido");
            Expect(PianoScreen.LoadRecords().gamesPlayed == 2, "la primera vez cuenta");
            player.Tap("Intentar otra vez"); player.Wait(0.5f); player.Tap("Empezar"); player.Wait(0.5f);
            theirs = Rules<PianoScreen, PianoGame>();
            theirs.Touched += key => { if (same.Count < 30) same.Add((key.Lane, key.Start)); };
            same.Clear();
            Perform(theirs, hand, () => theirs.Score > mark + 40);
            Expect(same.SequenceEqual(keys), "son las mismas teclas, una por una");
            Shoot("retos_9_por_delante");
            Slip(theirs, hand);
            player.Wait(2.2f);
            Expect(Player.Reads("¡Ganaste el reto!") && Says("Ya habías jugado este reto"), "repetido se puede ganar, pero no cuenta para los récords");
            Expect(PianoScreen.LoadRecords().gamesPlayed == 2, "y no se apunta");
            Shoot("retos_10_ganado");
            Expect(Sent().Contains(theirs.Score + " puntos"), "se puede devolver con la marca nueva");
            player.Tap("Ver mi partida"); player.Wait(0.6f);
            player.Tap("Elegir canción"); player.Wait(0.5f); player.Tap("Empezar"); player.Wait(0.5f);
            Expect(UnityEngine.Object.FindAnyObjectByType<DuelTrack>() == null, "jugar otra vez ya es una partida normal");
            player.Tap("Pause"); player.Tap("Salir al inicio"); player.Wait(0.3f);
            if (Player.Shows("Aceptar")) player.Tap("Aceptar");
            player.Wait(1.8f);
            CollectGifts(false);
        }

        /// <summary>Goes on until a mistake ends the game. During a fever it would not.</summary>
        private static void Slip(PianoGame game, System.Random hand)
        {
            for (int tries = 0; tries < 6 && game.Phase != PianoPhase.Finished; tries++)
            {
                // While the music waits, a touch in the wrong place is forgiven.
                Perform(game, hand, () => false, 1);
                Perform(game, hand, () => Free(game) >= 0 && !game.Fever.IsOn);
                Finger(Free(game), 0.9);
                World.Tick(1f / 60f);
            }
            Expect(game.Phase == PianoPhase.Finished, "un fallo acaba la partida");
        }

        private static void ChallengeMemory()
        {
            Make("Memory");
            Expect(World.SceneName == "Memory" && Player.Reads("Tu reto"), "Memory también");
            player.Tap("Empezar"); player.Wait(4f);
            MemoryGame game = Rules<MemoryScreen, MemoryGame>();
            int[] board = Enumerable.Range(0, game.Size.Cards).Select(game.DrawingOf).ToArray();
            SolveMemory(game);
            player.Wait(2.6f);
            Expect(Player.Reads("Tu reto está listo"), "con el tablero resuelto hay reto");
            Shoot("retos_11_memory_listo");
            string message = Sent();
            player.Tap("Ver mi partida"); player.Wait(0.8f); Shoot("retos_12_memory_partida");
            GoHome();
            Accept(message);
            player.Tap("Empezar"); player.Wait(4f);
            MemoryGame theirs = Rules<MemoryScreen, MemoryGame>();
            Expect(board.SequenceEqual(Enumerable.Range(0, theirs.Size.Cards).Select(theirs.DrawingOf)), "las cartas están en el mismo sitio");
            // The clock does not run until the first card.
            FindPair(theirs); player.Wait(3f); Shoot("retos_13_memory_carrera");
            SolveMemory(theirs);
            player.Wait(2.6f);
            Expect(Player.Reads("Esta vez no"), "quien tarda más pierde");
            Shoot("retos_14_memory_perdido");
            player.Tap("Ver mi partida"); player.Wait(0.8f);
            GoHome();
        }

        private static void ChallengeTrivia()
        {
            Make("Trivia");
            player.Tap("Empezar"); player.Wait(0.6f);
            TriviaGame game = Rules<TriviaScreen, TriviaGame>();
            List<string> asked = new List<string>();
            FinishTrivia(game, null);
            player.Wait(0.8f);
            Expect(Player.Reads("Tu reto está listo"), "Trivia deja su marca");
            string message = Sent();
            player.Tap("Ver mi partida"); player.Wait(0.8f); Shoot("retos_15_trivia_partida");
            GoHome();
            Accept(message);
            player.Tap("Empezar"); player.Wait(0.6f);
            TriviaGame theirs = Rules<TriviaScreen, TriviaGame>();
            for (int i = 0; theirs.Phase != TriviaPhase.Finished; i++)
            {
                if (theirs.Phase == TriviaPhase.Choosing) player.Tap("Libro 1");
                asked.Add(theirs.Question.id);
                player.Wait(0.2f);
                if (i == 3) Shoot("retos_16_trivia_carrera");
                player.Tap("Answer " + ((theirs.RightAnswer + (i == 4 ? 1 : 0)) % 4 + 1));
                player.Tap(theirs.Index + 1 == theirs.Count ? "Ver resultados" : "Siguiente");
            }
            player.Wait(0.8f);
            Expect(asked.SequenceEqual(game.Questions.Select(q => q.id)), "son las mismas preguntas en el mismo orden");
            Expect(Player.Reads("Esta vez no"), "con un fallo se pierde contra quien no tuvo ninguno");
            Shoot("retos_17_trivia_perdido");
            player.Tap("Ver mi partida"); player.Wait(0.8f);
            GoHome();
        }

        private static void ChallengeChoices()
        {
            Make("¿Qué prefieres?");
            Shoot("retos_18_choices");
            player.Tap("Empezar"); player.Wait(0.6f);
            ChoicesGame game = Rules<ChoicesScreen, ChoicesGame>();
            string[] mine = game.Turns.Select(t => t.Dilemma.id).ToArray();
            FinishRound(game);
            player.Wait(0.8f);
            string message = Sent();
            Expect(message.StartsWith("¿Pensamos igual?"), "el mensaje pregunta si piensan igual");
            player.Tap("Ver mi partida"); player.Wait(0.6f);
            GoHome();
            Accept(message);
            player.Tap("Empezar"); player.Wait(0.6f);
            ChoicesGame theirs = Rules<ChoicesScreen, ChoicesGame>();
            Expect(mine.SequenceEqual(theirs.Turns.Select(t => t.Dilemma.id)), "son las mismas decisiones");
            while (!theirs.IsFinished)
            {
                // The same as before in all but three, and one that is left.
                bool upper = theirs.Index % 2 == 0 != theirs.Index < 3;
                player.Tap(theirs.Index == 5 ? "Saltar" : upper ? "Upper" : "Lower");
                player.Wait(0.9f);
            }
            player.Wait(1.2f);
            Expect(Player.Reads("Coinciden en 6 de 9"), "se cuentan las que coinciden, sin las que alguien saltó");
            Shoot("retos_19_coinciden");
            player.Tap("Enviar mis respuestas"); player.Wait(0.2f);
            player.Tap("Ver mi partida"); player.Wait(0.6f);
            GoHome();
        }

        private static void ChallengeZombie()
        {
            Make("Zombie Survival");
            player.Wait(0.5f);
            Expect(World.SceneName == "ZombiePrototype", "Zombie Survival empieza sin más");
            Screen.Resize(2400, 1080, 100f);
            player.Wait(0.5f);
            SurvivalSession s = SurvivalSession.Current;
            BoonId[] cards = s.Boons.Offer.ToArray();
            Expect(cards.Length == 3 && s.Duel != null, "los dones salen de la semilla del reto");
            Fall(s, 1);
            Expect(Player.Reads("Reta a un amigo"), "al caer, el código espera");
            Shoot("retos_20_zombie_tarjeta");
            string message = Sent();
            int mark = s.CurrentResult().Score;
            Fingers.PressBack(); player.Wait(0.3f); Shoot("retos_21_zombie_partida");
            Expect(Player.Shows("Jugar otra vez") && Player.Shows("Retar a un amigo"), "debajo están los resultados de siempre");
            player.Tap("Volver al inicio"); player.Wait(2f);
            player.Wait(0.5f);
            CollectGifts(false);
            Accept(message);
            Screen.Resize(2400, 1080, 100f); player.Wait(0.8f);
            s = SurvivalSession.Current;
            Expect(s.Boons.Offer.SequenceEqual(cards), "a los dos les salen las mismas cartas");
            Shoot("retos_22_zombie_carrera");
            Fall(s, 3);
            Expect(Player.Reads("¡Ganaste el reto!") && Says("contra " + mark), "el título dice quién ganó");
            Shoot("retos_23_zombie_ganado");
            player.Tap("Intentar otra vez"); player.Wait(3f); player.Wait(1f);
            Expect(SurvivalSession.Current != s && SurvivalSession.Current.Duel != null, "intentarlo otra vez es el mismo reto");
            LeaveForest();
        }

        /// <summary>Takes down so many zombies and then falls.</summary>
        private static void Fall(SurvivalSession s, int zombies)
        {
            if (BoonPanel.Current != null) player.ChooseBoon();
            player.Wait(0.5f);
            s.Horde.enabled = false;
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, s.Player.transform.position.y, -3f);
            s.Movement.Teleport(stand);
            for (int i = 0; i < zombies; i++)
            {
                PrototypeZombieEnemy one = Put(s, ZombieKind.Walker, stand + new Vector3(0f, 0f, 2f));
                player.Wait(0.1f);
                one.TakeDamage(1000f, s.Player.transform.position, 0.5f);
                player.Wait(0.3f);
            }
            // Just after choosing a boon nobody is hurt.
            for (int i = 0; i < 60 && s.Player.IsAlive; i++) { s.Player.TakeDamage(1000f); player.Wait(0.05f); }
            player.Wait(4.5f);
        }

        private static void LeaveForest()
        {
            if (BoonPanel.Current != null) player.ChooseBoon();
            player.Tap("Pause"); player.Wait(0.3f);
            player.Tap("Salir al inicio"); player.Wait(0.2f);
            player.Tap("Aceptar"); player.Wait(2f);
            Screen.Resize(1080, Tall, 0f); player.Wait(0.5f);
            CollectGifts(false);
        }

        // ---- At the same time ----------------------------------------------------------------

        private static Process OpenServer()
        {
            string script = Path.Combine(SceneFile.Project, "../tools/playtest/rooms.mjs");
            Process server = Process.Start(new ProcessStartInfo("node", '"' + Path.GetFullPath(script) + '"') { RedirectStandardInput = true, RedirectStandardOutput = true });
            UnityWebRequest.Real = server.StandardOutput.ReadLine() ?? throw new InvalidOperationException("El servidor de prueba no arranca: node tools/playtest/rooms.mjs");
            UnityWebRequest.Known = "https://retos.invalid/";
            BerneoxWallet.Keys.duels = UnityWebRequest.Known;
            return server;
        }

        /// <summary>The other phone.</summary>
        private sealed class Friend
        {
            private readonly string key = new string('f', 32);
            public string Room;
            public DuelAnswer Heard;
            private readonly DuelCall call = new DuelCall { action = "tell" };

            public DuelAnswer Say(DuelCall what)
            {
                what.key = key;
                (int status, string body) = UnityWebRequest.Post(JsonUtility.ToJson(what));
                Heard = JsonUtility.FromJson<DuelAnswer>(body);
                if (status < 400) Room = Heard.room;
                return Heard;
            }
            public DuelAnswer Open(Challenge game) => Say(new DuelCall { action = "open", game = (int)game.Game, variant = game.Variant, seed = game.Seed, edition = game.Edition });
            public DuelAnswer Join(string room) => Say(new DuelCall { action = "join", room = room, editions = BerneoxDuels.Editions() });
            public DuelAnswer Tell(int step, int mark, bool done = false)
            {
                call.room = Room;
                call.ready = true;
                call.step = step;
                call.mark = mark;
                call.done = done;
                return Say(call);
            }
            public void Leave() => Say(new DuelCall { action = "leave", room = Room });
        }

        private static void Together(System.Random hand)
        {
            // This phone opens the room, and the other one comes in.
            player.Tap("Retos"); player.Wait(0.5f);
            player.Tap("Piano"); player.Wait(0.2f);
            player.Tap("Jugar los dos a la vez"); player.Wait(0.6f);
            Expect(Player.Reads("Código de la sala") && Player.Reads("Esperando a que entre tu amigo…"), "se crea la sala y se espera");
            Shoot("retos_30_sala");
            GUIUtility.systemCopyBuffer = string.Empty;
            player.Tap("Enviar a un amigo"); player.Wait(0.1f);
            Expect(ChallengeCode.Find(GUIUtility.systemCopyBuffer, out string code) == CodeKind.Room, "la invitación lleva el código de la sala");
            player.Wait(6f);
            Friend friend = new Friend();
            Expect(string.IsNullOrEmpty(friend.Join(code).error), "el amigo entra con él");
            for (float t = 0f; t < 8f && World.SceneName != "Piano"; t += 0.1f) player.Wait(0.1f);
            player.Wait(1.5f);
            Expect(World.SceneName == "Piano" && Player.Reads("A la vez"), "los dos van al juego");
            Shoot("retos_31_espera");
            friend.Tell(0, 0);
            for (float t = 0f; t < 8f && !Says("Empieza en"); t += 0.1f) player.Wait(0.1f);
            Expect(Says("Empieza en"), "con los dos listos hay cuenta atrás");
            Shoot("retos_32_cuenta");
            PianoGame game = null;
            for (float t = 0f; t < 6f && (game = Rules<PianoScreen, PianoGame>()) == null; t += 0.1f) player.Wait(0.1f);
            Expect(game != null && game.Phase == PianoPhase.Waiting, "y empieza sola");
            friend.Tell(20, 120);
            Perform(game, hand, () => game.Keys >= 16);
            Expect(DuelLink.Room.TheirMark == 120, "se ve cómo va el otro");
            Shoot("retos_33_carrera");
            DuelAnswer heard = friend.Tell(30, 200);
            Expect(heard.step > 0 && heard.mark > 0, "y el otro ve cómo va este: " + heard.mark);

            // A tunnel: the game does not notice, and it comes back.
            UnityWebRequest.IsCut = true;
            int before = game.Keys;
            Perform(game, hand, () => game.Keys >= before + 60);
            Expect(DuelLink.Room.IsShaky && game.Phase == PianoPhase.Playing, "sin conexión se sigue jugando");
            Shoot("retos_34_sin_conexion");
            UnityWebRequest.IsCut = false;
            Perform(game, hand, () => !DuelLink.Room.IsShaky);
            Expect(friend.Tell(31, 210).mark > heard.mark, "al volver, el otro se entera de lo que se hizo");
            Slip(game, hand);
            player.Wait(2.5f);
            Expect(Player.Reads("Terminaste primero"), "quien acaba antes espera al otro");
            Shoot("retos_35_termino_primero");
            friend.Tell(33, 240, true);
            player.Wait(4f);
            Expect(Player.Reads("¡Ganaste el reto!"), "cuando acaba el otro se sabe quién ganó");
            Shoot("retos_36_ganado");
            Expect(DuelLink.Room == null, "y la sala se deja");
            int calls = UnityWebRequest.Calls;
            player.Wait(5f);
            Expect(UnityWebRequest.Calls == calls, "no se llama más al servidor");
            player.Tap("Volver al inicio"); player.Wait(1.8f);
            CollectGifts(false);

            // The other one opens it: Memory, with a wrong code first, and a friend who leaves half way.
            friend = new Friend();
            friend.Open(Challenge.OfMemory(2, false, 4321, BerneoxDuels.EditionOf(DuelGame.Memory)));
            player.Tap("Retos"); player.Wait(0.4f); player.Tap("Escribir un código"); player.Wait(0.4f);
            foreach (char letter in friend.Room == "BBBBBB" ? "CCCCCC" : "BBBBBB") player.Tap(letter.ToString());
            Expect(Player.Reads("Entrar en la sala"), "seis letras son una sala");
            player.Tap("Empezar"); player.Wait(1f);
            Expect(Says("No hay ninguna sala con ese código"), "una sala que no existe se dice");
            Shoot("retos_37_sin_sala");
            for (int i = 0; i < 6; i++) player.Tap("Borrar");
            foreach (char letter in friend.Room) player.Tap(letter.ToString());
            player.Tap("Empezar"); player.Wait(3.5f);
            Expect(World.SceneName == "Memory", "con el código bueno se entra en su juego");
            friend.Tell(0, 0);
            for (float t = 0f; t < 12f && Rules<MemoryScreen, MemoryGame>() == null; t += 0.1f) player.Wait(0.1f);
            player.Wait(3f);
            MemoryGame board = Rules<MemoryScreen, MemoryGame>();
            Expect(board != null && board.Level == 2 && !board.Timed, "es el tablero de quien abrió la sala");
            friend.Tell(3, 90);
            player.Wait(3.5f); Shoot("retos_38_memory_a_la_vez");
            friend.Leave();
            SolveMemory(board);
            player.Wait(5.5f);
            Expect(Player.Reads("Sin respuesta") && Says("Tu rival se fue antes de terminar"), "si el otro se va, se dice sin inventar un ganador");
            Shoot("retos_39_se_fue");
            player.Tap("Volver al inicio"); player.Wait(1.8f);
            CollectGifts(false);

            // Two forests.
            friend = new Friend();
            friend.Open(Challenge.OfZombie(0, 99, BerneoxDuels.EditionOf(DuelGame.Zombie)));
            GUIUtility.systemCopyBuffer = "Sala: " + ChallengeCode.Show(friend.Room);
            player.Tap("Retos"); player.Wait(0.4f); player.Tap("Escribir un código"); player.Wait(0.4f);
            player.Tap("Pegar"); player.Tap("Empezar"); player.Wait(5f);
            Expect(World.SceneName == "ZombiePrototype", "también en Zombie Survival");
            Screen.Resize(2400, 1080, 100f); player.Wait(0.5f);
            SurvivalSession s = SurvivalSession.Current;
            Expect(s.ElapsedSeconds < 0.2f && Player.Reads("Esperando a tu rival…"), "el bosque espera a los dos");
            Shoot("retos_40_bosque_espera");
            friend.Tell(0, 0);
            for (float t = 0f; t < 12f && s.ElapsedSeconds < 0.5f; t += 0.1f) player.Wait(0.1f);
            Expect(s.ElapsedSeconds >= 0.5f, "y empieza a la vez");
            friend.Tell(1, 640);
            player.Wait(4f);
            Shoot("retos_41_bosque");
            Fall(s, 2);
            Expect(Player.Reads("Tu rival sigue en pie…"), "al caer se sabe que el otro sigue");
            Shoot("retos_42_sigue_en_pie");
            friend.Tell(1, 700, true);
            player.Wait(4f);
            Expect(Player.Reads("Esta vez no") && Says("contra 700"), "y al final, quién ganó");
            Shoot("retos_43_bosque_final");
            player.Tap("Volver al inicio"); player.Wait(2f);
            Expect(DuelLink.Room == null, "no queda ninguna sala abierta");
        }
    }
}
