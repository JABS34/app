using System.Linq;
using System.Reflection;
using Berneox.Survival;
using UnityEngine;

namespace Berneox.Playtest
{
    /// <summary>A whole day of the forest, from the first evening to the second one: the light, the clock, the sounds and the fog of the hordes.</summary>
    public static partial class Program
    {
        /// <summary>Goes straight to an hour of the forest, as if somebody had played until then.</summary>
        private static void GoToHour(float hours)
        {
            typeof(SurvivalSession).GetProperty(nameof(SurvivalSession.ElapsedSeconds), BindingFlags.Public | BindingFlags.Instance)
                .GetSetMethod(true).Invoke(SurvivalSession.Current, new object[] { (hours - ForestDay.FirstHour) * ForestDay.SecondsPerHour });
            player.Wait(0.1f);
        }

        /// <summary>The next horde waits as long as it is needed to look at the sky.</summary>
        private static void HoldHorde(SurvivalSession s, float seconds) =>
            typeof(HordeCycle).GetProperty(nameof(HordeCycle.TimeToNextHorde)).GetSetMethod(true).Invoke(s.Horde.Cycle, new object[] { seconds });

        private static void WholeDay()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            Vector3 camp = SurvivalWorld.YardCenter + new Vector3(3f, 1.05f, 9f);
            s.Movement.Teleport(camp);
            player.Wait(0.4f);
            Shoot("dia_17_empieza");
            Expect(Player.Reads("Día 1") && Player.Reads("Tarde"), "la partida empieza una tarde, y el reloj lo dice");

            // The pace, for a while and for real: whatever happens, the sky takes its time.
            Vector3 way = ForestSky.LightWay;
            float last = ForestSky.Clock, started = last, most = 0f, night = ForestSky.Night, jump = 0f;
            int seconds = 0;
            void Live(float time, System.Action also = null)
            {
                last = ForestSky.Clock; way = ForestSky.LightWay; night = ForestSky.Night;
                for (float t = 0f; t < time; t += 0.25f)
                {
                    s.Player.Heal(100f);
                    also?.Invoke();
                    player.Wait(0.25f);
                    float passed = ForestSky.Clock - last;
                    Expect(passed >= 0f && passed < 0.4f / ForestDay.SecondsPerHour + 0.002f, "el reloj del bosque va siempre al mismo paso");
                    most = System.Math.Max(most, (float)System.Math.Acos(Mathf.Clamp(Vector3.Dot(way, ForestSky.LightWay), -1f, 1f)) * Mathf.Rad2Deg);
                    jump = System.Math.Max(jump, Mathf.Abs(ForestSky.Night - night));
                    way = ForestSky.LightWay;
                    night = ForestSky.Night;
                    last = ForestSky.Clock;
                }
                seconds += (int)time;
            }
            Live(20f);
            // Somebody who calls the horde does not move the sun, and those who fall do not either.
            if (Player.Shows("Start Horde")) player.Tap("Start Horde"); else s.Horde.StartNow();
            Live(8f); Shoot("dia_17_niebla_de_horda");
            Expect(s.Horde.HordeActive && ForestSky.Night > 0.05f, "la horda trae su propia niebla aunque sea de día");
            bool near = false;
            while (s.Horde.HordeActive && seconds < 120)
                Live(1f, () =>
                {
                    near |= s.Horde.Cycle.NearlyCleared > 0;
                    foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.Take(1).ToArray()) z.TakeDamage(1000f, s.Player.transform.position, 0f);
                });
            Expect(!s.Horde.HordeActive && s.Horde.Round == 1, "la primera horda cae");
            player.Wait(0.4f); Shoot("dia_17_horda_superada");
            Expect(Player.Reads("Horda superada"), "se dice que la horda quedó atrás, sin hablar del amanecer");
            Expect(Mathf.Abs(ForestSky.Clock - started - (seconds + 0.4f) / ForestDay.SecondsPerHour) < 0.05f, $"en {seconds} segundos pasaron {(ForestSky.Clock - started) * 60f:0} minutos del bosque, los que tocaban");
            Expect(most < 1f && jump < 0.05f, $"nada cambia de golpe: la luz gira como mucho {most:0.00} grados y la oscuridad {jump:0.000} en un cuarto de segundo");

            // Now the rest of the day, hour by hour.
            void See(float hour, string name, DayPart part)
            {
                HoldHorde(s, 170f);
                s.Player.Heal(100f);
                s.Movement.Teleport(camp);
                GoToHour(hour);
                player.Wait(0.4f);
                Expect(ForestDay.PartOf(ForestSky.Clock) == part && Player.Reads(ForestDay.NameOf(part)), "a las " + hour + " el reloj dice " + ForestDay.NameOf(part));
                Shoot("dia_" + name);
            }
            // The fog of the horde leaves little by little.
            Live(27f, () => HoldHorde(s, 170f));
            See(19.3f, "19_rojo", DayPart.Dusk);
            See(20.15f, "20_azul", DayPart.Night);
            Live(3.5f, () => HoldHorde(s, 170f));
            Expect(Player.Reads("Cae la noche"), "se avisa de que cae la noche");
            Shoot("dia_20_cae_la_noche");
            See(21.5f, "21_noche", DayPart.Night);
            Expect(ForestSky.Night > 0.99f, "es noche cerrada");
            See(24f, "24_luna", DayPart.Night);
            See(27.6f, "27_la_mas_oscura", DayPart.Night);
            See(29.3f, "29_alba", DayPart.Night);
            Expect(Player.Reads("Día 1"), "la noche es del día que cierra");
            See(30.4f, "30_amanece", DayPart.Dawn);
            Expect(Player.Reads("Día 2"), "amanece otro día");
            Live(3.5f, () => HoldHorde(s, 170f));
            string[] loops = Object.FindObjectsByType<AudioSource>().Where(a => a.loop && a.isPlaying && a.clip).Select(a => a.clip.name).ToArray();
            Expect(loops.Any(n => n.EndsWith(BerneoxSound.DawnAmbience)), "al amanecer cantan los pájaros, y suena " + string.Join(", ", loops));
            const string Views = "Toca el ojo: primera persona";
            for (float t = 0f; t < 14f && !Player.Reads(Views); t += 0.2f) { HoldHorde(s, 170f); player.Wait(0.2f); }
            Expect(Player.Reads(Views) && BerneoxPreferences.KnowsViews, "tras la primera horda se cuenta que hay otra vista");
            See(33f, "33_manana", DayPart.Morning);
            See(36.6f, "36_mediodia", DayPart.Noon);
            See(40f, "40_tarde", DayPart.Afternoon);

            // A guardian by day darkens it, and does not take the sun away.
            typeof(HordeCycle).GetProperty(nameof(HordeCycle.Round)).GetSetMethod(true).Invoke(s.Horde.Cycle, new object[] { 4 });
            s.Horde.StartNow();
            GoToHour(36.6f);
            Live(16f); Shoot("dia_x_guardian_de_dia");
            Expect(s.Horde.Boss != null && ForestSky.Night > 0.6f && ForestSky.Night < 0.95f, "el guardián trae su propia oscuridad");
            Expect(most < 1f && jump < 0.05f, $"tampoco aquí cambia nada de golpe: {most:0.00} grados y {jump:0.000}");

            // Whoever falls when the horde was nearly done is told so.
            for (float t = 0f; t < 90f && s.Horde.Cycle.Remaining > 1; t += 0.5f)
            {
                foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.Take(s.Horde.Cycle.Remaining - 1).ToArray()) z.TakeDamage(100000f, s.Player.transform.position, 0f);
                s.Player.Heal(100f);
                player.Wait(0.5f);
            }
            while (s.Player.IsAlive) { s.Player.TakeDamage(1000f); player.Wait(0.1f); }
            for (float t = 0f; t < 6f && !Player.Shows("Jugar otra vez"); t += 0.2f) { if (Player.Shows("No, gracias")) player.Tap("No, gracias"); player.Wait(0.2f); }
            float fell = ForestSky.Clock;
            player.Wait(3f); Shoot("dia_y_casi");
            Expect(ForestSky.Clock - fell < 0.001f, "con la partida acabada el cielo se queda quieto");
            Expect(Player.Reads("¡A 1 zombi de superar la horda!"), "se dice lo cerca que quedó");
        }
    }
}
