using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    /// <summary>Plays the scripted sessions. Usage: playtest [catalog|run|soak|inspect] [seed] [output folder]</summary>
    public static class Program
    {
        private static string folder;
        private static Stopwatch clock;
        private static Player player;

        public static int Main(string[] args)
        {
            string session = args.Length > 0 ? args[0] : "run";
            int seed = args.Length > 1 ? int.Parse(args[1]) : 1;
            folder = args.Length > 2 ? Path.GetFullPath(args[2]) : null;
            SceneFile.Project = FindProject();
            UnityEngine.Random.InitState(seed);
            player = new Player(seed, Shoot, Log);
            clock = Stopwatch.StartNew();
            string failure = null;
            try
            {
                Screen.Resize(1080, 2340, 90f);
                World.Boot("BERNEOXHub");
                if (session == "catalog") Catalog();
                else if (session == "run") Run();
                else if (session == "cases") Cases();
                else if (session == "inspect") { Enter(); Inspect(); }
                else Soak();
            }
            catch (InvalidOperationException e) { failure = e.Message; Shoot("fallo"); }

            foreach (string problem in World.Problems) Console.WriteLine("PROBLEMA " + problem);
            if (failure != null) Console.WriteLine("FALLO " + failure);
            Console.WriteLine($"{session} semilla {seed}: {World.Frame} fotogramas en {clock.Elapsed.TotalSeconds:0.0} s; " + string.Join(", ", player.Counters.Where(c => !c.Key.StartsWith("vista")).Select(c => c.Key + " " + c.Value)));
            Console.WriteLine($"  física: {Physics.Rebuilds} reconstrucciones; " + string.Join(", ", Physics.Movers.OrderByDescending(m => m.Value).Take(4)));
            if (session != "catalog")
                foreach (var cost in World.Cost.OrderByDescending(c => c.Value).Take(6))
                    Console.WriteLine($"  {cost.Key}: {cost.Value * 1e6 / Stopwatch.Frequency / World.Frame:0.0} us por fotograma");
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

        private static void Catalog()
        {
            player.Wait(0.4f); Shoot("cat_1_apertura");
            player.Wait(2.5f); Shoot("cat_2_juegos");
            foreach (string game in new[] { "Reflex", "Memory" }) player.Tap(game);
            Expect(!Player.Shows("Jugar"), "un juego en planes no ofrece Jugar");
            Shoot("cat_3_en_planes");
            player.Tap("Perfil"); Shoot("cat_4_perfil");
            player.Tap("Ajustes"); player.Tap("Tema oscuro"); Shoot("cat_5_ajustes_claro");
            player.Tap("Juegos"); player.Tap("Zombie Survival"); Shoot("cat_6_juegos_claro");
            player.Tap("Ajustes"); player.Tap("Tema oscuro"); player.Tap("Movimiento reducido");
            Fingers.PressBack(); player.Wait(0.1f);
            Expect(Player.Shows("Jugar"), "atrás vuelve a los juegos");
        }

        private static void Enter()
        {
            player.Wait(3f);
            player.Tap("Jugar");
            player.Wait(1f);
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
            Shoot("run_3_pausa");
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
            if (s.Player.IsAlive) { player.Wait(1f); player.Tap("Start Horde"); player.Fight(300f, true); }
            for (float t = 0f; t < 120f && s.Player.IsAlive; t += 1f) player.Wait(1f);
            Expect(!s.Player.IsAlive, "la partida termina al caer");
            player.Wait(4f);
            Shoot("run_9_resultados");
            RunResult result = s.CurrentResult();
            Expect(Player.Shows("Jugar otra vez"), "aparece el resumen");
            Expect(SurvivalSession.LoadRecords().bestScore == result.Score && result.Score > 0, "el récord queda guardado: " + result.Score + " puntos");
            player.Tap("Jugar otra vez");
            player.Wait(0.5f);
            s = SurvivalSession.Current;
            Expect(s.Player.CurrentHealth == 100f && s.Horde.Round == 0 && s.Shelter.PieceCount == 0, "la partida nueva empieza de cero");
            player.Tap("Pause");
            player.Tap("Salir al catálogo");
            Shoot("run_10_confirmar");
            player.Tap("Aceptar");
            player.Wait(0.5f);
            Expect(World.SceneName == "BERNEOXHub", "se vuelve al catálogo");
            Screen.Resize(1080, 2340, 90f);
            player.Wait(0.5f);
            player.Tap("Perfil");
            Shoot("run_11_perfil");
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
                zombie.Activate(s.Horde, s.Player, ZombieKind.Walker, 1f, wall + new Vector3(0f, zombie.transform.position.y, 0.6f));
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
            if (!Hurried(s, 10f)) player.Tap("Start Horde");
            for (float t = 0f; t < 20f && !s.Horde.HordeActive; t += 0.5f) player.Wait(0.5f);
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
        private static void Soak()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            while (s.Player.IsAlive && s.ElapsedSeconds < 1200f)
            {
                Prepare(s);
                float health = s.Player.CurrentHealth, at = s.ElapsedSeconds;
                player.Fight(400f);
                Log($"horda {s.Horde.Round}: {(s.Player.IsAlive ? s.Horde.HordeActive ? "SIN TERMINAR" : "superada" : "derrota")} en {s.ElapsedSeconds - at:0} s, vida {health:0} a {s.Player.CurrentHealth:0}, arma {s.Combat.Equipped}, piezas {s.Shelter.PieceCount}");
                if (s.Horde.HordeActive && s.Player.IsAlive) throw new InvalidOperationException("Una horda no se puede terminar");
            }
        }
    }
}
