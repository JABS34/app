using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Survival;
using UnityEngine;

namespace Berneox.Playtest
{
    /// <summary>Everything that the survivor does with its legs, and whether anybody can get stuck or out of the forest with it.</summary>
    public static partial class Program
    {
        private static float Feet(SurvivalSession s) => s.Movement.FeetHeight;

        private static void Clear(SurvivalSession s)
        {
            List<PrototypeZombieEnemy> active = (List<PrototypeZombieEnemy>)s.Horde.ActiveZombies;
            foreach (PrototypeZombieEnemy z in active.ToArray()) { active.Remove(z); z.gameObject.SetActive(false); }
        }

        private static PrototypeZombieEnemy Put(SurvivalSession s, ZombieKind kind, Vector3 at, float strength = 1f)
        {
            PrototypeZombieEnemy zombie = UnityEngine.Object.Instantiate(ZombieTemplate(s)).GetComponent<PrototypeZombieEnemy>();
            zombie.gameObject.SetActive(true);
            at = ForestGround.Floor(at, PrototypeZombieEnemy.SizeOf(kind));
            zombie.Activate(s.Horde, s.Player, kind, new RoundStrength(strength), at, false);
            ((List<PrototypeZombieEnemy>)s.Horde.ActiveZombies).Add(zombie);
            return zombie;
        }

        /// <summary>The middle of the body is inside something that stops people.</summary>
        private static string Inside(Vector3 body)
        {
            Collider[] around = new Collider[8];
            int count = Physics.OverlapSphereNonAlloc(body, 0.2f, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!(around[i] is CharacterController)) return around[i].transform.parent != null ? around[i].transform.parent.name : around[i].name;
            return null;
        }

        private static void LeapsAll(int seed)
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            s.Horde.enabled = false;
            PrototypeFollowCamera view = Camera.main.GetComponent<PrototypeFollowCamera>();
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, s.Player.transform.position.y, -3f);
            void Back(Vector3 at, float turn = 0f)
            {
                s.Movement.Teleport(at);
                s.Player.transform.rotation = Quaternion.Euler(0f, turn, 0f);
                view.SetTarget(s.Player.transform);
                player.Wait(0.12f);
            }
            void Rest() { for (int i = 0; i < 12 && s.Movement.CurrentStamina < 95f; i++) { s.Player.Heal(100f); player.Wait(0.5f); } }
            const float frame = 1f / 30f;

            // ---- Up and down ----------------------------------------------------------------------
            Clear(s);
            Back(stand, 150f);
            bool heard = false;
            void Heard() => heard = true;
            s.Movement.Jumped += Heard;
            player.Tap("Jump");
            s.Movement.Jumped -= Heard;
            Expect(heard, "el botón de saltar salta");
            Rest();
            Back(stand, 150f);
            // A finger takes some moments to go up and down: from here on, what is measured begins at once.
            float top = 0f, air = 0f, before = s.Movement.CurrentStamina;
            s.Movement.TryJump();
            Expect(before - s.Movement.CurrentStamina > 5f, "cuesta fuerza");
            for (int i = 0; i < 40; i++)
            {
                if (i == 1) Shoot("salto_1_sale");
                if (i == 8) Shoot("salto_2_arriba");
                if (i == 20) Shoot("salto_3_cae");
                player.Wait(frame);
                top = Math.Max(top, Feet(s));
                if (s.Movement.IsAirborne) air += frame;
            }
            Expect(top > 0.95f && top < 1.2f && air > 0.5f && air < 0.85f && Feet(s) < 0.05f, $"un salto sube {top:0.00} m, dura {air:0.00} s y vuelve al suelo");
            Rest();
            Back(stand);
            player.HoldDown("Sprint");
            for (int i = 0; i < 14; i++) { player.Push(Vector3.forward, 1f); player.Wait(frame); }
            Vector3 from = s.Player.transform.position;
            player.LetGo();
            s.Movement.TryJump();
            for (int i = 0; i < 60 && (i < 3 || s.Movement.IsAirborne); i++) { player.Push(Vector3.forward, 1f); player.Wait(frame); if (i == 8) Shoot("salto_4_corriendo"); }
            float far = s.Player.transform.position.z - from.z;
            player.StopPushing();
            Expect(far > 3.2f && far < 6f, $"corriendo, el salto cruza {far:0.0} m");

            // ---- Sliding --------------------------------------------------------------------------
            Rest(); Clear(s);
            Back(stand);
            PrototypeZombieEnemy first = Put(s, ZombieKind.Walker, stand + new Vector3(0.1f, 0f, 5.6f), 6f), second = Put(s, ZombieKind.Walker, stand + new Vector3(-0.2f, 0f, 7.6f), 6f);
            first.enabled = second.enabled = false;
            float life = s.Player.CurrentHealth, hurt = first.Health;
            player.HoldDown("Sprint");
            for (int i = 0; i < 14; i++) { player.Push(Vector3.forward, 1f); player.Wait(frame); }
            from = s.Player.transform.position;
            first.enabled = second.enabled = true;
            player.LetGo();
            s.Movement.TryDodge();
            Expect(s.Movement.IsSliding, "esquivar corriendo es deslizarse");
            for (int i = 0; i < 21; i++) { player.Wait(frame); if (i == 7) Shoot("salto_5_desliza"); if (i == 12) Shoot("salto_5b_desliza"); }
            far = s.Player.transform.position.z - from.z;
            Expect(first.Health < hurt && far > 3.6f, $"tumba a quien toca y sigue: {far:0.0} m, le quita {hurt - first.Health:0}");
            Expect(s.Player.CurrentHealth >= life, "sin recibir golpes por el camino");
            player.StopPushing();

            // ---- Falling blow -----------------------------------------------------------------------
            foreach (ItemId weapon in new[] { ItemId.Knife, ItemId.Hammer })
            {
                Rest(); Clear(s);
                Back(stand, 150f);
                if (s.Backpack.GetAmount(weapon) == 0) s.Backpack.TryAdd(weapon, 1);
                if (s.Combat.Equipped != weapon) { s.Combat.Equip(weapon); player.Wait(0.6f); }
                var ring = new List<PrototypeZombieEnemy>();
                foreach (Vector3 way in new[] { Vector3.forward, Vector3.right, Vector3.left, Vector3.back }) { ring.Add(Put(s, ZombieKind.Walker, stand + way * 1.8f, 8f)); ring[ring.Count - 1].enabled = false; }
                float[] healths = ring.Select(z => z.Health).ToArray();
                s.Movement.TryJump();
                player.Wait(0.2f);
                s.Combat.Attack();
                Expect(s.Combat.Style == BlowStyle.Drop, weapon + ": un golpe en el aire es de caída");
                Shoot("salto_6_caida_" + weapon + "_a");
                for (int i = 0; i < 24 && s.Movement.IsAirborne; i++) player.Wait(frame);
                player.Wait(frame * 2f);
                Shoot("salto_6_caida_" + weapon + "_b");
                player.Wait(0.3f);
                Expect(ring.Select((z, i) => z.Health < healths[i]).All(hit => hit), weapon + ": el golpe alcanza a los cuatro lados");
            }

            // ---- Hands on the ground -----------------------------------------------------------------
            int grabs = 0, tries = 0;
            for (int turn = 0; turn < 6; turn++)
            {
                Rest(); Clear(s);
                Back(stand);
                s.Player.Heal(100f);
                PrototypeZombieEnemy low = Put(s, ZombieKind.Crawler, stand + new Vector3(0f, 0f, 1.5f), 1f);
                bool started = false;
                low.AttackStarted += () => started = true;
                float health = s.Player.CurrentHealth;
                for (int i = 0; i < 120 && !started; i++) player.Wait(frame);
                if (!started) continue;
                tries++;
                player.Wait(0.08f);
                s.Movement.TryJump();
                for (int i = 0; i < 18; i++) player.Wait(frame);
                if (s.Movement.IsGrabbed || s.Player.CurrentHealth < health) grabs++;
            }
            Expect(tries >= 4 && grabs == 0, $"saltar a tiempo evita las manos del arrastrado ({tries} intentos, {grabs} agarres)");
            Clear(s);

            Cables(s, Back);
        }

        /// <summary>Over, onto and against everything: where nobody may end stuck, safe for ever or out of the forest.</summary>
        private static void Climbs(int seed)
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            s.Horde.enabled = false;
            PrototypeFollowCamera view = Camera.main.GetComponent<PrototypeFollowCamera>();
            void Back(Vector3 at, float turn)
            {
                s.Movement.Teleport(at);
                s.Player.transform.rotation = Quaternion.Euler(0f, turn, 0f);
                view.SetTarget(s.Player.transform);
                player.Wait(0.12f);
            }
            Clear(s);
            Perched(s, Back);
            Vaults(s);
            Wander(s, seed, Back);
        }

        /// <summary>Every low thing of the forest, from eight sides: nobody ends inside anything, under water or unable to go on.</summary>
        private static void Vaults(SurvivalSession s)
        {
            float half = s.Movement.transform.position.y - Feet(s);
            var low = new List<(Vector3 center, float reach, string name)>();
            foreach (Collider c in World.Objects.SelectMany(o => o.components).OfType<Collider>().Where(c => !(c is CharacterController) && !c.isTrigger && c.enabled && c.gameObject.activeInHierarchy).ToArray())
            {
                Bounds b = c.bounds;
                if (b.min.y > 0.6f || !Leaps.IsLow(b.max.y) || !SurvivalWorld.IsInside(b.center)) continue;
                low.Add((b.center, Mathf.Max(b.size.x, b.size.z) * 0.5f, c.transform.parent != null && c.name == "Wall" ? c.transform.parent.name : c.name));
            }
            int over = 0, up = 0, none = 0, shots = 0;
            var faults = new List<string>();
            var seen = new HashSet<string>();
            foreach ((Vector3 center, float reach, string name) in low)
                for (int side = 0; side < 8; side++)
                {
                    float turn = side * 45f + 7f;
                    Vector3 way = Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
                    // Backwards from the thing until there is room to stand.
                    Vector3 start = center;
                    bool found = false;
                    for (float away = 0.6f; away < reach + 2.5f && !found; away += 0.2f)
                    {
                        start = center - way * away;
                        start.y = half + 0.02f;
                        found = Inside(start) == null && Inside(start + Vector3.down * 0.6f) == null && SurvivalWorld.IsInside(start) && !ForestPlan.IsWater(start.x, start.z, 0.5f);
                    }
                    if (!found) continue;
                    s.Movement.Teleport(start);
                    s.Player.transform.rotation = Quaternion.Euler(0f, turn, 0f);
                    typeof(PrototypePlayerController).GetField("stamina", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(s.Movement, 100f);
                    player.Wait(1f / 15f);
                    s.Movement.TryJump();
                    if (!s.Movement.IsVaulting) { none++; for (int i = 0; i < 40 && s.Movement.IsAirborne; i++) player.Wait(1f / 30f); continue; }
                    bool shows = seen.Add(name) && shots < 6;
                    for (int i = 0; i < 24 && s.Movement.IsVaulting; i++) { player.Wait(1f / 30f); if (shows && i == 6) { Shoot("salto_7_sobre_" + name); shots++; } }
                    player.Wait(0.1f);
                    Vector3 end = s.Player.transform.position;
                    if (Feet(s) > 0.2f) up++; else over++;
                    string stuck = Inside(end);
                    if (stuck != null) faults.Add($"{name} lado {side}: acaba dentro de {stuck}");
                    if (!SurvivalWorld.IsInside(end) || ForestPlan.IsWater(end.x, end.z)) faults.Add($"{name} lado {side}: acaba fuera, en {end.x:0.0}, {end.z:0.0}");
                    if (Feet(s) > Leaps.HighestPerch) faults.Add($"{name} lado {side}: acaba a {Feet(s):0.0} m");
                    // It can always go on walking to some side.
                    bool leaves = false;
                    for (int k = 0; k < 8 && !leaves; k++)
                    {
                        Vector3 at = s.Player.transform.position, go = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                        for (int i = 0; i < 8; i++) s.Player.GetComponent<CharacterController>().Move(go * 0.15f + Vector3.down * 0.02f);
                        Vector3 moved = s.Player.transform.position - at;
                        moved.y = 0f;
                        leaves = moved.magnitude > 0.8f;
                        if (!leaves) s.Movement.Teleport(at);
                    }
                    if (!leaves) faults.Add($"{name} lado {side}: no puede salir de {end.x:0.0}, {end.z:0.0}");
                }
            foreach (string fault in faults.Take(12)) Console.WriteLine("    " + fault);
            Expect(faults.Count == 0, $"{low.Count} cosas bajas: {over} veces al otro lado, {up} encima, {none} sin sitio; nadie se queda atascado");
            Expect(over > low.Count, "casi todas se pueden cruzar por algún lado");
        }

        private static void Cables(SurvivalSession s, Action<Vector3, float> back)
        {
            float half = s.Movement.transform.position.y - Feet(s);
            foreach (ZipLine cable in SurvivalInteractable.All.OfType<ZipLine>().ToArray())
            {
                ZipRoute route = cable.Route;
                Clear(s);
                back(new Vector3(route.FootX, half, route.FootZ) - Quaternion.Euler(0f, route.Turn, 0f) * Vector3.forward * 0.7f, route.Turn);
                player.Wait(0.4f);
                Expect(s.Interactor.Target == cable && Player.Shows("Interact"), route.Name + ": el botón ofrece subir");
                string name = route.Name.Split(' ')[0] + route.Name.Split(' ').Last();
                Shoot("salto_8_" + name + "_a");
                // Somebody waits at the foot of the ladder, and nobody is hurt from there.
                Put(s, ZombieKind.Runner, new Vector3(route.FootX, 0f, route.FootZ) - Quaternion.Euler(0f, route.Turn, 0f) * Vector3.forward * 4f);
                float health = s.Player.CurrentHealth, time = 0f, lowest = 99f, fastest = 0f;
                player.Tap("Interact");
                Expect(s.Movement.IsRiding, route.Name + ": empieza a subir");
                Vector3 last = s.Player.transform.position;
                bool once = false, twice = false;
                while (s.Movement.IsRiding && time < 8f)
                {
                    player.Wait(1f / 30f);
                    time += 1f / 30f;
                    Vector3 now = s.Player.transform.position;
                    fastest = Math.Max(fastest, (now - last).magnitude * 30f);
                    last = now;
                    if (!s.Movement.IsClimbing) lowest = Math.Min(lowest, Feet(s));
                    if (!once && s.Movement.IsClimbing && time > 0.5f) { once = true; Shoot("salto_8_" + name + "_b"); }
                    if (!twice && s.Movement.RideShare > 0.45f) { twice = true; Shoot("salto_8_" + name + "_c"); }
                    string wall = s.Movement.IsClimbing ? null : Inside(now);
                    if (wall != null && !wall.StartsWith("Zip")) throw new InvalidOperationException(route.Name + ": el cable pasa por " + wall);
                }
                player.Wait(0.7f);
                Expect(!s.Movement.IsAirborne && Feet(s) < 0.1f && lowest > 0.4f, $"{route.Name}: {time:0.0} s, sin arrastrar los pies ({lowest:0.0} m) y a {fastest:0} m/s como mucho");
                Expect(s.Player.CurrentHealth >= health, route.Name + ": nadie lo alcanza por el camino");
                Expect(s.Player.transform.position.x > -62f && Inside(s.Player.transform.position) == null, route.Name + ": llega a un sitio libre");
                Shoot("salto_8_" + name + "_d");
                Expect(!cable.IsReady, route.Name + ": la barra tarda en volver");
                player.Wait(route.Length / 7f + 0.5f);
                Expect(cable.IsReady, route.Name + ": y vuelve sola");
            }
        }

        /// <summary>On top of a car or a bale, the dead still reach whoever is there.</summary>
        private static void Perched(SurvivalSession s, Action<Vector3, float> back)
        {
            float half = s.Movement.transform.position.y - Feet(s);
            Spot car = ForestPlan.Cars[0], bale = ForestPlan.Furniture.First(f => f.Model == "Prop_HayBale"), rock = ForestPlan.Furniture.First(f => f.Model == "Rock_Tall");
            foreach ((Spot spot, float height) in new[] { (car, 1.45f), (bale, 1.4f) })
            {
                Clear(s);
                back(new Vector3(spot.X, height + half + 0.05f, spot.Z), 0f);
                player.Wait(0.5f);
                Expect(Feet(s) > 1.2f, $"{spot.Model}: se queda encima, a {Feet(s):0.0} m");
                for (int i = 0; i < 4; i++) Put(s, ZombieKind.Walker, new Vector3(spot.X, 0f, spot.Z) + Quaternion.Euler(0f, 90f * i + 30f, 0f) * Vector3.forward * 5f);
                float health = s.Player.CurrentHealth, time = 0f;
                while (s.Player.CurrentHealth >= health && time < 25f) { player.Wait(0.1f); time += 0.1f; }
                Shoot("salto_9_encima_" + spot.Model);
                Expect(time < 20f, $"{spot.Model}: subirse no es un refugio, lo alcanzan en {time:0.0} s");
            }
            Clear(s);
            s.Player.Heal(100f);
            back(new Vector3(rock.X, 2.4f + half, rock.Z), 0f);
            float stays = 0f;
            while (Feet(s) > Leaps.HighestPerch && stays < 6f) { player.Wait(0.1f); stays += 0.1f; }
            Expect(stays < 5f, $"de lo que es demasiado alto se resbala en {stays:0.0} s");
        }

        /// <summary>Somebody that jumps, slides and runs everywhere without thinking, mostly against walls, water and the edge of the forest.</summary>
        private static void Wander(SurvivalSession s, int seed, Action<Vector3, float> back)
        {
            Clear(s);
            var random = new System.Random(seed);
            float half = s.Movement.transform.position.y - Feet(s), high = 0f;
            (float x, float z)[] corners = { (61f, 61f), (-61f, -61f), (61f, -61f), (-61f, 61f), (45f, 31f), (33f, 44f), (-25f, -31f), (30f, -29f), (-34f, 27f), (12f, 37f), (-45f, -40f), (0f, -45f), (0f, -20f), (20f, -5f) };
            var faults = new List<string>();
            foreach ((float x, float z) in corners)
            {
                Vector3 place = new Vector3(x, half, z);
                for (int i = 0; i < 40 && Inside(place) != null; i++) place = new Vector3(x + (float)random.NextDouble() * 6f - 3f, half, z + (float)random.NextDouble() * 6f - 3f);
                place = SurvivalWorld.Clamp(place);
                back(place, (float)random.NextDouble() * 360f);
                float heading = (float)random.NextDouble() * 360f, still = 0f;
                Vector3 last = place;
                for (int i = 0; i < 240; i++)
                {
                    if (random.Next(14) == 0) heading += (float)random.NextDouble() * 200f - 100f;
                    s.Movement.SetSprintHeld(random.Next(5) != 0);
                    player.Push(Quaternion.Euler(0f, heading, 0f) * Vector3.forward, 1f);
                    if (random.Next(7) == 0) s.Movement.TryJump();
                    if (random.Next(20) == 0) s.Movement.TryDodge();
                    if (random.Next(25) == 0) s.Combat.Attack();
                    if (i % 30 == 0) typeof(PrototypePlayerController).GetField("stamina", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(s.Movement, 100f);
                    player.Wait(1f / 30f);
                    Vector3 now = s.Player.transform.position;
                    high = s.Movement.IsAirborne || s.Movement.IsVaulting ? high : Math.Max(high, Feet(s));
                    if (Math.Abs(now.x) > ForestPlan.Border + 0.6f || Math.Abs(now.z) > ForestPlan.Border + 0.6f || Feet(s) < -0.3f || Feet(s) > 4f) faults.Add($"sale del bosque en {now.x:0.0}, {now.y:0.0}, {now.z:0.0}");
                    if (ForestPlan.IsWater(now.x, now.z, -0.6f)) faults.Add($"acaba en el lago en {now.x:0.0}, {now.z:0.0}");
                    if (!s.Movement.IsVaulting && Inside(now) is string wall) faults.Add($"entra en {wall} en {now.x:0.0}, {now.z:0.0}");
                    Vector3 moved = now - last;
                    if (moved.magnitude > 0.8f) { last = now; still = 0f; } else still += 1f / 30f;
                    if (still > 0.9f) heading = (float)random.NextDouble() * 360f;
                    if (still > 6f) { faults.Add($"atascado en {now.x:0.0}, {now.y:0.0}, {now.z:0.0}"); break; }
                }
                s.Movement.SetSprintHeld(false);
                player.StopPushing();
            }
            foreach (string fault in faults.Distinct().Take(12)) Console.WriteLine("    " + fault);
            Expect(faults.Count == 0, $"dos minutos saltando a lo loco en {corners.Length} sitios: nadie sale, se hunde ni se atasca (lo más alto, {high:0.0} m)");
        }
    }
}
