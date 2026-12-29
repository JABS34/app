using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    public static partial class Program
    {
        private const int FallsAllowed = 4;

        /// <summary>The story, with the thumbs. Seeds 1 to 6 play that chapter whole, 11 to 16 play it as somebody new; 0, what surrounds the chapters: the page, the map, the pause and coming back.</summary>
        private static void Story(int seed)
        {
            if (seed == 0) { AroundTheStory(); return; }
            player.IsNew = seed > 10;
            seed %= 10;
            var before = new StoryRecords { done = seed - 1, chapter = seed - 1 };
            if (seed == 1) before = new StoryRecords();
            BerneoxStorage.Save("berneox.zombie.story", before);
            EnterStory(seed == 1 ? "Empezar la historia" : "Continuar capítulo " + seed);
            StoryTeller.CheckMarks();
            var teller = new StoryTeller(true);
            teller.Play();
            StoryRecords after = BerneoxStory.Load();
            Expect(after.done == seed, "el capítulo " + seed + " queda superado");
            for (float t = 0f; t < 12f && !Player.Shows("Volver al inicio"); t += 0.1f) teller.Listen();
            player.Wait(0.8f); Shoot($"historia_{seed}_fin");
            Expect(Player.Shows(seed == 6 ? "Jugar sin fin" : "Siguiente capítulo"), "el capítulo termina con lo que sigue");
            player.Tap("Volver al inicio"); player.Wait(3f);
            Screen.Resize(1080, 2340, 90f); player.Wait(1.5f);
            Expect(World.SceneName == "BERNEOXHub", "se vuelve al inicio");
        }

        private static void EnterStory(string way)
        {
            Arrive();
            player.TakesEndless = false;
            player.Tap("Jugar"); player.Wait(0.9f); Shoot("historia_0_pagina");
            Expect(StoryPage.IsOpen && Player.Shows(way), "la historia ofrece: " + way);
            player.Tap(way);
            player.Wait(3.5f);
            Expect(World.SceneName == "ZombiePrototype" && SurvivalSession.Current.Story != null, "la historia empieza");
            Screen.Resize(2400, 1080, 100f);
            player.Wait(0.5f);
        }

        private static void AroundTheStory()
        {
            Arrive();
            player.TakesEndless = false;
            player.Tap("Jugar"); player.Wait(0.9f); Shoot("historia_0_nueva");
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(!StoryPage.IsOpen && World.SceneName == "BERNEOXHub", "atrás cierra la historia");
            player.Tap("Jugar"); player.Wait(0.6f);
            // A phone that takes its time: every frame behind the curtain lasts seconds, and the title still comes first.
            player.Tap("Capítulo 1");
            for (float t = 0f; t < 10f && World.SceneName != "ZombiePrototype"; t += 0.05f) player.Wait(0.05f);
            for (int i = 0; i < 400 && SceneCurtain.IsBusy; i++) World.Tick(4f);
            player.Wait(0.3f);
            Expect(Player.Reads("Capítulo 1 de 6") && !Player.Shows("Talk"), "el título del capítulo sale antes que nadie hable");
            Expect(!Player.Shows("Start Horde"), "sin «Horda ya» desde el primer momento");
            player.Wait(1.2f);
            Expect(ForestRooms.Inside != null && Camera.main.transform.eulerAngles.x > 35f, $"dentro de casa la cámara mira desde arriba ({Camera.main.transform.eulerAngles.x:0}°)");
            Screen.Resize(2400, 1080, 100f); player.Wait(0.5f);
            SurvivalSession s = SurvivalSession.Current;
            Expect(s.Story != null && Zone.Current.Id == ZoneId.City, "el primer capítulo empieza en la ciudad");
            Shoot("historia_0_titulo");
            for (float t = 0f; t < 8f && !Player.Shows("Talk"); t += 0.1f) player.Wait(0.1f);
            Expect(Player.Shows("Talk") && Time.timeScale == 0f, "alguien habla y el tiempo espera");
            player.Wait(0.5f); Shoot("historia_0_habla");
            player.Tap("Saltar"); player.Wait(0.5f);
            Expect(!Player.Shows("Talk") && Time.timeScale == 1f, "saltar cierra la conversación");
            Expect(s.Horde.Cycle.IsHeld && !Player.Shows("Start Horde") && !Player.Shows("Construir"), "sin hordas ni construcción todavía");
            Shoot("historia_0_objetivo");
            player.Tap("Window"); player.Wait(0.5f); Shoot("historia_0_mapa");
            Expect(Time.timeScale == 0f && Player.Shows("Seguir jugando"), "tocar el mapa lo abre en grande y para el tiempo");
            Fingers.PressBack(); player.Wait(0.3f);
            Expect(Time.timeScale == 1f && !Player.Shows("Seguir jugando"), "atrás cierra el mapa");
            Fingers.PressBack(); player.Wait(0.5f); Shoot("historia_0_pausa");
            Expect(Player.Shows("Volver al último punto"), "la pausa ofrece volver al último punto");
            player.Tap("Continuar"); player.Wait(0.3f);

            // One goal, then a fall: the point that was kept is there.
            var teller = new StoryTeller(false);
            teller.Until(() => s.Story.Run.GoalIndex == 2);
            teller.Listen();
            int reached = BerneoxStory.Load().goal;
            Expect(reached > 0, "el punto queda guardado");
            s.Player.TakeDamage(9999f, s.Player.transform.position + Vector3.forward);
            Fallen(); player.Wait(2f); Shoot("historia_0_caida");
            player.Tap("Intentar otra vez"); player.Wait(3f);
            s = SurvivalSession.Current;
            Expect(s.Story != null && s.Story.Run.GoalIndex == reached && s.Player.IsAlive, "se vuelve al punto guardado");
            Expect(s.Backpack.Slots(), "con lo que había en la mochila");
            Fingers.PressBack(); player.Wait(0.4f); player.Tap("Salir al inicio"); player.Wait(0.4f); Shoot("historia_0_salir");
            player.Tap("Aceptar"); player.Wait(3f);
            Screen.Resize(1080, 2340, 90f); player.Wait(1.5f); CollectGifts(false);
            player.Tap("Jugar"); player.Wait(0.9f); Shoot("historia_0_a_medias");
            Expect(Player.Shows("Continuar capítulo 1"), "la historia sigue donde quedó");
            player.Tap("Sin fin"); player.Wait(3.5f);
            Screen.Resize(2400, 1080, 100f); player.Wait(0.5f);
            Expect(SurvivalSession.Current.Story == null && Zone.Current.Id == ZoneId.Countryside, "sin fin es la partida de siempre, en el campo");
        }

        /// <summary>Early in a run nobody is offered to go on: there is little to lose.</summary>
        private static void Fallen()
        {
            for (float t = 0f; t < 4f && !Player.Shows("No, gracias") && !Player.Shows("Intentar otra vez"); t += 0.1f) player.Wait(0.1f);
            if (Player.Shows("No, gracias")) Decline();
        }

        /// <summary>Once the story is over, those of the community are at home in the run without an end, and what there is in the houses can be used.</summary>
        private static void Community()
        {
            BerneoxStorage.Save("berneox.zombie.story", new StoryRecords { done = StoryBook.Count, chapter = StoryBook.Count });
            Arrive();
            player.TakesEndless = false;
            player.Tap("Jugar"); player.Wait(0.9f); Shoot("comunidad_0_pagina");
            Expect(Player.Shows("Repetir el final"), "la historia terminada se puede repetir");
            player.Tap("Sin fin"); player.Wait(3.5f);
            Screen.Resize(2400, 1080, 100f); player.Wait(0.5f);
            SurvivalSession s = SurvivalSession.Current;
            s.Horde.enabled = false;
            StoryTeller.CheckMarks();
            // Those who live far away arrive with the rest of the land, some seconds later.
            float waited = 0f;
            for (; waited < 40f && UnityEngine.Object.FindObjectsByType<Villager>().Length < StoryBook.Homes.Count; waited += 0.5f) player.Wait(0.5f);
            Log($"todos en casa a los {waited + 4f:0.0} s");
            Villager[] people = UnityEngine.Object.FindObjectsByType<Villager>();
            Expect(people.Length == StoryBook.Homes.Count, "las seis personas viven en la comunidad");
            foreach (ItemId item in new[] { ItemId.Wood, ItemId.Stone, ItemId.Fiber, ItemId.Scrap, ItemId.Food }) s.Backpack.TryAdd(item, 12);
            var tried = new List<string>();
            var things = people.Cast<SurvivalInteractable>().Concat(UnityEngine.Object.FindObjectsByType<UsableThing>().Where(t => t.IsAvailable(s)))
                .OrderBy(t => t is Villager ? 0 : 1).ThenBy(t => t.InteractionPoint.x).ToArray();
            foreach (SurvivalInteractable thing in things)
            {
                // Hurt, and with a worn weapon: there is something to ask for.
                s.Player.TakeDamage(Math.Max(0f, s.Player.CurrentHealth - 50f), s.Player.transform.position + Vector3.forward);
                if (s.Combat.Equipped.HasValue) s.Backpack.WearWeapon(s.Combat.Equipped.Value);
                Expect(StoryTeller.Reach(thing.InteractionPoint, thing.InteractionRange - 0.7f), "se llega a " + thing.Label);
                for (int i = 0; i < 20 && s.Interactor.Target != thing; i++) player.Wait(0.1f);
                if (s.Interactor.Target != thing) { Log($"se ofrece antes {(s.Interactor.Target ? s.Interactor.Target.Label : "nada")} que {thing.Label}"); player.WalkTo(thing.InteractionPoint, 0.9f, 3f); player.Wait(0.3f); }
                Expect(s.Interactor.Target == thing, "se puede usar " + thing.Label);
                string name = thing is Villager who ? who.Who.ToString() : thing.name;
                bool fresh = !tried.Contains(name);
                player.Tap("Interact"); player.Wait(0.5f);
                if (fresh) Shoot("comunidad_" + name);
                tried.Add(name);
                if (thing is UsableThing bench && bench.IsBench) { Expect(Player.Shows("Close"), "el banco abre la mochila"); player.Tap("Close"); }
                else if (Player.Shows("Talk")) player.Tap("Talk");
                else
                {
                    Expect(Time.timeScale == 0f && (Player.Shows("Ahora no") || Player.Shows("Entendido")), thing.Label + " ofrece algo y se puede decir que no");
                    float health = s.Player.CurrentHealth;
                    int[] before = Enumerable.Range(0, SurvivalInventory.SlotCount).Select(i => s.Backpack.GetSlot(i).Amount * 1000 + s.Backpack.GetSlot(i).Durability).ToArray();
                    string yes = new[] { Favours.Of(thing is Villager v ? v.Who : (PersonId)(-1)), thing is Villager ? null : Favours.Of(thing.name) }.Where(f => f != null).Select(f => f.Verb).FirstOrDefault();
                    if (yes != null && Player.Shows(yes))
                    {
                        player.Tap(yes); player.Wait(0.3f);
                        bool changed = s.Player.CurrentHealth > health + 1f || !before.SequenceEqual(Enumerable.Range(0, SurvivalInventory.SlotCount).Select(i => s.Backpack.GetSlot(i).Amount * 1000 + s.Backpack.GetSlot(i).Durability));
                        Expect(changed, yes + " hace algo");
                    }
                    else { Log("solo se puede cerrar: " + thing.Label); Fingers.PressBack(); }
                }
                player.Wait(0.3f);
                Expect(Time.timeScale == 1f, "el tiempo vuelve a correr");
            }
            Log("probado: " + string.Join(", ", tried));
        }

        private static bool Slots(this SurvivalInventory pack)
        {
            for (int i = 0; i < SurvivalInventory.SlotCount; i++) if (pack.GetSlot(i).Amount > 0) return true;
            return false;
        }

        /// <summary>Plays a chapter as somebody who does what the screen says, along ways that exist.</summary>
        private sealed class StoryTeller
        {
            private const float Cell = 0.5f;
            private readonly bool shoots;
            private int falls, photographed = -1, talks;
            private float lost, lowest = 100f, last;
            private PrototypePlayerHealth watched;
            private float goalSince;
            private int goal = -1;

            public StoryTeller(bool pictures) => shoots = pictures;

            private static SurvivalSession Now => SurvivalSession.Current;
            private static StoryDirector Tale => Now.Story;
            private static Vector3 Here => Now.Player.transform.position;

            public void Play()
            {
                Until(() => Tale.HasEnded);
                Listen();
                Log($"capítulo {Tale.Chapter.Number}: {falls} caídas, {talks} conversaciones, {lost:0} de daño, nunca por debajo de {lowest:0} de vida, {Now.CurrentResult().zombiesDefeated} zombis");
            }

            public void Until(Func<bool> done)
            {
                for (int step = 0; step < 4000 && !done(); step++)
                {
                    Listen();
                    if (done()) return;
                    if (watched != Now.Player)
                    {
                        watched = Now.Player;
                        last = watched.CurrentHealth;
                        watched.HealthChanged += (health, most) => { lost += Math.Max(0f, last - health); if (health < last && Environment.GetEnvironmentVariable("BLOWS") != null) Log($"golpe de {last - health:0.0}; cerca: " + string.Join(", ", Now.Horde.ActiveZombies.Where(z => (z.transform.position - Here).magnitude < 4f).Select(z => z.Kind + (z.IsSlamming ? "!" : "")))); last = health; lowest = Math.Min(lowest, health); };
                    }
                    if (!Now.Player.IsAlive) { Rise(); continue; }
                    if (Tale.Run.GoalIndex != goal)
                    {
                        goal = Tale.Run.GoalIndex;
                        goalSince = Now.ElapsedSeconds;
                        Log($"objetivo {goal + 1}: {Tale.Run.Title}");
                    }
                    if (Now.ElapsedSeconds - goalSince > 420f) throw new InvalidOperationException("Atascado en: " + Tale.Run.Title + " desde " + Here + " hacia " + string.Join(" ", Tale.Pins));
                    if (shoots && photographed != goal) { photographed = goal; player.Wait(0.6f); if (!Player.Shows("Talk")) Shoot($"historia_{Tale.Chapter.Number}_{goal + 1}"); }
                    if (step % 40 == 39 || Environment.GetEnvironmentVariable("STEPS") != null) Log($"paso {step}: {Here} hacia {string.Join(" ", Tale.Pins)}, zombis {Now.Horde.ActiveZombies.Count} despiertos {Now.Horde.AwakeCount}, objetivo {(Now.Interactor.Target ? Now.Interactor.Target.name : "nada")}");
                    if (Now.Horde.HordeActive) { player.Fight(240f); player.Wait(0.3f); continue; }
                    Do(Tale.Run.Goal);
                }
                if (!done()) throw new InvalidOperationException("La historia no avanza de: " + Tale.Run.Title);
            }

            /// <summary>Reads what they say, and goes on.</summary>
            public void Listen()
            {
                for (int i = 0; i < 40; i++)
                {
                    player.Wait(0.1f);
                    if (!Player.Shows("Talk")) return;
                    talks++;
                    player.Wait(0.4f);
                    if (shoots && talks <= 3) Shoot($"historia_{Tale.Chapter.Number}_habla_{talks}");
                    for (int line = 0; line < 12 && Player.Shows("Talk"); line++) { player.Tap("Talk"); player.Wait(0.1f); }
                }
            }

            private void Rise()
            {
                falls++;
                Log("caída " + falls + " en: " + Tale.Run.Title + $" (aguante {Now.Toughness:0.00})");
                if (falls > FallsAllowed) throw new InvalidOperationException("Demasiado difícil: " + falls + " caídas en " + Tale.Run.Title);
                Fallen(); player.Wait(2f);
                player.Tap("Intentar otra vez"); player.Wait(3f);
                goal = -1;
            }

            private void Do(StoryGoal now)
            {
                switch (now.Kind)
                {
                    case GoalKind.Gather: player.Gather(now.Item, now.Amount); player.Wait(0.4f); return;
                    case GoalKind.Build:
                        if (Now.Backpack.GetAmount(ItemId.Wood) < 8) { player.Gather(ItemId.Wood, 12); return; }
                        Go(SurvivalWorld.YardCenter, 1f);
                        Build(new[] { "Pared", "Barricada", "Pared" }[Now.Shelter.PieceCount % 3], new[] { Vector3.forward, Vector3.left, Vector3.back, Vector3.right }[Now.Shelter.PieceCount % 4], true);
                        // The last piece is the goal, and somebody may already be speaking.
                        Listen();
                        player.StopBuilding();
                        return;
                    case GoalKind.Endure:
                        if (Player.Shows("Start Horde")) player.Tap("Start Horde"); else player.Wait(0.5f);
                        return;
                }
                if (Tale.Pins.Count == 0) { player.Wait(0.5f); return; }
                Vector3 pin = Tale.Pins.OrderBy(p => (p - Here).sqrMagnitude).First();
                if (!Go(pin, now.Kind == GoalKind.Reach ? 2.5f : 1.2f)) return;
                if (now.Kind == GoalKind.Reach || now.Kind == GoalKind.Samples) { player.Wait(0.4f); return; }
                for (int i = 0; i < 20 && !Player.Shows("Interact"); i++) player.Wait(0.1f);
                if (!Player.Shows("Interact")) { Log($"no hay nada que usar en {pin} desde {Here}"); player.WalkTo(pin, 0.5f, 2f); return; }
                if (!Now.Interactor.Target.IsWanted) Log("lo que ofrece no es lo que pide la historia: " + Now.Interactor.Target.name);
                if (shoots) Shoot($"historia_{Tale.Chapter.Number}_{goal + 1}_usar");
                player.HoldDown("Interact"); player.Wait(0.5f); player.LetGo(); player.Wait(0.3f);
            }

            /// <summary>Walks to a place without any story.</summary>
            public static bool Reach(Vector3 target, float range)
            {
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    List<Vector3> way = Route(Here, target);
                    if (way == null) return false;
                    bool there = true;
                    for (int i = 0; there && i < way.Count; i++) there = player.WalkTo(way[i], 1f, 14f);
                    if (there && player.WalkTo(target, range, 6f)) return true;
                }
                return new Vector2(target.x - Here.x, target.z - Here.z).magnitude < range + 0.6f;
            }

            /// <summary>Walks there by a way that exists, corner by corner.</summary>
            private bool Go(Vector3 target, float range)
            {
                List<Vector3> way = Route(Here, target);
                if (way == null) throw new InvalidOperationException($"No hay camino de {Here} a {target}: {Tale.Run.Title}");
                for (int i = 0; i < way.Count; i++)
                {
                    int at = Tale.Run.GoalIndex;
                    if (!player.WalkTo(way[i], i == way.Count - 1 ? range : 1f, 14f)) return false;
                    if (Player.Shows("Talk") || at != Tale.Run.GoalIndex) return false;
                }
                return true;
            }

            /// <summary>Everything that is used, searched or visited has a way to it that the others can walk too.</summary>
            public static void CheckMarks()
            {
                var marks = (Dictionary<(string Place, string Mark), (Vector3 Position, float Turn)>)typeof(ForestPlaces).GetField("marks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(SurvivalWorld.Current.Places);
                string[] closed = marks.Where(m => m.Key.Mark == "search" || m.Key.Mark.StartsWith("use_") || m.Key.Mark.StartsWith("item_") || m.Key.Mark.StartsWith("person_"))
                    .Where(m => Route(Here, m.Value.Position, m.Key.Mark == "search" ? 2.4f : 1.6f) == null).Select(m => m.Key.Place + " " + m.Key.Mark + " " + m.Value.Position).ToArray();
                // What is closed is drawn, to see what stands in the way.
                foreach (var mark in marks.Where(m => closed.Any(c => c.StartsWith(m.Key.Place + " " + m.Key.Mark + " "))))
                    for (float z = 8f; z >= -8f; z -= 0.5f)
                        Console.WriteLine("  " + string.Concat(Enumerable.Range(-16, 33).Select(i => i == 0 && z == 0f ? 'X' : SurvivalWorld.Current.Ways.IsFree(mark.Value.Position.x + i * 0.5f, mark.Value.Position.z + z) ? '.' : '#')));
                Expect(closed.Length == 0, "se llega a pie a las cosas de cada lugar: " + string.Join(", ", closed));
            }

            private static List<Vector3> Route(Vector3 from, Vector3 to, float near = 2.6f)
            {
                WayMap map = SurvivalWorld.Current.Ways;
                int half = (int)(Zone.Current.Border / Cell), side = half * 2 + 1;
                int Of(Vector3 p) => Math.Clamp((int)Math.Round(p.x / Cell) + half, 0, side - 1) + Math.Clamp((int)Math.Round(p.z / Cell) + half, 0, side - 1) * side;
                Vector3 At(int cell) => new Vector3((cell % side - half) * Cell, 0f, (cell / side - half) * Cell);
                int start = Of(from), end = -1;
                var came = new int[side * side];
                Array.Fill(came, -1);
                came[start] = start;
                var next = new Queue<int>();
                next.Enqueue(start);
                float best = near;
                while (next.Count > 0)
                {
                    int cell = next.Dequeue();
                    Vector3 here = At(cell);
                    float left = new Vector2(here.x - to.x, here.z - to.z).magnitude;
                    if (left < best) { best = left; end = cell; if (left < 0.4f) break; }
                    foreach (int step in new[] { 1, -1, side, -side })
                    {
                        int other = cell + step;
                        if (other < 0 || other >= came.Length || came[other] >= 0 || Math.Abs(other % side - cell % side) > 1) continue;
                        Vector3 there = At(other);
                        if (!map.IsFree(there.x, there.z)) continue;
                        came[other] = cell;
                        next.Enqueue(other);
                    }
                }
                if (end < 0) return null;
                var cells = new List<Vector3>();
                for (int cell = end; cell != start; cell = came[cell]) cells.Add(At(cell));
                cells.Reverse();
                // Straight on for as long as nothing is in between.
                var way = new List<Vector3>();
                Vector3 corner = new Vector3(from.x, 0f, from.z);
                for (int i = 0; i < cells.Count; i++)
                {
                    bool last = i == cells.Count - 1;
                    if (!last && map.IsOpen(corner.x, corner.z, cells[i + 1].x, cells[i + 1].z) && (cells[i + 1] - corner).magnitude < 14f) continue;
                    way.Add(cells[i]);
                    corner = cells[i];
                }
                return way;
            }
        }
    }
}
