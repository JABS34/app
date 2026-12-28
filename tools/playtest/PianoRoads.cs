using System.Linq;
using Berneox.Piano;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    /// <summary>The road of the piano: every landscape and the long stretches in which one turns into the next, with the light that each one brings.</summary>
    public static partial class Program
    {
        private static long Litter() => World.Garbage.Where(g => g.Key.Contains("PianoWorld") || g.Key.Contains("PianoBoard")).Sum(g => g.Value);

        private static void Road(int seed)
        {
            // Two seeds show the same with reduced motion, where nothing travels.
            BerneoxPreferences.ReducedMotion = seed > 2;
            // Somebody has already played it: a line of pennants hangs at the best mark.
            PianoLand known = new PianoLand(new PianoRoute(PianoSongs.All[0]));
            int best = (int)(known.StartOf(1) + known.EdgeOf(1) + 12);
            PianoRecords saved = new PianoRecords();
            saved.Register(new PianoResult { song = PianoSongs.All[0].Id, mode = PianoMode.Normal, score = 1, keys = 1, landscapes = 2, metres = best });
            BerneoxStorage.Save("berneox.piano.records", saved);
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
            PianoLand land = new PianoLand(game.Route);
            double speed = game.Speed;
            void Weigh()
            {
                Load.Tally load = Load.Count();
                most = System.Math.Max(most, load.Drawn); casters = System.Math.Max(casters, load.Casters);
                triangles = System.Math.Max(triangles, load.Triangles); shadows = System.Math.Max(shadows, load.ShadowTriangles);
                int pieces = World.Objects.Count(o => o.activeInHierarchy && o.name.StartsWith("Road_"));
                Expect(pieces < 42, "solo existe el trozo de camino que se ve: " + pieces + " piezas");
            }
            bool Seen(string start) => World.Objects.Any(o => o.activeInHierarchy && o.name.StartsWith(start));
            for (int number = 0; number < PianoRoute.Places + 1; number++)
            {
                PianoPlace where = PianoRoute.PlaceOf(number), next = PianoRoute.PlaceOf(number + 1);
                string name = "camino_" + (number + 1) + "_" + where;
                float before = eye.position.z;
                if (number == 1)
                {
                    Expect(Player.Reads("Récord " + best + " m"), "se lee hasta dónde se llegó la mejor vez");
                    Perform(game, hand, () => game.Metres >= best - 26);
                    Shoot("camino_record_a_a_la_vista");
                    if (seed <= 2) Expect(Seen("Road_Record"), "los banderines cuelgan en la mejor marca");
                    Perform(game, hand, () => game.Metres > best + 2);
                    PlayFor(game, hand, 0.3f, "camino_record_b_pasado");
                    Expect(Player.Reads("¡Récord!"), "al pasar por debajo se dice que es un récord");
                }
                double from = number == 0 ? 0 : land.StartOf(number) + land.EdgeOf(number), to = land.StartOf(number + 1) - land.EdgeOf(number + 1), joint = land.StartOf(number + 1), edge = land.EdgeOf(number + 1);
                double At() => game.Place * PianoLens.KeyMetres;
                Perform(game, hand, () => At() >= from + (to - from) * 0.3 && game.Keys > 5);
                Expect(game.Phase != PianoPhase.Finished, "la canción llega a cada paisaje");
                if (number > 0 && seed <= 2) Expect(eye.position.z > before, "la cámara avanza por el camino");
                PlayFor(game, hand, 0.2f, name + "_a");
                Expect(Seen("Road_" + where + "_"), "el paisaje de " + PianoRoute.NameOf(where) + " está puesto");
                Expect(game.Speed > speed || number == 0, $"va más rápido que en el paisaje anterior: {game.Speed:0.00} teclas por segundo");
                speed = game.Speed;
                Weigh();
                if (number == PianoRoute.Places) break;
                // The way into the next one: what is left of this and the first of that, in the same picture and without a step.
                long last = Litter();
                bool mixed = false;
                for (int part = 0; part < 4; part++)
                {
                    double goal = joint + edge * (part * 0.5 - 0.9);
                    Perform(game, hand, () => { long now = Litter(); each.Add(now - last); last = now; mixed |= Seen("Road_" + where + next); return At() >= goal; });
                    Shoot(name + "_" + "bcde"[part] + "_hacia_" + next);
                    Weigh();
                }
                if (seed <= 2) Expect(mixed, "entre " + PianoRoute.InPhrase(where) + " y " + PianoRoute.InPhrase(next) + " hay un tramo que es de los dos");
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
