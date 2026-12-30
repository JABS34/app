using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = System.Random;

namespace Berneox.Playtest
{
    /// <summary>
    /// A simulated person. It looks at the state of the run to decide, but acts only with fingers on the
    /// screen: if a button is covered, disabled or missing, the run gets stuck just as it would for anybody.
    /// </summary>
    public sealed class Player
    {
        private const int Left = 1, Right = 2, Look = 3;
        private const float Step = 1f / 30f;

        private readonly Random random;
        private readonly Action<string> shoot;
        private readonly Action<string> log;
        private SurvivalInteractable goal;
        private float goalSince;
        private readonly Dictionary<SurvivalInteractable, float> avoided = new Dictionary<SurvivalInteractable, float>();
        private float side = 1f, sideUntil;

        public readonly Dictionary<string, int> Counters = new Dictionary<string, int>();
        public float LongestStill { get; private set; }

        public Player(int seed, Action<string> shoot, Action<string> log) { random = new Random(seed); this.shoot = shoot; this.log = log; }

        private static SurvivalSession Session => SurvivalSession.Current;
        private static Vector3 Here => Session.Player.transform.position;

        // ---- Fingers ----------------------------------------------------------------------------

        public void Wait(float seconds) { for (float t = 0f; t < seconds; t += Step) Advance(); }

        /// <summary>False for whoever chooses in the page of the story.</summary>
        public bool TakesEndless = true;

        /// <summary>False for the sessions that want to answer the choice of boons by themselves.</summary>
        public bool ChoosesBoons = true;
        private bool choosing;

        /// <summary>One moment. With the lantern full everything is stopped until something is chosen, so it is chosen here.</summary>
        private void Advance()
        {
            World.Tick(Step);
            if (!ChoosesBoons || choosing || BoonPanel.Current is null) return;
            choosing = true;
            ChooseBoon();
            choosing = false;
        }

        /// <summary>Taps one of the cards, as a person would: after reading them.</summary>
        /// <param name="wanted">Learned if it is on the table. Otherwise, any of them.</param>
        public BoonId ChooseBoon(BoonId? wanted = null)
        {
            BoonPanel panel = BoonPanel.Current;
            Fingers.Lift(Left);
            Fingers.Lift(Right);
            for (float t = 0f; t < 0.9f; t += Step) World.Tick(Step);
            IReadOnlyList<BoonId> offer = Session.Boons.Offer;
            BoonId id = wanted.HasValue && offer.Contains(wanted.Value) ? wanted.Value : offer.FirstOrDefault(b => BoonCatalog.Get(b).Rarity == BoonRarity.Combined);
            if (!offer.Contains(id)) id = offer[random.Next(offer.Count)];
            if (Counters.GetValueOrDefault("dones") < 3) shoot("dones_" + (Counters.GetValueOrDefault("dones") + 1));
            string name = "Mejora " + BoonCatalog.Get(id).Name;
            string hit = Fingers.Press(Right, Find(name).OnScreen.center);
            if (hit != name) throw new InvalidOperationException("Al tocar " + name + " el dedo cae en " + (hit ?? "el mundo"));
            World.Tick(Step);
            Fingers.Lift(Right);
            for (float t = 0f; t < 3f && ReferenceEquals(BoonPanel.Current, panel); t += Step) World.Tick(Step);
            if (ReferenceEquals(BoonPanel.Current, panel)) throw new InvalidOperationException("Elegir " + name + " no cierra la pantalla");
            Count("dones");
            log("mejora: " + BoonCatalog.Get(id).Name + " " + Session.Boons.LevelOf(id));
            return id;
        }

        private static RectTransform Find(string name) => UnityEngine.Object.FindObjectsByType<Graphic>().Where(g => g.name == name && g.raycastTarget).Select(g => g.rectTransform).LastOrDefault();
        public static bool Shows(string name) => Find(name) is object;
        public static bool Reads(string text) => UnityEngine.Object.FindObjectsByType<Text>().Any(t => Plain(t) == text);
        /// <summary>What a text says, with the spaces that never break turned into plain ones.</summary>
        public static string Plain(Text text) => text.text?.Replace('\u00A0', ' ');

        /// <summary>Taps a control by name, and fails if the finger would land on something else.</summary>
        public void Tap(string name)
        {
            RectTransform target = Find(name);
            if (target is null) throw new InvalidOperationException("No está en pantalla: " + name + (Session ? $" (vida {Session.Player.CurrentHealth:0}, construyendo {Session.Shelter.IsBuilding}, pausa {Time.timeScale <= 0f})" : ""));
            Vector2 at = target.OnScreen.center;
            string hit = Fingers.Press(Right, at);
            Wait(0.08f);
            Fingers.Lift(Right);
            Wait(0.1f);
            if (hit != name) throw new InvalidOperationException("Al tocar " + name + " el dedo cae en " + (hit ?? "el mundo"));
            // Zombie Survival asks what to play. Every session but that of the story wants the run without an end.
            if (TakesEndless && StoryPage.IsOpen) { Wait(0.7f); Tap("Sin fin"); }
            Counters["toques"] = Counters.GetValueOrDefault("toques") + 1;
        }
        /// <summary>Drags a finger sideways from a control, as when moving a list.</summary>
        public void Swipe(string name, float pixels)
        {
            Vector2 at = Find(name).OnScreen.center;
            Fingers.Press(Right, at);
            for (int i = 1; i <= 12; i++) { Fingers.Move(Right, at + new Vector2(pixels * i / 12f, 0f)); Advance(); }
            Fingers.Lift(Right);
            Wait(0.1f);
        }
        /// <summary>Moves a page up or down.</summary>
        public void Slide(string name, float pixels)
        {
            Vector2 at = Find(name).OnScreen.center;
            Fingers.Press(Right, at);
            for (int i = 1; i <= 12; i++) { Fingers.Move(Right, at + new Vector2(0f, pixels * i / 12f)); Advance(); }
            Fingers.Lift(Right);
            Wait(0.1f);
        }
        public static void TapWorld(Vector2 at) { Fingers.Press(Right, at); World.Tick(Step); Fingers.Lift(Right); World.Tick(Step); }

        private void Steer(Vector3 direction, float strength = 1f)
        {
            RectTransform pad = Find("Joystick");
            if (pad is null) return;
            Vector2 center = pad.OnScreen.center;
            Vector3 local = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) * direction;
            Vector2 at = center + new Vector2(local.x, local.z).normalized * pad.OnScreen.width * 0.42f * strength;
            if (!Fingers.IsDown(Left)) Fingers.Press(Left, center);
            Fingers.Move(Left, at);
        }
        private static void Halt() => Fingers.Lift(Left);
        /// <summary>The same, for the sessions that move the thumbs by themselves.</summary>
        public void Push(Vector3 direction, float strength) => Steer(direction, strength);
        public void StopPushing() => Halt();
        public void HoldDown(string name) => Hold(name);
        public void LetGo() => Release();
        private void Hold(string name)
        {
            if (Fingers.IsDown(Right)) return;
            RectTransform target = Find(name);
            if (target is object) Fingers.Press(Right, target.OnScreen.center);
        }
        private static void Release() => Fingers.Lift(Right);

        // ---- Moving -----------------------------------------------------------------------------

        private Vector3 Clear(Vector3 wanted, float reach = 1.5f)
        {
            if (Time.time > sideUntil) { sideUntil = Time.time + 2.5f; side = -side; }
            foreach (float angle in new[] { 0f, 30f, 60f, 95f, 130f })
                foreach (float s in new[] { side, -side })
                {
                    Vector3 way = Quaternion.Euler(0f, angle * s, 0f) * wanted;
                    RaycastHit[] hits = new RaycastHit[8];
                    int n = Physics.SphereCastNonAlloc(Here + Vector3.up * -0.2f, 0.42f, way, hits, angle == 0f ? reach : 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    bool free = true;
                    for (int i = 0; i < n; i++) if (!(hits[i].collider is CharacterController) && hits[i].collider.GetComponent<PrototypeZombieEnemy>() is null && hits[i].normal.y < 0.7f) free = false;
                    if (free) return way;
                }
            return -wanted;
        }

        /// <summary>One moment of walking. True once within range.</summary>
        private bool Approach(Vector3 target, float range)
        {
            Vector3 gap = target - Here;
            gap.y = 0f;
            if (gap.magnitude <= range) { Halt(); return true; }
            Steer(Clear(gap.normalized, Math.Clamp(gap.magnitude - range, 0.05f, 1.5f)));
            return false;
        }
        public bool WalkTo(Vector3 target, float range, float limit)
        {
            Vector3 mark = Here;
            float markTime = Time.time, closest = float.MaxValue, closerSince = Time.time, aroundUntil = 0f, aroundSide = 1f;
            Vector3 around = Vector3.zero;
            for (float t = 0f; t < limit; t += Step)
            {
                if (Time.time < aroundUntil) Steer(Clear(around));
                else if (Approach(target, range)) return true;
                Advance();
                // Pacing in front of a wall: walk along it for a while, each time to the other side.
                if (Time.time - closerSince > 3f && Time.time > aroundUntil)
                {
                    aroundSide = -aroundSide;
                    around = Quaternion.Euler(0f, 90f * aroundSide, 0f) * new Vector3(target.x - Here.x, 0f, target.z - Here.z).normalized;
                    aroundUntil = closerSince = Time.time + 0.9f;
                    closest = float.MaxValue;
                }
                float left = new Vector2(target.x - Here.x, target.z - Here.z).magnitude;
                if (left < closest - 0.3f) { closest = left; closerSince = Time.time; }
                if ((Here - mark).magnitude > 0.7f) { mark = Here; markTime = Time.time; }
                LongestStill = Math.Max(LongestStill, Time.time - markTime);
                if (Session.Horde.HordeActive || !Session.Player.IsAlive) break;
                Defend();
            }
            Halt();
            return false;
        }

        // ---- Gathering ----------------------------------------------------------------------------

        private static ItemId? Gives(SurvivalInteractable i) => i is ResourceNode node ? node.Resource : i is PrototypeResourcePickup p ? p.Item : (ItemId?)null;

        public void Gather(ItemId item, int target)
        {
            float limit = Time.time + 75f;
            while (Session.Backpack.GetAmount(item) < target && Time.time < limit && !Session.Horde.HordeActive && Session.Player.IsAlive)
            {
                if (Session.Horde.Cycle.TimeToNextHorde < 12f) break;
                goal = SurvivalInteractable.All.Where(i => i.IsAvailable(Session) && Gives(i) == item && !(avoided.TryGetValue(i, out float until) && until > Time.time))
                    .OrderBy(i => (i.InteractionPoint - Here).sqrMagnitude).FirstOrDefault();
                if (goal is null) { log("no queda " + item + " a la vista"); break; }
                int before = Session.Backpack.GetAmount(item);
                if (!WalkTo(goal.InteractionPoint, goal.InteractionRange - 0.5f, 25f)) { if (!Session.Horde.HordeActive) { avoided[goal] = Time.time + 60f; Count("destinos inalcanzables"); log($"no llego a {goal.name} en {goal.InteractionPoint} desde {Here}"); } continue; }
                Wait(0.1f);
                goalSince = Time.time;
                while (goal && goal.IsAvailable(Session) && Time.time - goalSince < 9f && !Session.Horde.HordeActive && Session.Player.IsAlive)
                {
                    if (!Shows("Interact")) { Advance(); Release(); if (Time.time - goalSince > 1.5f) break; continue; }
                    Hold("Interact");
                    Advance();
                    Defend();
                }
                Release();
                Wait(0.1f);
                if (Session.Backpack.GetAmount(item) == before) { avoided[goal] = Time.time + 60f; Count("recolecciones fallidas"); log($"sin {item} tras trabajar {goal.name} en {goal.InteractionPoint}, objetivo {(Session.Interactor.Target ? Session.Interactor.Target.name : "ninguno")}"); }
            }
        }

        private void Count(string key) => Counters[key] = Counters.GetValueOrDefault(key) + 1;

        // ---- Crafting and building ------------------------------------------------------------------

        public bool Craft(ItemId product, bool atBench = false)
        {
            if (atBench)
            {
                PrototypeCraftingStation bench = UnityEngine.Object.FindAnyObjectByType<PrototypeCraftingStation>();
                if (!WalkTo(bench.transform.position, 2.1f, 40f)) return false;
            }
            Tap("Backpack");
            Button button = UnityEngine.Object.FindObjectsByType<Image>().First(i => i.name == "Recipe " + product).GetComponentInChildren<Button>();
            if (ItemCatalog.IsWeapon(product) && Session.Backpack.GetAmount(product) > 0 && !Session.Backpack.HasUsableWeapon(product) && Shows("Reparar"))
            {
                Tap("Reparar");
                shoot("mochila_reparar");
                if (Session.Backpack.HasUsableWeapon(product))
                {
                    Count("reparaciones");
                    Tap("Close");
                    return true;
                }
            }
            bool ready = button.IsInteractable();
            int before = Session.Backpack.GetAmount(product);
            if (ready)
            {
                Fingers.Press(Right, ((RectTransform)button.transform).OnScreen.center);
                Wait(0.08f);
                Fingers.Lift(Right);
                Wait(0.1f);
            }
            shoot("mochila_" + product);
            Tap("Close");
            if (ready && Session.Backpack.GetAmount(product) <= before) throw new InvalidOperationException("Fabricar " + product + " no dio nada; mochila: " + string.Join(", ", Enumerable.Range(0, SurvivalInventory.SlotCount).Select(i => Session.Backpack.GetSlot(i)).Select(k => k.IsEmpty ? "-" : k.Item + " " + k.Amount + (ItemCatalog.IsWeapon(k.Item) ? " (" + k.Durability + ")" : ""))));
            log((ready ? "fabricado " : "no se pudo fabricar ") + product);
            return ready;
        }

        /// <summary>Places a piece with the ghost, walking to each slot as a person would.</summary>
        public bool Place(string piece, Vector3 stand, Vector3 facing)
        {
            if (!WalkTo(stand, 0.4f, 40f)) return false;
            Steer(facing, 0.4f);
            Wait(0.2f);
            Halt();
            Wait(0.1f);
            if (!Session.Shelter.IsBuilding) Tap("Build");
            Tap(piece);
            Wait(0.1f);
            BuildState state = Session.Shelter.State;
            int before = Session.Shelter.PieceCount;
            if (Counters.GetValueOrDefault("vista " + piece) == 0) { Counters["vista " + piece] = 1; shoot("construir_" + piece.Replace(' ', '_').ToLowerInvariant() + (state == BuildState.Ready ? "" : "_bloqueado")); }
            Tap("Place");
            bool placed = Session.Shelter.PieceCount > before;
            log((placed ? "colocado " : "sin colocar (" + state + ") ") + piece);
            return placed;
        }
        /// <summary>Opens the door with the button and walks out through it.</summary>
        public bool LeaveThrough(Vector3 door, Vector3 outward)
        {
            if (!WalkTo(door - outward * 0.9f, 0.3f, 10f)) return false;
            Tap("Interact");
            Wait(0.8f);
            shoot("puerta_abierta");
            for (float t = 0f; t < 3f && Vector3.Dot(Here - door, outward) < 1.2f; t += Step) { Steer(outward); Advance(); }
            Halt();
            return Vector3.Dot(Here - door, outward) >= 1f;
        }
        public void StopBuilding() { if (Session.Shelter.IsBuilding) Tap("Leave"); }

        // ---- Fighting -----------------------------------------------------------------------------

        private PrototypeZombieEnemy Nearest() => Session.Horde.ActiveZombies.OrderBy(z => (z.transform.position - Here).sqrMagnitude * (z.IsLying ? 9f : 1f)).FirstOrDefault();

        /// <summary>Whoever is about to slam or to burst close enough to matter. One that lies burst-ready counts too.</summary>
        private static PrototypeZombieEnemy Threat() => UnityEngine.Object.FindObjectsByType<PrototypeZombieEnemy>().FirstOrDefault(z =>
            z.IsSlamming && (z.transform.position - Here).magnitude < 4.6f || z.Swelling > 0f && (z.transform.position - Here).magnitude < Burst.Radius + 1f);

        /// <summary>Between hordes: somebody by the houses was not dead.</summary>
        private bool Ambushed(out PrototypeZombieEnemy zombie)
        {
            zombie = Session.Horde.HordeActive ? null : Session.Horde.ActiveZombies.Where(z => !z.IsLying && !z.IsDefeated && (z.transform.position - Here).magnitude < (z.IsCalm ? 3f : 9f)).OrderBy(z => (z.transform.position - Here).sqrMagnitude).FirstOrDefault();
            return zombie is object;
        }
        private void Defend()
        {
            if (!Ambushed(out _)) return;
            Release();
            Count("emboscadas");
            for (float t = 0f; t < 25f && Session.Player.IsAlive && Ambushed(out PrototypeZombieEnemy zombie); t += Step) Duel(zombie);
            Release();
            Halt();
        }

        /// <summary>Somebody who is still learning: goes straight at them, strikes late, never rolls, and walks out of a circle two times out of three.</summary>
        public bool IsNew;
        private float nextTry;
        private PrototypeZombieEnemy warned;
        private bool noticed;

        /// <summary>One moment against one of them: keep out of reach, and strike when ready.</summary>
        private void Duel(PrototypeZombieEnemy zombie)
        {
            Vector3 gap = zombie.transform.position - Here;
            gap.y = 0f;
            float distance = gap.magnitude - zombie.BodyRadius - 0.38f, reach = Session.Combat.Stats.Reach;
            if (IsNew)
            {
                PrototypeZombieEnemy circle = Threat();
                if (circle != warned) { warned = circle; noticed = random.NextDouble() < 0.67; }
                if (circle is object && noticed)
                {
                    Release();
                    Vector3 back = Here - circle.transform.position;
                    back.y = 0f;
                    Steer(Clear(back.normalized));
                    Advance();
                    return;
                }
                if (distance > reach * 0.85f) { Release(); Steer(Clear(gap.normalized)); }
                else if (Session.Combat.Readiness > 0.85f && Time.time > nextTry) { Steer(gap); Hold("Attack"); nextTry = Time.time + 0.35f + (float)random.NextDouble() * 0.5f; }
                else { Release(); Halt(); }
                Advance();
                return;
            }
            if (Session.Skills.Fury.IsFull && Session.Horde.ActiveZombies.Count > 1 && Shows("Fury")) { Release(); Tap("Fury"); Count("furias"); return; }
            // Nobody sees all of them coming.
            if (Session.Horde.IsBlowNear(0.3f) && Session.Movement.CanDodge && random.NextDouble() < 0.12)
            {
                Release();
                Steer(Clear(Quaternion.Euler(0f, 90f, 0f) * gap.normalized));
                Tap("Dodge");
                Count("esquivas a tiempo");
                return;
            }
            PrototypeZombieEnemy threat = Threat();
            if (threat is object)
            {
                // Out of the circle, with a roll when there is strength for it.
                Release();
                Vector3 away = Here - threat.transform.position;
                away.y = 0f;
                Steer(Clear(away.normalized));
                Advance();
                if (Session.Player.IsAlive && Session.Movement.CanDodge) { Tap("Dodge"); Count("esquivas"); }
                return;
            }
            if (Session.Movement.IsGrabbed && Session.Movement.CanDodge) { Release(); Steer(Clear(-gap.normalized)); Tap("Dodge"); Count("tobillos sueltos"); return; }
            // Surrounded, and with strength for it: up, and down on all of them.
            if (Session.Movement.CanJump && Session.Movement.CurrentStamina > Leaps.JumpCost + Leaps.DropCost + 6f && Session.Horde.ActiveZombies.Count(z => (z.transform.position - Here).magnitude < 2.4f) >= 3)
            {
                Release();
                Tap("Jump");
                if (Session.Player.IsAlive && Session.Movement.CanDrop) { Tap("Attack"); Count("golpes en caída"); }
                return;
            }
            if (distance > reach * 0.85f) { Release(); Steer(Clear(gap.normalized)); }
            else if (Session.Combat.Readiness > 0.85f) { Steer(gap); Hold("Attack"); }
            else { Release(); Steer(Clear(-gap.normalized)); }
            Advance();
        }

        /// <summary>Fights until the horde ends, the survivor falls or time runs out.</summary>
        public void Fight(float limit, bool careless = false)
        {
            bool photographed = false;
            float started = Time.time, nextMeal = 0f;
            while (Session.Horde.HordeActive && Session.Player.IsAlive && Time.time - started < limit)
            {
                // The time does not run while somebody speaks: whoever fights would wait for ever.
                if (Shows("Talk")) throw new InvalidOperationException("Alguien habla en plena horda");
                PrototypeZombieEnemy zombie = Nearest();
                if (zombie is null) { Release(); Halt(); Advance(); continue; }
                Vector3 gap = zombie.transform.position - Here;
                gap.y = 0f;
                float distance = gap.magnitude - zombie.BodyRadius - 0.38f;
                if (!careless && Session.Player.CurrentHealth < 55f && Session.Backpack.GetAmount(ItemId.Food) > 0 && Time.time > nextMeal && (distance > 2f || IsNew)) { Release(); Eat(); nextMeal = Time.time + 1f; }
                if (careless) { Halt(); Advance(); continue; }
                Duel(zombie);
                if (!photographed && distance < 1.6f && Session.Horde.ActiveZombies.Count > 1) { photographed = true; shoot("horda_" + Session.Horde.Round); }
            }
            Release();
            Halt();
            if (Session.Horde.HordeActive && Session.Player.IsAlive)
                foreach (PrototypeZombieEnemy z in Session.Horde.ActiveZombies)
                    log($"queda {z.Kind} en {z.transform.position}, activo {z.isActiveAndEnabled}; yo en {Here} mirando {Session.Player.transform.forward}, alcance {Session.Combat.Stats.Reach}");
        }
        private void Eat()
        {
            foreach (Image slot in UnityEngine.Object.FindObjectsByType<Image>().Where(i => i.name == "Slot"))
                if (slot.GetComponentsInChildren<Image>().Any(i => i.name == "Picture" && i.enabled && i.sprite is object && i.sprite.name == "Item_Food"))
                {
                    Fingers.Press(Right, slot.rectTransform.OnScreen.center);
                    Advance();
                    Fingers.Lift(Right);
                    Advance();
                    Count("comidas");
                    return;
                }
        }
        /// <summary>Heals beside the campfire while there is time.</summary>
        public void Rest(float until)
        {
            if (!WalkTo(new Vector3(ForestPlan.FireX - 1.8f, 0f, ForestPlan.FireZ - 1f), 0.8f, 40f)) return;
            while (Session.Player.CurrentHealth < until && !Session.Horde.HordeActive && Session.Horde.Cycle.TimeToNextHorde > 12f) Wait(0.5f);
            Count("descansos");
        }
        /// <summary>Turns the look with the finger, as many times as it takes, in degrees to the right and down.</summary>
        public void Turn(float right, float down)
        {
            const float DegreesOfHeight = 170f;
            int times = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(right), Math.Abs(down)) / 45f));
            Vector2 at = new Vector2(Screen.width * 0.6f, Screen.height * 0.5f), way = new Vector2(right, -down) * (Screen.height / DegreesOfHeight / times / BerneoxPreferences.CameraSensitivity);
            for (int n = 0; n < times; n++)
            {
                Fingers.Press(Look, at);
                Advance();
                for (int i = 1; i <= 6; i++) { Fingers.Move(Look, at + way * (i / 6f)); Advance(); }
                Fingers.Lift(Look);
                Advance();
            }
            Wait(0.3f);
        }
        public void DragCamera(float pixels)
        {
            Vector2 at = new Vector2(Screen.width * 0.55f, Screen.height * 0.55f);
            Fingers.Press(Look, at);
            for (int i = 1; i <= 12; i++) { Fingers.Move(Look, at + new Vector2(pixels * i / 12f, 0f)); Advance(); }
            Fingers.Lift(Look);
            Advance();
        }
    }
}
