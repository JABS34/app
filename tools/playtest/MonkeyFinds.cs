using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Berneox.Memory;
using Berneox.Pass;
using Berneox.Piano;
using Berneox.Progress;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Berneox.Playtest
{
    /// <summary>The shortest way to each fault that the monkey or a reading of the code once found, so that none comes back. Usage: playtest finds [seed] [output folder].</summary>
    internal sealed class MonkeyFinds
    {
        private const BindingFlags Inside = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        private readonly Player player;
        private readonly Action<string> shoot;
        public MonkeyFinds(Player player, Action<string> shoot) { this.player = player; this.shoot = shoot; }

        private int back;
        private void Tell(string name, bool broken, string detail)
        {
            if (broken) back++;
            Console.WriteLine((broken ? "HA VUELTO " : "bien      ") + name + ": " + detail);
        }
        private static string[] Texts() => UnityEngine.Object.FindObjectsByType<Text>().Where(t => t.gameObject.activeInHierarchy).Select(Player.Plain).ToArray();
        private static object Field(object of, string name)
        {
            for (Type t = of.GetType(); t != null; t = t.BaseType) if (t.GetField(name, Inside) is FieldInfo f) return f.GetValue(of);
            throw new InvalidOperationException(name);
        }
        private static T Rules<T>() where T : class => Field(UnityEngine.Object.FindAnyObjectByType<CasualGameScreen>(), "game") as T;

        private void Gifts() { for (float t = 0f; t < 3f && !Player.Shows("Recoger"); t += 0.1f) player.Wait(0.1f); if (Player.Shows("Recoger")) { player.Wait(0.8f); player.Tap("Recoger"); player.Wait(2f); } }
        private void Start(bool clean = true)
        {
            if (clean) PlayerPrefs.Values.Clear();
            foreach (GameObject o in World.Objects.Where(o => o.transform.parentRaw is null).ToArray()) World.Kill(o);
            Time.timeScale = 1f;
            Screen.Resize(1080, 2340, 90f);
            World.Boot("BERNEOXHub");
            player.Wait(0.5f); player.Tap("Ground"); player.Wait(0.6f);
            if (Player.Shows("Entrar como invitado")) player.Tap("Entrar como invitado");
            player.Wait(1.5f);
            Gifts();
        }
        private void Open(string game) { player.Tap("Juegos"); player.Tap(game); player.Wait(0.3f); player.Tap("Jugar"); player.Wait(3f); }
        private void Trivia()
        {
            player.Tap("Empezar"); player.Wait(0.5f);
            TriviaGame game = Rules<TriviaGame>();
            while (game.Phase != TriviaPhase.Finished) { if (game.Phase == TriviaPhase.Choosing) player.Tap("Libro 1"); player.Wait(0.2f); player.Tap("Answer " + (game.RightAnswer + 1)); player.Tap(game.Index + 1 == game.Count ? "Ver resultados" : "Siguiente"); }
            player.Wait(1.5f);
        }
        private void Delete()
        {
            player.Tap("Ajustes"); player.Tap("Más opciones"); player.Slide("Scroll", 900f);
            player.Tap("Borrar mis récords"); player.Tap("Toca otra vez para borrarlos");
        }

        /// <returns>What has gone wrong, or nothing.</returns>
        public string All()
        {
            foreach (Action each in new Action[] { PointsAfterDeleting, GiftsNotOffered, SwappedCard, PianoTwice, OldNote, Farm, OnlySkipping, RecordsInHand, AdThatFails, AdClosedTwice, AdLeftWithBack, BackOnResults, TwoFingersOnTheLevel, CardInTheAir, TwoFingersOnTheResults, TwoFingersOnLeaving, TwoFingersOnTheOffer, ClosedAfterGoingOn, TrialThatIsWon, OpenFoldable, ComeAndGo })
                try { each(); } catch (InvalidOperationException e) { back++; Console.WriteLine("SIN COMPROBAR " + each.Method.Name + ": " + e.Message); shoot("sin_comprobar_" + each.Method.Name); }
            return back > 0 ? back + " fallos han vuelto" : null;
        }

        /// <summary>Both fingers ask for the previous level at once, and there is only one before it.</summary>
        private void TwoFingersOnTheLevel()
        {
            Start();
            var records = new MemoryRecords();
            records.Register(new MemoryResult { level = 1, timed = true, won = true, milliseconds = 30000 });
            BerneoxStorage.Save("berneox.memory.records", records);
            Open("Memory");
            player.Tap("Con límite"); player.Wait(0.4f);
            string from = Texts().First(t => t.StartsWith("Nivel "));
            Vector2 at = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == "Nivel anterior").rectTransform.OnScreen.center;
            int problems = World.Problems.Count;
            Fingers.Press(2, at); Fingers.Press(3, at); World.Tick(1f / 60f); Fingers.Lift(2); Fingers.Lift(3); World.Tick(1f / 60f);
            player.Wait(0.3f);
            string to = Texts().FirstOrDefault(t => t.StartsWith("Nivel ")) ?? "nada";
            Tell("dos dedos en «Nivel anterior» rompen la portada de Memory", World.Problems.Count > problems || from != "Nivel 2" || to != "Nivel 1", $"de {from} a {to}, {World.Problems.Count - problems} errores");
        }

        /// <summary>On an open foldable, almost square, everything that can be touched is inside and in sight.</summary>
        private void OpenFoldable()
        {
            var faults = new List<string>();
            void See(string page) => faults.AddRange(Monkey.Reach().Select(f => page + ": " + f));
            Start();
            Screen.Resize(1800, 2000, 0f); player.Wait(0.5f);
            See("inicio");
            player.Tap("Pase"); player.Wait(1f); See("pase"); player.Tap("Estilos"); player.Wait(0.5f); See("estilos"); player.Tap("Cerrar pase"); player.Wait(0.5f);
            player.Tap("Billetes"); player.Wait(1f); See("billetes"); player.Tap("Cerrar billetes"); player.Wait(0.5f); Gifts();
            foreach ((string game, string start) in new[] { ("Piano", null), ("Memory", "Empezar"), ("Trivia", "Empezar"), ("¿Qué prefieres?", "Empezar") })
            {
                Open(game); See(game);
                if (start != null) { player.Tap(start); player.Wait(2f); See(game + " jugando"); }
                if (Player.Shows("Pause")) { player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar"); } else player.Tap("Volver");
                player.Wait(3f); Gifts();
            }
            Screen.Resize(1080, 2340, 90f);
            Tell("controles tapados o fuera en un plegable abierto", faults.Count > 0, faults.Count == 0 ? "ninguno" : string.Join("; ", faults.Take(8)));
        }

        /// <summary>Two fingers, on the same control or on another one, that come up in the same frame.</summary>
        private void BothFingers(string name, string other = null)
        {
            Vector2 At(string each) => UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == each && g.gameObject.activeInHierarchy).rectTransform.OnScreen.center;
            Fingers.Press(2, At(name)); Fingers.Press(3, At(other ?? name)); World.Tick(1f / 60f);
            Fingers.Lift(2); Fingers.Lift(3); World.Tick(1f / 60f);
        }

        /// <summary>Somebody in a hurry touches two cards while they are still being dealt, and they are not a pair.</summary>
        private void CardInTheAir()
        {
            Start();
            Open("Memory"); player.Tap("Sin límite"); player.Wait(0.4f);
            Vector2 start = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == "Empezar").rectTransform.OnScreen.center;
            Fingers.Press(2, start); World.Tick(1f / 60f); Fingers.Lift(2); World.Tick(1f / 60f);
            MemoryGame game = Rules<MemoryGame>();
            Array cards = (Array)Field(UnityEngine.Object.FindAnyObjectByType<MemoryScreen>(), "cards");
            RectTransform Place(int i) => (RectTransform)cards.GetValue(i).GetType().GetProperty("Place").GetValue(cards.GetValue(i));
            bool Flies(int i) => (bool)cards.GetValue(i).GetType().GetProperty("IsTravelling").GetValue(cards.GetValue(i));
            // The last one is the last to arrive. The other one is any that is not its pair.
            int last = cards.Length - 1, other = Enumerable.Range(0, last).First(i => game.DrawingOf(i) != game.DrawingOf(last));
            for (int frame = 0; frame < 120 && game.Phase != MemoryPhase.Comparing; frame++)
            {
                int next = game[other] == MemoryCard.Down ? other : last;
                if (Place(next).OnScreen.center.y > 300f && (next == other || Flies(last))) { Fingers.Press(2, Place(next).OnScreen.center); Fingers.Lift(2); }
                World.Tick(1f / 60f);
            }
            if (game.Phase != MemoryPhase.Comparing) throw new InvalidOperationException("no se pudo fallar con una carta en el aire");
            player.Wait(2.5f);
            float side = Place(0).sizeDelta.x, pitch = side + Convert.ToSingle(Field(UnityEngine.Object.FindAnyObjectByType<MemoryScreen>(), "CardGap"));
            int lost = Enumerable.Range(0, cards.Length).Count(i => Vector2.Distance(Place(i).anchoredPosition + new Vector2(-side * Place(i).pivot.x, side * (1f - Place(i).pivot.y)), new Vector2(i % game.Size.Columns * pitch, -(i / game.Size.Columns) * pitch)) > 2f);
            shoot("carta_en_el_aire");
            Tell("carta de Memory que se queda fuera de su sitio", lost > 0, lost + " fuera de " + cards.Length);
        }

        /// <summary>A game is written down once, however many fingers ask for its results.</summary>
        private void TwoFingersOnTheResults()
        {
            Start();
            Open("Trivia"); player.Tap("Empezar"); player.Wait(0.5f);
            TriviaGame game = Rules<TriviaGame>();
            while (game.Index + 1 < game.Count || game.Phase != TriviaPhase.Explaining)
            {
                if (game.Phase == TriviaPhase.Choosing) player.Tap("Libro 1");
                player.Wait(0.2f); player.Tap("Answer " + (game.RightAnswer + 1));
                if (game.Index + 1 < game.Count) player.Tap("Siguiente");
            }
            player.Wait(0.5f);
            BothFingers("Ver resultados"); player.Wait(1.5f);
            TriviaRecords records = TriviaScreen.LoadRecords();
            Tell("dos dedos en «Ver resultados» apuntan la partida dos veces", records.gamesPlayed != 1 || records.asked.Sum() != game.Count, $"{records.gamesPlayed} partidas, {records.asked.Sum()} preguntas, {records.hits.Sum()} aciertos");
        }

        private void TwoFingersOnLeaving()
        {
            Start();
            Open("Piano"); player.Tap(Player.Shows("Empezar") ? "Empezar" : "Tocar"); player.Wait(0.8f);
            Keys(12);
            int keys = Rules<PianoGame>().Keys;
            player.Tap("Pause"); player.Tap("Salir al inicio");
            BothFingers("Aceptar"); player.Wait(3f);
            PianoRecords records = PianoScreen.LoadRecords();
            Tell("dos dedos en «Sí, salir» apuntan la partida de Piano dos veces", records.gamesPlayed != 1 || records.totalKeys != keys, $"{records.gamesPlayed} partidas, {records.totalKeys} teclas de {keys}");
        }

        /// <summary>Whoever says no is not charged, and the forest shows one page of results, with what has been won.</summary>
        private void TwoFingersOnTheOffer()
        {
            string ticket = "Usar " + BerneoxWallet.Count(Berneox.Wallet.SecondChance.Price);
            Start(); LosePiano();
            int before = BerneoxWallet.Current.Balance;
            BothFingers("No, gracias", ticket); player.Wait(2f);
            Tell("se cobra un billete a quien dice «No, gracias» con otro dedo encima", BerneoxWallet.Current.Balance != before, $"billetes de {before} a {BerneoxWallet.Current.Balance}");
            Start(); LoseForest();
            Vector2 no = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == "No, gracias").rectTransform.OnScreen.center;
            Fingers.Press(2, no); World.Tick(1f / 60f);
            Fingers.Lift(2); Fingers.PressBack(); World.Tick(1f / 60f); player.Wait(2f);
            int pages = UnityEngine.Object.FindObjectsByType<Graphic>().Count(g => g.name == "Volver al inicio");
            shoot("no_gracias_y_atras");
            Tell("«No, gracias» y «atrás» a la vez enseñan dos veces los resultados del bosque", pages != 1, pages + " páginas de resultados");
        }

        /// <summary>A lost game goes on with a billete, and the phone closes the app in the middle of it.</summary>
        private void ClosedAfterGoingOn()
        {
            Start(); LosePiano();
            int keys = Rules<PianoGame>().Keys;
            player.Tap("Usar " + BerneoxWallet.Count(Berneox.Wallet.SecondChance.Price)); player.Wait(1f);
            PianoRecords closed = PianoScreen.LoadRecords();
            Tell("lo tocado se pierde si la app se cierra después de seguir", closed.totalKeys != keys, $"guardadas {closed.totalKeys} teclas de {keys}");
            Keys(6);
            int all = Rules<PianoGame>().Keys;
            player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar"); player.Wait(3f);
            PianoRecords records = PianoScreen.LoadRecords();
            Tell("una partida seguida cuenta dos veces", records.gamesPlayed != 1 || records.totalKeys != all, $"{records.gamesPlayed} partidas, {records.totalKeys} teclas de {all}");
        }

        /// <summary>A look is won while another one of the same kind is being tried, and what was tried is won.</summary>
        private void TrialThatIsWon()
        {
            Start();
            Look tried = Looks.Find("fuego_verde");
            DailyState daily = PlayerProgress.LoadDaily();
            daily.completed = DayTrail.StepOf(DayTrail.Prizes[0]); BerneoxStorage.Save("berneox.daily", daily);
            Open("Memory"); player.Tap("Volver");
            for (int i = 0; i < 300 && !(World.SceneName == "BERNEOXHub" && Player.Shows("Pase") && !SceneCurtain.IsBusy); i++) World.Tick(1f / 30f);
            // Into the pass before the card of the prize opens, as whoever is in a hurry.
            try { player.Tap("Pase"); } catch (InvalidOperationException) { player.Wait(0.2f); player.Tap("Pase"); }
            player.Wait(0.5f);
            BerneoxPass.TryOn(tried);
            player.Tap("Cerrar pase"); player.Wait(0.2f);
            bool said = Texts().Contains("Estás probando");
            Gifts();
            bool still = Texts().Contains("Estás probando");
            shoot("prueba_ganada");
            Look worn = BerneoxPass.Wardrobe.Worn(LookKind.Fire);
            Tell("el inicio dice que se prueba algo que ya no se lleva", !said || worn.IsFirst || still, $"antes lo decía: {said}; al ganar «{worn.Name}» se prueba {BerneoxPass.Trial?.Name ?? "nada"} y lo dice: {still}");

            tried = Looks.Find("fuego_azul");
            BerneoxPass.TryOn(tried);
            player.Tap("Pase"); player.Wait(0.5f); player.Tap("Cerrar pase"); player.Wait(0.5f);
            player.Tap("Quitar prueba"); player.Wait(0.3f);
            player.Tap("Pase"); player.Wait(0.5f);
            BerneoxPass.Give(new List<Look> { tried }); BerneoxPass.Wear(tried);
            player.Tap("Cerrar pase"); player.Wait(0.5f);
            string back = Texts().FirstOrDefault(t => t == "Vuelves a llevar " + tried.Name);
            Tell("se despide de un estilo que se acaba de poner", back != null, back ?? "no dice nada");
        }

        private void PointsAfterDeleting()
        {
            Start();
            Open("Trivia"); Trivia();
            int first = BerneoxPass.Current.points;
            player.Tap("Volver al inicio"); player.Wait(2f); Gifts();
            int home = BerneoxPass.Current.points;
            Delete();
            Open("Trivia"); Trivia();
            string note = Texts().FirstOrDefault(t => t.Contains("pase") || t.Contains("COINS")) ?? "(sin nota)";
            shoot("puntos_tras_borrar");
            int again = BerneoxPass.Current.points;
            player.Tap("Volver al inicio"); player.Wait(2f); Gifts();
            Tell("puntos perdidos tras borrar los récords", BerneoxPass.Current.points - home < first / 2, $"primera partida +{first}, al borrar había {home}, tras otra partida igual {BerneoxPass.Current.points}; la nota de resultados: {note}");
        }

        private void GiftsNotOffered()
        {
            Start();
            Open("Trivia"); Trivia();
            string note = Texts().FirstOrDefault(t => t.Contains("inicio")) ?? "(sin nota)";
            player.Tap("Volver al inicio");
            for (int i = 0; i < 300 && !(World.SceneName == "BERNEOXHub" && Player.Shows("Pase") && !SceneCurtain.IsBusy); i++) World.Tick(1f / 30f);
            int waited = 0;
            try { player.Tap("Pase"); } catch (InvalidOperationException) { waited = 1; player.Wait(0.2f); player.Tap("Pase"); }
            player.Wait(2f);
            player.Tap("Cerrar pase");
            player.Wait(12f);
            bool offered = Player.Shows("Recoger");
            shoot("regalo_sin_ofrecer");
            Tell("premio que no se ofrece si se abre el pase al volver", !offered, $"la nota decía: {note}; 12 s después de cerrar el pase {(offered ? "se ofrece" : "no se ofrece")} (espera {waited})");
        }

        private void SwappedCard()
        {
            Start();
            var records = new MemoryRecords();
            for (int level = 1; level <= 30; level++) foreach (bool timed in new[] { true, false }) records.Register(new MemoryResult { level = level, timed = timed, won = true, milliseconds = 30000, mistakes = 0 });
            BerneoxStorage.Save("berneox.memory.records", records);
            Open("Memory"); player.Tap("Sin límite"); player.Wait(0.4f); player.Tap("Empezar"); player.Wait(1.5f);
            MemoryGame game = Rules<MemoryGame>();
            int moves = 0, wrong = 0, seconds = 0;
            string example = "";
            var state = new Dictionary<int, string>();
            game.CardsMoved += (a, b) =>
            {
                moves++;
                Array cards = (Array)Field(UnityEngine.Object.FindAnyObjectByType<MemoryScreen>(), "cards");
                foreach (int i in new[] { a, b })
                {
                    object card = cards.GetValue(i);
                    if ((MemoryCard)Field(card, "shown") == MemoryCard.Down) continue;
                    string seen = ((Image)Field(card, "picture")).sprite.name, now = (string)Field(card, "drawing");
                    wrong++;
                    example = $"la carta {i + 1} viaja con la cara de «{seen}» a la vista y es ya «{now}»";
                    if (seconds++ == 0) { World.Tick(1f / 60f); World.Tick(1f / 60f); }
                }
            };
            for (int turn = 0; turn < 60; turn++)
            {
                int cards = game.Size.Cards;
                int first = Enumerable.Range(0, cards).First(i => game[i] == MemoryCard.Down && i >= turn % (cards - 4));
                int second = Enumerable.Range(0, cards).First(i => i != first && game[i] == MemoryCard.Down && game.DrawingOf(i) != game.DrawingOf(first));
                player.Tap("Card " + (first + 1)); player.Tap("Card " + (second + 1));
                for (int i = 0; i < 90 && game.Phase == MemoryPhase.Comparing; i++) World.Tick(1f / 60f);
                if (wrong == 1 && seconds == 1) { shoot("memory_cambio"); seconds = 2; }
                // Until the cards that changed places are still again, a finger would touch the other one.
                player.Wait(0.8f);
            }
            Tell("carta de Memory que cambia de sitio enseñando su cara", wrong > 0, $"{wrong} cartas en {moves} cambios; {example}");
        }

        private void PianoTwice()
        {
            Start();
            Open("Piano"); player.Tap(Player.Shows("Empezar") ? "Empezar" : "Tocar"); player.Wait(0.8f);
            PianoGame game = Rules<PianoGame>();
            Keys(30);
            int keys = game.Keys;
            player.Tap("Pause"); player.Tap("Salir al inicio");
            // Back twice while the curtain closes: the game goes on behind it.
            RectTransform accept = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == "Aceptar").rectTransform;
            Fingers.Press(2, accept.OnScreen.center); World.Tick(1f / 60f); Fingers.Lift(2); World.Tick(1f / 60f);
            Fingers.PressBack(); World.Tick(1f / 60f); Fingers.PressBack(); World.Tick(1f / 60f);
            string stage = Field(UnityEngine.Object.FindAnyObjectByType<CasualGameScreen>(), "stage").ToString();
            bool paused = ((GameObject)Field(UnityEngine.Object.FindAnyObjectByType<CasualGameScreen>(), "pause")).activeSelf;
            player.Wait(3f);
            PianoRecords records = PianoScreen.LoadRecords();
            Tell("la partida de Piano sigue tras decir que se sale", !paused, $"tras dos «atrás» la partida está {stage}, en pausa {paused}; teclas {keys}, apuntadas {records.totalKeys}, partidas {records.gamesPlayed}");
        }

        private void OldNote()
        {
            Start();
            TicketStore store = new GameObject("Simulated Store").AddComponent<TicketStore>();
            player.Tap("Billetes"); player.Wait(1f);
            store.OnStore("account"); player.Wait(0.3f);
            string[] during = Texts();
            player.Tap("Cerrar billetes"); player.Wait(0.5f);
            player.Tap("Billetes"); player.Wait(1f);
            bool still = Texts().Any(t => t.StartsWith("No se pudo comprobar tu cuenta"));
            Tell("aviso viejo en la tienda", still, $"antes de cerrar {during.Any(t => t.StartsWith("No se pudo comprobar"))}, al volver a abrir {still}; TicketStore.Note={TicketStore.Note ?? "nada"}");
        }

        /// <summary>The records say that today's missions have been done, as after playing.</summary>
        private static void Done() => Program.FinishMissions();

        /// <summary>Deleting the records on the same day opens the same missions again.</summary>
        private void Farm()
        {
            Start();
            int[] tickets = new int[4], points = new int[4];
            for (int round = 0; round < 4; round++)
            {
                Done();
                Open("Memory"); player.Tap("Volver"); player.Wait(2.5f); Gifts();
                tickets[round] = BerneoxWallet.Current.Balance; points[round] = BerneoxPass.Current.points;
                Delete(); player.Tap("Juegos"); player.Wait(1.5f); Gifts();
            }
            DailyState daily = PlayerProgress.LoadDaily();
            Tell("las mismas misiones pagadas varias veces en un día", tickets[3] > tickets[1] || daily.missions > Missions.PerDay, daily.missions + " misiones, billetes " + string.Join(", ", tickets) + "; puntos " + string.Join(", ", points));
        }

        private void OnlySkipping()
        {
            Start();
            Open("¿Qué prefieres?");
            float from = Time.unscaledTime;
            int rounds = 0;
            player.Tap("Empezar");
            while (Time.unscaledTime - from < 60f)
            {
                if (Player.Shows("Saltar")) { player.Tap("Saltar"); continue; }
                if (Player.Shows("Jugar otra vez")) { rounds++; player.Tap("Jugar otra vez"); continue; }
                World.Tick(1f / 30f);
            }
            player.Tap(Player.Shows("Pause") ? "Pause" : "Volver al inicio");
            if (Player.Shows("Salir al inicio")) { player.Tap("Salir al inicio"); player.Tap("Aceptar"); }
            player.Wait(3f); Gifts();
            Tell("puntos del pase solo por saltar decisiones", BerneoxPass.Current.points > 200, $"en un minuto {rounds} rondas saltadas enteras, {BerneoxPass.Current.points} puntos, nivel {BerneoxPass.Current.Level}");
        }

        /// <summary>The records are deleted and the first missions are done before the start screen has looked again.</summary>
        private void RecordsInHand()
        {
            foreach (bool hurry in new[] { false, true })
            {
                Start();
                for (int i = 0; i < 3; i++) { Done(); Open("Memory"); player.Tap("Volver"); player.Wait(2.5f); Gifts(); DailyState d = PlayerProgress.LoadDaily(); d.paid = false; foreach (MissionMark m in d.marks) { m.done = false; m.from = 100000; } BerneoxStorage.Save("berneox.daily", d); PlayerProgress.RefreshDaily(PlayerProgress.Load(), out _); }
                int paid = BerneoxWallet.Current.challenges;
                Delete();
                player.Tap("Juegos");
                if (!hurry) player.Wait(1.5f);
                player.Tap("Trivia"); player.Tap("Jugar"); player.Wait(3f);
                int before = BerneoxWallet.Current.Balance;
                Done();
                player.Tap("Empezar"); player.Wait(0.5f); player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar"); player.Wait(3f); Gifts();
                Tell("billete del reto perdido tras borrar los récords" + (hurry ? " y entrar deprisa en un juego" : " y esperar un poco"), BerneoxWallet.Current.Balance == before, $"retos pagados antes {paid}; billetes de {before} a {BerneoxWallet.Current.Balance}; retos {PlayerProgress.LoadDaily().completed}");
            }
        }

        /// <summary>Loses a game of Piano after some keys, up to the page that offers to go on.</summary>
        private void LosePiano()
        {
            Open("Piano"); player.Tap(Player.Shows("Empezar") ? "Empezar" : "Tocar"); player.Wait(0.8f);
            Keys(40);
            LetGo();
            player.Wait(0.9f);
        }

        /// <summary>The advertisement cannot be shown just when it is asked for, and the finger taps twice.</summary>
        private void AdThatFails()
        {
            Start(); LosePiano();
            int before = BerneoxWallet.Current.Balance;
            // On the lower half of the button: the card gets shorter, and the billete comes up under the finger.
            Rect button = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == "Ver un anuncio y seguir").rectTransform.OnScreen;
            Vector2 at = new Vector2(button.center.x, button.y + button.height * 0.25f);
            // Without a connected AdMob, there are only advertisements in a development build.
            UnityEngine.Debug.isDebugBuild = false;
            for (int i = 0; i < 2; i++) { Fingers.Press(2, at); player.Wait(0.07f); Fingers.Lift(2); player.Wait(0.07f); }
            int after = BerneoxWallet.Current.Balance;
            UnityEngine.Debug.isDebugBuild = true;
            Tell("doble toque en el anuncio que falla gasta un billete", after < before, $"billetes de {before} a {after}");
        }

        /// <summary>The advertisement is closed before its end with a double tap: the second one reaches the offer below.</summary>
        private void AdClosedTwice()
        {
            string where = "";
            bool spent = false;
            // The place of both buttons depends on the shape of the phone, and on whether the game is played lying down.
            foreach (bool forest in new[] { false, true })
            foreach (int tall in forest ? new[] { 2340 } : new[] { 1920, 2160, 2340, 2640 })
            {
                Start();
                if (forest) LoseForest(); else LosePiano();
                Screen.Resize(forest ? tall : 1080, forest ? 1080 : tall, 90f); player.Wait(1f);
                if (!Player.Shows("Ver un anuncio y seguir")) { shoot("sin_oferta_" + tall); throw new InvalidOperationException("no hay oferta en " + (forest ? "el bosque" : "Piano") + " con " + tall); }
                int before = BerneoxWallet.Current.Balance;
                foreach (float at in new[] { 0.2f, 0.5f, 0.8f })
                {
                    if (!Player.Shows("Ver un anuncio y seguir")) break;
                    player.Tap("Ver un anuncio y seguir"); player.Wait(1f);
                    Rect button = UnityEngine.Object.FindObjectsByType<Graphic>().Last(g => g.name == "Cerrar el anuncio").rectTransform.OnScreen;
                    for (int i = 0; i < 2; i++) { Fingers.Press(2, new Vector2(button.center.x, button.y + button.height * at)); player.Wait(0.07f); Fingers.Lift(2); player.Wait(0.07f); }
                    if (BerneoxWallet.Current.Balance < before) { spent = true; where += $" {(forest ? "bosque" : "Piano")} {tall} a {at:0.0};"; break; }
                    player.Wait(1f);
                }
            }
            Screen.Resize(1080, 2340, 90f);
            Tell("doble toque en cerrar el anuncio gasta un billete", spent, where.Length > 0 ? where : "en ninguna altura");
        }

        /// <summary>The start screen after many visits to the forest: what runs in it, by class.</summary>
        private void ComeAndGo()
        {
            Start();
            Dictionary<string, int> first = null, last = null;
            string counts = "";
            for (int visit = 0; visit < 9; visit++)
            {
                player.Tap("Zombie Survival"); player.Tap("Jugar"); player.Wait(4f);
                player.Tap("Backpack"); player.Wait(0.5f); player.Tap("Close"); player.Wait(0.3f);
                Fingers.PressBack(); player.Wait(0.6f); player.Tap("Salir al inicio"); player.Wait(0.3f); player.Tap("Aceptar"); player.Wait(6f); Gifts(); player.Wait(4f);
                last = UnityEngine.Object.FindObjectsByType<MonoBehaviour>().GroupBy(b => b.GetType().Name).ToDictionary(g => g.Key, g => g.Count());
                first ??= last;
                counts += " " + last.Values.Sum();
            }
            string more = string.Join(", ", last.Where(e => e.Value > first.GetValueOrDefault(e.Key)).Select(e => $"{e.Key} {first.GetValueOrDefault(e.Key)}->{e.Value}"));
            Tell("el inicio crece con cada visita al bosque", last.Values.Sum() > first.Values.Sum() + 12, $"componentes en cada vuelta:{counts}; más que al principio: {(more.Length > 0 ? more : "nada")}");
        }

        /// <summary>Back is pressed while the test advertisement is on the screen.</summary>
        private void AdLeftWithBack()
        {
            Start(); LosePiano();
            player.Tap("Ver un anuncio y seguir"); player.Wait(0.5f);
            Fingers.PressBack(); player.Wait(1f);
            bool gone = UnityEngine.Object.FindAnyObjectByType<GoOnPanel>() is null;
            for (int i = 0; i < 3; i++) { Fingers.PressBack(); player.Wait(2f); }
            Tell("atrás durante el anuncio de prueba", AudioListener.pause, $"la oferta se cierra debajo del anuncio: {gone}; escena {World.SceneName}; sonido parado para siempre: {AudioListener.pause}");
            AudioListener.pause = false;
        }

        /// <summary>Falls in the forest, up to the page that offers to go on.</summary>
        private void LoseForest()
        {
            player.Tap("Zombie Survival"); player.Tap("Jugar"); player.Wait(5f);
            // Whoever falls at once has nothing worth going on with, and is offered nothing.
            for (float t = 0f; t < 80f && SurvivalSession.Current.ElapsedSeconds < 50f; t += 0.1f) player.Wait(0.1f);
            for (int i = 0; i < 90 && SurvivalSession.Current.Player.IsAlive; i++) { SurvivalSession.Current.Player.TakeDamage(1000f); player.Wait(0.1f); }
            for (float t = 0f; t < 12f && !Player.Shows("No, gracias"); t += 0.1f) player.Wait(0.1f);
            player.Wait(0.9f);
        }

        private void BackOnResults()
        {
            Start();
            player.Tap("Zombie Survival"); player.Tap("Jugar"); player.Wait(5f);
            SurvivalSession s = SurvivalSession.Current;
            for (int i = 0; i < 90 && s.Player.IsAlive; i++) { s.Player.TakeDamage(1000f); player.Wait(0.1f); }
            for (float t = 0f; t < 12f && !Player.Shows("Volver al inicio"); t += 0.1f) { if (Player.Shows("No, gracias")) { player.Wait(0.8f); player.Tap("No, gracias"); } player.Wait(0.1f); }
            player.Wait(2f);
            bool results = Player.Shows("Volver al inicio");
            for (int i = 0; i < 5; i++) { Fingers.PressBack(); player.Wait(1f); }
            Tell("«atrás» en los resultados del zombi no hace nada", results && World.SceneName == "ZombiePrototype" && Player.Shows("Volver al inicio"), "tras cinco «atrás» sigue en " + World.SceneName);
        }

        // ---- Pictures ----------------------------------------------------------------------------

        /// <summary>Touches a control even when something covers it: this is only to reach each page.</summary>
        private void Press(string name)
        {
            Button button = UnityEngine.Object.FindObjectsByType<Button>().LastOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);
            if (button is null) { Console.WriteLine("  no está " + name); return; }
            button.onClick.Invoke();
            player.Wait(0.2f);
        }

        /// <summary>Every page of the new version, in both themes and on five screens. Usage: playtest look [0 to 9] [output folder].</summary>
        public void Look(int which)
        {
            (string Name, int W, int H, float Notch) shape = new[] { ("bajo", 720, 1280, 0f), ("desplegado", 1800, 2000, 0f), ("normal", 1080, 1920, 0f), ("muylargo", 1080, 2640, 100f), ("tableta", 1200, 1920, 0f) }[which / 2 % 5];
            bool dark = which % 2 == 0;
            string tag = shape.Name + (dark ? "_noche_" : "_claro_");
            void Snap(string name, float after = 1.6f) { player.Wait(after); shoot(tag + name); }
            PlayerPrefs.Values.Clear();
            BerneoxPreferences.DarkTheme = dark;
            var memory = new MemoryRecords();
            for (int level = 1; level <= 9; level++) memory.Register(new MemoryResult { level = level, timed = false, won = true, milliseconds = 83000, mistakes = 12 });
            BerneoxStorage.Save("berneox.memory.records", memory);
            var piano = new PianoRecords();
            for (int i = 0; i < 6; i++) piano.Register(new PianoResult { song = PianoSongs.All[i % 3].Id, mode = PianoMode.Normal, score = 4310, keys = 900, perfects = 640, bestStreak = 212, rounds = 2 });
            // The profile lists the songs by their points: the ones with the longest titles go first.
            foreach (PianoSong song in PianoSongs.All.OrderByDescending(s => s.Title.Length).Take(4)) piano.songs.Add(new PianoSongRecord { id = song.Id, bestScore = 91000 + song.Title.Length, bestCalmScore = 90210, stars = 3, plays = 9 });
            BerneoxStorage.Save("berneox.piano.records", piano);
            foreach (GameObject o in World.Objects.Where(o => o.transform.parentRaw is null).ToArray()) World.Kill(o);
            Time.timeScale = 1f;
            Screen.Resize(shape.W, shape.H, shape.Notch);
            World.Boot("BERNEOXHub");
            player.Wait(4f); shoot(tag + "00_entrar");
            Press("Entrar como invitado"); player.Wait(1.5f);
            for (float t = 0f; t < 4f && !Player.Shows("Recoger"); t += 0.1f) player.Wait(0.1f);
            Snap("01_regalo"); Press("Recoger"); Snap("02_inicio", 3f);
            Press("Misiones de hoy"); Snap("02_misiones"); Press("Cerrar misiones"); player.Wait(0.6f);
            Press("Retos"); Snap("02_retos"); Press("Escribir un código"); Snap("02_retos_teclado");
            Berneox.Duels.Challenge duel = BerneoxDuels.New(Berneox.Duels.DuelGame.Memory).With(483);
            GUIUtility.systemCopyBuffer = Berneox.Duels.DuelWords.Invite(duel);
            Press("Pegar"); Snap("02_retos_codigo"); Press("Empezar"); player.Wait(3f); shoot(tag + "02_retos_te_retan"); Press("Ahora no"); player.Wait(0.6f); Fingers.PressBack(); player.Wait(4f);
            Press("Pase"); Snap("03_pase"); Press("Estilos"); Snap("04_pase_estilos"); Press("Cómo subir"); Snap("05_pase_subir"); Press("Premios"); player.Wait(0.3f);
            Press("Golden Reward"); Snap("06_pase_oferta"); Press("No, gracias"); player.Wait(0.5f);
            foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>().Where(b => b.name.StartsWith("Recoger mis")).ToArray()) b.onClick.Invoke();
            Snap("07_pase_recogido");
            Press("Cerrar pase"); player.Wait(0.6f);
            Press("Billetes"); Snap("08_billetes"); Press("Cerrar billetes"); player.Wait(0.6f);
            Press("Perfil"); Snap("09_perfil"); Press("Ver todos los récords");
            foreach (string game in new[] { "Zombie Survival", "Piano", "Memory", "Trivia", "¿Qué prefieres?" })
            {
                Press(game); player.Slide("Scroll", Screen.height * 0.4f); player.Slide("Scroll", Screen.height * 0.4f);
                Snap("09_perfil_" + (game == "¿Qué prefieres?" ? "decisiones" : game.Split(' ')[0].ToLowerInvariant()), 0.8f);
            }
            Press("Ajustes"); Snap("10_ajustes"); Press("Más opciones"); Snap("11_ajustes_mas"); Press("Juegos"); player.Wait(0.5f);

            Press("Memory"); Snap("12_inicio_memory"); Press("Jugar"); player.Wait(3f);
            Press("Sin límite"); Snap("13_memory_portada");
            Press("Empezar"); Snap("14_memory_tablero", 2.5f);
            MemoryGame cards = Rules<MemoryGame>();
            for (int i = 0; i < cards.Size.Cards; i++)
            {
                if (cards[i] == MemoryCard.Solved) continue;
                int partner = Enumerable.Range(0, cards.Size.Cards).First(o => o != i && cards.DrawingOf(o) == cards.DrawingOf(i));
                if (cards.PairsFound == 6) { int odd = Enumerable.Range(0, cards.Size.Cards).First(o => o != i && o != partner && cards[o] == MemoryCard.Down); cards.Touch(i); player.Wait(0.2f); cards.Touch(odd); Snap("15_memory_fallo", 0.35f); player.Wait(2f); }
                partner = Enumerable.Range(0, cards.Size.Cards).First(o => o != i && cards.DrawingOf(o) == cards.DrawingOf(i));
                cards.Touch(i); player.Wait(0.1f); cards.Touch(partner); player.Wait(0.1f);
            }
            Snap("16_memory_resultado", 3f);
            Press("Volver al inicio"); player.Wait(4f); if (Player.Shows("Recoger")) { Snap("17_regalo_memory", 0.5f); Press("Recoger"); player.Wait(2.5f); }

            Press("Piano"); player.Wait(0.5f); Press("Jugar"); player.Wait(3f); shoot(tag + "18_piano_portada");
            Press("Empezar"); player.Wait(0.8f); Keys(40); shoot(tag + "19_piano"); LetGo(); player.Wait(1.5f); shoot(tag + "20_piano_seguir"); Press("No, gracias"); Snap("21_piano_resultado", 2.5f);
            Fingers.PressBack(); player.Wait(0.3f); Fingers.PressBack(); player.Wait(4f); if (Player.Shows("Recoger")) { Press("Recoger"); player.Wait(2.5f); }

            Press("Trivia"); player.Wait(0.5f); Press("Jugar"); player.Wait(3f); shoot(tag + "22_trivia_portada"); Press("Empezar"); Snap("23_trivia_pregunta");
            TriviaGame trivia = Rules<TriviaGame>();
            for (int turn = 0; trivia.Phase != TriviaPhase.Finished && turn < 40; turn++)
            {
                if (trivia.Phase == TriviaPhase.Choosing) Press("Libro 1");
                player.Wait(0.2f);
                Press("Answer " + ((turn == 1 ? trivia.RightAnswer + 1 : trivia.RightAnswer) % 4 + 1));
                if (turn < 2) Snap(turn == 0 ? "24_trivia_acierto" : "25_trivia_fallo", 1.2f);
                Press(trivia.Index + 1 == trivia.Count ? "Ver resultados" : "Siguiente");
            }
            Snap("26_trivia_resultado", 2.5f);
            Press("Volver al inicio"); player.Wait(4f); if (Player.Shows("Recoger")) { Press("Recoger"); player.Wait(2.5f); }

            Press("¿Qué prefieres?"); player.Wait(0.5f); Press("Jugar"); player.Wait(3f); shoot(tag + "27_decisiones_portada"); Press("Empezar"); Snap("28_decision");
            for (int i = 0; i < 10; i++) { Press(i % 3 == 0 ? "Saltar" : "Upper"); player.Wait(1f); }
            Snap("29_decisiones_resultado", 2f);
        }

        /// <summary>Lets the keys of the piano go by until the piece ends. A fever forgives the first one, and then one more is touched.</summary>
        private void LetGo()
        {
            for (float t = 0f; t < 16f && !Player.Shows("No, gracias"); t += 0.1f)
            {
                if (Rules<PianoGame>().Phase == PianoPhase.Waiting) Keys(1);
                player.Wait(0.1f);
            }
        }

        /// <summary>So many keys of the piano, each at its time.</summary>
        private static void Keys(int many)
        {
            PianoGame game = Rules<PianoGame>();
            for (int done = 0; done < many;)
            {
                for (int lane = 0; lane < PianoGame.Lanes; lane++) if (Fingers.IsDown(40 + lane) && !game.Falling.Any(k => k.IsHeld && k.Lane == lane)) Fingers.Lift(40 + lane);
                FallingKey next = game.Next();
                if (next != null && (game.Phase == PianoPhase.Waiting || game.Place >= next.Start))
                {
                    if (Fingers.IsDown(40 + next.Lane)) Fingers.Lift(40 + next.Lane);
                    Fingers.Press(40 + next.Lane, new Vector2((next.Lane + 0.5f) / PianoGame.Lanes * Screen.width, (float)((PianoGame.Below + 0.35) / (PianoGame.Below + PianoGame.Above)) * Screen.height));
                    done++;
                }
                World.Tick(1f / 60f);
            }
            for (int lane = 0; lane < PianoGame.Lanes; lane++) if (Fingers.IsDown(40 + lane)) Fingers.Lift(40 + lane);
        }
    }
}
