using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Berneox.Survival;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Zombie Survival in the film: the beginning of the story, what can be done in the countryside, and the hordes.</summary>
public sealed partial class BerneoxFilmScript
{
    private static SurvivalSession Now => SurvivalSession.Current;
    private static Vector3 Here => Now.Player.transform.position;
    private static Vector3 Camp => SurvivalWorld.YardCenter + new Vector3(-2f, 0f, -3f);

    // ---- The thumbs -------------------------------------------------------------------------

    private void Steer(Vector3 way, float strength = 1f)
    {
        RectTransform pad = Find("Joystick");
        way.y = 0f;
        if (pad == null || way.sqrMagnitude < 0.0001f) return;
        Vector2 center = stage.Middle(pad);
        Vector3 local = Quaternion.Euler(0f, -Camera.main.transform.eulerAngles.y, 0f) * way.normalized;
        if (!stage.IsDown(Left)) stage.Press(Left, center);
        stage.Move(Left, center + new Vector2(local.x, local.z).normalized * (stage.Size.y * 0.13f * strength));
    }
    private void Halt() { if (stage.IsDown(Left)) stage.Lift(Left); }
    private void Hold(string name)
    {
        if (stage.IsDown(Right)) return;
        RectTransform target = Find(name);
        if (target != null) stage.Press(Right, stage.Middle(target));
    }
    private void Release() { if (stage.IsDown(Right)) stage.Lift(Right); }

    /// <summary>The nearest way to that one that has nothing in front.</summary>
    private static Vector3 Clear(Vector3 wanted, float reach = 1.4f)
    {
        RaycastHit[] hits = new RaycastHit[8];
        foreach (float angle in new[] { 0f, 30f, -30f, 60f, -60f, 95f, -95f, 130f, -130f })
        {
            Vector3 way = Quaternion.Euler(0f, angle, 0f) * wanted;
            int count = Physics.SphereCastNonAlloc(Here + Vector3.down * 0.2f, 0.42f, way, hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool free = true;
            for (int i = 0; i < count; i++)
                if (!(hits[i].collider is CharacterController) && hits[i].collider.GetComponent<PrototypeZombieEnemy>() == null && hits[i].normal.y < 0.7f) free = false;
            if (free) return way;
        }
        return -wanted;
    }

    private IEnumerator Walk(Vector3 way, float seconds, float strength = 1f)
    {
        for (float t = 0f; t < seconds; t += Frame) { Steer(way, strength); yield return null; }
        Halt();
    }

    /// <summary>To a place, corner by corner, by a way that exists.</summary>
    private IEnumerator Go(Vector3 target, float range, float most, Func<bool> until = null)
    {
        List<Vector3> way = Route(Here, target);
        if (way == null) { stage.Note("no hay camino a " + target); yield break; }
        int corner = 0;
        Vector3 before = Here;
        float looked = 0f;
        for (float t = 0f; t < most && corner < way.Count && (until == null || !until()); t += Frame)
        {
            Vector3 gap = way[corner] - Here;
            gap.y = 0f;
            if (gap.magnitude <= (corner == way.Count - 1 ? range : 0.6f)) { corner++; continue; }
            if (Shows("Talk")) break;
            Steer(gap);
            yield return null;
            if (t - looked < 0.5f) continue;
            looked = t;
            if ((Here - before).magnitude > 0.6f) { before = Here; continue; }
            // Something is in the way: round it, and look for the way again from there.
            yield return Walk(Clear(gap.normalized), 0.4f);
            t += 0.4f;
            before = Here;
            way = Route(Here, target) ?? way;
            corner = 0;
        }
        Halt();
    }

    /// <summary>The last steps, until the button offers that thing.</summary>
    private IEnumerator Reach(SurvivalInteractable thing, float most)
    {
        for (float t = 0f; t < most && Now.Interactor.Target != thing; t += Frame)
        {
            Vector3 gap = thing.InteractionPoint - Here;
            gap.y = 0f;
            Steer(gap, 0.7f);
            yield return null;
        }
        Halt();
        if (Now.Interactor.Target != thing) stage.Note("no se llega a " + thing.name + ": está a " + (thing.InteractionPoint - Here).magnitude.ToString("0.0") + " m");
    }

    private static List<Vector3> Route(Vector3 from, Vector3 to)
    {
        const float Cell = 0.5f;
        WayMap map = SurvivalWorld.Current.Ways;
        int half = (int)(Zone.Current.Border / Cell), side = half * 2 + 1;
        int Of(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt(p.x / Cell) + half, 0, side - 1) + Mathf.Clamp(Mathf.RoundToInt(p.z / Cell) + half, 0, side - 1) * side;
        Vector3 Place(int cell) => new Vector3((cell % side - half) * Cell, 0f, (cell / side - half) * Cell);
        int start = Of(from), end = -1;
        int[] came = Enumerable.Repeat(-1, side * side).ToArray();
        came[start] = start;
        Queue<int> next = new Queue<int>();
        next.Enqueue(start);
        float best = 2.6f;
        while (next.Count > 0)
        {
            int cell = next.Dequeue();
            Vector3 here = Place(cell);
            float left = new Vector2(here.x - to.x, here.z - to.z).magnitude;
            if (left < best) { best = left; end = cell; if (left < 0.4f) break; }
            foreach (int step in new[] { 1, -1, side, -side })
            {
                int other = cell + step;
                if (other < 0 || other >= came.Length || came[other] >= 0 || Math.Abs(other % side - cell % side) > 1) continue;
                Vector3 there = Place(other);
                if (!map.IsFree(there.x, there.z)) continue;
                came[other] = cell;
                next.Enqueue(other);
            }
        }
        if (end < 0) return null;
        List<Vector3> cells = new List<Vector3>(), way = new List<Vector3>();
        for (int cell = end; cell != start; cell = came[cell]) cells.Add(Place(cell));
        cells.Reverse();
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

    // ---- Fighting ---------------------------------------------------------------------------

    private static PrototypeZombieEnemy Nearest() =>
        Now.Horde.ActiveZombies.Where(z => !z.IsDefeated).OrderBy(z => (z.transform.position - Here).sqrMagnitude * (z.IsLying ? 9f : 1f)).FirstOrDefault();

    /// <summary>As somebody who knows how to play. It is a film: whoever fights does not fall.</summary>
    private IEnumerator Fight(float seconds, Func<bool> until = null)
    {
        float dodged = -9f, leapt = -9f;
        for (float t = 0f; t < seconds && Now.Player.IsAlive && (until == null || !until()); t += Frame)
        {
            if (BoonPanel.Current != null) { Halt(); Release(); yield return Choose(); continue; }
            if (Now.Player.CurrentHealth < 45f) Now.Player.Heal(30f);
            PrototypeZombieEnemy zombie = Nearest();
            if (zombie == null) { Release(); Halt(); yield return null; continue; }
            Vector3 gap = zombie.transform.position - Here;
            gap.y = 0f;
            float distance = gap.magnitude - zombie.BodyRadius - 0.38f, reach = Now.Combat.Stats.Reach;
            if (PrototypeFollowCamera.IsFirstPerson) Face(gap, 9f);
            if (Now.Horde.IsBlowNear(0.3f) && Now.Movement.CanDodge && t - dodged > 1.6f)
            {
                dodged = t;
                Release();
                Steer(Clear(Quaternion.Euler(0f, 90f, 0f) * gap.normalized));
                yield return Tap("Dodge");
                t += 0.24f;
            }
            else if (Now.Movement.CanJump && Now.Movement.CurrentStamina > 60f && t - leapt > 5f && Now.Horde.ActiveZombies.Count(z => (z.transform.position - Here).magnitude < 2.4f) >= 3)
            {
                leapt = t;
                Release();
                yield return Tap("Jump");
                if (Now.Movement.CanDrop) yield return Tap("Attack");
                t += 0.48f;
            }
            else if (distance > reach * 0.85f) { Release(); Steer(Clear(gap.normalized)); }
            else if (Now.Combat.Readiness > 0.85f) { Steer(gap); Hold("Attack"); }
            else { Release(); Steer(Clear(-gap.normalized), 0.6f); }
            yield return null;
        }
        Release();
        Halt();
    }

    /// <summary>Takes the first improvement of every hand that there is to take.</summary>
    private IEnumerator Choose()
    {
        for (int i = 0; i < 20 && (BoonPanel.Current != null || Now.Boons.Owed > 0); i++)
        {
            yield return Until(() => BoonPanel.Current != null || Now.Boons.Owed == 0, 6f, "las mejoras");
            yield return Wait(0.7f);
            if (BoonPanel.Current != null) yield return Tap("Mejora " + BoonCatalog.Get(Now.Boons.Offer[0]).Name);
            yield return Until(() => BoonPanel.Current == null, 4f, "la mejora elegida");
            yield return Wait(0.2f);
        }
    }

    /// <summary>With no experience, no choice comes in the middle of what is being shown.</summary>
    private static void Dim() => typeof(BoonSet).GetProperty(nameof(BoonSet.Experience)).GetSetMethod(true).Invoke(Now.Boons, new object[] { 0 });

    // ---- What a film may do -----------------------------------------------------------------

    private static PrototypeFollowCamera View => Camera.main.GetComponent<PrototypeFollowCamera>();

    private static IEnumerator Stand(Vector3 at, Vector3 look, float wait = 0.8f)
    {
        look.y = 0f;
        Now.Movement.Teleport(ForestGround.At(at.x, at.z) + Vector3.up * 1.05f);
        Now.Player.transform.rotation = Quaternion.LookRotation(look);
        View.SetTarget(Now.Player.transform);
        Now.Player.Heal(200f);
        yield return Wait(wait);
    }

    private static void Face(Vector3 way, float degrees)
    {
        Transform me = Now.Player.transform;
        way.y = 0f;
        float turn = Mathf.DeltaAngle(me.eulerAngles.y, Quaternion.LookRotation(way).eulerAngles.y);
        me.rotation = Quaternion.Euler(0f, me.eulerAngles.y + Mathf.Clamp(turn, -degrees, degrees), 0f);
        View.SetTarget(me);
    }

    private static void GoToHour(float hours) => typeof(SurvivalSession).GetProperty(nameof(SurvivalSession.ElapsedSeconds)).GetSetMethod(true)
        .Invoke(Now, new object[] { (hours - ForestDay.FirstHour) * ForestDay.SecondsPerHour });
    private static void HoldHorde(float seconds) => typeof(HordeCycle).GetProperty(nameof(HordeCycle.TimeToNextHorde)).GetSetMethod(true).Invoke(Now.Horde.Cycle, new object[] { seconds });

    private static void Empty()
    {
        Dim();
        List<PrototypeZombieEnemy> active = (List<PrototypeZombieEnemy>)Now.Horde.ActiveZombies;
        foreach (PrototypeZombieEnemy each in active.ToArray()) { active.Remove(each); each.gameObject.SetActive(false); }
    }

    private static void Put(ZombieKind kind, Vector3 at, float strength = 1f)
    {
        PrototypeZombieEnemy zombie = Object.Instantiate(Field<GameObject>(Now.Horde, "zombieTemplate")).GetComponent<PrototypeZombieEnemy>();
        zombie.gameObject.SetActive(true);
        zombie.Activate(Now.Horde, Now.Player, kind, new RoundStrength(strength), ForestGround.Floor(at, PrototypeZombieEnemy.SizeOf(kind)), false);
        zombie.transform.rotation = Quaternion.LookRotation(new Vector3(Here.x - at.x, 0f, Here.z - at.z));
        ((List<PrototypeZombieEnemy>)Now.Horde.ActiveZombies).Add(zombie);
    }

    private static void Give(ItemId item, int amount) { if (Now.Backpack.GetAmount(item) < amount) Now.Backpack.TryAdd(item, amount - Now.Backpack.GetAmount(item)); }

    /// <summary>From the home, by the page that asks what to play.</summary>
    private IEnumerator EnterForest(string way, string title, string line)
    {
        yield return Tap("Zombie Survival"); yield return Wait(1.4f);
        if (title != null) { stage.Roll(title, line); yield return Wait(1.4f); }
        yield return Tap("Jugar"); yield return Wait(title == null ? 0.9f : 2.4f);
        yield return Tap(Shows(way) ? way : "Continuar capítulo 1");
        yield return Until(() => Scene == "ZombiePrototype", 25f, "el bosque");
        stage.Cut();
        stage.Turn(true);
        yield return Until(() => Now != null && !SceneCurtain.IsBusy, 25f, "el telón");
    }

    // ---- The story --------------------------------------------------------------------------

    private IEnumerator Story()
    {
        yield return EnterForest("Empezar la historia", "Zombie Survival", "Una historia de seis capítulos, o jugar sin fin");
        stage.Roll("La historia", "Empieza en una ciudad a oscuras, y hay que cruzarla");
        yield return Listen(8f, 3);
        yield return Wait(0.8f);
        // The house: something to defend oneself with, and the radio.
        for (int goal = 0; goal < 2; goal++)
        {
            int before = Now.Story.Run.GoalIndex;
            yield return Go(Now.Story.Pins.OrderBy(p => (p - Here).sqrMagnitude).First(), 1.2f, 12f);
            yield return Until(() => Shows("Interact"), 3f, "qué usar");
            Hold("Interact"); yield return Wait(0.9f); Release(); yield return Wait(0.5f);
            yield return Listen(2f, goal == 0 ? 1 : 2);
            yield return Until(() => Now.Story.Run.GoalIndex > before, 4f, "el objetivo siguiente");
        }
        stage.Roll("La historia", "Los objetivos salen en la pantalla y en el mapa");
        yield return Tap("Window"); yield return Wait(2.2f); yield return Tap("Seguir jugando"); yield return Wait(0.4f);
        Vector3 market = Now.Story.Pins.OrderBy(p => (p - Here).sqrMagnitude).First();
        yield return Go(market, 1.4f, 9f, () => Nearest() != null && (Nearest().transform.position - Here).magnitude < 6f);
        for (int i = 0; i < 3; i++) Put(ZombieKind.Walker, Here + Quaternion.Euler(0f, -24f + 24f * i, 0f) * Now.Player.transform.forward * (5.4f + i));
        yield return Fight(7f);
        stage.Cut();
        Empty();
        yield return Go(market, 1.2f, 60f, () => (market - Here).magnitude < 9f);
        stage.Roll("La historia", "Se entra en los edificios y se usa lo que hay dentro");
        yield return Fight(4f, () => Nearest() == null || (Nearest().transform.position - Here).magnitude > 7f);
        yield return Go(market, 1.2f, 9f);
        SurvivalInteractable food = SurvivalInteractable.All.Where(i => i.IsAvailable(Now)).OrderBy(i => (i.InteractionPoint - market).sqrMagnitude).First();
        yield return Reach(food, 3f);
        Hold("Interact"); yield return Wait(0.9f); Release();
        yield return Listen(1.6f, 1);
        yield return Wait(0.6f);
    }

    /// <summary>Reads what they say, and goes on.</summary>
    /// <param name="slowly">So many lines are given time to be read in the film.</param>
    private IEnumerator Listen(float most, int slowly)
    {
        yield return Until(() => Shows("Talk"), most, "que alguien hable");
        for (int line = 0; line < 16 && Shows("Talk"); line++)
        {
            yield return Wait(line < slowly ? 2.3f : 0.3f);
            if (Shows("Talk")) yield return Tap("Talk");
            yield return Wait(0.15f);
        }
    }

    // ---- The countryside --------------------------------------------------------------------

    /// <summary>The nearest one that can be walked to in a straight line, from the side of the camp.</summary>
    private static ResourceNode Find(ItemId item) => SurvivalInteractable.All.OfType<ResourceNode>().Where(n => n.Resource == item && n.isActiveAndEnabled && n.IsAvailable(Now))
        .OrderBy(n => (n.InteractionPoint - Camp).sqrMagnitude).First(n => IsClear(Beside(n, 3f), Beside(n, n.InteractionRange - 0.5f)));

    private static Vector3 Beside(ResourceNode node, float away)
    {
        Vector3 from = SurvivalWorld.YardCenter - node.InteractionPoint;
        from.y = 0f;
        return node.InteractionPoint + from.normalized * away;
    }

    private static bool IsClear(Vector3 from, Vector3 to)
    {
        WayMap ways = SurvivalWorld.Current.Ways;
        return ways.IsFree(from.x, from.z) && ways.IsOpen(from.x, from.z, to.x, to.z);
    }

    private IEnumerator Work(ItemId item, float seconds)
    {
        ResourceNode node = Find(item);
        yield return Stand(Beside(node, 3f), node.InteractionPoint - Beside(node, 3f), 1f);
        stage.Roll("El campo", item == ItemId.Wood ? "Se tala con el hacha y se pica con el pico, sin cambiar de arma" : "Con lo que se junta se fabrica y se construye");
        yield return Reach(node, 3f);
        Hold("Interact"); yield return Wait(seconds); Release(); yield return Wait(0.3f);
        stage.Cut();
    }

    private IEnumerator Country()
    {
        yield return EnterForest("Sin fin", null, null);
        Now.Horde.enabled = false;
        Empty();
        foreach (ItemId weapon in new[] { ItemId.Axe, ItemId.Bat }) Give(weapon, 1);
        Now.Combat.Equip(ItemId.Axe);
        GoToHour(33.5f);
        // The rest of the land arrives in parts.
        yield return Wait(9f);
        yield return Choose();
        isCalm = true;

        Vector3 Ahead(ZipLine line) => Quaternion.Euler(0f, line.Route.Turn, 0f) * Vector3.forward;
        Vector3 Foot(ZipLine line) => new Vector3(line.Route.FootX, 0f, line.Route.FootZ);
        ZipLine cable = SurvivalInteractable.All.OfType<ZipLine>().OrderByDescending(z => z.Route.Length)
            .OrderBy(z => IsClear(Foot(z) - Ahead(z) * 9f, Foot(z) - Ahead(z) * 1.2f) ? 0 : 1).First();
        Vector3 ahead = Ahead(cable), foot = Foot(cable);
        yield return Stand(foot - ahead * 9f, ahead, 1.4f);
        stage.Roll("El campo", "Correr, saltar, deslizarse y bajar en tirolesa");
        Hold("Sprint");
        yield return Walk(ahead, 0.9f); Release(); Steer(ahead);
        yield return Tap("Jump");
        yield return Go(foot - ahead * 1.2f, 0.5f, 4f);
        yield return Until(() => !Now.Movement.IsAirborne, 2f, "el suelo");
        yield return Reach(cable, 2f);
        yield return Tap("Interact");
        if (!Now.Movement.IsRiding) stage.Note("no se sube a la tirolesa");
        yield return Until(() => !Now.Movement.IsRiding, 9f, "el final del cable"); yield return Wait(0.5f);
        stage.Cut();

        yield return Work(ItemId.Wood, 2.6f);
        yield return Work(ItemId.Stone, 2.4f);
        foreach ((ItemId item, int amount) in new[] { (ItemId.Wood, 40), (ItemId.Stone, 12), (ItemId.Fiber, 8), (ItemId.Scrap, 6), (ItemId.Food, 3) }) Give(item, amount);

        Vector3 room = SurvivalWorld.YardCenter + new Vector3(1.5f, 0f, 1f);
        yield return Stand(room, Vector3.forward, 3.5f);
        stage.Roll("El campo", "La mochila, y un refugio pieza a pieza");
        yield return Tap("Backpack"); yield return Wait(2f); yield return Tap("Close"); yield return Wait(0.3f);
        yield return Tap("Build"); yield return Wait(0.4f);
        foreach ((string piece, Vector3 side) in new[] { ("Pared", Vector3.forward), ("Pared con hueco", Vector3.right), ("Puerta", Vector3.right) })
        {
            yield return Walk(side, 0.12f, 0.3f); yield return Wait(0.15f);
            yield return Tap(piece); yield return Wait(0.35f);
            yield return Tap("Place"); yield return Wait(0.45f);
        }
        yield return Tap("Leave"); yield return Wait(0.5f);
        stage.Cut();

        // The way to whoever lives there.
        Landmark chapel = ForestPlan.Landmarks.First(l => l.Spot.Model == "Place_Chapel");
        Quaternion turn = Quaternion.Euler(0f, chapel.Spot.Turn, 0f);
        Vector3 front = turn * Vector3.forward, door = new Vector3(chapel.Spot.X, 0f, chapel.Spot.Z) + front * (chapel.Radius + 6f);
        yield return Stand(door, -front, 6f);
        yield return Stand(door, -front, 0.6f);
        stage.Roll("El campo", "26 lugares, con colinas, y ciclo de día y noche");
        yield return Walk(-front, 2.6f, 0.8f); yield return Wait(0.3f);
        stage.Cut();
        GoToHour(43.4f);
        yield return Stand(new Vector3(ForestPlan.FireX - 2.4f, 0f, ForestPlan.FireZ - 3.4f), new Vector3(0.5f, 0f, 1f), 3f);
        stage.Roll("El campo", "La hoguera cura entre horda y horda");
        yield return Wait(2.8f);
    }

    // ---- The hordes -------------------------------------------------------------------------

    private IEnumerator Horde()
    {
        yield return EnterForest("Sin fin", null, null);
        foreach (ItemId weapon in new[] { ItemId.Axe, ItemId.Bat }) Give(weapon, 1);
        Give(ItemId.Food, 6);
        Now.Combat.Equip(ItemId.Axe);
        Now.Horde.enabled = false;
        GoToHour(45.6f);
        yield return Wait(9f);
        yield return Choose();
        Now.Horde.enabled = true;
        Empty();
        Dim();
        yield return Stand(Camp, Vector3.forward, 0.5f);
        yield return Tap("Start Horde");
        yield return Until(() => Now.Horde.HordeActive, 6f, "la horda");
        yield return Until(() => Nearest() != null && (Nearest().transform.position - Here).magnitude < 12f, 40f, "que se acerquen");
        ZombieKind[] kinds = { ZombieKind.Walker, ZombieKind.Armed, ZombieKind.Bloater, ZombieKind.Walker, ZombieKind.Runner, ZombieKind.Walker };
        for (int i = 0; i < kinds.Length; i++) Put(kinds[i], Camp + Quaternion.Euler(0f, -50f + 20f * i, 0f) * Vector3.forward * (6.5f + i % 3 * 1.6f));
        stage.Roll("Las hordas", "Llegan cada minuto, y cada una es más dura que la anterior");
        yield return Fight(10f);
        stage.Cut();

        while (Now.Horde.HordeActive)
        {
            foreach (PrototypeZombieEnemy each in Now.Horde.ActiveZombies.ToArray()) each.TakeDamage(9999f, Here, 0f);
            yield return Wait(0.2f);
        }
        yield return Choose();
        Dim();
        Now.Boons.Grant();
        yield return Until(() => BoonPanel.Current != null, 8f, "las mejoras");
        stage.Roll("Las hordas", "Al ganar experiencia se elige una mejora");
        yield return Wait(2.4f);
        if (BoonPanel.Current != null) yield return Tap("Mejora " + BoonCatalog.Get(Now.Boons.Offer[0]).Name);
        yield return Wait(1f);
        stage.Cut();
        yield return Choose();
        Now.Horde.enabled = false;
        Empty();

        // Through its eyes.
        yield return Stand(Camp, Vector3.forward, 0.6f);
        yield return Tap("View"); yield return Wait(0.8f);
        foreach ((float side, float far) in new[] { (-0.7f, 6f), (1.6f, 8f), (-1.8f, 10f), (0.6f, 12f) }) Put(ZombieKind.Walker, Camp + new Vector3(side, 0f, far));
        stage.Roll("Las hordas", "También en primera persona, con un botón");
        yield return Fight(8f, () => Nearest() == null);
        stage.Cut();
        yield return Tap("View"); yield return Wait(0.8f);
        Empty();

        // The big one.
        yield return Stand(Camp, Vector3.forward, 0.6f);
        Put(ZombieKind.Colossus, Camp + new Vector3(0.6f, 0f, 9f), 1.2f);
        Now.Skills.Fury.Add(FuryMeter.Full);
        stage.Roll("Las hordas", "Un jefe cada cinco, y la adrenalina para responderle");
        yield return Wait(0.5f);
        yield return Tap("Fury"); yield return Wait(0.3f);
        yield return Fight(8f, () => Nearest() == null);
        yield return Wait(0.5f);
        stage.Cut();
        Empty();
    }
}
