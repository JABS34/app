using System.Linq;
using Berneox.Survival;
using UnityEngine;

namespace Berneox.Playtest
{
    /// <summary>A whole day of the forest, from the first morning to the second noon: the light, the clock and the sounds.</summary>
    public static partial class Program
    {
        private static void WholeDay()
        {
            Enter();
            SurvivalSession s = SurvivalSession.Current;
            Vector3 camp = SurvivalWorld.YardCenter + new Vector3(3f, 1.05f, 9f);
            s.Movement.Teleport(camp);
            player.Wait(0.4f);
            Shoot("dia_00_empieza");
            Expect(Player.Reads("Día 1") && Player.Reads("Mañana"), "la partida empieza una mañana, y el reloj lo dice");
            Vector3 way = ForestSky.LightWay;
            float last = ForestSky.Clock, most = 0f;
            void Until(float hours)
            {
                for (float t = 0f; t < 200f && ForestSky.Clock < hours; t += 0.25f)
                {
                    // Somebody comes ahead of the first horde, and nobody fights here.
                    s.Player.Heal(100f);
                    player.Wait(0.25f);
                    Expect(ForestSky.Clock >= last, "el cielo nunca va hacia atrás");
                    // Shadows turn little by little, or one light goes out before the other comes.
                    float turn = (float)System.Math.Acos(Mathf.Clamp(Vector3.Dot(way, ForestSky.LightWay), -1f, 1f)) * Mathf.Rad2Deg, light = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional).intensity;
                    if (light > 0.12f && !s.Horde.HordeActive && s.Horde.Round == 0) most = System.Math.Max(most, turn);
                    way = ForestSky.LightWay;
                    last = ForestSky.Clock;
                }
                s.Movement.Teleport(camp);
                player.Wait(0.05f);
            }
            foreach (float hour in new[] { 12.6f, 15.4f, 17.7f, 19.3f })
            {
                Until(hour);
                Shoot($"dia_{hour:00}_{ForestDay.PartOf(ForestSky.Clock)}");
                Expect(Player.Reads(ForestDay.NameOf(ForestDay.PartOf(ForestSky.Clock))), "el reloj dice qué parte del día es");
            }
            Expect(most < 3f, $"las sombras giran despacio: como mucho {most:0.0} grados en un cuarto de segundo");
            Until(20f);
            Expect(s.Horde.HordeActive, "la horda llega al ponerse el sol");
            Until(20.4f); Shoot("dia_20_azul");
            Until(21f); Shoot("dia_21_noche");
            Expect(ForestSky.Night > 0.99f && Player.Reads("Noche"), "es noche cerrada");
            float before = ForestSky.Clock;
            player.Wait(1.5f);
            Expect(Mathf.Abs(ForestSky.Clock - before) < 0.02f, "la noche no avanza sola");
            bool half = false;
            while (s.Horde.HordeActive)
            {
                foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.Take(1).ToArray()) z.TakeDamage(1000f, s.Player.transform.position, 0f);
                s.Player.Heal(100f);
                player.Wait(0.8f);
                if (!half && s.Horde.HordeActive && s.Horde.Cycle.Defeated > 0) { half = true; Expect(ForestSky.Clock > before + 0.2f, "cada zombi que cae acerca el amanecer"); Shoot("dia_24_luna"); }
            }
            Until(29.5f); Shoot("dia_29_alba");
            Until(30.4f); Shoot("dia_30_amanece");
            Expect(Player.Reads("Día 2") && Player.Reads("Amanecer"), "amanece otro día");
            player.Wait(2f);
            string[] loops = Object.FindObjectsByType<AudioSource>().Where(a => a.loop && a.isPlaying && a.clip).Select(a => a.clip.name).ToArray();
            Expect(loops.Any(n => n.EndsWith(BerneoxSound.DawnAmbience)), "al amanecer cantan los pájaros, y suena " + string.Join(", ", loops));
            const string Views = "Toca el ojo: primera persona";
            for (float t = 0f; t < 12f && !Player.Reads(Views); t += 0.2f) player.Wait(0.2f);
            Expect(Player.Reads(Views) && BerneoxPreferences.KnowsViews, "en el primer amanecer se cuenta que hay otra vista");
            player.Wait(0.3f); Shoot("dia_30_otra_vista");
            Until(33f); Shoot("dia_33_manana");
            // Whoever does not want to wait sees the day go by quickly.
            float hours = ForestSky.Clock;
            if (Player.Shows("Start Horde")) player.Tap("Start Horde");
            else s.Horde.StartNow();
            player.Wait(1.2f); Shoot("dia_x_deprisa");
            Expect(ForestSky.Clock > hours + 2f && ForestSky.Clock < 24f + 20f, "llamar a la horda hace correr el día");
            player.Wait(7f);
            Expect(ForestSky.Night > 0.99f, "y enseguida es de noche");
            // Whoever falls when the dawn was nearly there is told so.
            for (float t = 0f; t < 90f && s.Horde.Cycle.Remaining > 1; t += 0.5f)
            {
                foreach (PrototypeZombieEnemy z in s.Horde.ActiveZombies.Take(s.Horde.Cycle.Remaining - 1).ToArray()) z.TakeDamage(1000f, s.Player.transform.position, 0f);
                s.Player.Heal(100f);
                player.Wait(0.5f);
            }
            while (s.Player.IsAlive) { s.Player.TakeDamage(1000f); player.Wait(0.1f); }
            for (float t = 0f; t < 6f && !Player.Shows("Jugar otra vez"); t += 0.2f) { if (Player.Shows("No, gracias")) player.Tap("No, gracias"); player.Wait(0.2f); }
            player.Wait(3f); Shoot("dia_y_casi");
            Expect(Player.Reads("¡A 1 zombi del amanecer!"), "se dice lo cerca que quedó el amanecer");
        }
    }
}
