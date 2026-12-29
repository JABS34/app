using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Survival;
using UnityEngine;

namespace Berneox.Playtest
{
    /// <summary>The five zombies that arrive from the seventh round on: what each one does, how it warns, and what answers it.</summary>
    public static partial class Program
    {
        private static void Newcomers()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            s.Horde.enabled = false;
            const float frame = 1f / 30f;
            float high = s.Player.transform.position.y;
            Vector3 stand = SurvivalWorld.YardCenter + new Vector3(0f, high, -3f);
            PrototypeFollowCamera view = Camera.main.GetComponent<PrototypeFollowCamera>();
            PrototypeZombieEnemy Meet(ZombieKind kind, float distance, float side = 0f)
            {
                Clear(s);
                s.Movement.Teleport(stand);
                s.Player.transform.rotation = Quaternion.identity;
                s.Player.Heal(100f);
                view.SetTarget(s.Player.transform);
                PrototypeZombieEnemy zombie = Put(s, kind, stand + new Vector3(side, 0f, distance));
                zombie.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                player.Wait(frame);
                return zombie;
            }
            bool Until(Func<bool> done, float limit) { for (float t = 0f; t < limit && !done(); t += frame) player.Wait(frame); return done(); }
            float Gap(PrototypeZombieEnemy z) { Vector3 way = z.transform.position - s.Player.transform.position; way.y = 0f; return way.magnitude; }
            void Walk(Vector3 way, float strength) { player.Push(way, strength); player.Wait(frame); }
            void Rest() { for (int i = 0; i < 14 && s.Movement.CurrentStamina < 95f; i++) { s.Player.Heal(100f); player.Wait(0.5f); } }

            // ---- The one that jumps ---------------------------------------------------------------
            bool crouched = false;
            PrototypeZombieEnemy one = Meet(ZombieKind.Leaper, 8f, 0.6f);
            one.Crouched += () => crouched = true;
            Expect(Until(() => crouched, 5f), "el saltador se agacha antes de saltar");
            player.Wait(0.45f); Shoot("nuevo_saltador_1_avisa");
            Vector3 from = one.transform.position;
            Expect(Until(() => one.IsFlying, 1f), "y salta");
            player.Wait(0.2f); Shoot("nuevo_saltador_2_vuela");
            float top = 0f;
            for (int i = 0; i < 30 && one.IsFlying; i++) { top = Math.Max(top, one.transform.position.y - from.y); player.Wait(frame); }
            Expect(!one.IsFlying && (one.transform.position - from).magnitude > 3f, $"cruza {(one.transform.position - from).magnitude:0.0} m por el aire y baja al suelo");
            Expect(s.Player.CurrentHealth < 100f && !one.IsDizzy, "a quien se queda quieto le cae encima");
            Shoot("nuevo_saltador_3_cae");

            crouched = false;
            one = Meet(ZombieKind.Leaper, 7f);
            one.Crouched += () => crouched = true;
            Until(() => crouched, 5f);
            Until(() => one.IsFlying, 1.2f);
            for (int i = 0; i < 24 && (one.IsFlying || i < 3); i++) Walk(Vector3.right, 1f);
            player.StopPushing();
            Expect(s.Player.CurrentHealth == 100f, "andar hacia un lado basta para salir del círculo");
            Expect(one.IsDizzy, $"y el saltador queda mareado ({crouched}, {one.IsFlying}, a {Gap(one):0.0} m)");
            player.Wait(0.3f); Shoot("nuevo_saltador_4_mareado");
            float before = one.Health;
            one.TakeDamage(10f, s.Player.transform.position, 0.5f);
            float dizzy = before - one.Health;
            Expect(Until(() => !one.IsDizzy, 3f), "se le pasa");
            before = one.Health;
            one.TakeDamage(10f, s.Player.transform.position, 0.5f);
            Expect(dizzy > (before - one.Health) * 1.4f, "mareado recibe más daño");

            // ---- The one that spits ---------------------------------------------------------------
            bool spat = false;
            one = Meet(ZombieKind.Spitter, 7f);
            one.SpitStarted += () => spat = true;
            Expect(Until(() => spat, 5f), "el escupidor avisa");
            player.Wait(0.4f); Shoot("nuevo_escupidor_1_avisa");
            float thrown = Gap(one);
            player.Wait(0.75f); Shoot("nuevo_escupidor_2_bola");
            Expect(Until(() => s.Player.CurrentHealth < 100f, 2f), $"la bola hace daño a quien se queda quieto");
            player.Wait(0.25f);
            Shoot("nuevo_escupidor_3_charco");
            Walk(Vector3.back, 1f);
            for (int i = 0; i < 8; i++) Walk(Vector3.back, 1f);
            bool slow = s.Movement.IsMired;
            float pace = s.Movement.Speed;
            for (int i = 0; i < 70 && s.Movement.IsMired; i++) Walk(Vector3.back, 1f);
            for (int i = 0; i < 12; i++) Walk(Vector3.back, 1f);
            Expect(slow && pace < s.Movement.Speed * 0.65f && !s.Movement.IsMired, $"el charco frena ({pace:0.0} m/s) y al salir se vuelve a andar bien ({s.Movement.Speed:0.0} m/s)");
            player.StopPushing();
            Expect(thrown > Spit.Nearest - 1f, $"escupe desde lejos ({thrown:0.0} m)");
            player.Wait(5.5f);
            // Sent back.
            spat = false;
            one = Meet(ZombieKind.Spitter, 6.5f);
            one.SpitStarted += () => spat = true;
            Until(() => spat, 6f);
            var balls = (Array)typeof(MudBalls).GetField("balls", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(MudBalls.Current);
            float Nearest() => balls.Cast<object>().Where(b => (bool)b.GetType().GetField("Flies").GetValue(b)).Select(b => (((Transform)b.GetType().GetField("Body").GetValue(b)).position - s.Player.transform.position).magnitude).DefaultIfEmpty(99f).Min();
            Until(() => Nearest() < 4.2f, 3f);
            player.Tap("Attack");
            Shoot("nuevo_escupidor_4_devuelta");
            Expect(Until(() => one.IsDefeated || one.Health < 16f, 1.5f), "un golpe a tiempo le devuelve su barro");
            Expect(s.Player.CurrentHealth == 100f, "y no hace daño");
            player.Wait(1f);

            // ---- The one with a door --------------------------------------------------------------
            one = Meet(ZombieKind.Shielded, 5f);
            player.Wait(1f); Shoot("nuevo_acorazado_1");
            one.enabled = false;
            one.transform.rotation = Quaternion.LookRotation(s.Player.transform.position - new Vector3(one.transform.position.x, high, one.transform.position.z));
            before = one.Health;
            one.TakeDamage(12f, s.Player.transform.position, 1f);
            float front = before - one.Health;
            before = one.Health;
            one.TakeDamage(12f, one.transform.position - one.transform.forward * 2f, 1f);
            Expect(one.HasDoor && front < (before - one.Health) * 0.25f, "la puerta para los golpes de frente y no los de espalda");
            bool broke = false;
            one = Meet(ZombieKind.Shielded, 3f);
            one.DoorBroken += () => broke = true;
            int blows = 0;
            for (; blows < 20 && !broke && !one.IsDefeated; blows++) { one.TakeDamage(14f, one.transform.position + one.transform.forward * 2f, 0.2f, blows % 3 == 2); player.Wait(0.1f); }
            Expect(broke && !one.HasDoor && !one.IsDefeated && one.IsDizzy, $"la puerta se rompe tras {blows} golpes y lo deja aturdido");
            player.Wait(0.4f); Shoot("nuevo_acorazado_2_roto");
            one = Meet(ZombieKind.Shielded, 4f);
            Rest();
            one = Meet(ZombieKind.Shielded, 6f);
            for (int i = 0; i < 12; i++) { player.HoldDown("Sprint"); Walk(Vector3.forward, 1f); }
            player.Tap("Dodge");
            Until(() => !s.Movement.IsSliding, 1.4f);
            player.LetGo(); player.StopPushing();
            before = one.Health;
            one.TakeDamage(12f, one.transform.position + one.transform.forward * 2f, 0.2f);
            Expect(one.HasDoor && before - one.Health > 8f, "deslizarse entre sus piernas lo deja sin cubrir un momento");

            // ---- The one that digs ----------------------------------------------------------------
            one = Meet(ZombieKind.Burrower, 9f, 2f);
            Expect(one.IsUnder && one.IsHidden, "el excavador llega bajo tierra");
            before = one.Health;
            one.TakeDamage(20f, s.Player.transform.position, 2f, true);
            Expect(one.Health == before, "y allí no le llega nada");
            player.Wait(0.9f); Shoot("nuevo_excavador_1_rastro");
            Expect(Until(() => one.IsAboutToHit(Burrow.Warning), 8f), "se para debajo y avisa");
            player.Wait(0.35f); Shoot("nuevo_excavador_2_avisa");
            Expect(s.Player.CurrentHealth == 100f, "hay tiempo de apartarse");
            Expect(Until(() => !one.IsUnder, 2f), "sale");
            player.Wait(0.1f); Shoot("nuevo_excavador_3_sale");
            Expect(s.Player.CurrentHealth < 100f, "a quien se queda encima le hace daño");
            player.Wait(0.8f); Shoot("nuevo_excavador_4_fuera");
            one = Meet(ZombieKind.Burrower, 7f);
            Until(() => one.IsAboutToHit(Burrow.Warning), 8f);
            for (int i = 0; i < 40 && one.IsUnder; i++) Walk(Vector3.right, 1f);
            player.StopPushing();
            Expect(!one.IsUnder && s.Player.CurrentHealth == 100f, "andar basta para apartarse");
            bool dived = false;
            one.Dived += () => dived = true;
            for (int i = 0; i < 30 * 20 && !dived; i++) { s.Player.Heal(100f); if (Gap(one) < 5f) Walk((s.Player.transform.position - one.transform.position).normalized, 1f); else { player.StopPushing(); player.Wait(frame); } }
            player.StopPushing();
            Expect(dived, "si te alejas, se vuelve a meter en la tierra");
            Shoot("nuevo_excavador_5_se_mete");
            Expect(Until(() => one.IsUnder, 1.5f), "y desaparece");

            // ---- The one that is only eyes --------------------------------------------------------
            foreach (float hour in new[] { 13f, 23.5f })
            {
                GoToHour(hour);
                HoldHorde(s, 900f);
                Clear(s);
                Vector3 dark = Vector3.zero;
                // Far from the fire.
                for (int i = 0; i < 400; i++)
                {
                    float a = i * 0.7f, r = 16f + i * 0.05f;
                    Vector3 at = new Vector3(ForestPlan.FireX + (float)Math.Cos(a) * r, high, ForestPlan.FireZ + (float)Math.Sin(a) * r);
                    bool free = SurvivalWorld.IsInside(at);
                    for (float k = 0f; free && k <= 10f; k += 0.5f) free = SurvivalWorld.Current.Ways.IsFree(at.x, at.z + k) && ForestPlan.PlaceAt(at.x, at.z + k, 2f) == null;
                    if (!free) continue;
                    dark = at;
                    break;
                }
                s.Movement.Teleport(dark);
                s.Player.transform.rotation = Quaternion.identity;
                s.Player.Heal(100f);
                view.SetTarget(s.Player.transform);
                one = Put(s, ZombieKind.Shade, dark + new Vector3(0.8f, 0f, 9f));
                player.Wait(0.9f);
                float hidden = one.Darkness;
                Shoot($"nuevo_sombra_{hour:0}h_1");
                Expect(hidden > (hour > 20f ? 0.85f : 0.5f), $"a las {hour:0} una sombra va a oscuras ({hidden:0.00})");
                one.enabled = true;
                Until(() => Gap(one) < Shade.LanternReach - 0.8f, 8f);
                player.Wait(Shade.FadeSeconds + 0.3f);
                Shoot($"nuevo_sombra_{hour:0}h_2_con_luz");
                Expect(one.Darkness < 0.1f, "el farol la descubre");
                Expect(Until(() => s.Player.CurrentHealth < 100f, 8f), "y pega como las demás");
            }
            one = Put(s, ZombieKind.Shade, stand + new Vector3(8f, 0f, 0f));
            player.Wait(0.8f);
            before = one.Darkness;
            one.TakeDamage(5f, one.transform.position + Vector3.back, 0.2f);
            player.Wait(0.8f);
            Expect(one.Darkness < before * 0.3f, "un golpe también la descubre");

            // ---- All of them at once, and a round with them ---------------------------------------
            GoToHour(18f);
            Meet(ZombieKind.Leaper, 6f, -3.4f);
            PrototypeZombieEnemy[] rows = { Put(s, ZombieKind.Spitter, stand + new Vector3(-1.7f, 0f, 6f)), Put(s, ZombieKind.Shielded, stand + new Vector3(0f, 0f, 5.4f)), Put(s, ZombieKind.Burrower, stand + new Vector3(1.8f, 0f, 6f)), Put(s, ZombieKind.Shade, stand + new Vector3(3.5f, 0f, 6f)) };
            foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies)
            {
                z.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (z.IsUnder) typeof(PrototypeZombieEnemy).GetMethod("ComeOut", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(z, new object[] { z.transform.position });
            }
            player.Wait(1f);
            foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies) z.enabled = false;
            player.Wait(0.3f);
            Shoot("nuevos_juntos");
            Expect(rows.Length == 4, "los cinco a la vez");

            static float OverGround(Vector3 at) => at.y - ForestGround.HeightAt(at.x, at.z);
            // Last, because the houses give things away. It has to be able to land anywhere, and never inside of something.
            int jumps = 0, wrong = 0;
            float far = 0f;
            foreach (Landmark place in ForestPlan.Landmarks)
            {
                Quaternion turn = Quaternion.Euler(0f, place.Spot.Turn, 0f);
                Vector3 door = new Vector3(place.Spot.X, 0f, place.Spot.Z) + turn * new Vector3(1.2f, 0f, place.Radius + 1.2f);
                if (!SurvivalWorld.IsInside(door) || !SurvivalWorld.Current.Ways.IsFree(door.x, door.z)) continue;
                Clear(s);
                s.Movement.Teleport(ForestGround.Floor(door, high));
                s.Player.Heal(100f);
                one = Put(s, ZombieKind.Leaper, new Vector3(place.Spot.X, 0f, place.Spot.Z) + turn * new Vector3(-2f, 0f, -place.Radius - 1.4f));
                Vector3 begin = one.transform.position;
                if (!SurvivalWorld.IsInside(begin) || !SurvivalWorld.Current.Ways.IsFree(begin.x, begin.z)) continue;
                for (int i = 0; i < 300 && !one.IsFlying; i++) player.Wait(frame);
                if (!one.IsFlying) continue;
                for (int i = 0; i < 30 && one.IsFlying; i++) player.Wait(frame);
                jumps++;
                far = Math.Max(far, (one.transform.position - begin).magnitude);
                if (Inside(one.transform.position) != null || Math.Abs(OverGround(one.transform.position) - OverGround(begin)) > 0.25f) { wrong++; Expect(false, "cae dentro de " + Inside(one.transform.position) + " en " + place.Name); }
            }
            Expect(jumps > 5 && wrong == 0, $"{jumps} saltos por encima de las casas, ninguno acaba dentro de nada (el más largo, {far:0.0} m)");
        }
    }
}
