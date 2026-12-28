using System.Linq;
using Berneox.Piano;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    /// <summary>The road of the piano: every landscape and the gates between them, with the light that each one brings.</summary>
    public static partial class Program
    {
        private static long Litter() => World.Garbage.Where(g => g.Key.Contains("PianoWorld") || g.Key.Contains("PianoBoard")).Sum(g => g.Value);

        private static void Road(int seed)
        {
            // Two seeds show the same with reduced motion, where nothing travels.
            BerneoxPreferences.ReducedMotion = seed > 2;
            Arrive();
            player.Tap("Piano"); player.Wait(1.5f); player.Tap("Jugar"); player.Wait(3f);
            player.Tap("Empezar"); player.Wait(0.35f); Shoot("camino_0_a_levantarse");
            player.Wait(0.5f); Shoot("camino_0_b_levantarse"); player.Wait(1.4f);
            PianoGame game = Rules<PianoScreen, PianoGame>();
            System.Random hand = new System.Random(seed);
            Transform eye = Camera.main.transform;
            int most = 0, casters = 0;
            System.Collections.Generic.List<long> each = new System.Collections.Generic.List<long>();
            long triangles = 0, shadows = 0, garbage = Litter(), frames = World.Frame;
            for (int number = 0; number < PianoRoute.Places + 1; number++)
            {
                string name = "camino_" + (number + 1) + "_" + PianoRoute.PlaceOf(number);
                float before = eye.position.z;
                Perform(game, hand, () => game.Landscape >= number);
                Expect(game.Phase != PianoPhase.Finished, "la canción llega a cada paisaje");
                if (number > 0)
                {
                    PlayFor(game, hand, 0.9f, name + "_a_llega");
                    if (seed <= 2) Expect(eye.position.z > before, "la cámara avanza por el camino");
                }
                PlayFor(game, hand, number == 0 ? 4f : 3.6f, name + "_b");
                GameObject[] seen = World.Objects.Where(o => o.activeInHierarchy && o.name.StartsWith("Road_")).ToArray();
                Expect(seen.Any(o => o.name.StartsWith("Road_" + PianoRoute.PlaceOf(number))), "el paisaje de " + PianoRoute.NameOf(PianoRoute.PlaceOf(number)) + " está puesto");
                Expect(seen.Length < 42, "solo existe el trozo de camino que se ve: " + seen.Length + " piezas");
                Load.Tally load = Load.Count();
                most = System.Math.Max(most, load.Drawn); casters = System.Math.Max(casters, load.Casters);
                triangles = System.Math.Max(triangles, load.Triangles); shadows = System.Math.Max(shadows, load.ShadowTriangles);
                double end = game.Route.StartOf(number + 1);
                // The next one is seen from here before getting to it.
                long last = Litter();
                Perform(game, hand, () => { long now = Litter(); each.Add(now - last); last = now; return end - game.Place < 5 || game.Landscape > number; });
                if (number < PianoRoute.Places) Shoot(name + "_c_puerta");
            }
            each.Sort();
            Log($"camino: hasta {most} objetos y {triangles / 1000} mil triángulos a la vez, más {casters} sombras con {shadows / 1000} mil; {each[each.Count / 2]} bytes en un fotograma corriente y {(Litter() - garbage) / (float)(World.Frame - frames):0} de media con las piezas que se ponen");
            // A fever would forgive it.
            Perform(game, hand, () => !game.Fever.IsOn && Free(game) >= 0);
            Finger(Free(game), 0.9);
            Expect(game.Phase == PianoPhase.Finished, "el fallo termina la partida");
            player.Wait(3.5f);
            if (Player.Shows("No, gracias")) { Shoot("camino_x_seguir"); player.Tap("No, gracias"); }
            player.Wait(2f); Shoot("camino_y_resultados");
            Expect(PianoScreen.LoadRecords().landscapes == PianoRoute.Places, "quedan apuntados los ocho paisajes");
            Fingers.PressBack(); player.Wait(0.6f); Shoot("camino_z_inicio");
            Expect(!World.Objects.Any(o => o.activeInHierarchy && o.name.StartsWith("Road_")), "en la página de canciones el camino descansa");
            BerneoxPreferences.ReducedMotion = false;
        }
    }
}
