using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Berneox.Choices;
using Berneox.Memory;
using Berneox.Pass;
using Berneox.Piano;
using Berneox.Progress;
using Berneox.Survival;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = System.Random;

namespace Berneox.Playtest
{
    /// <summary>
    /// Somebody who touches everything without reading: random taps, back, double taps, screens that change
    /// their shape, pauses, and games entered and left in a hurry. After every step it checks what must always
    /// be true. A broken rule does not stop it: each one is told once, with the last steps before it.
    /// Usage: playtest monkey [seed] [output folder]. MONKEY_STEPS says how many steps (400) and MONKEY_SHOTS how many different screens to export (0).
    /// </summary>
    internal sealed class Monkey
    {
        private const float Step = 1f / 30f;
        private const int Thumb = 2, Other = 3, Keyboard = 40;
        private const BindingFlags Inside = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        private static readonly (int W, int H, float Notch, string Name)[] Shapes =
            { (720, 1280, 0f, "bajo"), (1080, 1920, 0f, "normal"), (1080, 2340, 90f, "largo"), (1080, 2640, 100f, "muy largo"), (1800, 2000, 0f, "desplegado") };

        private readonly Random random, second;
        private readonly int seed;
        private readonly string folder;
        private readonly List<string> trail = new List<string>();
        private readonly Dictionary<string, int> tapped = new Dictionary<string, int>();
        private readonly Dictionary<string, int> screens = new Dictionary<string, int>();
        private readonly Dictionary<string, (int Times, string Trail)> faults = new Dictionary<string, (int, string)>();
        private readonly HashSet<string> shot = new HashSet<string>();
        private int shape = 2, shots;
        private float busySince = -1f;

        // What was true after the last step.
        private int balance = -1, points = -1;
        private HashSet<string> collected = new HashSet<string>(), owned = new HashSet<string>();
        private bool mayPay, mayDelete;
        private int[] totals;
        private readonly long[] played = new long[PassSources.All.Count];
        private int deletions;
        private int basePoints;
        private readonly Dictionary<string, (int Objects, int Routines, int Running)> settled = new Dictionary<string, (int, int, int)>();
        private Dictionary<string, int> listeners;

        public int Taps { get; private set; }
        public int Steps { get; private set; }
        public int Homes { get; private set; }

        public Monkey(int seed, string folder) { this.seed = seed; this.folder = folder; random = new Random(seed * 7919 + 13); second = new Random(seed * 104729 + 7); }

        // ---- The visit ---------------------------------------------------------------------------

        /// <summary>Records of somebody who has played, so that far levels and closed songs can be reached.</summary>
        public static void Seed(int seed)
        {
            if (seed % 3 == 0) return;
            var records = new MemoryRecords();
            for (int level = 1; level <= (seed % 3 == 1 ? 9 : 16); level++)
                foreach (bool timed in new[] { true, false }) records.Register(new MemoryResult { level = level, timed = timed, won = true, milliseconds = 30000 + level * 900, mistakes = level / 3 });
            BerneoxStorage.Save("berneox.memory.records", records);
            var piano = new PianoRecords();
            foreach (PianoSong song in PianoSongs.All.Take(seed % 3 == 1 ? 3 : 8)) piano.Register(new PianoResult { song = song.Id, mode = PianoMode.Normal, score = 900, keys = 400, perfects = 200, bestStreak = 60, rounds = 3 });
            BerneoxStorage.Save("berneox.piano.records", piano);
        }

        public void Play()
        {
            int wanted = int.TryParse(Environment.GetEnvironmentVariable("MONKEY_STEPS"), out int s) ? s : 400;
            shots = int.TryParse(Environment.GetEnvironmentVariable("MONKEY_SHOTS"), out int n) ? n : 0;
            Wait(0.5f);
            while (Steps < wanted)
            {
                Steps++;
                Act();
                Check();
                if (Steps % 40 == 0) GoHome();
            }
            GoHome();
        }

        public void Report()
        {
            foreach (var fault in faults.OrderByDescending(f => f.Value.Times))
                Console.WriteLine($"ROTO x{fault.Value.Times} [{seed}] {fault.Key}\n    antes: {fault.Value.Trail}");
            Console.WriteLine($"MONO semilla {seed}: {Steps} pasos, {Taps} toques, {Homes} vueltas al inicio, {faults.Count} reglas rotas; pantallas: " + string.Join(", ", screens.OrderByDescending(p => p.Value).Select(p => p.Key + " " + p.Value)));
        }
        public int Faults => faults.Count;

        private void Broken(string what)
        {
            faults.TryGetValue(what, out (int Times, string Trail) known);
            faults[what] = (known.Times + 1, known.Trail ?? string.Join(" > ", trail.Skip(Math.Max(0, trail.Count - 14))));
        }
        private void Note(string what) { trail.Add(what); if (trail.Count > 400) trail.RemoveRange(0, 200); if (Environment.GetEnvironmentVariable("MONKEY_TELL") != null) Console.WriteLine($"  {Steps} f{World.Frame} {Where()}: {what}"); }

        // ---- What it sees ------------------------------------------------------------------------

        private static bool Has<T>() where T : MonoBehaviour => UnityEngine.Object.FindAnyObjectByType<T>() is object;
        private static object Field(object of, string name)
        {
            for (Type t = of.GetType(); t != null; t = t.BaseType)
                if (t.GetField(name, Inside) is FieldInfo f) return f.GetValue(of);
            throw new InvalidOperationException("No hay un campo " + name);
        }
        private static CasualGameScreen Game => UnityEngine.Object.FindAnyObjectByType<CasualGameScreen>();
        private static T Rules<T>() where T : class => Game is CasualGameScreen g ? Field(g, "game") as T : null;
        private static string Stage => Game is CasualGameScreen g ? Field(g, "stage").ToString() : null;

        /// <summary>Which screen is this, in a word.</summary>
        private string Where()
        {
            string over = SceneCurtain.IsBusy ? "+telón" : string.Empty;
            if (Has<TestAd>()) over += "+anuncio";
            if (TicketShop.IsOpen) over += "+tienda";
            if (PassPage.IsOpen) over += "+pase";
            if (MissionPage.IsOpen) over += "+misiones";
            if (LegalPage.IsOpen) over += "+documentos";
            if (DuelPage.IsOpen) over += "+retos";
            if (UnityEngine.Object.FindAnyObjectByType<GoOnPanel>() is object) over += "+seguir";
            if (World.SceneName == "BERNEOXHub")
            {
                BerneoxHubController hub = UnityEngine.Object.FindAnyObjectByType<BerneoxHubController>();
                if (hub is null) return "nada" + over;
                if (Field(hub, "intro") is object intro && !(intro is UnityEngine.Object o && !o)) return "entrada" + over;
                if (Field(hub, "gift") is object g && !(g is UnityEngine.Object p && !p)) over += "+regalo";
                return Field(hub, "page") + over;
            }
            if (Game is CasualGameScreen game) return World.SceneName + "." + Stage + (((GameObject)Field(game, "pause")).activeSelf ? "+pausa" : "") + (((GameObject)Field(game, "confirm")).activeSelf ? "+pregunta" : "") + over;
            if (UnityEngine.Object.FindAnyObjectByType<PrototypeCombatHud>() is PrototypeCombatHud hud && Field(hud, "menus") is HudMenus menus)
            {
                if (BoonPanel.Current is object) over += "+dones";
                if (((HudBackpack)Field(hud, "backpack")).IsOpen) over += "+mochila";
                if (((GameObject)Field(menus, "pause")).activeSelf) over += "+pausa";
                if (((GameObject)Field(menus, "confirm")).activeSelf) over += "+pregunta";
                if (Field(menus, "results") is GameObject end && end) over += "+resultados";
                if (SurvivalSession.Current is SurvivalSession run && run && run.Shelter.IsBuilding) over += "+construir";
            }
            return World.SceneName + over;
        }

        /// <summary>Everything that would answer to a finger, with a place where the finger finds it.</summary>
        private static List<(string Name, Component Owner, Vector2 At)> Controls()
        {
            var found = new List<(string, Component, Vector2)>();
            foreach (Graphic graphic in UnityEngine.Object.FindObjectsByType<Graphic>())
            {
                if (!graphic.raycastTarget || !graphic.enabled) continue;
                if (!(graphic.TryGetComponent(out Button button) && button.IsInteractable() || graphic.TryGetComponent(out HoldButton _))) continue;
                Rect on = graphic.rectTransform.OnScreen;
                foreach (Vector2 share in new[] { new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.15f), new Vector2(0.5f, 0.85f) })
                {
                    Vector2 at = new Vector2(on.x + on.width * share.x, on.y + on.height * share.y);
                    if (at.x < 0f || at.y < 0f || at.x >= Screen.width || at.y >= Screen.height) continue;
                    if (!ReferenceEquals(UnityEngine.EventSystems.Ui.Hit(at), graphic)) continue;
                    found.Add((graphic.name, graphic, at));
                    break;
                }
            }
            return found;
        }

        // ---- Fingers -----------------------------------------------------------------------------

        private void Wait(float seconds) { for (float t = 0f; t < seconds; t += Step) Tick(); }
        private void Tick()
        {
            World.Tick(Step);
            if (!SceneCurtain.IsBusy) busySince = -1f;
            else if (busySince < 0f) busySince = Time.unscaledTime;
            else if (Time.unscaledTime - busySince > 12f) Broken("el telón tapa todo más de 12 s");
        }

        private void TapAt(string name, Vector2 at, float hold = 0.07f)
        {
            tapped[name] = tapped.GetValueOrDefault(name) + 1;
            Taps++;
            if (name == "Usar 1 billete") mayPay = true;
            if (name == "Toca otra vez para borrarlos") mayDelete = true;
            Fingers.Press(Thumb, at);
            // Sometimes another finger is on something else, and both come up in the same frame.
            var others = Controls();
            bool both = others.Count > 0 && second.Next(5) == 0;
            if (both)
            {
                var other = others[second.Next(others.Count)];
                if (other.Name == "Usar 1 billete") mayPay = true;
                if (other.Name == "Toca otra vez para borrarlos") mayDelete = true;
                Note("y a la vez " + other.Name);
                Fingers.Press(Other, other.At);
            }
            Wait(hold);
            Fingers.Lift(Thumb);
            if (both) Fingers.Lift(Other);
            Tick();
        }

        private bool TapNamed(string name)
        {
            foreach (var c in Controls()) if (c.Name == name) { Note(name); TapAt(name, c.At); return true; }
            return false;
        }

        // ---- Steps -------------------------------------------------------------------------------

        private void Act()
        {
            string where = Where();
            screens[where] = screens.GetValueOrDefault(where) + 1;
            int dice = random.Next(100);
            // Most of what can go wrong is inside of the games.
            if (where == "Games" && random.Next(3) == 0) Enter();
            else if (Stage != null && !SceneCurtain.IsBusy && random.Next(4) == 0) Macro();
            else if (dice < 52) Poke();
            else if (dice < 60) Back();
            else if (dice < 65) Twice();
            else if (dice < 69) Together();
            else if (dice < 74) Drag();
            else if (dice < 79) Reshape();
            else if (dice < 83) Suspend();
            else if (dice < 84) { Note("poca memoria"); Application.RunOutOfMemory(); Tick(); }
            else if (dice < 95) Macro();
            else if (dice < 96) Store();
            else if (dice < 97 && random.Next(3) == 0) Reboot();
            else { Note("espera"); Wait(0.4f + (float)random.NextDouble() * 2.5f); }
            // Most of the time it does not even wait for what it has just started.
            int patience = random.Next(4);
            if (patience > 0) Wait(patience == 1 ? 0.1f : patience == 2 ? 0.4f : 1.2f);
        }

        /// <summary>One of the visible controls, sooner the ones that have been touched less.</summary>
        private void Poke()
        {
            var all = Controls();
            if (all.Count == 0) { Note("nada que tocar"); Wait(0.2f); return; }
            double Weight(string name) => (name == "Volver" || name == "Pause" ? 0.4 : 1.0) / (1.0 + tapped.GetValueOrDefault(name));
            double sum = all.Sum(c => Weight(c.Name)), dice = random.NextDouble() * sum;
            foreach (var c in all)
            {
                dice -= Weight(c.Name);
                if (dice > 0.0) continue;
                Note(c.Name);
                TapAt(c.Name, c.At, random.Next(12) == 0 ? 0.7f : 0.07f);
                return;
            }
        }

        private void Back() { int times = random.Next(5) == 0 ? 2 : 1; for (int i = 0; i < times; i++) { Note("atrás"); Fingers.PressBack(); Tick(); } }

        /// <summary>The same control twice, with one finger in a hurry or with two at once.</summary>
        private void Twice()
        {
            var all = Controls();
            if (all.Count == 0) return;
            var c = all[random.Next(all.Count)];
            if (c.Name == "Toca otra vez para borrarlos" || c.Name == "Borrar mis récords") mayDelete = true;
            if (c.Name == "Usar 1 billete") mayPay = true;
            Taps += 2;
            if (random.Next(2) == 0)
            {
                Note("dos dedos en " + c.Name);
                Fingers.Press(Thumb, c.At); Fingers.Press(Other, c.At); Tick();
                Fingers.Lift(Thumb); Fingers.Lift(Other); Tick();
                return;
            }
            Note("doble toque en " + c.Name);
            for (int i = 0; i < 2; i++) { Fingers.Press(Thumb, c.At); Tick(); Fingers.Lift(Thumb); Tick(); }
        }

        private void Together()
        {
            var all = Controls();
            if (all.Count < 2) return;
            var a = all[random.Next(all.Count)];
            var b = all[random.Next(all.Count)];
            foreach (var c in new[] { a, b })
            {
                if (c.Name == "Toca otra vez para borrarlos") mayDelete = true;
                if (c.Name == "Usar 1 billete") mayPay = true;
            }
            Note("a la vez " + a.Name + " y " + b.Name);
            Taps += 2;
            Fingers.Press(Thumb, a.At); Fingers.Press(Other, b.At); Tick();
            Fingers.Lift(Thumb); Fingers.Lift(Other); Tick();
        }

        private void Drag()
        {
            Vector2 from = new Vector2(Screen.width * (0.15f + 0.7f * (float)random.NextDouble()), Screen.height * (0.15f + 0.7f * (float)random.NextDouble()));
            bool aside = random.Next(3) == 0;
            float way = (random.Next(2) == 0 ? -1f : 1f) * (0.2f + 0.5f * (float)random.NextDouble());
            Vector2 whole = aside ? new Vector2(way * Screen.width, 0f) : new Vector2(0f, way * Screen.height);
            Note((aside ? "desliza de lado " : "desliza ") + way.ToString("0.0"));
            Fingers.Press(Thumb, from);
            for (int i = 1; i <= 8; i++) { Fingers.Move(Thumb, from + whole * i / 8f); Tick(); }
            // Letting go after a slide is not a tap.
            if (Fingers.Get(Thumb) is Fingers.Finger f) f.Data.eligibleForClick = false;
            Fingers.Lift(Thumb);
            Tick();
        }

        private void Reshape()
        {
            shape = random.Next(Shapes.Length);
            Note("pantalla " + Shapes[shape].Name);
            Shape();
            Tick();
        }
        private void Shape()
        {
            var s = Shapes[shape];
            bool wide = World.SceneName == "ZombiePrototype" && !SceneCurtain.IsBusy;
            Screen.Resize(wide ? s.H : s.W, wide ? s.W : s.H, s.Notch);
            // Unity tells it to whatever has changed its size.
            World.Broadcast("OnRectTransformDimensionsChange");
        }

        private void Suspend()
        {
            Note("se va a otra app");
            World.Broadcast("OnApplicationFocus", false);
            World.Broadcast("OnApplicationPause", true);
            if (random.Next(2) == 0) Tick();
            World.Broadcast("OnApplicationPause", false);
            World.Broadcast("OnApplicationFocus", true);
            Tick();
        }

        /// <summary>Android closes the app, and it is opened again.</summary>
        private void Reboot()
        {
            Note("Android cierra la app y se abre otra vez");
            if (random.Next(2) == 0) World.Broadcast("OnApplicationPause", true);
            foreach (int finger in new[] { Thumb, Other }) if (Fingers.IsDown(finger)) Fingers.Lift(finger);
            foreach (GameObject o in World.Objects.Where(o => o.transform.parentRaw is null).ToArray()) World.Kill(o);
            Time.timeScale = 1f;
            Screen.Resize(Shapes[shape].W, Shapes[shape].H, Shapes[shape].Notch);
            World.Boot("BERNEOXHub");
            settled.Clear();
            listeners = null;
            Wait(0.5f);
        }

        /// <summary>The server answers about the account, whenever it pleases.</summary>
        private void Store()
        {
            TicketStore store = UnityEngine.Object.FindAnyObjectByType<TicketStore>();
            if (store is null) { store = new GameObject("Simulated Store").AddComponent<TicketStore>(); UnityEngine.Object.DontDestroyOnLoad(store.gameObject); }
            int bought = BerneoxWallet.Current.bought + (random.Next(2) == 0 ? 5 : 0);
            string message = new[]
            {
                "settled\nabc123\n" + bought + "\n" + BerneoxWallet.Current.spent + "\n" + SeasonPass.Id + "=" + (BerneoxPass.Current.points + random.Next(3) * 200),
                "cancelled", "pending", "later", "other", "account", "algo"
            }[random.Next(3) == 0 ? random.Next(1, 7) : 0];
            Note("tienda responde " + message.Replace('\n', '/'));
            int before = BerneoxPass.Current.points;
            store.OnStore(message);
            basePoints += Math.Max(0, BerneoxPass.Current.points - before);
            settled.Clear();
            Tick();
        }

        // ---- Things with a purpose ---------------------------------------------------------------

        private void Macro()
        {
            if (SceneCurtain.IsBusy) { Note("espera al telón"); Wait(0.3f); return; }
            if (Rules<MemoryGame>() is MemoryGame memory && Stage == "Playing") { Solve(memory); return; }
            if (Rules<PianoGame>() is PianoGame piano && Stage == "Playing") { Perform(piano); return; }
            if (Rules<TriviaGame>() is TriviaGame trivia && Stage == "Playing") { Answer(trivia); return; }
            if (Rules<ChoicesGame>() is ChoicesGame choices && Stage == "Playing") { Choose(choices); return; }
            if (Two() is PairGame two && Stage == "Playing") { ChooseForTwo(two); return; }
            if (Stage == "Start" || Stage == "Results") { if (random.Next(4) == 0) TapNamed("Para dos"); foreach (string name in new[] { "Listo", "Empezar", "La revancha", "Tocar", "Siguiente nivel", "Repetir nivel", "Jugar otra vez", "Jugar otra vez" }) if (TapNamed(name)) return; }
            if (World.SceneName == "ZombiePrototype") { Survive(); return; }
            if (DuelPage.IsOpen) { Dare(); return; }
            switch (random.Next(8))
            {
                case 6: case 7: if (TapNamed("Retos")) Dare(); return;
                case 0: Enter(); return;
                case 1: Enter(); Wait((float)random.NextDouble()); Back(); return;
                case 2: if (TapNamed("Billetes")) { Tick(); TapNamed("Pase"); } return;
                case 3: if (TapNamed("Pase")) { Tick(); TapNamed("Billetes"); } return;
                case 4:
                    BerneoxPreferences.DarkTheme = !BerneoxPreferences.DarkTheme;
                    Note("otro tema");
                    if (UnityEngine.Object.FindAnyObjectByType<BerneoxHubController>() is BerneoxHubController hub) hub.GetType().GetMethod("Rebuild", Inside).Invoke(hub, null);
                    Tick();
                    return;
                default:
                    if (TapNamed("Pase") || PassPage.IsOpen) { Wait(0.5f); foreach (string name in new[] { "Recoger mi premio", "Estilos", "Cómo subir", "Premios" }) if (random.Next(2) == 0) TapNamed(name); foreach (var c in Controls().Where(c => c.Name.StartsWith("Recoger mis")).ToArray()) { Note(c.Name); TapAt(c.Name, c.At); } }
                    return;
            }
        }

        private void Enter()
        {
            string[] games = { "Zombie Survival", "Piano", "Memory", "Trivia", "¿Qué prefieres?" };
            TapNamed("Juegos");
            TapNamed(games[random.Next(games.Length)]);
            if (random.Next(2) == 0) Wait(0.4f);
            if (!TapNamed("Jugar")) return;
            if (random.Next(3) > 0) Wait(3f);
        }

        /// <summary>A challenge: leaving a mark, or typing the code of a friend, which may be wrong.</summary>
        private void Dare()
        {
            Tick();
            string[] games = { "Zombie Survival", "Piano", "Memory", "Trivia", "¿Qué prefieres?" };
            if (random.Next(2) == 0)
            {
                TapNamed(games[random.Next(games.Length)]);
                if (random.Next(3) > 0 && TapNamed("Dejar mi marca") && random.Next(3) > 0) Wait(3f);
                return;
            }
            if (!TapNamed("Escribir un código")) { if (random.Next(2) == 0) Back(); return; }
            Berneox.Duels.Challenge duel = BerneoxDuels.New((Berneox.Duels.DuelGame)random.Next(5)).With(random.Next(1, 3000));
            string code = Berneox.Duels.ChallengeCode.Write(duel);
            GUIUtility.systemCopyBuffer = random.Next(4) == 0 ? code.Substring(random.Next(6)) : Berneox.Duels.DuelWords.Invite(duel);
            Tick();
            Note("pega " + code);
            TapNamed("Pegar");
            if (random.Next(4) == 0) TapNamed("Borrar");
            if (random.Next(4) == 0) TapNamed("K");
            if (TapNamed("Empezar") && random.Next(3) > 0) Wait(3f);
        }

        private void Solve(MemoryGame game)
        {
            Note("resuelve Memory");
            bool careless = random.Next(3) == 0;
            for (int turn = 0; turn < 60 && Stage == "Playing" && game.Phase != MemoryPhase.Won; turn++)
            {
                int cards = game.Size.Cards;
                int first = Enumerable.Range(0, cards).FirstOrDefault(i => game[i] != MemoryCard.Solved);
                int second = random.Next(careless ? 2 : 6) == 0 ? Enumerable.Range(0, cards).Where(i => i != first && game[i] != MemoryCard.Solved).OrderBy(_ => random.Next()).First()
                    : Enumerable.Range(0, cards).First(i => i != first && game.DrawingOf(i) == game.DrawingOf(first));
                foreach (int card in new[] { first, second })
                    foreach (var c in Controls()) if (c.Name == "Card " + (card + 1)) { TapAt(c.Name, c.At); break; }
                // The powers at any moment: with a card turned, with two and with none.
                if (random.Next(5) == 0) TapNamed("Poder " + new[] { "Ojo", "Rayo", "Reloj" }[random.Next(3)]);
                if (random.Next(20) == 0) { Reshape(); return; }
                if (random.Next(24) == 0) { Suspend(); return; }
                if (careless) Wait(0.9f);
                CheckCards();
            }
            Wait(2f);
        }

        private void Perform(PianoGame game)
        {
            int keys = random.Next(5, 90);
            Note("toca " + keys + " teclas");
            float started = Time.unscaledTime;
            for (int done = 0; done < keys && Stage == "Playing" && game.Phase != PianoPhase.Finished && Time.unscaledTime - started < 90f;)
            {
                for (int lane = 0; lane < PianoGame.Lanes; lane++) if (Fingers.IsDown(Keyboard + lane) && !game.Falling.Any(k => k.IsHeld && k.Lane == lane)) Fingers.Lift(Keyboard + lane);
                for (FallingKey next = game.Next(); done < keys && next != null && (game.Phase == PianoPhase.Waiting || game.Place >= next.Start); next = game.Next())
                {
                    int touched = game.Keys;
                    if (Fingers.IsDown(Keyboard + next.Lane)) Fingers.Lift(Keyboard + next.Lane);
                    Fingers.Press(Keyboard + next.Lane, new Vector2((next.Lane + 0.5f) / PianoGame.Lanes * Screen.width, (float)((PianoGame.Below + 0.35) / (PianoGame.Below + PianoGame.Above)) * Screen.height));
                    Taps++;
                    if (game.Keys == touched) { done = keys; break; }
                    done++;
                }
                World.Tick(1f / 60f);
            }
            for (int lane = 0; lane < PianoGame.Lanes; lane++) if (Fingers.IsDown(Keyboard + lane)) Fingers.Lift(Keyboard + lane);
            if (random.Next(2) == 0) Wait(5f);
        }

        private void Answer(TriviaGame game)
        {
            Note("responde Trivia");
            int most = random.Next(1, 16);
            for (int i = 0; i < most && Stage == "Playing"; i++)
            {
                if (game.Phase == TriviaPhase.Choosing) TapNamed("Libro " + random.Next(1, 3));
                Wait(0.2f);
                for (int help = 0; help < TriviaHelpBar.Names.Length; help++) if (random.Next(5) == 0) { TapNamed("Comodín " + TriviaHelpBar.Names[help]); CheckTrivia(); }
                int option = random.Next(3) == 0 ? random.Next(4) : game.RightAnswer;
                TapNamed("Answer " + (option + 1));
                CheckTrivia();
                if (random.Next(5) == 0) Wait(0.5f);
                if (!TapNamed("Siguiente")) TapNamed("Ver resultados");
                CheckTrivia();
            }
        }

        private void Choose(ChoicesGame game)
        {
            Note("decide");
            int most = random.Next(1, 14);
            for (int i = 0; i < most && Stage == "Playing"; i++) { TapNamed(random.Next(5) == 0 ? "Saltar" : random.Next(2) == 0 ? "Upper" : "Lower"); Wait(random.Next(2) == 0 ? 0.1f : 0.9f); }
        }

        /// <summary>The game of ¿Qué prefieres? for two, if there is one.</summary>
        private static PairGame Two() => Game is ChoicesScreen screen ? Field(screen, "pair") as PairGame : null;

        private void ChooseForTwo(PairGame game)
        {
            Note("se conocen");
            int most = random.Next(2, 45);
            for (int i = 0; i < most && Stage == "Playing"; i++)
            {
                if (random.Next(6) == 0) TapNamed(random.Next(2) == 0 ? "Otra decisión" : "Mano en el fuego");
                foreach (string name in new[] { "Tomar el teléfono", "Seguir", random.Next(2) == 0 ? "Upper" : "Lower" }) if (TapNamed(name)) break;
                Wait(random.Next(3) == 0 ? 0.1f : 0.8f);
                Check();
            }
        }

        private void Survive()
        {
            SurvivalSession s = SurvivalSession.Current;
            if (s is null || !s) return;
            if (random.Next(3) == 0 && Time.timeScale > 0f && s.Player.IsAlive)
            {
                Note("cae en el bosque");
                for (float t = 0f; t < 80f && s.ElapsedSeconds < 50f && s.Player.IsAlive; t += Step) if (!PickCard()) Tick();
                // With the forest stopped nobody is hurt.
                for (int i = 0; i < 90 && s && s.Player.IsAlive; i++) { if (PickCard()) continue; if (Time.timeScale > 0f) s.Player.TakeDamage(1000f); Tick(); }
                Wait(2.5f);
                return;
            }
            if (random.Next(2) == 0 && Time.timeScale > 0f && s.Player.IsAlive) { Fight(s); return; }
            Note("camina");
            Vector2 at = new Vector2(Screen.width * 0.16f, Screen.height * 0.25f);
            Fingers.Press(1, at);
            for (int i = 0; i < 40; i++) { Fingers.Move(1, at + new Vector2(MathF.Cos(i * 0.1f), MathF.Sin(i * 0.1f)) * Screen.height * 0.1f); Tick(); }
            Fingers.Lift(1);
        }

        /// <summary>Touches any of the buttons of the choice of boons. False if there is none.</summary>
        private bool PickCard()
        {
            if (BoonPanel.Current is null) return false;
            var cards = Controls().Where(c => c.Name.StartsWith("Don ") || c.Name == "No, gracias" || c.Name == "Cambiar").ToArray();
            if (cards.Length == 0) { Tick(); return true; }
            var card = cards[random.Next(cards.Length)];
            Note(card.Name);
            TapAt(card.Name, card.At);
            return true;
        }

        /// <summary>A horde with everything at once: choices owed, a full fury, and buttons touched without looking.</summary>
        private void Fight(SurvivalSession s)
        {
            Note("pelea");
            for (int owed = random.Next(3); owed > 0; owed--) s.Boons.AddEmbers(s.Boons.Needed);
            if (random.Next(2) == 0) s.Skills.Fury.Add(FuryMeter.Full);
            TapNamed("Start Horde");
            int most = random.Next(60, 420);
            for (int i = 0; i < most && s && s.Player.IsAlive && World.SceneName == "ZombiePrototype"; i++)
            {
                if (BoonPanel.Current is object)
                {
                    // Sometimes it leaves the cards on the table, and does anything else with them there.
                    if (random.Next(4) == 0) return;
                    PickCard();
                }
                else if (random.Next(12) == 0) TapNamed(new[] { "Fury", "Dodge", "Interact", "Backpack", "Close", "Pause", "Continuar" }[random.Next(7)]);
                else if (random.Next(3) == 0 && s.Horde.ActiveZombies.Count > 0) s.Horde.ActiveZombies[random.Next(s.Horde.ActiveZombies.Count)].TakeDamage(30f, s.Player.transform.position, 2.4f, random.Next(3) == 0);
                else Tick();
                if (i % 5 == 0 && World.SceneName == "ZombiePrototype" && !SceneCurtain.IsBusy) CheckForest();
            }
        }

        // ---- What must always be true ------------------------------------------------------------

        /// <summary>In the forest the time only stops behind a screen, only bends for an instant, and what has been learned adds up.</summary>
        private void CheckForest()
        {
            SurvivalSession s = SurvivalSession.Current;
            PrototypeCombatHud hud = UnityEngine.Object.FindAnyObjectByType<PrototypeCombatHud>();
            if (s is null || !s || hud is null || !(Field(hud, "menus") is HudMenus menus) || !SurvivalWorld.Current || !SurvivalWorld.Current.IsReady) return;
            bool cards = Field(hud, "choosing") is BoonPanel panel && panel, offer = Field(hud, "offered") is GoOnPanel asked && asked, bag = ((HudBackpack)Field(hud, "backpack")).IsOpen;
            bool ends = Field(menus, "results") is GameObject end && end, ended = ends && ((CanvasGroup)Field(menus, "resultsGroup")).interactable;
            int open = (cards ? 1 : 0) + (offer ? 1 : 0) + (bag ? 1 : 0) + (menus.IsOpen ? 1 : 0);
            if (open > 1) Broken("dos pantallas a la vez en el bosque: " + Where());
            if (open == 0 && Time.timeScale == 0f) Broken("el bosque está parado y no hay nada abierto");
            if (open > 0 && Time.timeScale > 0f && (!ends || ended)) Broken("el bosque corre detrás de " + Where());
            if (Time.timeScale > 0f && Time.timeScale < 1f && !SlowMotion.IsOn) Broken("el tiempo se queda lento: " + Time.timeScale);
            if (cards != (BoonPanel.Current is object) || UnityEngine.Object.FindObjectsByType<BoonPanel>().Length > 1) Broken("la elección de dones no es una sola");

            BoonSet boons = s.Boons;
            if (boons.Owed < 0 || boons.Embers < 0 || boons.Embers >= boons.Needed) Broken($"la linterna tiene {boons.Embers} brasas de {boons.Needed} y debe {boons.Owed}");
            if (boons.Carried.Count(b => BoonCatalog.Get(b).Rarity != BoonRarity.Secret) > BoonSet.Places || boons.Carried.Any(b => boons.LevelOf(b) < 1 || boons.LevelOf(b) > BoonCatalog.Get(b).Levels)) Broken("dones de más: " + string.Join(", ", boons.Carried));
            PrototypePlayerHealth body = s.Player;
            if (body.CurrentHealth < 0f || body.CurrentHealth > body.MaximumHealth + 0.01f || Math.Abs(body.MaximumHealth - 100f - boons.ExtraHealth) > 0.01f) Broken($"vida {body.CurrentHealth} de {body.MaximumHealth}, con {boons.ExtraHealth} de más");
            if (!body.IsAlive && s.Skills.Fury.IsActive) Broken("la furia sigue después de caer");
            foreach (PrototypeZombieEnemy zombie in s.Horde.ActiveZombies) if (!zombie || zombie.IsDefeated || !zombie.gameObject.activeSelf) Broken("un zombi que ya no está sigue contando");
            foreach (PrototypeResourcePickup find in UnityEngine.Object.FindObjectsByType<PrototypeResourcePickup>()) if (!find.IsPulled && find.transform.position.y > 0.32f) Broken("algo flota sin que nadie se lo lleve");
            RunResult run = s.CurrentResult(), sane = run.Checked();
            if (run.style != sane.style || run.bestStreak != sane.bestStreak || run.hordesCleared != sane.hordesCleared) Broken($"cuentas imposibles: estilo {run.style}, racha {run.bestStreak} y {run.zombiesDefeated} zombis");
        }

        private int problems;
        private void Check()
        {
            // Turning the phone by hand while a scene turns it leaves the stand-in lying down, which no phone does.
            if (World.SceneName != "ZombiePrototype" && !SceneCurtain.IsBusy && Screen.width > Screen.height) { Shape(); Tick(); }
            for (; problems < World.Problems.Count; problems++) Broken("PROBLEMA " + World.Problems[problems].Split('\n')[0] + " en " + (World.Problems[problems].Split('\n').Skip(1).FirstOrDefault() ?? "").Trim());
            string where = Where();

            // Billetes only go away one by one, and only when somebody has said so.
            int now = BerneoxWallet.Current.Balance;
            if (balance >= 0 && now < balance && !(mayPay && now == balance - 1)) Broken($"se pierden billetes: de {balance} a {now} en {where}");
            balance = now;
            mayPay = false;
            PassState pass = BerneoxPass.Current;
            if (points >= 0 && pass.points < points) Broken($"se pierden puntos del pase: de {points} a {pass.points}");
            points = pass.points;
            if (collected.Any(c => !pass.collected.Contains(c))) Broken("se olvida un premio ya recogido");
            collected = new HashSet<string>(pass.collected);
            var looks = Looks.All.Where(l => BerneoxPass.Wardrobe.Has(l)).Select(l => l.Id).ToHashSet();
            if (owned.Any(l => !looks.Contains(l))) Broken("se pierde un estilo");
            owned = looks;
            foreach (string key in pass.collected)
            {
                PassReward reward = SeasonPass.Rewards(false).Concat(SeasonPass.Rewards(true)).FirstOrDefault(r => r.Key == key);
                if (reward?.Look != null && !looks.Contains(reward.Look.Id)) Broken("un estilo consta como recogido y no está: " + key);
            }
            Same("berneox.wallet", BerneoxWallet.Current);
            Same("berneox.pass", pass);
            Same("berneox.wardrobe", BerneoxPass.Wardrobe);

            if (World.SceneName != "ZombiePrototype" && Time.timeScale != 1f) Broken("el tiempo va a " + Time.timeScale + " en " + where);
            if (World.SceneName == "ZombiePrototype" && !SceneCurtain.IsBusy) CheckForest();
            if (AudioListener.pause && !Has<TestAd>()) Broken("el sonido se queda parado en " + where);
            if (World.SceneName == "BERNEOXHub" && !SceneCurtain.IsBusy) CheckGains();
            if (Game is MemoryScreen && !SceneCurtain.IsBusy) CheckCards();
            if (Game is TriviaScreen && !SceneCurtain.IsBusy) CheckTrivia();
            if (Two() is PairGame two && Stage == "Playing" && !SceneCurtain.IsBusy) CheckSecret(two);
            if (Game is PianoScreen && Stage == "Playing" && !SceneCurtain.IsBusy) CheckFever();
            Look(where);
        }

        private void Same(string key, object known)
        {
            string stored = PlayerPrefs.GetString(key, string.Empty);
            // A look that was never chosen is written as nothing at all until it is read again.
            if (stored.Length > 0 && stored.Replace("null", "\"\"") != JsonUtility.ToJson(known).Replace("null", "\"\"")) Broken("lo guardado no es lo que hay: " + key);
        }

        /// <summary>What has been played since the first visit must have become points, also after deleting the records.</summary>
        private void CheckGains()
        {
            BerneoxHubController hub = UnityEngine.Object.FindAnyObjectByType<BerneoxHubController>();
            if (hub is null) return;
            PlayerRecords records = PlayerProgress.Load();
            DailyState daily = BerneoxStorage.Load<DailyState>("berneox.daily");
            int[] now = PassSources.All.Select(s => s.Total(records, daily)).ToArray();
            if (totals == null) { totals = now; for (int i = 0; i < now.Length; i++) played[i] = now[i]; }
            bool less = false;
            for (int i = 0; i < now.Length; i++)
            {
                if (now[i] < totals[i]) { less = true; if (!mayDelete) Broken("bajan los récords de " + PassSources.All[i].Text + ": de " + totals[i] + " a " + now[i]); played[i] += now[i]; }
                else played[i] += now[i] - totals[i];
            }
            if (less) deletions++;
            mayDelete = false;
            totals = now;
            long due = 0;
            for (int i = 0; i < now.Length; i++) due += Math.Max(0, played[i] / PassSources.All[i].Every - deletions) * PassSources.All[i].Points;
            if (BerneoxPass.Current.points - basePoints < due) { Broken("faltan puntos del pase por lo jugado" + (deletions > 0 ? " tras borrar los récords" : "")); basePoints = BerneoxPass.Current.points - (int)due; }
        }

        private PianoGame heard;
        private int heardScore, heardFevers;

        /// <summary>The board says what the rules do: when there is a fever, how full the line is, and points that only go up.</summary>
        private void CheckFever()
        {
            if (!(Rules<PianoGame>() is PianoGame game)) return;
            if (!ReferenceEquals(heard, game)) { heard = game; heardScore = heardFevers = 0; }
            if (game.Score < heardScore) Broken("bajan los puntos de Piano: de " + heardScore + " a " + game.Score);
            if (game.Fever.Count < heardFevers || game.Fever.Count > heardFevers + 6) Broken("las fiebres pasan de " + heardFevers + " a " + game.Fever.Count + " en un paso");
            heardScore = game.Score;
            heardFevers = game.Fever.Count;
            if (game.Fever.IsOn != UnityEngine.Object.FindObjectsByType<Graphic>().Any(g => g.name == "Double")) Broken("hay fiebre " + game.Fever.IsOn + " y el ×2 dice lo contrario");
            if (game.Fever.IsOn && game.Phase == PianoPhase.Finished) Broken("una canción acaba con la fiebre encendida");
            if (game.Fever.IsOn && game.Fever.Charge > 0 || game.Fever.Charge > game.Fever.Need) Broken("la línea se llena de más");
            if (game.Golden > game.GoldenSeen || game.Fever.Whole > game.Fever.Count) Broken("se cuentan más doradas o fiebres de las que hubo");
            if (game.Falling.Count(k => k.IsSpark && !k.IsTouched) > 1) Broken("dos teclas encienden la misma fiebre");
            if (game.Falling.Count > 40) Broken("se quedan teclas ya tocadas: " + game.Falling.Count);
        }

        /// <summary>Once still, each card is in its place, with the face that the rules say.</summary>
        private void CheckCards()
        {
            if (!(Game is MemoryScreen screen) || Stage != "Playing" || UiMotion.IsMoving || !(Field(screen, "cards") is Array cards)) return;
            MemoryGame game = Rules<MemoryGame>();
            if (game == null || cards.Length != game.Size.Cards) return;
            float gap = Convert.ToSingle(Field(screen, "CardGap"));
            for (int i = 0; i < cards.Length; i++)
            {
                object card = cards.GetValue(i);
                if (!(RectTransform)card.GetType().GetProperty("Place").GetValue(card)) return;
                RectTransform place = (RectTransform)card.GetType().GetProperty("Place").GetValue(card);
                if ((float)Field(card, "turn") < 1f || (bool)card.GetType().GetProperty("IsTravelling").GetValue(card)) continue;
                if ((MemoryCard)Field(card, "shown") != game[i]) Broken("una carta de Memory enseña " + Field(card, "shown") + " y es " + game[i]);
                float side = place.sizeDelta.x, pitch = side + gap;
                Vector2 corner = new Vector2(place.anchoredPosition.x - side * place.pivot.x, place.anchoredPosition.y + side * (1f - place.pivot.y));
                if (Math.Abs(corner.x - i % game.Size.Columns * pitch) > 2f || Math.Abs(corner.y + i / game.Size.Columns * pitch) > 2f) Broken("una carta de Memory está fuera de su sitio");
            }
            CheckPowers(screen, game);
        }

        private MemoryGame powersOf;
        private int[] powersKept;

        /// <summary>What shines at the thumb is what the player has, and it is already written.</summary>
        private void CheckPowers(MemoryScreen screen, MemoryGame game)
        {
            int[] kept = MemoryScreen.LoadRecords().pouch.held;
            Array slots = (Array)Field(Field(screen, "powers"), "slots");
            // In a challenge both begin without any: what this phone keeps is neither used nor touched.
            bool isDuel = Field(screen, "duel") is object;
            if (!ReferenceEquals(powersOf, game)) (powersOf, powersKept) = (game, kept);
            if (isDuel && !kept.SequenceEqual(powersKept)) Broken("un reto toca los poderes guardados");
            for (int i = 0; i < kept.Length; i++)
            {
                MemoryPower power = (MemoryPower)i;
                if (!isDuel && kept[i] != (game.Has(power) ? 1 : 0)) Broken("el poder " + power + " guardado no es el que hay");
                object slot = slots.GetValue(i);
                if (slot == null) { if (MemoryPowers.IsFor(power, game.Limit.HasValue)) Broken("falta el botón de " + power); continue; }
                if (!(bool)Field(slot, "IsComing") && (bool)Field(slot, "IsHeld") != game.Has(power)) Broken("el botón de " + power + " no dice si lo hay");
            }
        }

        private TriviaGame quiz;
        private int quizScore;
        private readonly TriviaHelpState[] quizHelps = new TriviaHelpState[TriviaGame.HelpCount];

        /// <summary>The points of a game only go up, each help is spent once, and on the table there is what the rules say: always with the right answer among what can be touched.</summary>
        private void CheckTrivia()
        {
            TriviaGame game = Rules<TriviaGame>();
            if (game == null || Stage != "Playing") return;
            bool same = ReferenceEquals(game, quiz);
            if (same && game.Score < quizScore) Broken($"Trivia quita puntos: de {quizScore} a {game.Score}");
            quizScore = game.Score;
            quiz = game;
            for (int i = 0; i < quizHelps.Length; i++)
            {
                TriviaHelpState now = game.StateOf((TriviaHelp)i);
                if (same && now < quizHelps[i]) Broken($"el comodín {TriviaHelpBar.Names[i]} pasa de {quizHelps[i]} a {now}");
                quizHelps[i] = now;
            }
            if (game.Questions.Select(q => q.id).Distinct().Count() != game.Count) Broken("Trivia repite una pregunta en la misma partida");
            if (((GameObject)Field(Game, "pause")).activeSelf) return;
            for (int i = 0; i < 4; i++)
            {
                bool should = game.Phase == TriviaPhase.Asking && !game.IsRemoved(i);
                if (Player.Shows("Answer " + (i + 1)) != should) Broken($"la respuesta {i + 1} de Trivia {(should ? "no se puede tocar" : "se puede tocar")} en {game.Phase}");
            }
            if (game.Phase == TriviaPhase.Asking && game.IsRemoved(game.RightAnswer)) Broken("un comodín quita la respuesta buena");
            if (Player.Shows("Libro 1") != (game.Phase == TriviaPhase.Choosing)) Broken("los libros de Trivia no están cuando toca");
        }

        /// <summary>Between both players nothing on the screen may tell what the first one chose.</summary>
        private void CheckSecret(PairGame game)
        {
            string shown = Field(Game, "shown").ToString();
            bool uncovered = (bool)Field(Game, "uncovered");
            Text[] texts = UnityEngine.Object.FindObjectsByType<Text>().ToArray();
            if (game.Stage == PairStage.Pass && Field(Game, "sign") is RectTransform sign && sign && texts.Any(t => Player.Plain(t) == game.Upper || Player.Plain(t) == game.Lower)) Broken("mientras el teléfono cambia de manos se lee una opción");
            if (game.Stage == PairStage.Pass && shown != "Shut") Broken("la elección está hecha y la puerta no se cierra");
            if (game.Stage == PairStage.Guess && game.Results.Count != game.Index) Broken("hay un resultado antes de adivinar");
            if (game.Stage == PairStage.Guess && texts.Any(t => t.name == "Word" || t.name == "Line")) Broken("se comenta una respuesta que nadie ha dado");
            if (game.Stage == PairStage.Reveal && !uncovered && texts.Any(t => Player.Plain(t) == game.Last.Word || Player.Plain(t) == game.Last.Line)) Broken("el resultado se lee antes de destaparlo");
            if (PlayerPrefs.Keeps(game.NameOf(0)) || PlayerPrefs.Keeps(game.NameOf(1))) Broken("un nombre acaba en lo guardado");
        }

        // ---- What is seen ------------------------------------------------------------------------

        /// <summary>Exports each different screen once, for shots.js, and looks for controls that a finger cannot reach.</summary>
        private void Look(string where)
        {
            if (SceneCurtain.IsBusy || UiMotion.IsMoving) return;
            // The two doors of a dilemma come in from the sides.
            if (Game is ChoicesScreen doors && Stage == "Playing" && Time.unscaledTime - (float)Field(doors, "changedAt") < 1f) return;
            // Cards that change places fly over the others.
            if (Game is MemoryScreen table && Field(table, "cards") is Array dealt && dealt.Cast<object>().Any(c => c is object && (bool)c.GetType().GetProperty("IsTravelling").GetValue(c))) return;
            string name = where + " " + Shapes[shape].Name;
            CheckReach(where);
            if (shots <= 0 || folder == null) return;
            name = new string((name + (BerneoxPreferences.DarkTheme ? " noche" : " claro")).Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            if (!shot.Add(name)) return;
            shots--;
            Export.Frame(folder, name);
        }

        private readonly HashSet<string> measured = new HashSet<string>();
        private void CheckReach(string where)
        {
            string key = where + "|" + Shapes[shape].Name;
            if (measured.Contains(key + "|3")) return;
            for (int i = 1; i <= 3; i++) if (measured.Add(key + "|" + i)) break;
            foreach (string fault in Reach()) Broken(fault + " [" + where + ", " + Shapes[shape].Name + "]");
        }

        /// <summary>The page or the dialog that something belongs to: the nearest thing around it that takes the whole screen.</summary>
        private static Transform Sheet(Transform at)
        {
            Transform last = at;
            for (; at is object; at = at.parentRaw)
            {
                last = at;
                if (!at.TryGetComponent(out Graphic g) || !g.raycastTarget) continue;
                Rect on = g.rectTransform.OnScreen;
                if (on.width > Screen.width * 0.95f && on.height > Screen.height * 0.75f) return at;
            }
            return last;
        }
        private static bool IsWithin(Transform at, Transform root) { for (; at is object; at = at.parentRaw) if (ReferenceEquals(at, root)) return true; return false; }

        /// <summary>Controls of the page on top that are cut by the edge of the screen or by another control.</summary>
        public static IEnumerable<string> Reach()
        {
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            foreach (Graphic graphic in UnityEngine.Object.FindObjectsByType<Graphic>().ToArray())
            {
                if (!graphic.raycastTarget || !graphic.enabled || !graphic.gameObject.activeInHierarchy) continue;
                if (!(graphic.TryGetComponent(out Button button) && button.IsInteractable() || graphic.TryGetComponent(out HoldButton _))) continue;
                if (graphic.GetComponentInParent<CanvasGroup>() is CanvasGroup g && (!g.blocksRaycasts || g.alpha < 0.05f)) continue;
                // What is in a list can be brought into sight.
                if (graphic.GetComponentInParent<ScrollRect>() is object) continue;
                Rect on = graphic.rectTransform.OnScreen;
                if (on.width < 2f || on.height < 2f) continue;
                int mine = 0, cut = 0, all = 0;
                var over = new Dictionary<string, int>();
                for (int x = 0; x < 7; x++)
                    for (int y = 0; y < 7; y++)
                    {
                        all++;
                        Vector2 at = new Vector2(on.x + on.width * (x + 0.5f) / 7f, on.y + on.height * (y + 0.5f) / 7f);
                        if (!screen.Contains(at)) { cut++; continue; }
                        Graphic hit = UnityEngine.EventSystems.Ui.Hit(at);
                        if (hit is object && (ReferenceEquals(hit, graphic) || IsWithin(hit.transform, graphic.transform))) { mine++; continue; }
                        if (hit is null) continue;
                        // A page over another one is meant to cover it.
                        if (!ReferenceEquals(Sheet(hit.transform), Sheet(graphic.transform))) { all = 0; x = y = 99; break; }
                        over[hit.name] = over.GetValueOrDefault(hit.name) + 1;
                    }
                if (all == 0) continue;
                if (cut * 5 > all) yield return $"«{graphic.name}» se sale de la pantalla ({cut * 100 / all} %)";
                foreach (var o in over) if (o.Value * 8 > all) yield return $"«{o.Key}» tapa «{graphic.name}» ({o.Value * 100 / all} %)";
            }
        }

        // ---- The way out -------------------------------------------------------------------------

        /// <summary>From anywhere, with back and with the buttons that say so, one gets to the start screen. There everything is counted.</summary>
        private void GoHome()
        {
            string from = Where(), path = from;
            for (int i = 0; ; i++)
            {
                string at = Where();
                if (at == "Games") break;
                if (i == 24) { Broken("no hay forma de volver al inicio desde " + from + ": " + path); return; }
                if (at.Contains("telón")) { Wait(1f); path += " > " + Where(); continue; }
                if (Has<TestAd>()) { Wait(6f); TapNamed("Cerrar el anuncio"); }
                else if (at == "entrada") { if (!TapNamed("Entrar como invitado") && !TapNamed("Seguir como invitado") && !TapNamed("Ground")) Wait(1f); }
                else if (TapExit()) { }
                else { Fingers.PressBack(); Note("atrás"); Tick(); }
                Wait(0.9f);
                path += " > " + Where();
            }
            Homes++;
            // Whatever was won flies to its place.
            for (int i = 0; i < 6 && !Where().StartsWith("Games+"); i++) Wait(0.7f);
            if (Where() == "Games+regalo") { TapNamed("Recoger"); Wait(3f); }
            Check();
            if (Where() != "Games") return;
            Count();
        }

        private bool TapExit()
        {
            if (World.SceneName == "BERNEOXHub") return false;
            foreach (string name in new[] { "Aceptar", "Salir al inicio", "No, gracias", "Volver al inicio" }) if (TapNamed(name)) return true;
            return false;
        }

        private readonly Dictionary<string, Dictionary<string, int>> firstClasses = new Dictionary<string, Dictionary<string, int>>();

        private static Dictionary<string, int> Classes() => ((System.Collections.IEnumerable)typeof(World).GetField("Running", Inside).GetValue(null)).Cast<object>().GroupBy(b => b.GetType().Name).ToDictionary(g => g.Key, g => g.Count());

        /// <summary>Twelve for the screen, twelve for the world, music and ambience.</summary>
        private const int MostVoices = 26;

        /// <summary>Things on the start screen must not grow from one visit to the next.</summary>
        private void Count()
        {
            string key = BerneoxPreferences.DarkTheme + "|" + BerneoxPreferences.ReducedMotion + "|" + BerneoxPreferences.LargeText + "|" + BerneoxPass.Waiting + "|" + BerneoxPass.ShowsGold;
            // The twelve voices of the world are made as they are needed and stay for good: they have a limit of their own.
            Dictionary<string, int> classes = Classes();
            int voices = classes.GetValueOrDefault("AudioSource");
            if (voices > MostVoices) Broken($"voces de sonido en el inicio: {voices}");
            int objects = World.Objects.Count, routines = World.Coroutines.Count, running = classes.Values.Sum() - voices;
            if (!settled.TryGetValue(key, out var first)) { settled[key] = (objects, routines, running); firstClasses[key] = Classes(); }
            else
            {
                if (objects > first.Objects + 25) Broken($"objetos en el inicio: de {first.Objects} a {objects}");
                if (routines > first.Routines + 2) Broken($"corrutinas en el inicio: de {first.Routines} a {routines}");
                if (running > first.Running + 12) Broken($"guiones en marcha en el inicio: de {first.Running} a {running}: " + string.Join(", ", Classes().Where(e => e.Value != firstClasses[key].GetValueOrDefault(e.Key)).Select(e => $"{e.Key} {firstClasses[key].GetValueOrDefault(e.Key)}->{e.Value}")));
            }
            Dictionary<string, int> now = Listeners();
            if (listeners == null) listeners = now;
            else foreach (var each in now) if (each.Value > listeners.GetValueOrDefault(each.Key)) { Broken($"oyentes de {each.Key}: de {listeners.GetValueOrDefault(each.Key)} a {each.Value}"); listeners[each.Key] = each.Value; }

            // What the start screen says is what there is.
            BerneoxHubController hub = UnityEngine.Object.FindAnyObjectByType<BerneoxHubController>();
            if (Field(hub, "chipLabel") is Text label && label && label.text != BerneoxWallet.Current.Balance.ToString()) Broken($"el inicio dice {label.text} billetes y hay {BerneoxWallet.Current.Balance}");
            if (Field(hub, "passChip") is RectTransform pill && pill)
            {
                string level = pill.GetComponentsInChildren<Text>().First(t => t.name == "Level").text;
                if (level != "Nivel " + BerneoxPass.Current.Level) Broken($"el inicio dice {level} y es {BerneoxPass.Current.Level}");
                string badge = pill.GetComponentsInChildren<Text>().FirstOrDefault(t => t.name == "Count")?.text ?? "0";
                if (badge != BerneoxPass.Waiting.ToString()) Broken($"el globo del pase dice {badge} y esperan {BerneoxPass.Waiting}");
            }
        }

        /// <summary>How many listen to each event that outlives a scene.</summary>
        private static Dictionary<string, int> Listeners()
        {
            var found = new Dictionary<string, int>();
            foreach (Type type in typeof(World).Assembly.GetTypes().Where(t => !t.IsGenericTypeDefinition))
                foreach (EventInfo each in type.GetEvents(Inside | BindingFlags.DeclaredOnly))
                    if (type.GetField(each.Name, BindingFlags.NonPublic | BindingFlags.Static) is FieldInfo field && field.GetValue(null) is Delegate calls) found[type.Name + "." + each.Name] = calls.GetInvocationList().Length;
            return found;
        }
    }
}
