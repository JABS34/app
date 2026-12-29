using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Berneox.Memory;
using Berneox.Pass;
using Berneox.Piano;
using Berneox.Survival;
using Berneox.Choices;
using Berneox.Trivia;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    /// <summary>Plays the scripted sessions. Usage: playtest [catalog|entries|damage|run|cases|zombies|limbs|moves|boons|bones|tour|dread|piano|memory|trivia|choices|billetes|pase|misiones|legal|soak|load|inspect|monkey|finds|look] [seed] [output folder]</summary>
    public static partial class Program
    {
        private static string folder;
        private static Stopwatch clock;
        private static Player player;
        /// <summary>Height of the phone of this session, held upright.</summary>
        private static int Tall = 2340;

        public static int Main(string[] args)
        {
            string session = args.Length > 0 ? args[0] : "run";
            int seed = args.Length > 1 ? int.Parse(args[1]) : 1;
            folder = args.Length > 2 ? Path.GetFullPath(args[2]) : null;
            SceneFile.Project = FindProject();
            UnityEngine.Random.InitState(seed);
            player = new Player(seed, Shoot, Log);
            World.Watches = Environment.GetEnvironmentVariable("PLAYTEST_GARBAGE") != null;
            clock = Stopwatch.StartNew();
            string failure = null;
            try
            {
                // Even seeds of the portrait sessions use a short phone and the light theme.
                bool small = seed % 2 == 0 && (session == "catalog" || session == "billetes" || session == "pase" || session == "misiones" || session == "legal" || session == "piano" || session == "camino" || session == "memory" || session == "trivia" || session == "choices" || session == "retos");
                Tall = small ? 1920 : 2340;
                Screen.Resize(1080, Tall, small ? 0f : 90f);
                BerneoxPreferences.DarkTheme = !small;
                // The catalog is seen as in a release build, where Trivia and ¿Qué prefieres? only have reviewed content.
                UnityEngine.Debug.isDebugBuild = session != "catalog";
                World.Boot("BERNEOXHub");
                if (session == "catalog") Catalog();
                else if (session == "entries") Entries();
                else if (session == "run") Run();
                else if (session == "cases") Cases();
                else if (session == "piano") Piano(seed);
                else if (session == "camino") Road(seed);
                else if (session == "memory") Memory();
                else if (session == "billetes") Billetes(seed);
                else if (session == "pase") Pase(seed);
                else if (session == "misiones") Misiones(seed);
                else if (session == "legal") Documents();
                else if (session == "trivia") Trivia();
                else if (session == "choices") Choices();
                else if (session == "retos") Challenges(seed);
                else if (session == "zombies") Zombies();
                else if (session == "limbs") Limbs();
                else if (session == "nuevos") Newcomers();
                else if (session == "moves") Moves();
                else if (session == "saltos") LeapsAll(seed);
                else if (session == "trepar") Climbs(seed);
                else if (session == "boons") Boons();
                else if (session == "manos") Hands();
                else if (session == "primera") ThroughItsEyes(seed);
                else if (session == "damage") Damage();
                else if (session == "tour") Tour();
                else if (session == "dia") WholeDay();
                else if (session == "imagen") Pictures();
                else if (session == "dread") Dread();
                else if (session == "inspect") { Enter(); Inspect(); }
                else if (session == "soak") Soak();
                else if (session == "load") Weigh(seed);
                else if (session == "bones") Bones();
                else if (session == "finds") failure = new MonkeyFinds(player, Shoot).All();
                else if (session == "look") new MonkeyFinds(player, Shoot).Look(seed);
                else if (session == "monkey")
                {
                    Monkey.Seed(seed);
                    if (seed % 3 > 0) World.Boot("BERNEOXHub");
                    Monkey monkey = new Monkey(seed, folder);
                    monkey.Play();
                    monkey.Report();
                    if (monkey.Faults > 0) failure = monkey.Faults + " reglas rotas";
                }
                else throw new InvalidOperationException("No hay ninguna sesión llamada " + session);
            }
            catch (InvalidOperationException e) { failure = e.Message; Shoot("fallo"); }

            foreach (string problem in World.Problems) Console.WriteLine("PROBLEMA " + problem);
            if (failure != null) Console.WriteLine("FALLO " + failure);
            Console.WriteLine($"{session} semilla {seed}: {World.Frame} fotogramas en {clock.Elapsed.TotalSeconds:0.0} s; " + string.Join(", ", player.Counters.Where(c => !c.Key.StartsWith("vista")).Select(c => c.Key + " " + c.Value)));
            Console.WriteLine($"  física: {Physics.Rebuilds} reconstrucciones; " + string.Join(", ", Physics.Movers.OrderByDescending(m => m.Value).Take(4)));
            Console.WriteLine("  sonidos: " + string.Join(", ", AudioSource.Played.OrderByDescending(p => p.Value).Select(p => p.Key + " " + p.Value)));
            if (session != "catalog")
                foreach (var cost in World.Cost.OrderByDescending(c => c.Value).Take(6))
                    Console.WriteLine($"  {cost.Key}: {cost.Value * 1e6 / Stopwatch.Frequency / World.Frame:0.0} us por fotograma, como mucho {World.Worst[cost.Key] * 1e3 / Stopwatch.Frequency:0.0} ms");
            if (Environment.GetEnvironmentVariable("PLAYTEST_GARBAGE") != null)
                foreach (var left in World.Garbage.Where(g => g.Key.EndsWith("Update")).OrderByDescending(g => g.Value).Take(14))
                    Console.WriteLine($"  {left.Key}: {left.Value / (double)World.Frame:0} bytes por fotograma");
            foreach (var one in Load.Scenes)
            {
                var canvases = Load.Joins.Where(j => j.Key.StartsWith(one.Key + " ")).OrderByDescending(j => j.Value.Pieces).ToArray();
                Console.WriteLine($"  {one.Key}: {one.Value.Frames} fotogramas, {canvases.Sum(j => j.Value.Pieces) / (double)one.Value.Frames:0.0} piezas de interfaz rehechas por fotograma, como mucho {one.Value.MostMade} objetos hechos en uno; "
                    + string.Join(", ", canvases.Take(6).Select(j => $"{j.Key.Substring(one.Key.Length + 1)} {j.Value.Pieces / (double)one.Value.Frames:0.0} (en {100 * j.Value.Frames / one.Value.Frames} %)")));
            }
            return failure == null && World.Problems.Count == 0 ? 0 : 1;
        }

        private static string FindProject()
        {
            for (DirectoryInfo at = new DirectoryInfo(AppContext.BaseDirectory); at != null; at = at.Parent)
                if (Directory.Exists(Path.Combine(at.FullName, "BERNEOXGame"))) return Path.Combine(at.FullName, "BERNEOXGame");
            throw new DirectoryNotFoundException("BERNEOXGame");
        }
        private static void Shoot(string name) { if (folder != null) Export.Frame(folder, name); }
        private static void Log(string text)
        {
            SurvivalSession s = SurvivalSession.Current;
            Console.WriteLine(s ? $"[{s.ElapsedSeconds,5:0}s horda {s.Horde.Round} vida {s.Player.CurrentHealth,3:0}] {text}" : "[catálogo] " + text);
        }
        private static void Expect(bool condition, string what) { if (!condition) throw new InvalidOperationException("Se esperaba: " + what); Log("bien: " + what); }

        /// <summary>The start screen: the opening, the five corners, the challenge, the medals and the settings.</summary>
        private static void Catalog()
        {
            // The logo draws itself from the edges to the middle.
            float shown = 0f;
            foreach (float moment in new[] { 0.42f, 0.7f, 1.05f, 1.45f, 1.8f, 1.95f, 2.12f, 2.35f, 3.2f }) { player.Wait(moment - shown); shown = moment; Shoot("ini_" + (int)(moment * 100f)); }
            player.Wait(1.2f); Shoot("ini_entrar");
            Expect(!Player.Shows("Continuar con Google") && Player.Shows("Entrar como invitado"), "sin Google configurado, a quien juega solo se le ofrece lo que funciona");
            Expect(BerneoxAccount.PurchaseGate == Berneox.Account.PurchaseGate.NeedsAccount, "sin cuenta no se puede comprar");
            player.Tap("Entrar como invitado");
            player.Wait(0.35f); Shoot("ini_salida_1"); player.Wait(0.25f); Shoot("ini_salida_2"); player.Wait(0.2f); Shoot("ini_salida_3"); player.Wait(0.3f); Shoot("ini_salida_4");
            CollectGifts();
            Shoot("cat_2_zombie");
            Expect(BerneoxAccount.Current.Kind == Berneox.Account.AccountKind.Guest, "queda dentro como invitado");
            Expect(Player.Shows("Jugar"), "Zombie Survival ofrece Jugar");
            string[] games = { "Zombie Survival", "Piano", "Memory", "Trivia", "¿Qué prefieres?" };
            for (int i = 1; i < games.Length; i++)
            {
                player.Swipe("Clearing", -420f);
                Expect(Player.Reads(games[i]), "deslizar el dedo lleva a " + games[i]);
                player.Wait(2f);
                Shoot("cat_2_" + new[] { "zombie", "piano", "memory", "trivia", "choices" }[i]);
            }
            Expect(Player.Shows("Jugar") == ChoicesScreen.IsReady, "¿Qué prefieres? se ofrece solo con decisiones revisadas: " + (ChoicesScreen.IsReady ? "sí" : "no"));
            player.Tap("Trivia");
            Expect(Player.Shows("Jugar") == TriviaScreen.IsReady, "Trivia se ofrece solo con preguntas revisadas: " + (TriviaScreen.IsReady ? "sí" : "no"));
            player.Swipe("Clearing", -60f);
            Expect(Player.Reads("Trivia"), "un roce corto no cambia de juego");
            player.Tap("Misiones de hoy");
            player.Wait(0.8f); Shoot("cat_3_misiones");
            Expect(MissionPage.IsOpen && PlayerProgress.LoadDaily().marks.Count == 3 && PlayerProgress.LoadDaily().marks.All(m => m.Mission.Game != "trivia" && m.Mission.Game != "choices"), "las tres misiones son de juegos que se pueden jugar");
            player.Tap("Cerrar misiones"); player.Wait(0.3f);
            player.Tap("Zombie Survival");

            // A short phone and a tablet.
            foreach ((string name, int width, int height) in new[] { ("bajo", 720, 1280), ("tableta", 1200, 1920) })
            {
                Screen.Resize(width, height, 0f);
                player.Tap("Piano"); player.Wait(2f); Shoot("cat_7_" + name + "_piano");
                player.Tap("Zombie Survival"); player.Wait(2f); Shoot("cat_7_" + name + "_zombie");
                player.Tap("Misiones de hoy"); player.Wait(0.8f); Shoot("cat_7_" + name + "_misiones"); player.Tap("Cerrar misiones"); player.Wait(0.3f);
                player.Tap("Perfil"); Shoot("cat_7_" + name + "_perfil");
                player.Tap("Ajustes"); Shoot("cat_7_" + name + "_ajustes");
                player.Tap("Juegos");
            }
            Screen.Resize(1080, 2340, 90f);

            // As if this person had already played for a while.
            Remember();
            player.Tap("Perfil"); Shoot("cat_4_perfil_nuevo");
            Leave("Piano"); Leave("Memory");
            player.Wait(0.5f);
            Shoot("cat_2_con_records");
            player.Tap("Perfil"); player.Tap("Zombie Survival"); player.Tap("Refugio firme"); Shoot("cat_4_perfil");
            player.Tap("Piano"); Shoot("cat_4_perfil_piano");
            player.Tap("Memory"); player.Slide("Scroll", 700f); player.Tap("Ver todos los récords"); player.Slide("Scroll", 900f); Shoot("cat_4_perfil_memory");

            player.Tap("Ajustes"); Shoot("cat_5_ajustes");
            player.Tap("Más opciones"); player.Slide("Scroll", 900f); Shoot("cat_5_mas_opciones");
            player.Tap("Borrar mis récords");
            Expect(Player.Shows("Toca otra vez para borrarlos"), "borrar pide confirmarlo");
            player.Slide("Scroll", -900f);
            player.Tap("Tema oscuro"); Shoot("cat_6_ajustes_claro");
            player.Tap("Juegos"); player.Wait(1f); Shoot("cat_6_juegos_claro");
            player.Tap("Memory"); player.Wait(2f); Shoot("cat_6_memory_claro");
            player.Tap("Perfil"); Shoot("cat_6_perfil_claro");
            player.Tap("Ajustes"); player.Tap("Tema oscuro"); player.Tap("Movimiento reducido");
            Fingers.PressBack(); player.Wait(0.1f);
            Expect(Player.Shows("Jugar"), "atrás vuelve a los juegos");
            player.Tap("Ajustes");
            Expect(AudioSource.Played.ContainsKey(BerneoxSound.HubMusic) && AudioSource.Played.ContainsKey("Tap_1"), "suenan la música y los botones");
            player.Tap("Efectos de sonido"); player.Tap("Música y ambiente");
            player.Wait(2f);
            int taps = AudioSource.Played["Tap_1"];
            player.Tap("Perfil"); player.Tap("Juegos");
            Expect(AudioSource.Played["Tap_1"] == taps, "sin efectos los botones callan");
            Expect(!UnityEngine.Object.FindObjectsByType<AudioSource>().Any(a => a.loop && a.isPlaying), "sin música no queda nada sonando");
        }

        /// <summary>The way into every game, from the touch on Jugar to the game in sight.</summary>
        private static void Entries()
        {
            player.Wait(0.5f); player.Tap("Ground"); player.Wait(0.8f); Shoot("ent_entrar");
            Expect(Player.Shows("Continuar con Google") && Player.Shows("Entrar como invitado"), "después del logo se elige cómo entrar");
            player.Tap("Continuar con Google"); player.Wait(0.5f); Shoot("ent_sin_google");
            Expect(Player.Shows("Entrar como invitado"), "si Google no responde se puede seguir como invitado");
            player.Tap("Entrar como invitado"); player.Wait(1.5f); CollectGifts();
            foreach (string game in new[] { "¿Qué prefieres?", "Trivia", "Memory", "Piano", "Zombie Survival" })
            {
                string name = game == "¿Qué prefieres?" ? "choices" : game == "Zombie Survival" ? "zombie" : game.ToLowerInvariant();
                player.Tap(game);
                player.Wait(2f);
                player.Tap("Jugar");
                string hub = World.SceneName;
                int step = 0;
                for (; World.SceneName == hub && step < 20; step++) { player.Wait(0.15f); if (World.SceneName == hub || name != "zombie") Shoot($"ent_{name}_{step:00}"); }
                Expect(World.SceneName != hub, "Jugar entra en " + game);
                // While the phone turns, the curtain is still closed.
                while (name == "zombie" && Screen.width < Screen.height) player.Wait(0.02f);
                for (int i = 0; i < 3; i++) { player.Wait(0.15f); Shoot($"ent_{name}_{step++:00}"); }
                player.Wait(0.6f);
                if (name == "zombie") break;
                Expect(Player.Shows("Empezar"), game + " se ve y se puede tocar");
                player.Tap("Volver");
                player.Wait(1.2f);
                Expect(Player.Shows("Jugar") && Player.Reads(game), "al volver se ve el mismo juego");
            }
        }

        /// <summary>The outline of each screen, as it is seen when loading takes long, and that nothing answers under it.</summary>
        private static void Bones()
        {
            player.Wait(0.5f); player.Tap("Ground"); player.Wait(0.8f); player.Tap("Entrar como invitado"); player.Wait(1.5f);
            foreach (string scene in new[] { "Piano", "Memory", "BERNEOXHub", "ZombiePrototype" })
            {
                bool ready = false;
                SceneCurtain.Go(scene, scene == "Memory" ? BerneoxPalette.Hex(0x2A2140) : BerneoxPalette.Night);
                while (World.SceneName != scene) player.Wait(1f / 30f);
                SceneCurtain.HoldWhile(() => !ready);
                if (scene == "ZombiePrototype") { Expect(!SurvivalWorld.Current.IsReady, "el bosque se levanta poco a poco"); while (Screen.width < Screen.height) player.Wait(1f / 30f); Screen.Resize(2400, 1080, 100f); }
                player.Wait(1.3f); Shoot("hueso_" + scene);
                Expect(SceneCurtain.IsBusy && UnityEngine.EventSystems.Ui.Hit(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)) is CurtainCloth, "mientras carga no se toca nada de detrás");
                ready = true;
                player.Wait(1.6f); Shoot("lista_" + scene);
                Expect(!SceneCurtain.IsBusy && !(UnityEngine.EventSystems.Ui.Hit(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)) is CurtainCloth), "al terminar se puede jugar en " + scene);
            }
            Expect(SurvivalWorld.Current.IsReady && Time.timeScale == 1f, "el bosque está entero y el tiempo corre");
        }

        /// <summary>Saved data that was cut short or edited by hand, little memory, and a page that nobody touches.</summary>
        private static void Damage()
        {
            string[] games = { "¿Qué prefieres?", "Trivia", "Memory", "Piano" };
            string[][] all =
            {
                new[] { "berneox.zombie.records", "{\"runsPlayed\":-5,\"bestSeconds\":2147483647,\"totalSeconds\":2147483647,\"totalZombies\":-9}", "{\"runsPlayed\":", "[]" },
                new[] { "berneox.zombie.unfinished", "{\"round\":-3,\"hordesCleared\":999999999,\"zombiesDefeated\":2147483647,\"secondsSurvived\":-1}", "nada", "{}" },
                new[] { "berneox.daily", "{\"day\":-2147483648,\"challenge\":\"otro\",\"baseline\":-7,\"missions\":-4,\"paid\":true,\"marks\":[{\"id\":\"no-existe\"},{\"id\":\"zombies\",\"from\":-2147483648},{\"id\":\"zombies\",\"done\":true},{}]}", "}{", "{\"day\":2147483647,\"completed\":2147483647,\"missions\":2147483647,\"marks\":[null,{\"id\":\"piano\",\"from\":2147483647},{\"id\":\"minutes\"},{\"id\":\"hunt\"},{\"id\":\"zombies\"},{\"id\":\"resources\"}]}" },
                new[] { "berneox.account", "{\"kind\":77,\"name\":\"\"}", "{", "null" },
                new[] { "berneox.wallet", "{\"gifts\":-5,\"bought\":2147483647,\"spent\":-9,\"collected\":[\"\",\"no-existe\"],\"challenges\":-2}", "{\"gifts\":", "{\"collected\":null}" },
                new[] { "berneox.piano.records", "{\"gamesPlayed\":-8,\"bestStreak\":-9,\"songs\":[{\"id\":\"no-existe\",\"bestScore\":-4},{\"id\":\"elisa\",\"bestScore\":-1,\"stars\":90,\"plays\":-3,\"bestFevers\":-2,\"bestGolden\":2147483647},{\"id\":\"elisa\"}]}", "{\"songs\":3", "{\"songs\":[null]}" },
                new[] { "berneox.memory.records", "{\"timed\":{\"highestLevel\":-50,\"sizes\":[]},\"relaxed\":{\"highestLevel\":2000000000,\"sizes\":[{\"timesSolved\":-1}]},\"pouch\":{\"held\":[9,-1],\"told\":[2147483647,-3]}}", "x", "{\"timed\":{},\"pouch\":null}" },
                new[] { "berneox.trivia.records", "{\"hits\":[1,2],\"asked\":[],\"recent\":[\"\",\"no-existe\"],\"bestStreak\":-4,\"helped\":[-1,2147483647],\"lastGame\":-7}", "{\"hits\":", "{\"recent\":[],\"helped\":null,\"lastGame\":2147483647}" },
                // What came with the missions, the pass, the powers, the helps and the fever.
                new[] { "berneox.pass", "{\"points\":-90,\"seen\":[-5,2147483647],\"collected\":[\"\",\"no-existe\",\"no-existe\"]}", "{\"points\":2147483647,\"seen\":[]}", "{\"seen\":null,\"collected\":null}" },
                new[] { "berneox.wardrobe", "{\"owned\":[\"\",\"no-existe\",\"fuego_verde\",\"fuego_verde\"],\"worn\":[\"no-existe\"]}", "{\"owned\":[\"dorso_luna\"],\"worn\":[\"dorso_luna\",\"dorso_luna\",\"\",\"\",\"\",\"\"]}", "{\"worn\":null}" },
                new[] { "berneox.choices.records", "{\"rounds\":-1,\"completed\":[9],\"seen\":[\"\"],\"last\":[\"no-existe\"]}", "\"", "{}" }
            };
            player.Wait(1f); player.Tap("Ground"); player.Wait(0.8f); player.Tap("Entrar como invitado"); player.Wait(1.5f); CollectGifts();
            for (int kind = 1; kind <= 3; kind++)
            {
                foreach (string[] each in all) PlayerPrefs.SetString(each[0], each[kind]);
                // As when the app is opened again: these two are only read once.
                foreach (Type kept in new[] { typeof(BerneoxPass), typeof(BerneoxWallet) })
                    kept.GetMethod("ResetCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
                foreach (string number in new[] { "berneox.choices.category", "berneox.memory.timed", "berneox.trivia.timed", "berneox.piano.mode" }) PlayerPrefs.SetInt(number, kind * 1000 - 2000);
                PlayerPrefs.SetFloat("berneox.camera.sensitivity", kind == 1 ? float.NaN : kind == 2 ? -4f : 1e9f);
                foreach (string game in games)
                {
                    player.Tap(game); player.Wait(0.5f); player.Tap("Jugar"); player.Wait(2.6f);
                    Expect(Player.Shows("Empezar"), game + " abre con datos dañados " + kind);
                    player.Tap("Empezar"); player.Wait(1.5f);
                    for (int step = 0; step < 8 && World.SceneName != "BERNEOXHub"; step++)
                    {
                        string way = new[] { "Aceptar", "Salir al inicio", "Volver" }.FirstOrDefault(Player.Shows);
                        if (way == null) Fingers.PressBack(); else player.Tap(way);
                        player.Wait(0.8f);
                    }
                    player.Wait(1.2f);
                    Expect(World.SceneName == "BERNEOXHub" && Player.Shows("Jugar"), game + " vuelve al inicio");
                    CollectGifts(false);
                }
                foreach (object read in new object[] { SurvivalSession.LoadRecords(), PianoScreen.LoadRecords(), MemoryScreen.LoadRecords(), TriviaScreen.LoadRecords(), ChoicesScreen.LoadRecords(), PlayerProgress.LoadDaily(), BerneoxPass.Current, BerneoxPass.Wardrobe, BerneoxWallet.Current })
                    Expect(!System.Text.RegularExpressions.Regex.IsMatch(JsonUtility.ToJson(read), "[:\\[,]-[0-9]|[:\\[,][0-9]{10}"), read.GetType().Name + " se lee sin cifras imposibles: " + JsonUtility.ToJson(read));
                player.Tap("Perfil"); player.Wait(1.5f); Shoot("dam_perfil_" + kind);
                Expect(!UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().Any(t => System.Text.RegularExpressions.Regex.IsMatch(t.text ?? "", "-[0-9]|NaN|Infinity")), "el perfil no enseña cifras imposibles");
                player.Tap("Juegos"); player.Wait(0.8f);
                foreach ((string open, string close) in new[] { ("Pase", "Cerrar pase"), ("Misiones de hoy", "Cerrar misiones") })
                {
                    if (!Player.Shows(open)) continue;
                    player.Tap(open); player.Wait(0.8f); Shoot("dam_" + open.Split(' ')[0].ToLowerInvariant() + "_" + kind);
                    Expect(!UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().Any(t => System.Text.RegularExpressions.Regex.IsMatch(t.text ?? "", "-[0-9]|NaN|Infinity|[0-9]{7}")), open + " no enseña cifras imposibles");
                    player.Tap(close); player.Wait(0.5f);
                }
                player.Tap("Juegos"); player.Wait(0.5f);
            }
            // Unity's own warnings about what was thrown away are expected here.
            World.Problems.RemoveAll(p => p.Contains("no se pudieron leer") || p.Contains("no se pudo leer"));

            player.Wait(6f);
            Expect(UnityEngine.Rendering.OnDemandRendering.renderFrameInterval == 2, "una página que nadie toca se dibuja la mitad de veces");
            player.Tap("Perfil");
            Expect(UnityEngine.Rendering.OnDemandRendering.renderFrameInterval == 1, "al tocarla vuelve a ir fina");
            typeof(Application).GetMethod("RunOutOfMemory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
            player.Wait(0.5f); player.Tap("Juegos"); player.Wait(0.5f); player.Tap("Piano"); player.Wait(1f);
            Expect(Player.Shows("Jugar"), "sigue funcionando después de soltar memoria");
            string[] idle = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Graphic>()
                .Where(g => g.raycastTarget && UnityEngine.EventSystems.Ui.Handler<UnityEngine.EventSystems.IEventSystemHandler>(g.transform) == null)
                .Select(g => g.name).Distinct().ToArray();
            Log("reciben toques sin usarlos: " + string.Join(", ", idle));
        }

        private static void DeleteRecords()
        {
            player.Tap("Ajustes");
            player.Tap("Más opciones");
            player.Slide("Scroll", 900f);
            player.Tap("Borrar mis récords");
            player.Tap("Toca otra vez para borrarlos");
        }

        /// <summary>Writes records like the ones of somebody who has played for a few days.</summary>
        private static void Remember()
        {
            RunRecords runs = SurvivalSession.LoadRecords();
            runs.Register(new RunResult { round = 5, hordesCleared = 4, zombiesDefeated = 86, secondsSurvived = 1012, resourcesGathered = 190 });
            BerneoxStorage.Save("berneox.zombie.records", runs);
        }

        /// <summary>As if a game of Trivia had just ended.</summary>
        private static void PlayedTrivia(int hits)
        {
            TriviaRecords quiz = TriviaScreen.LoadRecords();
            quiz.gamesPlayed++;
            quiz.hits[0] += hits;
            quiz.asked[0] += 10;
            BerneoxStorage.Save("berneox.trivia.records", quiz);
        }

        /// <summary>Goes into a game and comes back, which reads the records again.</summary>
        private static void Leave(string game)
        {
            player.Tap("Juegos");
            player.Tap(game);
            player.Tap("Jugar");
            player.Wait(2.6f);
            Expect(World.SceneName == game, "Jugar abre " + game);
            player.Tap("Volver");
            player.Wait(1.2f);
            Expect(Player.Reads(game), "al volver se ve el mismo juego");
            CollectGifts(false);
        }

        /// <summary>From the logo to the campfire, touching it to go faster.</summary>
        private static void Arrive()
        {
            player.Wait(0.5f);
            player.Tap("Ground");
            player.Wait(0.6f);
            player.Tap("Entrar como invitado");
            player.Wait(1.5f);
            CollectGifts();
        }

        /// <summary>Waits for the card with what has been won, and takes it.</summary>
        private static void CollectGifts(bool required = true)
        {
            for (float t = 0f; t < 3f && !Player.Shows("Recoger"); t += 0.1f) player.Wait(0.1f);
            if (required) Expect(Player.Shows("Recoger"), "espera un premio");
            if (!Player.Shows("Recoger")) return;
            player.Wait(0.8f);
            player.Tap("Recoger");
            player.Wait(2f);
        }

        /// <summary>When a lost game asks whether to go on, says no.</summary>
        private static void Decline()
        {
            for (float t = 0f; t < 4f && !Player.Shows("No, gracias"); t += 0.1f) player.Wait(0.1f);
            Expect(Player.Shows("No, gracias"), "al perder se ofrece seguir");
            player.Wait(0.8f);
            player.Tap("No, gracias");
            player.Wait(1.2f);
        }

        private static void Enter()
        {
            Arrive();
            Begin();
        }

        /// <summary>From the catalog to the forest, with the phone lying down.</summary>
        private static void Begin()
        {
            player.Tap("Jugar");
            player.Wait(3.5f);
            Expect(World.SceneName == "ZombiePrototype", "Jugar abre Zombie Survival");
            Screen.Resize(2400, 1080, 100f);
            player.Wait(0.5f);
        }

        /// <summary>One whole visit: learn, gather, craft, build, fight, fall, repeat, leave and see the record.</summary>
        private static void Run()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            Shoot("run_1_inicio");
            player.DragCamera(-260f);
            player.DragCamera(260f);
            player.Gather(ItemId.Wood, 8);
            Shoot("run_2_recolectar");
            player.Gather(ItemId.Fiber, 4);
            player.Craft(ItemId.Bat);
            Expect(s.Combat.Equipped == ItemId.Bat, "el bate queda en la mano");
            player.Gather(ItemId.Wood, 8);
            Build("Pared", Vector3.forward, true);
            Fingers.PressBack(); player.Wait(0.1f);
            Expect(!s.Shelter.IsBuilding, "atrás sale de construir");
            Fingers.PressBack(); player.Wait(0.1f);
            Expect(Time.timeScale == 0f && Player.Shows("Continuar"), "atrás abre la pausa y detiene el tiempo");
            player.Wait(0.4f); Shoot("run_3_pausa");
            float frozen = s.Horde.Cycle.TimeToNextHorde;
            player.Wait(1f);
            Expect(frozen == s.Horde.Cycle.TimeToNextHorde, "el reloj no avanza en pausa");
            player.Tap("Continuar");
            if (!s.Horde.HordeActive) player.Tap("Start Horde");
            Expect(s.Horde.HordeActive, "la horda empieza al pedirla");
            player.Fight(180f);
            Expect(s.Horde.Cycle.CompletedRounds == 1 && s.Player.IsAlive, "la primera horda se supera");
            Expect(Math.Abs(s.Horde.Cycle.TimeToNextHorde - 180f) < 1f, "quedan 3 minutos hasta la siguiente");

            Shelter(s);
            Prepare(s);
            player.Fight(240f);
            Log("fin de la horda 2");
            // With good boons somebody who stands still may outlive a horde, but not many.
            for (int more = 0; more < 8 && s.Player.IsAlive; more++) { player.Wait(1f); if (!s.Horde.HordeActive) player.Tap("Start Horde"); player.Fight(300f, true); }
            for (float t = 0f; t < 120f && s.Player.IsAlive; t += 1f) player.Wait(1f);
            Expect(!s.Player.IsAlive, "la partida termina al caer");
            Decline();
            player.Wait(3f);
            Shoot("run_9_resultados");
            RunResult result = s.CurrentResult();
            Expect(Player.Shows("Jugar otra vez"), "aparece el resumen");
            // A burst can still take a zombie after the end, so the summary is what counts.
            int best = SurvivalSession.LoadRecords().bestScore;
            Expect(best > 0 && UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().Any(t => t.text.StartsWith(best + " puntos")), "el récord queda guardado: " + best + " puntos");
            player.Tap("Jugar otra vez");
            player.Wait(1.4f);
            s = SurvivalSession.Current;
            Expect(s.Player.CurrentHealth == 100f && s.Horde.Round == 0 && s.Shelter.PieceCount == 0, "la partida nueva empieza de cero");
            player.Tap("Pause");
            player.Tap("Salir al inicio");
            Shoot("run_10_confirmar");
            player.Tap("Aceptar");
            player.Wait(1.6f);
            Expect(World.SceneName == "BERNEOXHub", "se vuelve al catálogo");
            Screen.Resize(1080, 2340, 90f);
            player.Wait(0.5f);
            CollectGifts(false);
            player.Tap("Perfil");
            Shoot("run_11_perfil");
        }

        /// <summary>
        /// The first ten levels of Memory with every power won and used, a pause, a lost level, the jokers and the cards
        /// that move, and then a game without limit.
        /// </summary>
        private static void Memory()
        {
            Arrive();
            player.Tap("Memory"); player.Tap("Jugar"); player.Wait(3f);
            Expect(World.SceneName == "Memory", "Jugar abre Memory");
            Shoot("memory_1_inicio");
            player.Tap("Empezar"); player.Wait(0.05f); Shoot("memory_2_reparto"); player.Wait(2f);
            MemoryGame game = Rules<MemoryScreen, MemoryGame>();
            Expect(game.Elapsed == 0.0, "el reloj espera a la primera carta");
            Shoot("memory_2_nivel_1");
            Expect(Player.Shows("Poder Ojo") && Player.Shows("Poder Rayo") && !Player.Shows("Poder Reloj"), "sin límite de tiempo no hay Reloj");
            player.Tap("Poder Rayo"); player.Wait(0.3f);
            Expect(Player.Reads("Rayo: se gana con 3 parejas seguidas.") && game.PowersUsed == 0 && !game.HasStarted, "un poder que falta dice cómo se gana");

            int other = Enumerable.Range(1, game.Size.Cards - 1).First(i => game.DrawingOf(i) != game.DrawingOf(0));
            player.Tap("Card 1"); player.Wait(0.3f); player.Tap("Card " + (other + 1)); player.Wait(0.25f);
            Expect(game.Phase == MemoryPhase.Comparing, "dos cartas distintas se comparan");
            Shoot("memory_3_distintas");
            player.Tap("Pause");
            double stopped = game.Elapsed;
            player.Wait(3f);
            Expect(game.Elapsed == stopped && CardsInSight() == 0, "la pausa detiene el reloj y esconde las cartas");
            Shoot("memory_4_pausa");
            player.Tap("Continuar"); player.Wait(1.2f);
            Expect(game[0] == MemoryCard.Down && game[other] == MemoryCard.Down && CardsInSight() == game.Size.Cards, "las cartas distintas se tapan");
            FindPair(game); FindPair(game); player.Wait(0.15f); Shoot("memory_5_ojo_ganado");
            player.Wait(0.8f); Shoot("memory_5_ojo_en_su_sitio");
            Expect(game.Has(MemoryPower.Eye) && Player.Reads("Ojo: todas las cartas se dejan ver un momento."), "dos parejas seguidas dan el Ojo, que se explica la primera vez");
            SolveMemory(game);
            player.Wait(0.35f);
            Expect(CardWidths().All(w => w == 1f), "la última carta termina de girar");
            Shoot("memory_5_ultima");
            player.Wait(0.62f); Shoot("memory_5_recogida");
            player.Wait(1.6f);
            Expect(Player.Shows("Siguiente nivel"), "aparecen los resultados");
            Shoot("memory_6_resultados");

            // Second level: the powers won in the first one.
            player.Tap("Siguiente nivel"); player.Wait(1f);
            game = Rules<MemoryScreen, MemoryGame>();
            Expect(game.Has(MemoryPower.Eye) && game.Has(MemoryPower.Bolt), "los poderes pasan al nivel siguiente");
            Shoot("memory_7_con_poderes");
            player.Tap("Poder Ojo"); player.Wait(0.05f); Shoot("memory_7_ojo_se_abre"); player.Wait(0.4f);
            Expect(game.Phase == MemoryPhase.Peeking && Faces() == game.Size.Cards, "el Ojo enseña todas las cartas");
            Shoot("memory_7_ojo");
            player.Tap("Pause"); player.Wait(4f);
            Expect(game.Phase == MemoryPhase.Peeking && CardsInSight() == 0, "la pausa también cierra el Ojo");
            player.Tap("Continuar");
            Expect(game.Phase == MemoryPhase.Peeking, "y al volver sigue abierto lo que le quedaba");
            player.Wait(1.6f);
            Expect(game.Phase == MemoryPhase.Playing && Faces() == 0 && game.PowersUsed == 1, "después todas se tapan");
            player.Tap("Card 1"); player.Wait(0.3f); player.Tap("Poder Rayo"); Shoot("memory_7_rayo");
            Expect(game[0] == MemoryCard.Solved && game.PairsFound == 1 && game.Streak == 0, "el Rayo trae la pareja de la carta destapada");
            player.Wait(0.6f); player.Tap("Poder Rayo"); player.Wait(0.4f); Shoot("memory_7_sin_poderes");
            Expect(game.PowersUsed == 2, "un poder gastado no se usa dos veces");
            SolveMemory(game);
            player.Wait(3f); Shoot("memory_7_resultados_con_poderes");
            Expect(MemoryScreen.LoadRecords().timed.sizes[1].bestMilliseconds == game.Result.milliseconds + 20000 && MemoryScreen.LoadRecords().timed.sizes[1].fewestMistakes == 2, "cada poder suma 10 s y un fallo al récord");

            for (int level = 3; level <= 5; level++)
            {
                player.Tap("Siguiente nivel"); player.Wait(0.3f);
                game = Rules<MemoryScreen, MemoryGame>();
                Expect(game.Level == level && !game.Limit.HasValue, "nivel " + level + ", tablero de " + game.Size);
                if (level == 3)
                {
                    // Asked for in the middle of a comparison: it waits for the two cards.
                    other = Enumerable.Range(1, game.Size.Cards - 1).First(i => game.DrawingOf(i) != game.DrawingOf(0));
                    player.Tap("Card 1"); player.Tap("Card " + (other + 1)); player.Tap("Poder Rayo");
                    Expect(game.Phase == MemoryPhase.Comparing && game.PowersUsed == 0 && game[0] == MemoryCard.Up, "un poder no toca las cartas que se comparan");
                    player.Wait(1f);
                    Expect(game.PowersUsed == 1 && game.PairsFound == 1, "y se usa en cuanto se tapan");
                }
                SolveMemory(game, level == 5);
                player.Wait(1.7f);
            }
            player.Tap("Siguiente nivel"); player.Wait(0.3f);
            game = Rules<MemoryScreen, MemoryGame>();
            Expect(game.Level == 6 && game.Limit == 42.0, "el nivel 6 tiene 42 segundos");
            player.Tap("Card 1"); player.Wait(35f);
            Shoot("memory_8_pocos_segundos");
            player.Wait(9f);
            Expect(game.Phase == MemoryPhase.TimeUp && Player.Shows("Repetir nivel"), "sin tiempo se pierde el nivel");
            player.Wait(1f); Shoot("memory_9_sin_tiempo");
            Expect(MemoryScreen.LoadRecords().timed.highestLevel == 5, "un nivel perdido no cuenta");
            player.Tap("Repetir nivel"); player.Wait(0.6f);
            game = Rules<MemoryScreen, MemoryGame>();
            Expect(!game.Has(MemoryPower.Clock) && Player.Shows("Poder Reloj"), "con límite aparece el Reloj");
            for (int i = 0; i < 4; i++) FindPair(game);
            player.Wait(1f); Shoot("memory_10_reloj_ganado");
            Expect(game.Has(MemoryPower.Clock), "cuatro parejas seguidas dan el Reloj");
            player.Tap("Poder Reloj"); player.Wait(0.2f); Shoot("memory_10_reloj_vuela"); player.Wait(0.35f); Shoot("memory_10_reloj_llega");
            Expect(game.Limit == 52.0 && Player.Reads(HudFormat.Clock((float)Math.Ceiling(game.Limit.Value - game.Elapsed))), "el Reloj da 10 segundos más");
            SolveMemory(game);
            player.Wait(2.5f);
            Expect(MemoryScreen.LoadRecords().timed.highestLevel == 6, "el nivel 6 queda guardado");
            Shoot("memory_10_resultado_con_limite");

            player.Tap("Siguiente nivel"); player.Wait(0.6f);
            game = Rules<MemoryScreen, MemoryGame>();
            for (int i = 0; i < 4; i++) FindPair(game);
            player.Wait((float)(game.Limit.Value - game.Elapsed) + 0.3f); Shoot("memory_11_reloj_salta_solo");
            Expect(game.Limit == 66.0 && game.Phase == MemoryPhase.Playing && !game.Has(MemoryPower.Clock), "nadie pierde con el Reloj en la mano");
            SolveMemory(game); player.Wait(2.5f); Shoot("memory_11_viene_un_comodin");
            player.Tap("Siguiente nivel"); player.Wait(0.8f);
            game = Rules<MemoryScreen, MemoryGame>();
            int joker = Enumerable.Range(0, game.Size.Cards).First(game.IsJoker), any = Enumerable.Range(0, game.Size.Cards).First(i => !game.IsJoker(i));
            player.Tap("Card " + (joker + 1)); player.Wait(0.3f); Shoot("memory_11_comodin");
            player.Tap("Card " + (any + 1)); Shoot("memory_11_comodin_une");
            Expect(Enumerable.Range(0, game.Size.Cards).Count(i => game[i] == MemoryCard.Solved) == 3 && game[any] == MemoryCard.Solved, "el comodín une una carta con su pareja");
            player.Wait(0.8f);
            for (int i = 0; i < game.Size.Cards; i++) if (!game.IsJoker(i) && game[i] == MemoryCard.Down) { FindPair(game, i); }
            Expect(game.Phase == MemoryPhase.Won, "el otro comodín no se queda solo");
            player.Wait(2.5f);

            player.Tap("Siguiente nivel"); player.Wait(0.6f); SolveMemory(Rules<MemoryScreen, MemoryGame>()); player.Wait(2.5f);
            player.Tap("Siguiente nivel"); player.Wait(0.8f);
            game = Rules<MemoryScreen, MemoryGame>();
            int moved = 0;
            game.CardsMoved += (a, b) => moved++;
            for (int i = 0; i < 4; i++)
            {
                int first = Enumerable.Range(0, game.Size.Cards).First(c => game[c] == MemoryCard.Down);
                player.Tap("Card " + (first + 1));
                player.Tap("Card " + (Enumerable.Range(0, game.Size.Cards).First(c => game[c] == MemoryCard.Down && game.DrawingOf(c) != game.DrawingOf(first)) + 1));
                while (game.Phase == MemoryPhase.Comparing) World.Tick(1f / 60f);
            }
            player.Wait(0.2f); Shoot("memory_12_cartas_se_cruzan");
            Expect(moved == 1, "al cuarto fallo dos cartas cambian de sitio");
            player.Wait(1f);
            SolveMemory(game); player.Wait(2.5f);
            Expect(MemoryScreen.LoadRecords().timed.highestLevel == 10, "se llega al nivel 10");

            Fingers.PressBack(); player.Wait(0.2f);
            player.Tap("Nivel anterior"); player.Tap("Nivel anterior"); player.Tap("Nivel anterior"); Shoot("memory_13_niveles");
            player.Tap("Sin límite");
            Expect(Player.Reads("Nivel 1"), "sin límite se empieza por el primer nivel");
            BerneoxPreferences.ReducedMotion = true;
            player.Tap("Empezar"); player.Wait(0.3f);
            game = Rules<MemoryScreen, MemoryGame>();
            player.Tap("Card 1");
            Expect(game[0] == MemoryCard.Up && CardWidths().All(w => w == 1f), "con movimiento reducido la carta no gira");
            player.Tap("Poder Ojo");
            Expect(game.Phase == MemoryPhase.Peeking && Faces() == game.Size.Cards && !UiMotion.IsMoving, "y el Ojo las enseña todas a la vez");
            Shoot("memory_14_ojo_sin_movimiento");
            player.Wait(1.5f); player.Tap("Poder Rayo");
            Expect(game.PairsFound == 1, "el Rayo tampoco espera a ninguna animación");
            player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Cancelar");
            player.Tap("Continuar"); SolveMemory(game); player.Wait(1.5f); Shoot("memory_15_resultado_sin_movimiento");
            player.Tap("Volver al inicio"); player.Wait(1.6f);
            Expect(World.SceneName == "BERNEOXHub" && Player.Shows("Jugar"), "se vuelve al catálogo con Memory elegido");
            CollectGifts(false);
            Shoot("memory_16_catalogo");
            player.Tap("Perfil"); Shoot("memory_17_perfil");
            DeleteRecords();
            Expect(MemoryScreen.LoadRecords().timed.highestLevel == 0 && MemoryScreen.LoadRecords().pouch.held.Sum() == 0, "borrar los récords incluye Memory y sus poderes");
        }

        /// <summary>One pair, with the finger on each of its cards.</summary>
        private static void FindPair(MemoryGame game, int from = 0)
        {
            int first = Enumerable.Range(from, game.Size.Cards - from).First(i => game[i] == MemoryCard.Down);
            player.Tap("Card " + (first + 1));
            player.Tap("Card " + (Enumerable.Range(0, game.Size.Cards).First(i => i != first && game.DrawingOf(i) == game.DrawingOf(first)) + 1));
        }
        /// <summary>How many cards show something else than their back.</summary>
        private static int Faces() => CardBodies().Count(b => b.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i => i.name.StartsWith("Icon ") && i.sprite is object && i.sprite.name != "pic_back"));

        private static void SolveMemory(MemoryGame game, bool shoot = false)
        {
            for (int i = 0; i < game.Size.Cards; i++)
            {
                if (game[i] == MemoryCard.Solved) continue;
                int partner = Enumerable.Range(0, game.Size.Cards).First(o => o != i && game.DrawingOf(o) == game.DrawingOf(i));
                if (game[i] == MemoryCard.Down) player.Tap("Card " + (i + 1));
                player.Tap("Card " + (partner + 1));
                if (shoot && game.PairsFound == 9) { player.Wait(0.3f); Shoot("memory_7_nivel_5"); }
            }
            Expect(game.Phase == MemoryPhase.Won, "todas las parejas en " + game.Elapsed.ToString("0.0") + " s");
        }
        private static System.Collections.Generic.IEnumerable<Transform> CardBodies() =>
            UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Image>().Where(i => i.name == "Body" && i.gameObject.activeInHierarchy).Select(i => i.transform);
        private static int CardsInSight() => CardBodies().Count();
        private static System.Collections.Generic.IEnumerable<float> CardWidths() => CardBodies().Select(b => b.localScale.x);

        /// <summary>A game of Trivia with every help, the books and every kind of answer, two more to look for repeated questions, and the longest texts.</summary>
        private static void Trivia()
        {
            Arrive();
            player.Tap("Memory"); player.Swipe("Memory", -500f); player.Tap("Trivia"); player.Tap("Jugar"); player.Wait(3f);
            Expect(World.SceneName == "Trivia", "Jugar abre Trivia");
            Shoot("trivia_1_inicio");
            player.Tap("Ver Segunda oportunidad"); player.Wait(0.4f);
            Expect(Player.Reads(TriviaHelpBar.Meanings[(int)TriviaHelp.SecondChance]), "la portada explica cada comodín");
            Shoot("trivia_1b_que_hace");
            player.Tap("Empezar"); player.Wait(0.6f);
            TriviaGame game = Rules<TriviaScreen, TriviaGame>();
            var read = new System.Collections.Generic.HashSet<string>();
            Shoot("trivia_2_pregunta");
            player.Tap("Pause");
            double stopped = game.SecondsLeft;
            player.Wait(3f);
            Expect(game.SecondsLeft == stopped && !Player.Shows("Answer 1") && !Player.Shows("Comodín 50 y 50") && !Player.Reads(game.Question.question), "la pausa detiene el reloj y esconde la pregunta");
            player.Tap("Continuar");
            player.Tap("Comodín Vale doble"); player.Wait(0.4f);
            Expect(game.StateOf(TriviaHelp.Double) == TriviaHelpState.Locked && Player.Reads("«Vale doble» se gana con 3 aciertos seguidos."), "«Vale doble» no se regala, y dice cómo se gana");
            Shoot("trivia_2b_por_ganar");

            // First question: right, without help.
            int worth = game.Worth;
            read.Add(game.Question.id);
            player.Tap("Answer " + (game.RightAnswer + 1));
            Expect(game.Score == worth && Player.Reads("¡Correcto! +" + worth + " puntos") && Player.Reads(game.Question.explanation), "un acierto suma y se explica");
            Shoot("trivia_3_acierto"); player.Wait(1.2f); Shoot("trivia_3b_acierto");
            Expect(Player.Reads(game.Score + " puntos"), "los puntos llegan al contador");
            Expect(!Player.Shows("Answer 1") && !Player.Shows("Comodín Otra pregunta"), "no se puede cambiar la respuesta");

            // Second: «50 y 50». A finger that taps twice does not spend it: the helps come up where the button was.
            player.Tap("Siguiente"); player.Tap("Comodín 50 y 50"); player.Wait(0.5f);
            Expect(game.StateOf(TriviaHelp.Half) == TriviaHelpState.Ready, "tocar dos veces «Siguiente» no gasta un comodín");
            read.Add(game.Question.id);
            player.Tap("Comodín 50 y 50"); player.Wait(0.12f); Shoot("trivia_4_cincuenta_cayendo"); player.Wait(0.8f); Shoot("trivia_4b_cincuenta");
            int[] left = Enumerable.Range(0, 4).Where(i => Player.Shows("Answer " + (i + 1))).ToArray();
            Expect(left.Length == 2 && left.Contains(game.RightAnswer), "quedan dos respuestas y una es la buena");
            Expect(!Player.Shows("Comodín 50 y 50") && game.StateOf(TriviaHelp.Half) == TriviaHelpState.Spent, "«50 y 50» se ve gastado y no se puede repetir");
            player.Tap("Answer " + (game.RightAnswer + 1));

            // Third: the streak earns «Vale doble».
            player.Tap("Siguiente"); player.Wait(0.5f); Shoot("trivia_5_dos_seguidas");
            read.Add(game.Question.id);
            player.Tap("Answer " + (game.RightAnswer + 1)); player.Wait(0.4f); Shoot("trivia_5b_racha");
            Expect(game.StateOf(TriviaHelp.Double) == TriviaHelpState.Ready && Player.Reads("Has ganado «Vale doble»"), "tres seguidas dan «Vale doble»");

            // The books: whoever wants more points takes the one that gives them.
            player.Tap("Siguiente"); player.Wait(0.7f); Shoot("trivia_6_libros");
            Expect(game.Phase == TriviaPhase.Choosing && !Player.Shows("Answer 1") && !Player.Shows("Comodín Vale doble") && !Player.Reads(game.Book(0).question) && !Player.Reads(game.Book(1).question), "llegan dos libros cerrados");
            player.Wait(40f);
            Expect(game.Phase == TriviaPhase.Choosing, "no hay prisa para elegir");
            int side = game.BookPoints(1) > game.BookPoints(0) ? 1 : 0;
            int told = game.BookPoints(side);
            player.Tap("Libro " + (side + 1)); Shoot("trivia_6b_se_abre"); player.Wait(0.12f); Shoot("trivia_6c_se_abre"); player.Wait(0.5f);
            Expect(game.Phase == TriviaPhase.Asking && game.Worth == told && Player.Reads(told + " puntos"), "la pregunta vale lo que decía su libro");
            read.Add(game.Question.id);
            int before = game.Score;
            player.Tap("Comodín Vale doble"); player.Wait(0.3f); Shoot("trivia_7_doble");
            Expect(game.Worth == told * 2 && Player.Reads(told * 2 + " puntos"), "«Vale doble» dobla la pregunta");
            player.Tap("Answer " + (game.RightAnswer + 1)); player.Wait(0.15f); Shoot("trivia_7b_doble_acierto");
            Expect(game.Score == before + told * 2 + 30, "y se cobra una vez, con la racha aparte");

            // Fifth: another question, and it is failed.
            player.Tap("Siguiente"); player.Wait(0.5f); Shoot("trivia_8_antes_de_cambiar");
            TriviaQuestion old = game.Question;
            read.Add(old.id);
            player.Tap("Comodín Otra pregunta"); Shoot("trivia_8b_cambiando"); player.Wait(0.6f); Shoot("trivia_8c_otra");
            Expect(game.Question.id != old.id && !read.Contains(game.Question.id) && game.Question.difficulty == old.difficulty && Player.Reads(game.Question.question) && !Player.Reads(old.question), "sale otra del mismo nivel que no había salido");
            read.Add(game.Question.id);
            before = game.Score;
            player.Tap("Answer " + ((game.RightAnswer + 1) % 4 + 1)); player.Wait(0.4f);
            Expect(game.Score == before && Player.Reads("No era esa"), "un fallo no suma ni quita");
            Shoot("trivia_9_fallo");

            // Sixth: the second chance.
            player.Tap("Siguiente"); player.Wait(0.5f);
            read.Add(game.Question.id);
            player.Tap("Comodín Segunda oportunidad"); player.Wait(0.4f); Shoot("trivia_10_segunda");
            worth = game.Worth;
            player.Tap("Answer " + ((game.RightAnswer + 1) % 4 + 1)); player.Wait(0.4f); Shoot("trivia_10b_perdonado");
            Expect(game.Phase == TriviaPhase.Asking && game.Worth == worth / 2 && !Player.Shows("Answer " + ((game.RightAnswer + 1) % 4 + 1)), "el primer fallo no cuenta");
            player.Tap("Answer " + (game.RightAnswer + 1)); player.Wait(0.4f); Shoot("trivia_10c_a_la_segunda");
            Expect(game.Score == before + worth / 2 && Player.Reads("¡A la segunda! +" + worth / 2 + " puntos"), "a la segunda se gana la mitad");

            // Seventh: the time runs out.
            player.Tap("Siguiente"); player.Wait(0.5f); player.Tap("Libro 2"); player.Wait(0.4f);
            read.Add(game.Question.id);
            player.Wait((float)game.SecondsLeft - 3.3f); Shoot("trivia_11_pocos_segundos"); player.Wait(3.6f);
            Expect(game.Phase == TriviaPhase.Explaining && Player.Reads("Se acabó el tiempo"), "sin tiempo se pasa a la explicación");
            Shoot("trivia_11b_sin_tiempo");
            player.Tap("Siguiente");
            FinishTrivia(game, read);
            Expect(game.Hits == 8 && Player.Reads("8 de 10 aciertos"), "aparecen los resultados: " + game.Score + " puntos");
            player.Wait(1.5f); Shoot("trivia_12_resultados");
            player.Tap("Pregunta 5"); player.Wait(0.4f); Shoot("trivia_12b_repaso");
            Expect(Player.Reads(game.Questions[4].question) && Player.Reads("Respuesta: " + game.Questions[4].answers[0]), "se puede repasar cada pregunta");
            player.Tap("Búho"); player.Wait(0.4f);
            Expect(Player.Reads("Para la próxima"), "el búho dice qué puede ir mejor");
            TriviaRecords saved = TriviaScreen.LoadRecords();
            Expect(saved.bestTimedScore == game.Score && saved.asked.Sum() == 10 && saved.helped.Sum() == 2, "el récord queda guardado, y aparte lo que se acertó con ayuda");
            Expect(read.Count == 11 && read.All(saved.recent.Contains), "la que se cambió también cuenta como vista");

            for (int i = 0; i < 2; i++)
            {
                player.Tap("Jugar otra vez"); player.Wait(0.3f);
                game = Rules<TriviaScreen, TriviaGame>();
                var more = new System.Collections.Generic.HashSet<string>();
                FinishTrivia(game, more);
                Expect(more.Count == 10 && !read.Overlaps(more), "otra partida sin repetir ninguna pregunta");
                read.UnionWith(more);
            }
            Expect(game.Hits == 10 && game.BestStreak == 10, "todo bien: " + game.Score + " puntos");
            player.Wait(1.5f); Shoot("trivia_13_record");

            // Somebody who knows little about history: its book gives more.
            saved = TriviaScreen.LoadRecords();
            saved.asked[3] = 9; saved.hits[3] = saved.helped[3] = 0;
            BerneoxStorage.Save("berneox.trivia.records", saved);
            player.Tap("Jugar otra vez"); player.Wait(0.3f);
            game = Rules<TriviaScreen, TriviaGame>();
            bool offered = false;
            while (game.Phase != TriviaPhase.Finished && !offered)
            {
                if (game.Phase == TriviaPhase.Choosing)
                {
                    side = game.IsPractice(0) ? 0 : 1;
                    if (offered = game.IsPractice(side)) { player.Wait(0.7f); Shoot("trivia_14_libro_por_repasar"); }
                    told = game.BookPoints(side);
                    player.Tap("Libro " + (side + 1));
                    player.Wait(0.2f);
                    Expect(game.Worth == told && (!offered || told == TriviaGame.PointsFor(game.Question.difficulty) + 50), "el libro da " + told + " puntos");
                }
                player.Wait(0.2f);
                player.Tap("Answer " + (game.RightAnswer + 1));
                player.Tap(game.Index + 1 == game.Count ? "Ver resultados" : "Siguiente");
            }
            Expect(offered, "el tema que más cuesta sale entre los libros");
            int games = TriviaScreen.LoadRecords().gamesPlayed;
            Fingers.PressBack(); player.Wait(0.3f); player.Tap("Empezar de nuevo"); player.Tap("Aceptar"); player.Wait(0.3f);

            // Without movement everything is in its place at once.
            BerneoxPreferences.ReducedMotion = true;
            Fingers.PressBack(); player.Wait(0.3f); player.Tap("Empezar de nuevo"); player.Tap("Aceptar"); player.Wait(0.2f);
            game = Rules<TriviaScreen, TriviaGame>();
            player.Tap("Comodín 50 y 50"); Shoot("trivia_15_sin_movimiento");
            player.Tap("Answer " + (game.RightAnswer + 1)); Shoot("trivia_15b_sin_movimiento");
            Expect(Player.Reads(game.Score + " puntos") && !UiMotion.IsMoving, "con movimiento reducido nada espera");
            BerneoxPreferences.ReducedMotion = false;

            // A bank whose texts all have the greatest length that review.py admits.
            string words = "Nombre muy largo que ocupa mucho espacio para comprobar que cabe entero en la pantalla sin cortarse nunca y sin salirse";
            System.Collections.Generic.List<TriviaQuestion> longest = Enumerable.Range(0, 60).Select(i => new TriviaQuestion
            {
                id = "largo" + i, category = i % 2 == 0 ? "entretenimiento" : "cultura", difficulty = i < 24 ? 1 : i < 48 ? 2 : 3,
                question = "¿" + words.Substring(0, 88) + "?", explanation = words.Substring(0, 110), source = "Comité Olímpico Internacional",
                answers = Enumerable.Range(0, 4).Select(a => words.Substring(a * 7, 27) + a).ToArray()
            }).ToList();
            System.Reflection.FieldInfo bank = typeof(TriviaScreen).GetField("available", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            object real = bank.GetValue(null);
            bank.SetValue(null, longest);
            BerneoxPreferences.LargeText = true;
            void Leave() { player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar"); player.Wait(1.6f); }
            Leave(); CollectGifts(false); player.Tap("Trivia"); player.Tap("Jugar"); player.Wait(3f);
            player.Tap("Sin tiempo"); player.Tap("Empezar"); player.Wait(30f);
            game = Rules<TriviaScreen, TriviaGame>();
            Expect(game.Phase == TriviaPhase.Asking, "sin tiempo se puede pensar");
            Shoot("trivia_16_letra_grande");
            player.Tap("Answer " + ((game.RightAnswer + 1) % 4 + 1)); player.Wait(0.5f); Shoot("trivia_16b_letra_grande_fallo");
            for (int i = 0; i < 2; i++) { player.Tap("Siguiente"); player.Wait(0.2f); player.Tap("Answer " + (game.RightAnswer + 1)); }
            player.Wait(0.8f); Shoot("trivia_16c_letra_grande_acierto");
            player.Tap("Siguiente"); player.Wait(0.8f); Shoot("trivia_16d_letra_grande_libros");
            FinishTrivia(game);
            player.Wait(1f); player.Tap("Pregunta 1"); player.Wait(0.5f); Shoot("trivia_16e_letra_grande_repaso");

            // So few questions that there is nothing to change them for.
            bank.SetValue(null, longest.Take(15).Concat(longest.Skip(30).Take(15)).ToList());
            player.Tap("Jugar otra vez"); player.Wait(0.6f); Shoot("trivia_17_pocas_preguntas");
            game = Rules<TriviaScreen, TriviaGame>();
            Expect(!Player.Shows("Comodín Otra pregunta") && Player.Reads("No hay otra"), "con muy pocas preguntas no se ofrece cambiarlas");
            Leave();
            bank.SetValue(null, real);
            Expect(TriviaScreen.LoadRecords().gamesPlayed == games + 1, "las partidas abandonadas no cuentan");
            Expect(World.SceneName == "BERNEOXHub" && Player.Shows("Jugar"), "se vuelve al catálogo con Trivia elegido");
            CollectGifts(false);
            Shoot("trivia_18_catalogo");
            player.Tap("Trivia");
            player.Tap("Perfil"); Shoot("trivia_19_perfil");
            DeleteRecords();
            Expect(TriviaScreen.LoadRecords().gamesPlayed == 0, "borrar los récords incluye Trivia");
        }
        /// <summary>Everything right from here to the end. It opens the first book of each pair.</summary>
        private static void FinishTrivia(TriviaGame game, System.Collections.Generic.HashSet<string> read = null)
        {
            while (game.Phase != TriviaPhase.Finished)
            {
                if (game.Phase == TriviaPhase.Choosing) player.Tap("Libro 1");
                read?.Add(game.Question.id);
                player.Wait(0.2f);
                player.Tap("Answer " + (game.RightAnswer + 1));
                player.Tap(game.Index + 1 == game.Count ? "Ver resultados" : "Siguiente");
            }
            player.Wait(0.2f);
        }

        /// <summary>Rounds of ¿Qué prefieres? with every kind of answer, doors that are pulled, a whole subject, two games for two, and the longest texts.</summary>
        private static void Choices()
        {
            Arrive();
            player.Tap("Memory"); player.Swipe("Memory", -500f); player.Tap("Trivia"); player.Tap("¿Qué prefieres?"); player.Tap("Jugar"); player.Wait(3f);
            Expect(World.SceneName == "Choices", "Jugar abre ¿Qué prefieres?");
            player.Wait(0.6f); Shoot("choices_1_inicio");
            player.Tap("Empezar"); player.Wait(0.5f);
            ChoicesGame game = Rules<ChoicesScreen, ChoicesGame>();
            string[] first = game.Turns.Select(t => t.Dilemma.id).ToArray();
            Shoot("choices_2_decision");
            player.Tap("Upper"); player.Wait(0.05f); Shoot("choices_3_crece"); player.Wait(0.3f);
            Expect(game.Turns[0].Chosen == game.Turns[0].Upper && Player.Reads(game.Turns[0].Chosen), "la elegida queda marcada");
            Shoot("choices_3_elegida");
            Expect(!Player.Shows("Lower"), "no se puede cambiar la elección");
            player.Tap("Pause"); player.Wait(2f);
            Expect(game.Index == 0, "la pausa no pasa a la siguiente");
            player.Tap("Continuar"); player.Wait(1f);
            Expect(game.Index == 1, "después llega otra decisión");
            player.Tap("Lower"); player.Wait(0.4f); Shoot("choices_4_abajo");
            for (int i = 0; i < 40 && game.Index == 1; i++) player.Wait(1f / 30f);
            player.Wait(0.24f); Shoot("choices_4_se_abre"); player.Wait(0.5f);
            player.Tap("Saltar"); player.Wait(0.8f);
            Expect(game.Index == 3 && game.Turns[2].Choice == Choice.Skipped, "se puede saltar");
            Pull(game);
            FinishRound(game);
            Expect(game.Chosen == 9 && Player.Reads("Tus elecciones") && Player.Reads("Elegiste 9 y saltaste 1."), "aparece el resumen");
            player.Wait(0.9f); Shoot("choices_5_resumen");
            Expect(ChoicesScreen.LoadRecords().rounds == 1, "la ronda queda contada");
            player.Tap("Jugar otra vez"); player.Wait(0.3f);
            game = Rules<ChoicesScreen, ChoicesGame>();
            Expect(!game.Turns.Any(t => first.Contains(t.Dilemma.id)), "la segunda ronda no repite nada");
            FinishRound(game);
            Expect(Player.Reads("¿Coinciden con las de quien tienes al lado?"), "sin saltar ninguna cambia el resumen");

            // A subject from the start to its end, and one round more.
            Fingers.PressBack(); player.Wait(0.2f);
            player.Tap("Comida"); Shoot("choices_6_tema");
            for (int round = 0; round < 4; round++)
            {
                player.Tap(round == 0 ? "Empezar" : "Jugar otra vez"); player.Wait(0.3f);
                game = Rules<ChoicesScreen, ChoicesGame>();
                Expect(game.Turns.All(t => t.Dilemma.category == "comida"), "la ronda es solo de comida");
                FinishRound(game);
            }
            Expect(ChoicesScreen.LoadRecords().completed[2] == 1, "el tema se completa una vez");
            Fingers.PressBack(); player.Wait(0.3f); player.Tap("Todos");
            ForTwo();

            // Options with the greatest length that review.py admits.
            const string words = "Encontrar extraordinarios laberintos subterráneos";
            System.Collections.Generic.List<Dilemma> longest = Enumerable.Range(0, 150).Select(i => new Dilemma
            {
                id = "largo" + i, category = new[] { "superpoderes", "viajes", "comida", "imposibles", "vida" }[i % 5], first = words.Substring(0, 44), second = words.Substring(4, 44)
            }).ToList();
            System.Reflection.FieldInfo bank = typeof(ChoicesScreen).GetField("available", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            object real = bank.GetValue(null);
            bank.SetValue(null, longest);
            BerneoxPreferences.LargeText = true;
            LongestForTwo();
            player.Tap("A solas"); player.Tap("Empezar"); player.Wait(0.5f);
            Shoot("choices_7_letra_grande");
            game = Rules<ChoicesScreen, ChoicesGame>();
            player.Tap("Lower"); player.Wait(0.4f); Shoot("choices_8_letra_grande_elegida"); player.Wait(0.7f);
            player.Tap("Saltar"); player.Wait(0.8f);
            FinishRound(game);
            player.Wait(0.9f); Shoot("choices_9_letra_grande_resumen");
            bank.SetValue(null, real);
            player.Tap("Jugar otra vez"); player.Wait(0.3f);
            player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar"); player.Wait(1.6f);
            Expect(ChoicesScreen.LoadRecords().rounds == 10, "la ronda abandonada no cuenta");
            Expect(World.SceneName == "BERNEOXHub" && Player.Shows("Jugar"), "se vuelve al catálogo con el juego elegido");
            CollectGifts(false);
            Shoot("choices_10_catalogo");
            player.Tap("Perfil"); Shoot("choices_11_perfil");
            DeleteRecords();
            Expect(ChoicesScreen.LoadRecords().rounds == 0, "borrar los récords incluye ¿Qué prefieres?");
        }
        /// <summary>The doors go with the finger: a small pull does nothing, and a long one chooses, to either side or over the other door.</summary>
        private static void Pull(ChoicesGame game)
        {
            int at = game.Index;
            player.Swipe("Upper", 90f); player.Wait(0.4f);
            Expect(game.Index == at && game.Current.Choice == Choice.None && Player.Shows("Upper"), "tirar un poco de una puerta y soltarla no elige nada");
            player.Slide("Upper", -120f); player.Wait(0.4f);
            Expect(game.Current.Choice == Choice.None, "empujarla un poco tampoco");
            float before = Height("Upper");
            Vector2 finger = Middle("Upper");
            Fingers.Press(2, finger);
            for (int i = 1; i <= 10; i++) { Fingers.Move(2, finger + new Vector2(-32f * i, 0f)); player.Wait(1f / 30f); }
            Expect(Height("Upper") > before + 200f && game.Current.Choice == Choice.None, "la puerta crece bajo el dedo antes de soltarla");
            Shoot("choices_4_tira");
            Fingers.Lift(2); player.Wait(0.1f);
            Expect(game.Turns[at].Choice == Choice.Upper, "tirar de una puerta hacia un lado la elige");
            player.Wait(1.2f);
            player.Swipe("Lower", 340f); Expect(game.Turns[at + 1].Choice == Choice.Lower, "también hacia el otro lado"); player.Wait(1.2f);
            player.Slide("Upper", 420f); Expect(game.Turns[at + 2].Choice == Choice.Lower, "empujar el borde hacia arriba agranda y elige la de abajo"); player.Wait(1.2f);
            player.Slide("Upper", -420f); Expect(game.Turns[at + 3].Choice == Choice.Upper, "y hacia abajo, la de arriba"); player.Wait(1.2f);
            Expect(game.Index == at + 4, "cada tirón elige una sola vez");
        }
        private static Rect On(string name) => UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Graphic>().Last(g => g.name == name && g.raycastTarget).rectTransform.OnScreen;
        private static float Height(string name) => On(name).height;
        private static Vector2 Middle(string name) => On(name).center;

        private static PairGame Two() => (PairGame)typeof(ChoicesScreen).GetField("pair", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .GetValue(UnityEngine.Object.FindAnyObjectByType<ChoicesScreen>());
        private static System.Collections.Generic.IEnumerable<Color> StepColours() => UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Image>().Where(i => i.name == "Step").Select(i => i.color);
        private static bool Says(string part) => UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().Any(t => t.text != null && Player.Plain(t).Contains(part));

        /// <summary>«¿Cuánto me conoces?» with fingers from the names to the talk at the end, and once more to improve it.</summary>
        private static void ForTwo()
        {
            player.Tap("Para dos"); player.Wait(0.5f); Shoot("choices_a_dos_inicio");
            Expect(Player.Reads("Gato") && Player.Reads("Pez"), "sin nombres, cada uno es su dibujo");
            player.Tap("Player 1"); player.Wait(0.4f); Shoot("choices_b_nombre_vacio");
            foreach (char letter in "INEO") player.Tap(letter.ToString());
            Expect(Player.Reads("Ineo"), "el nombre se escribe letra a letra");
            player.Tap("Borrar"); player.Tap("Tilde"); player.Tap("S"); player.Wait(0.2f);
            Expect(Player.Reads("Inés"), "se puede corregir");
            player.Tap("Cerrar"); player.Wait(0.3f);
            Expect(Player.Reads("Gato"), "cerrar sin «Listo» no cambia el nombre");
            player.Tap("Player 1"); foreach (char letter in "INE") player.Tap(letter.ToString()); player.Tap("Tilde"); player.Tap("S"); player.Wait(0.2f); Shoot("choices_b_nombre");
            player.Tap("Listo"); player.Wait(0.3f);
            Expect(Player.Reads("Inés"), "el nombre queda puesto");
            player.Tap("Player 2"); player.Wait(0.2f);
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(World.SceneName == "Choices" && Player.Reads("Pez") && !Player.Shows("Listo"), "atrás cierra el teclado y no el juego");
            Shoot("choices_c_dos_listos");

            int rounds = ChoicesScreen.LoadRecords().rounds;
            player.Tap("Empezar"); player.Wait(0.7f);
            PairGame game = Two();
            string[] played = ChoicesScreen.LoadRecords().last.ToArray();
            Expect(game.NameOf(0) == "Inés" && game.Stage == PairStage.Answer, "empieza eligiendo la primera persona");
            Shoot("choices_d_secreto");
            string swapped = game.Dilemma.id;
            player.Tap("Otra decisión"); player.Wait(0.7f);
            Expect(game.Dilemma.id != swapped && game.SparesLeft == 2 && Says("quedan 2"), "una decisión se puede cambiar por otra");

            string upper = game.Upper, lower = game.Lower;
            player.Tap("Upper"); Shoot("choices_e_se_cierra");
            Expect(game.Stage == PairStage.Pass, "la elección queda guardada");
            for (int i = 0; i < 30 && !Player.Shows("Tomar el teléfono"); i++) player.Wait(1f / 30f);
            player.Tap("Tomar el teléfono");
            Expect(game.Stage == PairStage.Pass, "un dedo con prisa no abre la puerta que se acaba de cerrar");
            player.Wait(0.8f); Shoot("choices_f_pasa_el_movil");
            Expect(!Says(upper) && !Says(lower) && !Player.Shows("Upper"), "mientras el teléfono cambia de manos no se ve ninguna opción");
            Expect(UnityEngine.EventSystems.Ui.Hit(new Vector2(Screen.width * 0.5f, Screen.height * 0.12f)).name.EndsWith("Leaf"), "la puerta cerrada recibe los toques de lo que tapa");
            player.Tap("Pause"); player.Wait(0.5f); player.Tap("Continuar"); player.Wait(0.2f);
            player.Tap("Tomar el teléfono"); player.Wait(0.05f); player.Tap("Lower");
            Expect(game.Stage == PairStage.Guess, "el segundo toque de un dedo con prisa no adivina sin haber visto nada");
            player.Wait(0.1f); Shoot("choices_g_se_abre"); player.Wait(0.6f);
            Expect(game.Stage == PairStage.Guess && Says(upper) && Says(lower), "la otra persona ve las dos opciones");
            Expect(game.Results.Count == 0 && UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Image>().Count(i => i.name == "Icon check" && i.rectTransform.localScale.x > 0f) == 0, "y nada marcado");
            Shoot("choices_h_adivina");
            player.Tap("Mano en el fuego"); player.Wait(0.4f); Shoot("choices_i_mano_en_el_fuego");
            Expect(game.IsVowed, "la mano está en el fuego");
            player.Tap(game.Upper == upper ? "Upper" : "Lower"); player.Wait(1.1f);
            Expect(game.Last.IsHit && !Player.Shows("Seguir") && !Player.Reads(game.Last.Word), "el resultado se hace esperar");
            Shoot("choices_j_dos_tapadas");
            Expect(StepColours().Distinct().Count() == 2, "tampoco lo cuenta la barra de arriba");
            player.Tap("Pause"); player.Wait(2f);
            Expect(!Player.Reads(game.Last.Word), "la pausa no las destapa");
            player.Tap("Continuar"); player.Wait(1.7f);
            Expect(Player.Reads(game.Last.Word) && Player.Reads(game.Last.Line), "se destapan las dos a la vez: " + game.Last.Word + " " + game.Last.Line);
            Shoot("choices_k_acierto");

            // A miss, by pulling instead of touching, and the rest as it comes.
            player.Tap("Seguir"); player.Tap("Otra decisión");
            Expect(game.SparesLeft == 2, "ni gasta una decisión de repuesto");
            player.Wait(0.7f);
            Expect(game.Answering == 1 && game.Stage == PairStage.Answer && Player.Reads("Pez, ¿qué prefieres?"), "ahora elige quien adivinaba, sin pasar el teléfono otra vez");
            upper = game.Upper;
            player.Swipe("Lower", -340f); player.Wait(1f);
            Expect(game.Stage == PairStage.Pass, "en secreto también se puede tirar de la puerta");
            player.Tap("Tomar el teléfono"); player.Wait(0.8f);
            player.Tap(game.Upper == upper ? "Upper" : "Lower"); player.Wait(3f);
            Expect(!game.Last.IsHit, "un fallo"); Shoot("choices_l_fallo");
            player.Tap("Seguir"); player.Wait(0.6f);
            PlayForTwo(game, new[] { true, true, true, false, true, true, false, true }, "choices_m_racha");
            Expect(game.Percent == 70 && Player.Reads("70 %") && Player.Reads("Inés y Pez se conocen un"), "el porcentaje es lo acertado: " + game.Percent + " %");
            Expect(game.HitsOf(0) + game.HitsOf(1) == 7 && Player.Reads("Acertó " + game.HitsOf(0) + " de 5") && Player.Reads("Acertó " + game.HitsOf(1) + " de 5"), "cada persona ve lo que acertó");
            Expect(Says("«" + game.Surprise.Guess + "»") && Player.Reads(game.Invitation), "y la decisión de la que hablar: " + game.Invitation);
            Shoot("choices_n_resultado");
            Expect(ChoicesScreen.LoadRecords().rounds == rounds + 1, "cuenta como una ronda");
            PlayerPrefs.SetString("prueba", JsonUtility.ToJson(new ChoicesRecords { last = { "Inés" } }));
            Expect(PlayerPrefs.Keeps("Inés"), "si un nombre se guardara en cualquier sitio, aquí se vería");
            PlayerPrefs.DeleteKey("prueba");
            Expect(!PlayerPrefs.Keeps("Inés") && !PlayerPrefs.Keeps("Ines") && !PlayerPrefs.Keeps("Pez") && !PlayerPrefs.Keeps(game.Surprise.Answer), "ni el nombre ni lo elegido se guardan");

            played = ChoicesScreen.LoadRecords().last.ToArray();
            player.Tap("La revancha"); player.Wait(0.6f);
            game = Two();
            Expect(game.NameOf(0) == "Inés" && !played.Contains(game.Dilemma.id), "la revancha conserva los nombres y no repite nada");
            PlayForTwo(game, new[] { true, true, true, true, true, true, true, true, true, true });
            Expect(game.Percent == 100 && !played.Intersect(game.Results.Select(r => r.Dilemma.id)).Any() && Says("La vez anterior, un 70 %."), "se compara con la vez anterior");
            Shoot("choices_o_cien");
            Fingers.PressBack(); player.Wait(0.5f);
            Expect(Player.Reads("Inés") && Player.Shows("Empezar"), "los nombres siguen puestos mientras no se sale");

            // With reduced motion, everything is in its place at once.
            BerneoxPreferences.ReducedMotion = true;
            player.Tap("Empezar"); player.Wait(0.2f);
            game = Two();
            upper = game.Upper;
            player.Tap("Upper"); Expect(Player.Shows("Tomar el teléfono") && !Says(upper), "con movimiento reducido la puerta tapa la elección al momento");
            player.Wait(0.5f); player.Tap("Tomar el teléfono"); player.Wait(0.4f); Shoot("choices_p_quieto_adivina");
            player.Tap("Lower"); player.Wait(0.5f); Shoot("choices_p_quieto_resultado");
            Expect(Player.Reads(game.Last.Word) && Player.Shows("Seguir"), "y el resultado no se hace esperar");
            BerneoxPreferences.ReducedMotion = false;
            player.Tap("Pause"); player.Tap("Empezar de nuevo"); player.Tap("Aceptar"); player.Wait(0.5f);
            Expect(Two().Results.Count == 0 && Two().Stage == PairStage.Answer, "se puede empezar de nuevo a la mitad");
            Fingers.PressBack(); player.Wait(0.2f); player.Tap("Continuar"); player.Wait(0.2f);
        }

        /// <summary>Plays what is left of a game for two. Each value says whether the guess is right.</summary>
        private static void PlayForTwo(PairGame game, bool[] hits, string picture = null)
        {
            foreach (bool hit in hits)
            {
                string wanted = game.Index % 3 == 0 ? game.Lower : game.Upper;
                player.Tap(game.Index % 3 == 0 ? "Lower" : "Upper"); player.Wait(0.8f);
                player.Tap("Tomar el teléfono"); player.Wait(game.Index % 2 == 0 ? 0.5f : 1.7f);
                player.Tap(game.Upper == wanted == hit ? "Upper" : "Lower"); player.Wait(2.5f);
                if (game.Last.IsHit != hit) throw new InvalidOperationException("La decisión " + (game.Index + 1) + " no sale como se esperaba");
                if (picture != null && game.Last.Streak == 3) Shoot(picture);
                player.Tap("Seguir"); player.Wait(0.6f);
            }
            player.Wait(1.6f);
        }

        /// <summary>The longest options and names, with large text.</summary>
        private static void LongestForTwo()
        {
            player.Tap("Pause"); player.Tap("Empezar de nuevo"); player.Tap("Aceptar"); player.Wait(0.5f);
            foreach (var each in new[] { (0, "Maximilian"), (1, "Maximilian") })
                ((string[])typeof(ChoicesScreen).GetField("names", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(UnityEngine.Object.FindAnyObjectByType<ChoicesScreen>()))[each.Item1] = each.Item2;
            player.Tap("Pause"); player.Tap("Empezar de nuevo"); player.Tap("Aceptar"); player.Wait(0.6f);
            PairGame game = Two();
            Expect(game.NameOf(1) == "Maximilian 2", "dos personas con el mismo nombre se distinguen");
            Shoot("choices_q_largo_secreto");
            player.Tap("Upper"); player.Wait(0.8f); Shoot("choices_q_largo_pasa");
            player.Tap("Tomar el teléfono"); player.Wait(0.7f); Shoot("choices_q_largo_adivina");
            player.Tap("Mano en el fuego"); player.Tap("Lower"); player.Wait(3f); Shoot("choices_q_largo_resultado");
            player.Tap("Seguir"); player.Wait(0.6f);
            PlayForTwo(game, new[] { false, false, true, false, false, false, false, false, false });
            Shoot("choices_q_largo_final");
            Fingers.PressBack(); player.Wait(1f); Shoot("choices_q_largo_inicio");
        }
        private static void FinishRound(ChoicesGame game)
        {
            while (!game.IsFinished)
            {
                player.Tap(game.Index % 2 == 0 ? "Upper" : "Lower");
                player.Wait(0.9f);
            }
            player.Wait(0.2f);
        }

        /// <summary>A song played well up to its crowns, another that ends in a slip, and one at an easy pace that loses its lives.</summary>
        private static void Piano(int seed)
        {
            Arrive();
            player.Tap("Piano"); player.Wait(2f); Shoot("piano_0_catalogo"); player.Tap("Jugar"); player.Wait(3f);
            Expect(World.SceneName == "Piano", "Jugar abre Piano");
            int preview = Strings();
            player.Wait(3f);
            Expect(Strings() > preview, "la canción elegida se oye antes de empezar");
            Shoot("piano_1_inicio");
            player.Swipe("Albums", -1400f); player.Tap("Noche y misterio"); player.Wait(0.4f); Shoot("piano_2_album");
            player.Tap("En la gruta del rey de la montaña"); player.Wait(0.4f);
            Expect(PlayerPrefs.GetString("berneox.piano.song", "") == "", "una canción cerrada no se puede elegir");
            player.Tap("Los clásicos"); player.Wait(0.3f);
            player.Slide("Songs", 900f); player.Wait(0.3f); Shoot("piano_2_lista"); player.Slide("Songs", -1800f); player.Wait(0.3f);
            Expect(Player.Shows("Tocar Himno a la alegría"), "mirar otro álbum no cambia la canción elegida, y el botón dice cuál es");
            player.Tap("Para Elisa"); player.Tap("Empezar"); player.Wait(0.6f);

            PianoGame game = Rules<PianoScreen, PianoGame>();
            Expect(game.Song.Id == "elisa" && game.Phase == PianoPhase.Waiting, "se toca la canción elegida, y la música espera");
            int before = Strings();
            player.Wait(2f);
            Expect(game.Place == 0 && Strings() == before && game.Lives == 1, "nada empieza hasta el primer toque");
            Shoot("piano_3_espera");
            System.Random hand = new System.Random(seed);
            SeeGold(game, hand);
            Perform(game, hand, () => game.Keys >= 17);
            Shoot("piano_4_partida");
            Expect(Strings() > before + 17, "suenan la melodía y la mano izquierda: " + (Strings() - before) + " notas");
            player.Tap("Pause"); before = Strings(); double place = game.Place;
            Shoot("piano_5_pausa");
            player.Wait(4f);
            Expect(game.Place == place && Strings() == before, "en pausa no avanza ni suena nada");
            Fingers.PressBack(); player.Wait(0.4f);
            Expect(!Player.Shows("Continuar") && game.Phase == PianoPhase.Waiting, "atrás reanuda, y la música espera a la tecla");
            Shoot("piano_6_reanudar");
            KeepFever(game, hand);

            bool held = false, pair = false;
            Perform(game, hand, () =>
            {
                if (!held && game.Falling.Any(k => k.IsHeld && k.HeldTo > k.Start + 0.6)) { held = true; Shoot("piano_7_sostenida"); }
                if (!pair && game.Rounds == 1 && game.Falling.Any(k => !k.IsTouched && k.Start - game.Place < 2 && game.Falling.Any(o => o != k && o.Start == k.Start))) { pair = true; Shoot("piano_8_dos_a_la_vez"); }
                return game.Rounds >= 3 && game.KeysOfRound > 20;
            });
            Expect(held && pair, "hay teclas largas y teclas a la vez");
            Expect(game.Rounds == 3 && game.Perfects > game.Keys * 0.6f, $"tres vueltas dan tres estrellas: {game.Keys} teclas, {game.Perfects} perfectas, racha {game.BestStreak}");
            Shoot("piano_9_coronas");
            SpendFever(game, hand);
            Perform(game, hand, () => false, 3);
            // The same finger on a lane with nothing: it ends.
            // The mistake is a touch where there is nothing, and that is not so at every moment.
            Perform(game, hand, () => Free(game) >= 0);
            Finger(Free(game), 0.9);
            Expect(game.Phase == PianoPhase.Finished, "en Normal, y sin fiebre, tocar donde no hay tecla acaba la partida");
            Shoot("piano_10_fallo");
            Decline();
            Shoot("piano_11_resultados");
            player.Wait(1.1f); Shoot("piano_11b_resultados");
            PianoRecords saved = PianoScreen.LoadRecords();
            Expect(saved.Of("elisa").bestFevers == game.Fever.Count && saved.Of("elisa").bestGolden == game.Golden, $"las fiebres y las doradas quedan guardadas: {game.Fever.Count} y {game.Golden} de {game.GoldenSeen}");
            Expect(saved.Of("elisa").BestScore(PianoMode.Normal) == game.Score && saved.Stars == 3, "el récord y las estrellas quedan guardados: " + game.Score + " puntos");

            Fingers.PressBack(); player.Wait(0.4f);
            Shoot("piano_12_estrellas");
            player.Swipe("Albums", 1400f); player.Tap("Primeras notas"); player.Wait(0.3f);
            player.Tap("Himno a la alegría"); player.Wait(0.2f); player.Tap("Tranquilo"); player.Tap("Empezar"); player.Wait(0.4f);
            game = Rules<PianoScreen, PianoGame>();
            Expect(game.Mode == PianoMode.Calm && game.Lives == 3, "el ritmo elegido se aplica");
            Perform(game, hand, () => game.Keys >= 6);
            for (int lives = 2; lives >= 0; lives--)
            {
                while (game.Lives > lives) player.Wait(0.05f);
                if (lives == 2) { player.Wait(0.3f); Shoot("piano_13_vida"); }
                if (lives == 0) break;
                Expect(game.Phase == PianoPhase.Waiting, "tras perder una vida la música espera");
                Perform(game, hand, () => false, 3);
            }
            Decline();
            Expect(Player.Shows("Jugar otra vez"), "sin vidas se acaba y se puede repetir");
            Shoot("piano_14_sin_vidas");
            player.Tap("Jugar otra vez"); player.Wait(0.4f);
            game = Rules<PianoScreen, PianoGame>();
            BerneoxPreferences.ReducedMotion = true;
            Perform(game, hand, () => game.Fever.IsOn);
            PlayFor(game, hand, 0.8f, "piano_f10_sin_movimiento");
            BerneoxPreferences.ReducedMotion = false;
            player.Tap("Pause"); player.Tap("Salir al inicio"); Shoot("piano_15_confirmar"); player.Tap("Aceptar"); player.Wait(1.8f);
            Expect(PianoScreen.LoadRecords().Of("alegria").plays == 2, "la partida abandonada también cuenta");
            Expect(World.SceneName == "BERNEOXHub" && Player.Shows("Jugar"), "se vuelve al catálogo con Piano elegido");
            CollectGifts(false);
            player.Tap("Perfil"); player.Wait(1.5f); player.Tap("Piano"); Shoot("piano_16_perfil");
        }
        /// <summary>Plays with one finger for each lane, never exactly on time, until something happens or so many keys have been touched.</summary>
        private static void Perform(PianoGame game, System.Random hand, Func<bool> until, int keys = int.MaxValue)
        {
            float started = Time.unscaledTime;
            for (int done = 0; done < keys && !until() && game.Phase != PianoPhase.Finished;)
            {
                Expect(Time.unscaledTime - started < 400f, "la canción avanza");
                for (int lane = 0; lane < PianoGame.Lanes; lane++)
                    if (Fingers.IsDown(Keyboard + lane) && !game.Falling.Any(k => k.IsHeld && k.Lane == lane)) Fingers.Lift(Keyboard + lane);
                double late = (hand.NextDouble() - 0.5) * 0.12 * game.Speed;
                for (FallingKey next = game.Next(); done < keys && next != null && (game.Phase == PianoPhase.Waiting || game.Place >= next.Start + late); next = game.Next())
                {
                    int touched = game.Keys;
                    Finger(next.Lane, 0.35);
                    Expect(game.Keys == touched + 1, "el dedo encuentra su tecla");
                    done++;
                }
                World.Tick(1f / 60f);
            }
            for (int lane = 0; lane < PianoGame.Lanes; lane++) if (Fingers.IsDown(Keyboard + lane)) Fingers.Lift(Keyboard + lane);
        }
        private const int Keyboard = 40;
        /// <summary>A finger on a lane, at so many keys over the line.</summary>
        private static void Finger(int lane, double height)
        {
            if (Fingers.IsDown(Keyboard + lane)) Fingers.Lift(Keyboard + lane);
            PianoLens lens = new PianoLens((double)Screen.width / Screen.height);
            lens.Project((lane + 0.5 - PianoGame.Lanes * 0.5) * lens.Lane, height * PianoLens.KeyMetres, 0, out double x, out double y);
            Fingers.Press(Keyboard + lane, new Vector2((float)x * Screen.width, (float)y * Screen.height));
        }
        private static int Strings() => AudioSource.Played.Where(p => p.Key.StartsWith("Piano_")).Sum(p => p.Value);

        /// <summary>The rules behind a quick game, to know what the simulated player should do.</summary>
        private static TGame Rules<TScreen, TGame>() where TScreen : MonoBehaviour => (TGame)typeof(TScreen)
            .GetField("game", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .GetValue(UnityEngine.Object.FindAnyObjectByType<TScreen>());
        /// <summary>
        /// The pass: its page, the points of a game, what each level gives, the golden way as the server would
        /// give it, and every look seen in its game.
        /// </summary>
        private static void Pase(int seed)
        {
            Arrive();
            PassState pass = BerneoxPass.Current;
            TicketWallet wallet = BerneoxWallet.Current;
            Wardrobe wardrobe = BerneoxPass.Wardrobe;
            Shoot("pase_1_inicio");
            Expect(Player.Reads("Nivel 0"), "el inicio enseña el nivel del pase");
            player.Tap("Pase"); player.Wait(0.9f); Shoot("pase_2_vacio");
            RecycledList list = UnityEngine.Object.FindAnyObjectByType<RecycledList>();
            Expect(PassPage.IsOpen && list.Built < 12, "de los 20 niveles solo existen las filas que caben: " + list.Built);
            Expect(!Player.Shows("Recoger mi premio") && Player.Shows("Ver el pase dorado"), "sin nada que recoger, la acción es ver el pase dorado");
            player.Tap("Ver el pase dorado"); player.Wait(0.5f); Shoot("pase_3_dorado");
            Expect(Player.Shows("No, gracias") && Player.Shows("Entrar con Google"), "se puede decir que no, y para comprar hace falta una cuenta");
            player.Tap("Entrar con Google"); player.Wait(0.5f);
            Expect(!wallet.OwnsPass, "sin configurar Google no se entra ni se vende nada");
            player.Tap("Condiciones y devoluciones"); player.Wait(0.4f); Shoot("pase_3b_devoluciones");
            Expect(Player.Reads("Compras y devoluciones"), "antes de comprar se lee cómo recuperar el dinero");
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(PassPage.IsOpen && Player.Shows("No, gracias"), "atrás vuelve a la oferta");
            player.Tap("No, gracias"); player.Wait(0.3f);
            Expect(PassPage.IsOpen && !Player.Shows("No, gracias"), "no, gracias cierra solo la oferta");
            player.Tap("Cómo subir"); player.Wait(0.3f); Shoot("pase_4_puntos");
            player.Tap("Estilos"); player.Wait(0.3f); Shoot("pase_5_estilos");
            player.Tap("Teclas de lava"); player.Wait(0.6f); Shoot("pase_5b_probar");
            Expect(Player.Reads("Nivel 7 del pase dorado") && wardrobe.Worn(LookKind.Keys).IsFirst, "un estilo cerrado dice dónde se gana y no se pone");
            player.Tap("No, gracias"); player.Wait(0.3f);
            Expect(PassPage.IsOpen && !Player.Shows("No, gracias"), "se puede decir que no");
            Trials(wallet, wardrobe, seed);
            player.Tap("Pase"); player.Wait(0.5f);
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(!PassPage.IsOpen && Player.Shows("Jugar"), "atrás cierra el pase");

            // A game of Piano gives its points, and the results say so.
            int played = PianoScreen.LoadRecords().totalKeys;
            player.Tap("Piano"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); player.Tap("Tranquilo"); player.Tap("Empezar"); player.Wait(0.5f);
            PianoGame song = Rules<PianoScreen, PianoGame>();
            System.Random hand = new System.Random(seed);
            Shoot("pase_6_piano_lento");
            double slow = song.Speed;
            Perform(song, hand, () => song.Keys >= 60);
            Expect(song.Speed > slow * 1.1, "la canción ya va más rápida que al empezar: " + slow.ToString("0.0") + " y " + song.Speed.ToString("0.0") + " teclas por segundo");
            Shoot("pase_7_piano_rapido");
            for (float t = 0f; t < 40f && song.Phase != PianoPhase.Finished; t += 0.1f)
            {
                if (song.Phase == PianoPhase.Waiting) Perform(song, hand, () => false, 1);
                player.Wait(0.1f);
            }
            Decline(); player.Wait(1f); Shoot("pase_8_resultados");
            int earned = (played + song.Keys) / 10 * 2 + PassSources.OfAMission.Points * pass.seen[PassSources.All.Count - 1];
            Expect(song.Keys >= 60 && pass.points == earned, "la partida ha dado " + pass.points + " puntos del pase");
            Fingers.PressBack(); player.Wait(0.3f); player.Tap("Volver"); player.Wait(1.6f); CollectGifts(false);
            Expect(pass.points == earned, "volver al inicio no los cuenta otra vez");

            // Records like the ones of a few days.
            Remember(); player.Tap("Memory"); player.Wait(0.5f); player.Tap("Jugar"); player.Wait(3f); player.Tap("Volver"); player.Wait(1.8f); CollectGifts(false);
            int level = pass.Level, waiting = BerneoxPass.Waiting, tickets = wallet.Balance;
            Shoot("pase_9_te_esperan");
            Expect(level >= 4 && waiting >= 3, "ahora es nivel " + level + " y esperan " + waiting + " premios");
            player.Tap("Pase"); player.Wait(0.9f); Shoot("pase_10_premios");
            player.Tap("Recoger mis " + waiting + " premios"); player.Wait(0.3f); Shoot("pase_11_recogidos");
            Expect(BerneoxPass.Waiting == 0 && wallet.Balance > tickets && wardrobe.Worn(LookKind.Keys).Id == "teclas_menta", "están en la cartera y el estilo nuevo queda puesto");

            // With a level, the offer says what would be collected at once.
            player.Tap("Ver el pase dorado"); player.Wait(0.5f); Shoot("pase_11b_dorado");
            player.Tap("No, gracias"); player.Wait(0.3f);

            // What the bridge of Android would say when the server confirms the purchase, on an account that played more elsewhere.
            TicketStore store = new GameObject("Simulated Store").AddComponent<TicketStore>();
            tickets = wallet.Balance;
            store.OnStore("settled\nabc123\n0\n0"); Expect(!wallet.OwnsPass, "una respuesta a medias no da nada");
            store.OnStore("settled\nabc123\n0\n0\n" + SeasonPass.Id + "=" + SeasonPass.PointsFor(12)); player.Wait(0.4f); Shoot("pase_12_dorado_mio");
            Expect(wallet.OwnsPass && pass.Level == Math.Max(level, 12) && wallet.Balance == tickets, "el pase dorado es suyo y recupera el nivel del otro teléfono");
            waiting = BerneoxPass.Waiting;
            player.Tap("Recoger mis " + waiting + " premios"); player.Wait(0.5f);
            Expect(BerneoxPass.Waiting == 0 && wardrobe.Has(Looks.Find("fuego_azul")), "se recogen los " + waiting + " de los niveles que ya tenía");
            player.Tap("Estilos"); player.Wait(0.3f);
            player.Tap("Teclas de lava"); player.Tap("Cartas de ascua"); player.Tap("Chaqueta roja"); player.Tap("Fuego azul"); player.Wait(0.3f); Shoot("pase_13_estilos");
            Expect(wardrobe.worn.SequenceEqual(new[] { "teclas_lava", "dorso_ascua", "chaqueta_roja", "fuego_azul" }), "cada estilo se elige con un toque");
            Expect(BerneoxStorage.Load<Wardrobe>("berneox.wardrobe").worn.SequenceEqual(wardrobe.worn), "y queda guardado");
            Fingers.PressBack(); player.Wait(0.5f); player.Tap("Zombie Survival"); player.Wait(2.5f); Shoot("pase_14_claro");

            player.Tap("Piano"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); player.Tap("Empezar"); player.Wait(0.5f);
            Perform(Rules<PianoScreen, PianoGame>(), hand, () => false, 12); Shoot("pase_15_teclas");
            player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar"); player.Wait(1.8f); CollectGifts(false);

            // Memory at the tenth level, where the cards move.
            MemoryRecords boards = MemoryScreen.LoadRecords();
            boards.Register(new MemoryResult { timed = true, won = true, level = 9, milliseconds = 60000, mistakes = 4 });
            BerneoxStorage.Save("berneox.memory.records", boards);
            player.Tap("Memory"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); Shoot("pase_16_memory");
            player.Tap("Empezar"); player.Wait(0.8f);
            MemoryGame cards = Rules<MemoryScreen, MemoryGame>();
            int moved = 0;
            cards.CardsMoved += (a, b) => { moved++; Expect(cards[a] == MemoryCard.Down && cards[b] == MemoryCard.Down, "solo se mueven cartas tapadas"); };
            for (int i = 0; i < 4; i++)
            {
                int first = Enumerable.Range(0, cards.Size.Cards).First(c => cards[c] == MemoryCard.Down);
                int second = Enumerable.Range(0, cards.Size.Cards).First(c => cards[c] == MemoryCard.Down && cards.DrawingOf(c) != cards.DrawingOf(first));
                player.Tap("Card " + (first + 1)); player.Wait(0.3f); player.Tap("Card " + (second + 1));
                while (cards.Phase == MemoryPhase.Comparing) player.Wait(0.05f);
            }
            player.Wait(0.15f); Shoot("pase_17_cartas_se_mueven");
            Expect(moved == 1, "al cuarto fallo dos cartas cambian de sitio");
            player.Wait(1.4f); Shoot("pase_18_cartas");
            SolveMemory(cards); player.Wait(2f);
            Expect(MemoryScreen.LoadRecords().timed.highestLevel == 10, "y cada dibujo sigue estando donde dice la regla");
            Fingers.PressBack(); player.Wait(0.3f); player.Tap("Volver"); player.Wait(1.6f); CollectGifts(false);

            player.Tap("Zombie Survival"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3.5f);
            Screen.Resize(2400, 1080, 100f); player.Wait(2f); Shoot("pase_19_chaqueta");
            player.Tap("Pause"); player.Wait(0.3f); player.Tap("Salir al inicio"); player.Wait(0.3f); player.Tap("Aceptar"); player.Wait(1.8f);
            Screen.Resize(1080, 2340, 90f); player.Wait(0.5f); CollectGifts(false);

            // Two games in a row without going through the start screen: the second one does not announce the billetes of the first.
            PlayedTrivia(10);
            string one = PlayerProgress.PrizeNote(out _);
            PlayedTrivia(1);
            string two = PlayerProgress.PrizeNote(out _);
            Expect(one.Contains("billete") && !two.Contains("billete") && (two.Contains("+8 puntos") || two.Contains("+38 puntos")), "cada partida dice solo lo que ha dado ella: «" + one + "» y «" + two + "»");

            // The records are deleted, and the next game gives its points as any other. The challenge of today is not paid again.
            int completed = PlayerProgress.LoadDaily().completed;
            player.Tap("Ajustes"); player.Wait(0.5f); player.Tap("Más opciones"); player.Wait(0.3f); player.Tap("Borrar mis récords"); player.Wait(0.3f); player.Tap("Toca otra vez para borrarlos"); player.Wait(0.3f);
            int kept = pass.points;
            PlayedTrivia(3); PlayerProgress.PrizeNote(out _);
            Expect((pass.points - kept - 24) % PassSources.OfAMission.Points == 0 && pass.points >= kept + 24 && PlayerProgress.LoadDaily().completed == completed, "borrar los récords no quita puntos ni deja la partida siguiente sin ellos");
            player.Tap("Juegos"); player.Wait(0.5f);

            // The server hears of a billete that was paid for, while nobody waits.
            store.OnStore("settled\nabc123\n5\n0\n" + SeasonPass.Id + "=0"); wallet.gifts = 0; wallet.TrySpend(2);
            store.OnStore("noted\notra\n2"); Expect(wallet.HasNews, "lo que se dice de otra cuenta no cuenta");
            store.OnStore("noted\nabc123\n2"); Expect(!wallet.HasNews && wallet.Balance == 3 && TicketStore.Note == null, "el servidor sabe que se han usado 2 billetes");
            player.Wait(0.3f);

            // A version for players in which the owner has not connected anything: only what can be had is seen.
            BerneoxPass.Wear(Looks.First(LookKind.Fire));
            wallet.Forget(); UnityEngine.Debug.isDebugBuild = false;
            player.Tap("Pase"); player.Wait(0.9f); Shoot("pase_20_sin_tienda");
            Expect(!Player.Shows("Golden Reward") && !Player.Shows("Ver el pase dorado"), "sin tienda conectada no se enseña lo que no se puede comprar");
            player.Tap("Estilos"); player.Wait(0.3f);
            Expect(!Player.Shows("Teclas de oro") && Player.Shows("Teclas de lava"), "tampoco sus estilos, salvo los que ya son suyos");
            UnityEngine.Debug.isDebugBuild = true;
        }

        /// <summary>Looks that are not theirs yet, each one on the real thing: they go back by themselves and nothing is left written.</summary>
        private static void Trials(TicketWallet wallet, Wardrobe wardrobe, int seed)
        {
            string saved = PlayerPrefs.GetString("berneox.wardrobe", string.Empty);
            // From the golden way: a picture of the offer, and straight into Piano.
            player.Tap("Premios"); player.Wait(0.2f); player.Tap("Ver el pase dorado"); player.Wait(0.5f);
            player.Tap("Icon pic_look_keys"); player.Wait(0.6f); Shoot("pase_5c_probar_de_la_oferta");
            Expect(Player.Shows("Probar en Piano") && Player.Shows("No, gracias") && Player.Shows("Ver el pase dorado"), "desde la oferta se prueba un estilo gratis");
            Look tried = Looks.All.Last(l => l.Kind == LookKind.Keys && Player.Reads(l.Name));
            player.Tap("Probar en Piano"); player.Wait(3.2f);
            Expect(World.SceneName == "Piano" && BerneoxPass.Trial == tried, "Probar entra en Piano con " + tried.Name);
            player.Tap("Empezar"); player.Wait(0.5f);
            Perform(Rules<PianoScreen, PianoGame>(), new System.Random(seed), () => false, 12); Shoot("pase_5d_teclas_de_prueba");
            player.Tap("Pause"); player.Tap("Salir al inicio"); player.Tap("Aceptar"); player.Wait(2f); Shoot("pase_5e_fin_de_la_prueba");
            Expect(BerneoxPass.Trial == null && Player.Reads("Fin de la prueba: " + tried.Name) && Player.Reads("Vuelves a llevar Teclas de marfil"), "al volver se quita solo, y se dice");
            CollectGifts(false);

            // The jacket, and then the fire, that is seen here.
            player.Tap("Pase"); player.Wait(0.6f); player.Tap("Estilos"); player.Wait(0.3f); player.Tap("Chaqueta dorada"); player.Wait(0.5f);
            player.Tap("Probar en Zombie Survival"); player.Wait(3.5f);
            Screen.Resize(2400, 1080, 100f); player.Wait(2f); Shoot("pase_5f_chaqueta_de_prueba");
            BackToHub(); CollectGifts(false);
            Expect(BerneoxPass.Trial == null, "la chaqueta también vuelve");
            player.Tap("Zombie Survival"); player.Wait(0.5f);
            player.Tap("Pase"); player.Wait(0.6f); player.Tap("Estilos"); player.Wait(0.3f); player.Tap("Fuego violeta"); player.Wait(0.6f); Shoot("pase_5g_probar_fuego");
            player.Tap("Probar en la hoguera"); player.Wait(1.5f); Shoot("pase_5h_fuego_de_prueba");
            Expect(!PassPage.IsOpen && Player.Reads("Estás probando") && Player.Reads("Fuego violeta"), "el fuego se prueba en el inicio");
            player.Tap("Quitar prueba"); player.Wait(0.8f); Shoot("pase_5i_fuego_de_siempre");
            Expect(BerneoxPass.Trial == null && Player.Reads("Vuelves a llevar Fuego de siempre"), "y se quita con un toque");
            player.Wait(7f);
            Expect(!Player.Reads("Vuelves a llevar Fuego de siempre"), "el aviso se va solo");
            Expect(wardrobe.owned.Count == 0 && PlayerPrefs.GetString("berneox.wardrobe", string.Empty) == saved && !wallet.OwnsPass, "probar no da ni guarda nada");
        }

        /// <summary>
        /// Everything about the billetes: the welcome, their page, going on with an advertisement or with one of
        /// them in the three games that offer it, saying no, and what a version for players without accounts shows.
        /// </summary>
        private static void Billetes(int seed)
        {
            TicketWallet wallet = BerneoxWallet.Current;
            player.Wait(0.5f); player.Tap("Ground"); player.Wait(0.6f); player.Tap("Entrar como invitado");
            for (float t = 0f; t < 4f && !Player.Shows("Recoger"); t += 0.1f) player.Wait(0.1f);
            player.Wait(0.8f); Shoot("bil_1_bienvenida");
            Expect(Player.Reads("¡3 billetes!") && wallet.Balance == 0, "la bienvenida son 3 billetes, y no se dan hasta recogerlos");
            player.Tap("Recoger"); player.Wait(0.45f); Shoot("bil_2_vuelan");
            Expect(wallet.Balance == 3, "al recogerlos están en la cartera");
            player.Wait(1.5f); Shoot("bil_3_inicio");
            Expect(Player.Reads("3") && AudioSource.Played.Keys.Any(k => k.StartsWith("Ticket_")), "el contador llega a 3 y suenan");

            player.Tap("Billetes"); player.Wait(0.8f); Shoot("bil_4_pagina");
            player.Tap("Condiciones y devoluciones"); player.Wait(0.4f);
            Expect(Player.Reads("Compras y devoluciones"), "en la tienda se lee cómo recuperar el dinero");
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(Player.Shows("15 billetes"), "atrás vuelve a la tienda");
            Expect(TicketShop.IsOpen && Player.Shows("15 billetes"), "sin cuenta de Google Play, quien desarrolla ve los paquetes");
            player.Tap("15 billetes"); player.Wait(0.3f);
            Expect(wallet.Balance == 3 && UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().Any(t => t.text.StartsWith("Para comprar hace falta")), "un invitado no puede comprar, y se le dice por qué");
            player.Tap("Entrar con Google"); player.Wait(0.5f); Shoot("bil_5_sin_conectar");
            Expect(wallet.Balance == 3 && wallet.bought == 0 && BerneoxAccount.Current.Kind == Berneox.Account.AccountKind.Guest, "sin configurar Google no se entra ni se vende nada");
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(!TicketShop.IsOpen && Player.Shows("Jugar"), "atrás cierra la página de los billetes");

            // Piano: an advertisement first, then two billetes, and then no more.
            player.Tap("Piano"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); player.Tap("Empezar"); player.Wait(0.5f);
            PianoGame song = Rules<PianoScreen, PianoGame>();
            System.Random hand = new System.Random(seed);
            void Lose(int keys)
            {
                Perform(song, hand, () => song.Keys >= keys);
                for (float t = 0f; t < 20f && song.Phase != PianoPhase.Finished; t += 0.05f)
                {
                    // A fever forgives the first key that gets away.
                    if (song.Phase == PianoPhase.Waiting) Perform(song, hand, () => false, 1);
                    player.Wait(0.05f);
                }
                player.Wait(1.7f);
            }
            Lose(5);
            Expect(!Player.Shows("No, gracias") && Player.Shows("Jugar otra vez"), "con muy pocas teclas se pasa directo a repetir");
            player.Tap("Jugar otra vez"); player.Wait(0.4f);
            song = Rules<PianoScreen, PianoGame>();
            Lose(30);
            Expect(Player.Shows("Ver un anuncio y seguir") && Player.Shows("Usar 1 billete") && Player.Shows("No, gracias"), "se puede ver un anuncio, usar un billete o dejarlo");
            player.Tap("No, gracias");
            Expect(Player.Shows("No, gracias"), "un toque que venía de la partida no elige nada");
            player.Wait(0.8f); Shoot("bil_6_seguir");
            int keys = song.Keys;
            Expect(PianoScreen.LoadRecords().gamesPlayed == 2, "mientras pregunta, la partida ya está guardada");
            player.Tap("Ver un anuncio y seguir"); player.Wait(1f); Shoot("bil_7_anuncio");
            Expect(AudioListener.pause, "el anuncio calla el juego");
            player.Tap("Cerrar el anuncio"); player.Wait(0.3f); Shoot("bil_8_sin_terminar");
            Expect(song.Phase == PianoPhase.Finished && !AudioListener.pause, "salir antes de tiempo no da nada");
            // The second tap of a hurried finger must not choose anything there.
            player.Wait(0.5f); player.Tap("Ver un anuncio y seguir"); player.Wait(5.4f); player.Tap("Cerrar el anuncio"); player.Wait(0.8f); Shoot("bil_9_sigue");
            Expect(song.Phase == PianoPhase.Waiting && song.Keys == keys && wallet.Balance == 3, "el anuncio entero devuelve a la misma tecla sin gastar billetes");
            Expect(PianoScreen.LoadRecords().gamesPlayed == 2, "lo tocado sigue guardado mientras la partida continúa");
            Lose(keys + 8);
            Expect(!Player.Shows("Ver un anuncio y seguir") && Player.Shows("Usar 1 billete"), "un anuncio por partida: después, billetes");
            player.Wait(0.8f); Shoot("bil_10_solo_billete"); player.Tap("Usar 1 billete"); player.Wait(0.25f); Shoot("bil_11_billete"); player.Wait(0.6f);
            Expect(wallet.Balance == 2 && song.Phase == PianoPhase.Waiting, "un billete sigue la partida");
            Lose(keys + 16); player.Wait(0.8f); player.Tap("Usar 1 billete"); player.Wait(0.9f);
            Lose(keys + 24);
            Expect(!Player.Shows("No, gracias") && UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().Any(t => t.text.StartsWith("Seguiste 3 veces")), "como mucho tres veces por partida, y los resultados lo dicen");
            player.Wait(1.2f); Shoot("bil_12_resultados");
            Expect(PianoScreen.LoadRecords().gamesPlayed == 2 && PianoScreen.LoadRecords().Of(song.Song.Id).BestScore(PianoMode.Normal) == song.Score, "cuenta como una sola partida");
            Fingers.PressBack(); player.Wait(0.3f); player.Tap("Volver"); player.Wait(1.6f);
            for (float t = 0f; t < 3f && !Player.Shows("Recoger"); t += 0.1f) player.Wait(0.1f);
            player.Wait(0.9f); Shoot("bil_13_medalla");
            CollectGifts();
            int now = wallet.Balance;
            Expect(now >= 2, "las medallas dan billetes: " + now);
            BerneoxWallet.Save();
            Expect(BerneoxStorage.Load<TicketWallet>("berneox.wallet").Balance == now, "la cartera queda guardada");

            // Memory: the same board with more time.
            MemoryRecords boards = MemoryScreen.LoadRecords();
            boards.Register(new MemoryResult { timed = true, won = true, level = 5, milliseconds = 30000, mistakes = 4 });
            BerneoxStorage.Save("berneox.memory.records", boards);
            player.Tap("Memory"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); player.Tap("Empezar"); player.Wait(0.4f);
            MemoryGame cards = Rules<MemoryScreen, MemoryGame>();
            Expect(cards.Limit.HasValue, "el nivel tiene límite");
            for (int found = 0; found < 2; found++)
            {
                int first = Enumerable.Range(0, cards.Size.Cards).First(i => cards[i] == MemoryCard.Down);
                int second = Enumerable.Range(0, cards.Size.Cards).First(i => i != first && cards.DrawingOf(i) == cards.DrawingOf(first));
                player.Tap("Card " + (first + 1)); player.Wait(0.3f); player.Tap("Card " + (second + 1)); player.Wait(0.4f);
                if (found == 1) Shoot("bil_14_racha_memory");
            }
            while (cards.Phase != MemoryPhase.TimeUp) player.Wait(0.2f);
            player.Wait(2f); Shoot("bil_15_memory");
            player.Tap("Usar 1 billete"); player.Wait(0.9f);
            Expect(cards.Phase == MemoryPhase.Playing && cards.PairsFound == 2 && wallet.Balance == now - 1, "el mismo tablero sigue con más tiempo");
            SolveMemory(cards); player.Wait(2f); Shoot("bil_16_memory_ganado");
            Expect(MemoryScreen.LoadRecords().timed.highestLevel >= cards.Level, "y se puede ganar");
            Fingers.PressBack(); player.Wait(0.3f); player.Tap("Volver"); player.Wait(1.6f); CollectGifts(false);

            // Zombie Survival: the survivor gets up in the same place.
            player.Tap("Zombie Survival"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3.5f);
            Screen.Resize(2400, 1080, 100f); player.Wait(0.5f);
            SurvivalSession s = SurvivalSession.Current;
            player.Wait(46f);
            player.Tap("Start Horde"); player.Wait(14f);
            int wood = s.Backpack.GetAmount(ItemId.Knife);
            foreach (PrototypeZombieEnemy each in s.Horde.ActiveZombies.Take(3).ToArray()) each.transform.position = s.Player.transform.position + new Vector3(1.4f, 0f, 0.6f);
            while (s.Player.IsAlive) { s.Player.TakeDamage(1000f); player.Wait(0.05f); }
            player.Wait(2.6f); Shoot("bil_17_levantarse");
            Expect(Player.Reads("¿Te levantas?") && Time.timeScale == 0f, "el bosque espera a la decisión");
            Expect(PlayerPrefs.GetString("berneox.zombie.unfinished", "") != "" && SurvivalSession.LoadRecords().runsPlayed == 0, "si el teléfono cierra la app, la partida no se pierde");
            int left = wallet.Balance; float seconds = s.ElapsedSeconds;
            player.Tap("Usar 1 billete"); player.Wait(0.75f); Shoot("bil_18_se_levanta");
            Expect(s.Player.IsAlive && Mathf.Abs(s.Player.CurrentHealth - 60f) < 0.5f && wallet.Balance == left - 1 && Time.timeScale == 1f, "se levanta con parte de la vida");
            player.Wait(1f); Shoot("bil_19_en_pie");
            Expect(s.Movement.enabled && s.Combat.enabled && s.Backpack.GetAmount(ItemId.Knife) == wood && s.Horde.HordeActive, "se mueve, conserva la mochila y la horda sigue");
            Expect(Mathf.Abs(s.Player.CurrentHealth - 60f) < 0.5f, "nada le hace daño al levantarse");
            Vector3 from = s.Player.transform.position;
            player.Push(Vector3.forward, 1f); player.Wait(0.8f); player.StopPushing();
            Expect((s.Player.transform.position - from).magnitude > 0.8f, "vuelve a andar");
            player.Wait(2.5f);
            while (s.Player.IsAlive) { s.Player.TakeDamage(1000f); player.Wait(0.05f); }
            player.Wait(2.6f);
            Expect(Player.Shows("Ver un anuncio y seguir"), "el anuncio de esta partida sigue disponible");
            Fingers.PressBack(); player.Wait(4f); Shoot("bil_20_fin");
            Expect(Player.Shows("Jugar otra vez") && SurvivalSession.LoadRecords().runsPlayed == 1, "atrás es no, gracias, y la partida cuenta una vez");
            player.Tap("Volver al inicio"); player.Wait(1.8f);
            Screen.Resize(1080, 2340, 90f); player.Wait(0.5f); CollectGifts(false);

            // A version for players in which the owner has not connected anything yet.
            UnityEngine.Debug.isDebugBuild = false;
            player.Tap("Billetes"); player.Wait(0.6f); Shoot("bil_21_publicada");
            Expect(!Player.Shows("15 billetes"), "sin Google Play, los jugadores no ven una tienda que no funciona");
            Fingers.PressBack(); player.Wait(0.3f);
            wallet.TrySpend(wallet.Balance); BerneoxWallet.Save();
            player.Tap("Piano"); player.Wait(1f); player.Tap("Jugar"); player.Wait(3f); player.Tap("Empezar"); player.Wait(0.5f);
            song = Rules<PianoScreen, PianoGame>();
            Lose(20);
            Expect(!Player.Shows("No, gracias") && Player.Shows("Jugar otra vez"), "sin anuncios ni billetes no se ofrece nada que no exista");
        }

        /// <summary>Situations that once failed: a finger lifted in a pause, a full backpack, a double tap, walls, a closed app.</summary>
        private static void Cases()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            const int finger = 77;
            Vector2 middle = new Vector2(Screen.width * 0.55f, Screen.height * 0.45f);
            Fingers.Press(finger, middle); player.Wait(0.1f);
            player.Tap("Backpack");
            Fingers.Lift(finger); player.Wait(0.2f);
            player.Tap("Close");
            float before = Camera.main.transform.eulerAngles.y;
            player.DragCamera(300f); player.Wait(0.4f);
            Expect(Mathf.Abs(Mathf.DeltaAngle(before, Camera.main.transform.eulerAngles.y)) > 5f, "la cámara responde tras soltar el dedo en pausa");

            s.Backpack.WearWeapon(ItemId.Knife);
            int worn = s.Backpack.GetSlot(0).Durability;
            player.Tap("Backpack");
            Shoot("caso_mochila");
            player.Tap("Soltar");
            Expect(s.Backpack.GetAmount(ItemId.Knife) == 0 && !s.Combat.Equipped.HasValue, "el cuchillo se suelta y deja la mano");
            player.Tap("Close"); player.Wait(0.3f);
            player.Tap("Interact");
            Expect(s.Backpack.GetAmount(ItemId.Knife) == 1 && s.Backpack.GetSlot(0).Durability == worn, "vuelve a la mochila con su desgaste");
            Expect(s.ResourcesGathered == 0, "recuperar algo no cuenta como recurso reunido");
            s.Combat.Equip(ItemId.Knife);

            s.Backpack.TryAdd(ItemId.Wood, 40);
            Build("Pared", Vector3.forward, true);
            int wood = s.Backpack.GetAmount(ItemId.Wood);
            player.Wait(1f);
            player.Tap("Place"); // Takes down the wall just built.
            Expect(s.Shelter.PieceCount == 0 && s.Backpack.GetAmount(ItemId.Wood) == wood + 4, "quitar devuelve la mitad");
            player.Wait(0.2f);
            player.Tap("Place"); player.Tap("Place");
            Expect(s.Shelter.PieceCount == 1, "un doble toque no retira la pieza nueva");
            while (s.Backpack.TryAdd(ItemId.Stone, 1)) { }
            while (s.Backpack.TryAdd(ItemId.Wood, 1)) { }
            int loose = UnityEngine.Object.FindObjectsByType<PrototypeResourcePickup>().Length;
            player.Wait(1f);
            player.Tap("Place");
            Expect(UnityEngine.Object.FindObjectsByType<PrototypeResourcePickup>().Length == loose + 1, "con la mochila llena el material queda en el suelo");

            s.Backpack.TrySpend(ItemId.Stone, 60);
            player.Place("Pared", Room, Vector3.forward);
            player.StopBuilding();
            player.Tap("Start Horde"); player.Wait(0.5f);
            PrototypeZombieEnemy zombie = s.Horde.ActiveZombies[0];
            Vector3 wall = Room + Vector3.forward * 1.5f;
            foreach (bool closed in new[] { true, false })
            {
                s.Movement.Teleport(wall + new Vector3(0f, s.Player.transform.position.y, -0.6f));
                s.Player.transform.rotation = Quaternion.identity;
                zombie.Activate(s.Horde, s.Player, ZombieKind.Walker, new RoundStrength(1f), wall + new Vector3(0f, zombie.transform.position.y, 0.6f), false);
                if (!closed) foreach (PrototypeShelterPiece piece in UnityEngine.Object.FindObjectsByType<PrototypeShelterPiece>()) piece.TakeDamage(1000f);
                player.Wait(0.1f);
                bool hit = false;
                Action hurt = () => hit = true;
                zombie.Hurt += hurt;
                s.Combat.Attack(); player.Wait(0.4f);
                zombie.Hurt -= hurt;
                Expect(hit != closed, closed ? "la pared para el golpe" : "sin pared el golpe llega");
            }

            typeof(SurvivalSession).GetMethod("OnApplicationPause", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, new object[] { true });
            int seconds = s.CurrentResult().secondsSurvived;
            Expect(SurvivalSession.LoadRecords().runsPlayed == 0, "ir a segundo plano aún no cierra la partida");
            World.Boot("BERNEOXHub");
            RunRecords records = SurvivalSession.LoadRecords();
            Expect(records.runsPlayed == 1 && records.bestSeconds == seconds, "la partida interrumpida entra en los récords");
        }

        // The room of the tests: one cell of the yard, with the survivor in its middle.
        private static readonly Vector3 Room = SurvivalWorld.YardCenter + new Vector3(1.5f, 0f, 1.5f);

        private static bool Build(string piece, Vector3 facing, bool required = false)
        {
            SurvivalSession s = SurvivalSession.Current;
            if (s.Horde.HordeActive) return false;
            bool placed = player.Place(piece, Room, facing);
            if (required) Expect(placed, "se coloca " + piece);
            return placed;
        }

        private static bool Hurried(SurvivalSession s, float seconds) => s.Horde.HordeActive || s.Horde.Cycle.TimeToNextHorde < seconds;

        /// <summary>A closed room with its door, and the way out through it.</summary>
        private static void Shelter(SurvivalSession s)
        {
            player.Gather(ItemId.Scrap, 1);
            player.Gather(ItemId.Fiber, 2);
            player.Gather(ItemId.Wood, 30);
            Build("Pared con hueco", Vector3.right, true);
            Build("Puerta", Vector3.right, true);
            Build("Barricada", Vector3.left, true);
            Build("Techo", Vector3.forward, true);
            Expect(s.Shelter.IsUnderRoof(Room), "el techo cubre la habitación");
            player.StopBuilding();
            Shoot("run_5_refugio");
            Expect(player.LeaveThrough(Room + Vector3.right * 1.5f, Vector3.right), "la puerta se abre y deja salir");
            Shoot("run_6_refugio_fuera");
        }

        private static void Prepare(SurvivalSession s)
        {
            player.Gather(ItemId.Scrap, 3);
            player.Gather(ItemId.Wood, 12);
            player.Gather(ItemId.Stone, 5);
            player.Gather(ItemId.Fiber, 4);
            if (!s.Backpack.HasUsableWeapon(ItemId.Axe) && !Hurried(s, 30f)) player.Craft(ItemId.Axe, true);
            if (!Hurried(s, 25f) && s.Shelter.PieceCount < 4)
            {
                player.Gather(ItemId.Wood, 16);
                if (!Hurried(s, 20f)) Build("Pared", s.Horde.Round % 2 == 0 ? Vector3.forward : Vector3.back);
                player.StopBuilding();
            }
            player.Gather(ItemId.Food, 2);
            if (s.Player.CurrentHealth < 70f) player.Rest(90f);
            if (!Hurried(s, 10f)) player.Tap("Start Horde");
            for (float t = 0f; t < 20f && !s.Horde.HordeActive; t += 0.5f) player.Wait(0.5f);
        }

        /// <summary>Every weapon, step and job of the survivor: each one has to show its own movement.</summary>
        private static void Moves()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            Animation body = s.Player.GetComponentInChildren<Animation>();
            s.Horde.enabled = false;
            // On the path that leaves the yard there is room to run.
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, s.Player.transform.position.y, -2f);
            string Now() => body.GestureState?.clip.name.Split('|').Last() ?? body.Main;
            // Whoever comes ahead of the first horde would put the survivor on guard.
            void Alone()
            {
                List<PrototypeZombieEnemy> active = (List<PrototypeZombieEnemy>)s.Horde.ActiveZombies;
                foreach (PrototypeZombieEnemy z in active.ToArray()) { active.Remove(z); z.gameObject.SetActive(false); }
            }
            void Back()
            {
                s.Movement.Teleport(stand);
                s.Player.transform.rotation = Quaternion.identity;
                Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
            }
            string Pace(float strength, bool sprint)
            {
                Back();
                if (sprint) player.HoldDown("Sprint");
                string seen = null;
                for (int i = 0; i < 26; i++) { player.Push(Vector3.back, strength); player.Wait(1f / 30f); if (i == 22) seen = body.Main; }
                if (sprint) player.LetGo();
                player.StopPushing();
                return seen;
            }

            foreach (ItemId weapon in new[] { ItemId.Knife, ItemId.Bat, ItemId.Axe, ItemId.Hammer, ItemId.Bow }) if (s.Backpack.GetAmount(weapon) == 0) s.Backpack.TryAdd(weapon, 1);
            s.Backpack.TryAdd(ItemId.Arrow, 20);
            PrototypeZombieEnemy target = UnityEngine.Object.Instantiate(ZombieTemplate(s)).GetComponent<PrototypeZombieEnemy>();
            target.gameObject.SetActive(true);
            foreach (ItemId? weapon in new ItemId?[] { ItemId.Knife, ItemId.Bat, ItemId.Axe, ItemId.Hammer, ItemId.Bow, null })
            {
                if (weapon.HasValue && s.Combat.Equipped != weapon) { s.Combat.Equip(weapon.Value); player.Wait(0.1f); Expect(Now() == "Draw", "saca " + weapon); }
                if (!weapon.HasValue)
                {
                    for (int i = 0; i < SurvivalInventory.SlotCount; i++) if (!s.Backpack.GetSlot(i).IsEmpty && ItemCatalog.IsWeapon(s.Backpack.GetSlot(i).Item)) s.Backpack.TakeSlot(i);
                    s.Combat.RefreshEquipped();
                }
                string name = weapon?.ToString() ?? "Manos";
                Alone();
                player.Wait(4f);
                Expect(body.Main == SurvivorMoves.Rest(weapon), name + ": en calma " + body.Main);
                Shoot("mov_" + name + "_calma");
                string walk = Pace(0.38f, false), jog = Pace(1f, false), run = Pace(1f, true);
                Expect(walk.StartsWith("Walk") && jog.StartsWith("Jog") && run.StartsWith("Run"), name + ": " + walk + ", " + jog + " y " + run);
                Shoot("mov_" + name + "_corre");

                // Somebody that does not defend itself.
                System.Collections.Generic.List<string> blows = new System.Collections.Generic.List<string>();
                Back();
                target.Activate(s.Horde, s.Player, ZombieKind.Colossus, new RoundStrength(50f), stand + new Vector3(0f, PrototypeZombieEnemy.SizeOf(ZombieKind.Colossus) - 1f, weapon == ItemId.Bow ? 6f : 1.75f), false);
                target.enabled = false;
                ((System.Collections.Generic.List<PrototypeZombieEnemy>)s.Horde.ActiveZombies).Add(target);
                player.Wait(0.5f);
                Expect(body.Main == SurvivorMoves.Guard(weapon), name + ": en guardia " + body.Main);
                int wanted = weapon == ItemId.Bow ? 1 : 3;
                float health = target.Health, start = Time.time, landed = 0f;
                void Attacked() { start = Time.time; }
                s.Combat.Attacked += Attacked;
                player.HoldDown("Attack");
                for (int i = 0; i < 200 && blows.Count < wanted; i++)
                {
                    player.Wait(1f / 30f);
                    string now = Now();
                    if (target.Health < health && landed == 0f) { landed = Time.time - start; }
                    if (now.Contains('_') && !now.StartsWith("Guard") && !now.StartsWith("Idle") && (blows.Count == 0 || blows[blows.Count - 1] != now)) { blows.Add(now); player.Wait(s.Combat.Stats.WindUp * 0.55f); Shoot("mov_" + now + "_a"); player.Wait(s.Combat.Stats.WindUp * 0.45f); Shoot("mov_" + now + "_b"); }
                }
                player.LetGo();
                s.Combat.Attacked -= Attacked;
                Expect(blows.SequenceEqual(Enumerable.Range(1, wanted).Select(i => SurvivorMoves.Blow(weapon, i))), name + ": golpes propios " + string.Join(", ", blows));
                Expect(target.Health < health, name + ": el golpe llega");
                ((System.Collections.Generic.List<PrototypeZombieEnemy>)s.Horde.ActiveZombies).Remove(target);
                target.transform.position = stand + new Vector3(60f, 0f, 60f);
                player.Wait(0.4f);
            }

            foreach (ItemId weapon in new[] { ItemId.Knife, ItemId.Axe, ItemId.Hammer }) s.Backpack.TryAdd(weapon, 1);
            foreach ((ItemId? tool, ItemId resource, string gesture) in new (ItemId?, ItemId, string)[] { (null, ItemId.Wood, "Tug"), (ItemId.Axe, ItemId.Wood, "Chop"), (ItemId.Hammer, ItemId.Stone, "Mine"), (ItemId.Hammer, ItemId.Scrap, "Mine"), (ItemId.Knife, ItemId.Stone, "Hack"), (ItemId.Knife, ItemId.Fiber, "Gather"), (ItemId.Axe, ItemId.Food, "Gather") })
            {
                if (tool.HasValue) s.Combat.Equip(tool.Value);
                ResourceNode node = SurvivalInteractable.All.OfType<ResourceNode>().Where(n => n.Resource == resource && n.isActiveAndEnabled).OrderBy(n => (n.transform.position - stand).sqrMagnitude).First();
                Vector3 beside = node.transform.position + (stand - node.transform.position).normalized * (node.InteractionRange - 0.7f);
                beside.y = stand.y;
                s.Movement.Teleport(beside);
                s.Player.transform.rotation = Quaternion.LookRotation(new Vector3(node.transform.position.x - beside.x, 0f, node.transform.position.z - beside.z), Vector3.up);
                Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
                player.Wait(0.6f);
                if (!(s.Interactor.Target is ResourceNode)) { Log("tapado: " + (s.Interactor.Target ? s.Interactor.Target.name : "nada")); }
                player.HoldDown("Interact");
                player.Wait(0.12f);
                string seen = Now();
                Shoot("mov_trabajo_" + gesture + "_" + resource + "_a");
                player.Wait(0.09f);
                Shoot("mov_trabajo_" + gesture + "_" + resource + "_b");
                player.LetGo();
                Expect(seen == gesture, resource + " con " + (tool?.ToString() ?? "las manos") + ": " + seen);
                player.Wait(0.7f);
            }

            Back();
            s.Player.TakeDamage(20f);
            player.Wait(0.05f);
            Expect(Now().StartsWith("Hit"), "acusa el golpe: " + Now());
            s.Backpack.TryAdd(ItemId.Food, 2);
            player.Wait(0.5f);
            s.TryEat();
            player.Wait(0.3f);
            Expect(Now() == "Eat", "come");
            Shoot("mov_come");
            PrototypeResourcePickup.Spawn(stand + new Vector3(0f, 0f, 1.6f), ItemId.Wood, 1);
            player.Wait(0.8f);
            player.Tap("Interact");
            Expect(body.Played.Contains("PickUp"), "se agacha a recoger");
            int wood = s.Backpack.GetAmount(ItemId.Wood);
            PrototypeResourcePickup.Spawn(stand + new Vector3(0f, 0f, 0.8f), ItemId.Wood, 1);
            player.Wait(0.8f);
            Expect(s.Backpack.GetAmount(ItemId.Wood) == wood + 1, "lo que pisa se recoge solo");
            player.Wait(0.7f);
            player.Tap("Dodge");
            Expect(Now() == "Dodge", "rueda por el suelo");
            player.Wait(0.8f);
            s.Movement.TryGrab(1f);
            player.Wait(0.3f);
            Expect(body.Main == "Struggle", "forcejea cuando lo agarran");
            player.Wait(1.2f);
            Feats(s, body, target, stand, Now, Back);
            string[] all = BerneoxModels.GetClips("Survivor").Select(c => c.Title).ToArray();
            string[] never = all.Where(c => !body.Played.Contains(c)).ToArray();
            Log(body.Played.Count(c => !c.EndsWith("_Legs")) + " movimientos vistos de " + all.Length + "; no vistos aquí: " + string.Join(", ", never));
        }

        /// <summary>The blows that begin from a run and from a roll, the roll at the last moment and the fury.</summary>
        private static void Feats(SurvivalSession s, Animation body, PrototypeZombieEnemy target, Vector3 stand, Func<string> now, Action back)
        {
            var active = (System.Collections.Generic.List<PrototypeZombieEnemy>)s.Horde.ActiveZombies;
            void Stand(float away)
            {
                back();
                target.Activate(s.Horde, s.Player, ZombieKind.Colossus, new RoundStrength(50f), stand + new Vector3(0f, PrototypeZombieEnemy.SizeOf(ZombieKind.Colossus) - 1f, away), false);
                target.enabled = false;
                if (!active.Contains(target)) active.Add(target);
            }
            foreach (ItemId weapon in new[] { ItemId.Knife, ItemId.Axe })
            {
                string heavy = weapon == ItemId.Axe ? "_Heavy" : "";
                s.Combat.Equip(weapon);
                player.Wait(6f);
                Stand(6.5f);
                player.HoldDown("Sprint");
                for (int i = 0; i < 22; i++) { player.Push(Vector3.forward, 1f); player.Wait(1f / 30f); }
                player.LetGo();
                player.StopPushing();
                float health = target.Health, from = s.Player.transform.position.z, strength = s.Movement.CurrentStamina;
                player.HoldDown("Attack");
                player.Wait(0.1f);
                Expect(now() == "Charge" + heavy, weapon + ": embestida, " + now());
                Shoot("mov_Charge_" + weapon + "_a");
                player.Wait(0.16f);
                Shoot("mov_Charge_" + weapon + "_b");
                player.LetGo();
                player.Wait(0.3f);
                Expect(target.Health < health && s.Player.transform.position.z - from > 1f && s.Movement.CurrentStamina < strength, weapon + ": la embestida avanza " + (s.Player.transform.position.z - from).ToString("0.0") + " m, llega y cansa");

                player.Wait(4f);
                Stand(1.8f);
                s.Movement.Teleport(stand + new Vector3(0f, 0f, -2.4f));
                health = target.Health;
                player.Push(Vector3.forward, 1f);
                player.Tap("Dodge");
                player.HoldDown("Attack");
                player.StopPushing();
                for (int i = 0; i < 30 && !now().StartsWith("Spin"); i++) player.Wait(1f / 30f);
                Expect(now() == "Spin" + heavy, weapon + ": giro al salir de rodar, " + now());
                player.Wait(0.07f);
                Shoot("mov_Spin_" + weapon + "_a");
                player.Wait(0.1f);
                Shoot("mov_Spin_" + weapon + "_b");
                player.LetGo();
                player.Wait(0.4f);
                Expect(target.Health < health, weapon + ": el giro llega");
            }

            // A real one that attacks: rolling when its blow is about to land.
            player.Wait(4f);
            Stand(1.7f);
            target.enabled = true;
            float strengthBefore;
            bool perfect = false;
            s.Skills.PerfectlyDodged += () => perfect = true;
            for (int i = 0; i < 300 && !perfect; i++)
            {
                player.Wait(1f / 30f);
                if (!s.Horde.IsBlowNear(0.25f) || !s.Movement.CanDodge) continue;
                strengthBefore = s.Movement.CurrentStamina;
                player.Push(Vector3.back, 1f);
                float life = s.Player.CurrentHealth;
                player.Tap("Dodge");
                player.StopPushing();
                Expect(perfect && s.Player.CurrentHealth == life && s.Movement.CurrentStamina >= strengthBefore - 0.01f && Time.timeScale < 1f, "esquiva perfecta: no cansa, no duele y el tiempo se frena a " + Time.timeScale.ToString("0.00"));
                Shoot("mov_perfecta");
                Expect(s.Skills.HasCounter, "el golpe siguiente es una respuesta");
            }
            Expect(perfect, "hay una esquiva perfecta");
            target.enabled = false;
            player.Wait(1.2f);
            Expect(Time.timeScale == 1f, "el tiempo vuelve a su paso");

            s.Skills.Fury.Add(FuryMeter.Full);
            player.Wait(0.4f);
            Shoot("mov_furia_lista");
            player.Tap("Fury");
            Expect(s.Skills.Fury.IsActive && now() == "Fury", "suelta la furia: " + now());
            player.Wait(0.12f);
            Shoot("mov_furia");
            Stand(1.75f);
            int before = 0;
            void Count() => before++;
            s.Combat.Attacked += Count;
            player.HoldDown("Attack");
            player.Wait(2.4f);
            Shoot("mov_furia_golpes");
            player.LetGo();
            s.Combat.Attacked -= Count;
            Log("golpes con furia en 2,4 s: " + before);
            player.Wait(5f);
            Expect(!s.Skills.Fury.IsActive && s.Skills.Fury.Charge < 100f, "la furia se acaba");
            active.Remove(target);
        }

        /// <summary>The disabled zombie that the director copies.</summary>
        private static GameObject ZombieTemplate(SurvivalSession s) =>
            (GameObject)typeof(PrototypeHordeDirector).GetField("zombieTemplate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(s.Horde);

        /// <summary>Zombies that lose a limb before or when they fall.</summary>
        private static void Limbs()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, s.Player.transform.position.y, -2f);
            player.Tap("Start Horde");
            while (s.Horde.ActiveZombies.Count < 3) player.Wait(0.2f);
            foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies) { z.enabled = false; z.transform.position = stand + new Vector3(30f, 0f, 30f); }
            PrototypeZombieEnemy one = s.Horde.ActiveZombies[0];
            int Loose() => LooseLimbs.Current.transform.children.Count(c => c.name == "Loose Limb" && c.gameObject.activeSelf);
            string Missing(PrototypeZombieEnemy z) => string.Join(" ", z.GetComponentsInChildren<Transform>().Where(t => t.localScale.x < 0.01f).Select(t => t.name));
            PrototypeZombieEnemy Face(ZombieKind kind, float side = 0.9f, float distance = 2.6f)
            {
                s.Movement.Teleport(stand);
                s.Player.transform.rotation = Quaternion.identity;
                s.Player.Heal(100f);
                PrototypeZombieEnemy z = one;
                z.gameObject.SetActive(true);
                z.Activate(s.Horde, s.Player, kind, new RoundStrength(50f), stand + new Vector3(side, PrototypeZombieEnemy.SizeOf(kind) - 1f, distance), false);
                Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
                player.Wait(0.3f);
                return z;
            }
            void Hit(PrototypeZombieEnemy z, float damage) => z.TakeDamage(damage, s.Player.transform.position, 2f, true);

            foreach ((ZombieKind kind, Limb arm, string name) in new[] { (ZombieKind.Walker, Limb.LeftArm, "brazo"), (ZombieKind.Armed, Limb.RightArm, "desarmado"), (ZombieKind.Brute, Limb.LeftArm, "bruto") })
            {
                PrototypeZombieEnemy z = Face(kind);
                if (kind == ZombieKind.Brute) z.TakeDamage(z.MaximumHealth * 0.5f, s.Player.transform.position, 0f);
                int before = Loose();
                for (int i = 0; i < 60 && z.MissingArm == Limb.None; i++) Hit(z, 1f);
                Expect(z.MissingArm == arm && !z.IsDefeated, kind + " pierde un brazo y sigue en pie");
                Expect(Loose() == before + 1, "el brazo sale volando");
                player.Wait(0.2f); Shoot("suelto_" + name + "_vuela");
                Expect(Missing(z) == (arm == Limb.LeftArm ? "UpperArmL" : "UpperArmR"), "el cuerpo se queda sin él: " + Missing(z));
                player.Wait(1.3f); Shoot("suelto_" + name);
                for (int i = 0; i < 40; i++) Hit(z, 1f);
                Expect(Loose() == before + 1, "no pierde dos brazos en pie");
            }

            // Several last blows, until every piece has been seen.
            System.Collections.Generic.HashSet<string> seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 40 && seen.Count < 4; i++)
            {
                PrototypeZombieEnemy z = Face(i % 2 == 0 ? ZombieKind.Walker : ZombieKind.Runner, 0.7f, 2.2f);
                while (!z.IsDefeated) Hit(z, 9999f);
                player.Wait(0.22f);
                string gone = Missing(z);
                if (gone.Length > 0 && gone.IndexOf(' ') < 0 && seen.Add(gone)) { Shoot("suelto_final_" + gone); player.Wait(1f); Shoot("suelto_final_" + gone + "_suelo"); }
                else player.Wait(0.4f);
                Expect(Loose() <= 12, "las piezas se reutilizan");
                z.gameObject.SetActive(true);
                z.enabled = false;
            }
            Expect(seen.Count == 4, "la última puede ser cualquier pieza: " + string.Join(", ", seen));
            PrototypeZombieEnemy again = Face(ZombieKind.Walker);
            Expect(Missing(again).Length == 0 && again.MissingArm == Limb.None, "el siguiente vuelve entero: " + Missing(again));
            again.enabled = false;
            player.Wait(9.5f);
            Expect(Loose() == 0, "las piezas se hunden en la hierba");
        }

        /// <summary>One of each kind, face to face: what it does, how it warns and what answers it.</summary>
        private static void Zombies()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, s.Player.transform.position.y, -2f);
            player.Tap("Start Horde");
            while (s.Horde.ActiveZombies.Count < 3) player.Wait(0.2f);
            PrototypeZombieEnemy[] all = s.Horde.ActiveZombies.ToArray();
            void Face(ZombieKind kind, float distance, bool lies = false, int who = 0, float side = 1.7f)
            {
                s.Movement.Teleport(stand);
                s.Player.transform.rotation = Quaternion.identity;
                s.Player.Heal(100f);
                foreach (PrototypeZombieEnemy z in all) if (z != all[who]) z.enabled = false;
                all[who].Activate(s.Horde, s.Player, kind, new RoundStrength(1f), stand + new Vector3(side, PrototypeZombieEnemy.SizeOf(kind) - 1f, distance), false, lies);
                Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
            }
            void Away() { foreach (PrototypeZombieEnemy z in all) { z.enabled = false; z.transform.position = stand + new Vector3(30f, 0f, 30f); } }
            bool Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += 1f / 30f) player.Wait(1f / 30f); return done(); }
            Away();
            PrototypeZombieEnemy one = all[0];

            bool leapt = false;
            one.Lunged += () => leapt = true;
            Face(ZombieKind.Runner, 9f); player.Wait(0.8f); Shoot("zombi_corredor");
            // It leaps from one to three seconds after it comes, and sometimes it has arrived before.
            for (int i = 0; i < 30 && !Until(() => leapt, 2f); i++) Face(ZombieKind.Runner, 9f);
            Expect(leapt, "el corredor salta");
            player.Wait(0.5f); Shoot("zombi_corredor_salta");

            Face(ZombieKind.Crawler, 5f); player.Wait(1f); Shoot("zombi_arrastrado");
            Expect(one.IsLow && Until(() => s.Movement.IsGrabbed, 9f), "el arrastrado agarra el tobillo");
            Shoot("zombi_arrastrado_agarra");
            player.Tap("Dodge");
            Expect(!s.Movement.IsGrabbed, "esquivar suelta el pie");

            float health = 0f;
            Face(ZombieKind.Bloater, 4f); player.Wait(0.6f); Shoot("zombi_hinchado");
            Expect(Until(() => one.Swelling > 0f, 8f), "el hinchado avisa antes de estallar");
            health = s.Player.CurrentHealth;
            Expect(Until(() => one.Swelling > 0.75f, 3f) && s.Player.CurrentHealth == health, "hay tiempo para salir del círculo");
            Shoot("zombi_hinchado_avisa");
            Expect(Until(() => one.IsDefeated, 2f), "el hinchado estalla");
            player.Wait(0.15f); Shoot("zombi_hinchado_estalla");
            Expect(s.Player.CurrentHealth <= health - Burst.DamageToPlayer, "estallar al lado hace daño");
            int left = s.Horde.Cycle.Active;
            Expect(left == 2, "el que estalla cuenta como derrotado");
            player.Wait(1.5f);
            all = s.Horde.ActiveZombies.ToArray();
            one = all[0];

            Face(ZombieKind.Armed, 5f); player.Wait(1f); Shoot("zombi_armado");
            float gap = 0f;
            bool swung = false;
            one.AttackStarted += () => { swung = true; gap = (one.transform.position - s.Player.transform.position).magnitude - one.BodyRadius - 0.38f; };
            Expect(Until(() => swung, 9f) && gap > 0.7f, "el armado golpea desde más lejos: " + gap.ToString("0.0") + " m");
            player.Wait(0.5f); Shoot("zombi_armado_golpea");
            health = s.Player.CurrentHealth;
            Expect(Until(() => s.Player.CurrentHealth < health, 3f), "el golpe llega");

            Face(ZombieKind.Fallen, 7f, true); player.Wait(1f); Shoot("zombi_caido");
            Vector3 there = one.transform.position;
            player.Wait(4f);
            Expect(one.IsLying && (one.transform.position - there).magnitude < 0.05f, "el caído no se mueve si nadie se acerca");
            s.Movement.Teleport(stand + new Vector3(0f, 0f, 4.4f));
            Expect(Until(() => !one.IsLying, 1f), "el caído se levanta al tenerte cerca");
            player.Wait(0.4f); Shoot("zombi_caido_se_levanta");

            Face(ZombieKind.Screamer, 9f);
            Expect(Until(() => one.IsScreaming, 8f), "el gritón coge aire");
            player.Wait(0.6f); Shoot("zombi_griton_avisa");
            one.TakeDamage(5f, s.Player.transform.position, 1f);
            Expect(!one.IsScreaming, "un golpe corta el grito");
            left = s.Horde.Cycle.Active;
            Expect(Until(() => s.Horde.Cycle.Active == left + Scream.Called, 14f), "el grito completo llama a dos más");
            Expect(one.IsFurious, "y enfurece a los demás");
            player.Wait(0.2f); Shoot("zombi_griton_grita");
            foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.ToArray()) if (z != one && z != all[1]) z.TakeDamage(1000f, stand, 0f);

            typeof(HordeCycle).GetProperty("Round").SetValue(s.Horde.Cycle, 2);
            Face(ZombieKind.Walker, 4.5f);
            player.Wait(0.4f);
            var tryLoseLeg = typeof(PrototypeZombieEnemy).GetMethod("TryLoseLeg", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Expect(Until(() => one.IsLow || (bool)tryLoseLeg.Invoke(one, null), 6f) && one.IsLow && !one.IsDefeated, "un caminante pierde la pierna y sigue");
            player.Wait(0.35f); Shoot("zombi_sin_pierna_cae");
            player.Wait(1.7f); Shoot("zombi_sin_pierna");
            Expect(Until(() => s.Player.CurrentHealth < 100f, 12f), "arrastrándose todavía llega");

            foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.ToArray()) { z.enabled = true; while (!z.IsDefeated) z.TakeDamage(1000f, stand, 0f); }
            Expect(!s.Horde.HordeActive, "la horda termina");
            PrototypeZombieEnemy[] waiting = s.Horde.ActiveZombies.ToArray();
            Expect(waiting.Length == Ambush.LurkersAfter(2) && waiting.All(z => z.IsLying), "después quedan " + waiting.Length + " cuerpos junto a las casas");
            int defeated = s.Horde.ZombiesDefeated;
            Vector3 body = waiting[0].transform.position;
            s.Movement.Teleport(body + new Vector3(5f, 0f, 0f));
            s.Player.transform.rotation = Quaternion.LookRotation(Vector3.left);
            Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
            player.Wait(0.5f); Shoot("zombi_junto_a_una_casa");
            while (!waiting[0].IsDefeated) waiting[0].TakeDamage(1000f, stand, 0f);
            Expect(s.Horde.ZombiesDefeated == defeated + 1 && !s.Horde.HordeActive && s.Horde.Cycle.Active == 0, "cuenta en la partida sin tocar el reloj de la horda");
        }

        /// <summary>A walk with a camera: every structure, the hours of the day and the guardian of the fifth horde.</summary>
        private static void Tour()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            foreach (Landmark place in ForestPlan.Landmarks)
            {
                Quaternion turn = Quaternion.Euler(0f, place.Spot.Turn, 0f);
                Vector3 door = new Vector3(place.Spot.X, 0f, place.Spot.Z) + turn * new Vector3(1.2f, 0f, place.Radius + 1.6f);
                bool Stands() => SurvivalWorld.Current.Ways.IsFree(door.x, door.z) && ForestPlan.PlaceAt(door.x, door.z, 4f) == place;
                for (int step = 1; !Stands() && step < 60; step++) door += turn * Vector3.forward * (step % 2 == 0 ? step : -step) * 0.35f;
                Expect(Stands(), "se puede llegar a " + place.Name);
                s.Movement.Teleport(door + Vector3.up * 1.05f);
                s.Player.transform.rotation = turn * Quaternion.Euler(0f, 180f, 0f);
                Camera.main.GetComponent<PrototypeFollowCamera>().SetTarget(s.Player.transform);
                player.Wait(0.6f);
                Expect(SurvivalWorld.Current.Places.IsFound(place), "se descubre " + place.Name);
                Shoot("tour_" + place.Spot.Model);
            }
            SearchSpot spot = SurvivalWorld.Current.Places.Searches[0];
            Expect(player.WalkTo(spot.transform.position, spot.InteractionRange - 0.3f, 60f), "se llega a donde se registra");
            Vector3 camp = SurvivalWorld.YardCenter + new Vector3(3f, 0f, 9f);
            foreach (float left in new[] { 45f, 14f, 3f })
            {
                while (s.Horde.Cycle.TimeToNextHorde > left && !s.Horde.HordeActive) player.Wait(0.5f);
                s.Movement.Teleport(camp + Vector3.up * 1.05f);
                player.Wait(0.4f);
                Shoot("tour_hora_" + left);
            }
            for (int round = 1; round <= 5; round++)
            {
                if (Player.Shows("Start Horde")) player.Tap("Start Horde");
                while (!s.Horde.HordeActive) player.Wait(0.1f);
                if (round == 5) break;
                while (s.Horde.HordeActive)
                {
                    foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.ToArray()) z.TakeDamage(1000f, s.Player.transform.position, 0f);
                    player.Wait(0.3f);
                }
                if (round == 1) { player.Wait(2f); Shoot("tour_amanece"); }
            }
            s.Backpack.TryAdd(ItemId.Axe, 1);
            s.Combat.Equip(ItemId.Axe);
            while (s.Horde.Boss == null) player.Wait(0.1f);
            player.Wait(1f); Shoot("tour_jefe_llega");
            Action slam = null;
            bool struck = false;
            slam = () => struck = true;
            s.Horde.Boss.SlamStarted += slam;
            for (float t = 0f; t < 40f && !struck && s.Player.IsAlive; t += 0.1f) { s.Player.Heal(100); player.Wait(0.1f); }
            Expect(struck, "el Coloso golpea el suelo");
            player.Wait(0.5f); Shoot("tour_jefe_avisa");
            player.Tap("Dodge"); player.Wait(0.1f); Shoot("tour_jefe_esquivar");
            player.Wait(1f); Shoot("tour_jefe_golpe");
        }

        /// <summary>What frightens: the signs beside the trails, the scarecrows that turn, the swing, and who looks from the trees.</summary>
        private static void Dread()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            PrototypeFollowCamera follow = Camera.main.GetComponent<PrototypeFollowCamera>();
            bool Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += 0.05f) player.Wait(0.05f); return done(); }
            float Apart(Vector3 a, Vector3 b) => (float)Math.Acos(Mathf.Clamp(Vector3.Dot(a.normalized, b.normalized), -1f, 1f)) * Mathf.Rad2Deg;
            void Stand(Vector3 place, Vector3 look)
            {
                s.Movement.Teleport(new Vector3(place.x, 1.05f, place.z));
                look.y = 0f;
                s.Player.transform.rotation = Quaternion.LookRotation(look);
                follow.SetTarget(s.Player.transform);
                player.Wait(0.5f);
            }
            Vector3 Beside(Spot sign, float away)
            {
                for (float turn = 0f; turn < 360f; turn += 20f)
                {
                    float around = sign.Turn + (turn % 40f == 0f ? turn : -turn) * 0.5f;
                    Vector3 place = new Vector3(sign.X, 0f, sign.Z) + Quaternion.Euler(0f, around, 0f) * Vector3.forward * away;
                    if (SurvivalWorld.IsInside(place) && SurvivalWorld.Current.Ways.IsFree(place.x, place.z)) return place;
                }
                Expect(false, "hay sitio junto a " + sign.Model);
                return Vector3.zero;
            }
            var seen = new HashSet<string>();
            foreach (Spot sign in ForestPlan.Furniture.Where(f => f.Model.StartsWith("Omen_")))
            {
                Vector3 place = Beside(sign, 4.2f), at = new Vector3(sign.X, 0f, sign.Z);
                if (!seen.Add(sign.Model)) continue;
                Stand(place, at - place);
                Shoot("miedo_" + sign.Model);
            }
            // The swing: alone it moves; with somebody close it stops.
            Spot tree = ForestPlan.Furniture.First(f => f.Model == "Omen_Swing");
            Transform seat = UnityEngine.Object.FindObjectsByType<Transform>().First(t => t.name.StartsWith("Omen_Swing_Seat"));
            float Reach(float seconds)
            {
                float most = 0f;
                for (float t = 0f; t < seconds; t += 0.1f) { player.Wait(0.1f); most = Math.Max(most, Apart(Vector3.up, seat.localRotation * Vector3.up)); }
                return most;
            }
            Vector3 swing = new Vector3(tree.X, 0f, tree.Z), far = Beside(tree, 11f);
            Stand(far, swing - far);
            player.Wait(4f);
            float alone = Reach(4f);
            Shoot("miedo_columpio");
            Vector3 near = Beside(tree, 3.4f);
            Stand(near, swing - near);
            player.Wait(5f);
            float watched = Reach(2f);
            Expect(alone > 12f && watched < 1f, $"el columpio se mueve solo ({alone:0}°) y se para si alguien se acerca ({watched:0}°)");

            // Scarecrows only turn while nobody looks.
            Transform crow = SurvivalWorld.Current.Places.Scarecrows.OrderBy(c => (c.position - new Vector3(8.7f, 0f, 19.5f)).sqrMagnitude).First();
            Vector3 front = crow.position + Vector3.back * 7f;
            Stand(front, Vector3.forward);
            Vector3 first = crow.forward;
            player.Wait(1.5f);
            Expect(Apart(first, crow.forward) < 0.5f, "mirándolo, el espantapájaros no se mueve");
            Vector3 back = crow.position + Vector3.right * 6f + Vector3.forward * 5f;
            Stand(back, Vector3.right);
            player.Wait(1f);
            Vector3 gaze = back - crow.position;
            gaze.y = 0f;
            Expect(Apart(crow.forward, gaze) < 6f, "de espaldas a él, se ha girado");
            Stand(back, -gaze);
            Shoot("miedo_espantapajaros");

            // Who looks from between the trees, by day and by night.
            ForestWatcher watcher = UnityEngine.Object.FindObjectsByType<ForestWatcher>().First();
            Vector3 path = new Vector3(4f, 0f, 2f);
            for (int visit = 0; visit < 5; visit++)
            {
                if (visit == 2)
                {
                    while (s.Horde.Cycle.TimeToNextHorde > 9f && !s.Horde.HordeActive) player.Wait(0.5f);
                }
                Stand(path, Vector3.forward);
                Expect(Until(() => !watcher.IsHere, 30f), "no se queda para siempre");
                // It does not come while there is somebody else to be afraid of.
                Expect(Until(() =>
                {
                    foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.ToArray()) if ((z.transform.position - path).sqrMagnitude < 200f) z.TakeDamage(1000f, path, 0f);
                    return watcher.IsHere;
                }, 90f), "viene a mirar, " + visit);
                Transform body = watcher.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("Omen_Watcher"));
                Vector3 way = body.position - path;
                way.y = 0f;
                Expect(way.magnitude > 9f && way.magnitude < 17f, $"se queda lejos: {way.magnitude:0} m");
                s.Player.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, 9f, 0f) * way);
                follow.SetTarget(s.Player.transform);
                player.Wait(1.5f);
                Shoot("miedo_acechador_" + visit);
                float health = s.Player.CurrentHealth;
                if (visit % 2 == 0) Expect(Until(() => !watcher.IsHere, 9f), "si lo miran, se va");
                else
                {
                    Stand(body.position - way.normalized * 7f, way);
                    Expect(Until(() => !watcher.IsHere, 2f), "si se acercan, se va");
                }
                Expect(s.Player.CurrentHealth >= health || s.Horde.HordeActive, "no hace daño");
            }
            player.Wait(25f);
            string[] heard = { "Howl", "Knock", "MusicBox", "Sting", "Caw", "Creak", "Twig", "Whisper" };
            Console.WriteLine("  se ha oído: " + string.Join(", ", heard.Select(h => h + " " + AudioSource.Played.Where(p => p.Key.StartsWith(h)).Sum(p => p.Value))));
        }

        /// <summary>Loose objects in the air, and how much the camera draws from the start.</summary>
        private static void Inspect()
        {
            Renderer[] all = UnityEngine.Object.FindObjectsByType<Renderer>().Where(r => r.enabled && r.GetComponentInParent<CharacterController>() is null).ToArray();
            Bounds[] boxes = all.Select(r => r.bounds).ToArray();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].GetComponent<MeshFilter>() is null || boxes[i].min.y < 0.05f || all[i].name == "Moon") continue;
                bool held = false;
                for (int j = 0; j < all.Length && !held; j++)
                    held = i != j && boxes[j].size.sqrMagnitude > 0f && Touch(boxes[i], boxes[j], 0.06f);
                if (!held) Console.WriteLine($"  en el aire: {all[i].name} en {boxes[i].center}, {boxes[i].min.y:0.00} m");
            }
            Transform view = Camera.main.transform;
            float far = Camera.main.farClipPlane, half = Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad;
            for (int turn = 0; turn < 4; turn++)
            {
                Quaternion back = Quaternion.Inverse(Quaternion.Euler(0f, 90f * turn, 0f) * view.rotation);
                var seen = all.Where((r, i) =>
                {
                    Vector3 local = back * (boxes[i].center - view.position);
                    float radius = Math.Max(1.5f, boxes[i].extents.magnitude), tall = Mathf.Tan(half), wide = tall * Screen.width / Screen.height;
                    float limit = Camera.main.layerCullDistances[r.gameObject.layer];
                    return local.z > -radius && local.magnitude - radius < (limit > 0f ? limit : far)
                        && Math.Abs(local.y) < local.z * tall + radius / Mathf.Cos(half) && Math.Abs(local.x) < local.z * wide + radius * 1.4f;
                }).ToArray();
                Console.WriteLine($"  girando {90 * turn}°: {seen.Length} objetos a la vista, {seen.Select(r => r.sharedMaterial).Distinct().Count()} materiales");
            }
            Console.WriteLine($"  en total: {all.Length} objetos, {all.Select(r => r.sharedMaterial).Distinct().Count()} materiales");
        }
        private static bool Touch(Bounds a, Bounds b, float gap) =>
            a.min.x - gap <= b.max.x && a.max.x + gap >= b.min.x && a.min.y - gap <= b.max.y && a.max.y + gap >= b.min.y && a.min.z - gap <= b.max.z && a.max.z + gap >= b.min.z;

        /// <summary>Plays normally for up to 20 minutes of game time, without waiting for hordes it is ready for and reports how far it got.</summary>
        /// <summary>How much work each picture asks for: a look around by day, one by night, and the middle of a large horde.</summary>
        private static void Weigh(int seed)
        {
            BerneoxPreferences.FirstPerson = seed % 2 == 0;
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, s.Player.transform.position.y, -2f);
            void Around(string name, int steps, float pause, Action each)
            {
                int moves = Physics.Steps, asks = Physics.Queries, frames = World.Frame, spare = 0, drawn = 0, casters = 0, bodies = 0, zombies = 0, many = 0;
                long triangles = 0, shadows = 0, joined = 0, sent = Mesh.Uploaded, garbage = World.Garbage.Where(g => g.Key.EndsWith("Update")).Sum(g => g.Value);
                for (int i = 0; i < steps; i++)
                {
                    each?.Invoke();
                    Load.Rejoined();
                    player.Wait(pause);
                    // One frame more, to see what changes from one picture to the next.
                    Load.Rejoined(); World.Tick(1f / 30f); joined += Load.Rejoined();
                    Load.Tally t = Load.Count();
                    spare += t.Checked; drawn += t.Drawn; casters += t.Casters; bodies += t.Bodies; triangles += t.Triangles; shadows += t.ShadowTriangles;
                    zombies += s.Horde.ActiveZombies.Count;
                    many = Math.Max(many, t.Drawn);
                }
                float f = World.Frame - frames;
                Log($"{name}: revisados {spare / steps}, dibujados {drawn / steps} (hasta {many}), personajes {bodies / (float)steps:0.0} de {zombies / (float)steps:0.0} zombis, triángulos {triangles / steps / 1000} mil + sombra {shadows / steps / 1000} mil ({casters / steps} objetos); "
                    + $"por fotograma: {(Physics.Steps - moves) / f:0.0} pasos, {(Physics.Queries - asks) / f:0.0} consultas, {joined / steps} piezas de interfaz rehechas, {(Mesh.Uploaded - sent) / f / 1024f:0.0} KB de partículas, {(World.Garbage.Where(g => g.Key.EndsWith("Update")).Sum(g => g.Value) - garbage) / f:0} bytes");
            }
            Around("día", 12, 0.25f, () => player.DragCamera(190f));
            s.Movement.Teleport(new Vector3(20f, stand.y, 14f)); player.Wait(1f);
            Around("día, en el bosque", 12, 0.25f, () => player.DragCamera(190f));
            // Straight to a large horde: the ones before it fall at once.
            s.Movement.Teleport(stand);
            while (s.Horde.Round < 7)
            {
                s.Horde.StartNow();
                while (s.Horde.HordeActive)
                {
                    s.Player.Heal(100f);
                    foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.ToArray()) z.TakeDamage(1e6f, z.transform.position - Vector3.forward, 0f);
                    player.Wait(0.2f);
                }
                player.Wait(4f);
            }
            s.Horde.StartNow();
            player.Wait(12f);
            Shoot("carga_noche");
            float before = s.Player.CurrentHealth;
            Around("horda " + s.Horde.Round, 40, 0.5f, () => { s.Player.Heal(100f); player.DragCamera(120f); });
            Log($"vida {before:0} a {s.Player.CurrentHealth:0}");
        }

        private static void Soak()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            int Bodies() => World.Objects.Count(o => o.name.StartsWith("Zombie_") && o.name.EndsWith(" Pivot"));
            while (s.Player.IsAlive && s.ElapsedSeconds < 1200f)
            {
                Prepare(s);
                int ready = Bodies();
                float health = s.Player.CurrentHealth, at = s.ElapsedSeconds;
                player.Fight(400f);
                Log($"cuerpos listos {ready}, hechos en plena horda {Bodies() - ready}");
                Log($"horda {s.Horde.Round}: {(s.Player.IsAlive ? s.Horde.HordeActive ? "SIN TERMINAR" : "superada" : "derrota")} en {s.ElapsedSeconds - at:0} s, vida {health:0} a {s.Player.CurrentHealth:0}, arma {s.Combat.Equipped}, piezas {s.Shelter.PieceCount}");
                if (s.Horde.HordeActive && s.Player.IsAlive) throw new InvalidOperationException("Una horda no se puede terminar");
            }
        }
    }
}
