using System;
using System.Linq;
using Berneox.Piano;
using UnityEngine;

namespace Berneox.Playtest
{
    /// <summary>The part of the session of Piano that goes after a fever: golden keys, the line, the fire, its end and a slip that it forgives.</summary>
    public static partial class Program
    {
        /// <summary>A lane where a finger would be a mistake now. A key that is already in sight may be touched early.</summary>
        private static int Free(PianoGame game)
        {
            for (int lane = 0; lane < PianoGame.Lanes; lane++) if (game.Falling.All(k => k.Lane != lane || k.Start > game.Place + PianoGame.Above || k.End < game.Place - 0.8)) return lane;
            return -1;
        }

        private static bool Comes(PianoGame game, Func<FallingKey, bool> which, double near) => game.Falling.Any(k => !k.IsTouched && which(k) && k.Start - game.Place < near);

        /// <summary>Plays on for some seconds, and takes a picture then.</summary>
        private static void PlayFor(PianoGame game, System.Random hand, float seconds, string picture = null)
        {
            float end = Time.unscaledTime + seconds;
            Perform(game, hand, () => Time.unscaledTime >= end);
            if (picture != null) Shoot(picture);
        }

        private static bool IsDouble => UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Graphic>().Any(g => g.name == "Double");

        /// <summary>Waits for a golden key and touches it on the line.</summary>
        private static void SeeGold(PianoGame game, System.Random hand)
        {
            Perform(game, hand, () => Comes(game, k => k.IsGolden, 1.6));
            Shoot("piano_f1_dorada");
            int caught = game.Golden;
            double line = game.Fever.Charge;
            Perform(game, hand, () => game.Golden > caught);
            Expect(game.Fever.Charge - line >= PianoFever.PerGolden, "una tecla dorada tocada a tiempo llena la línea de golpe");
            PlayFor(game, hand, 0.12f, "piano_f1b_dorada");
        }

        /// <summary>Lights the first fever with the fingers on the keys and keeps it until it goes out by itself.</summary>
        private static void KeepFever(PianoGame game, System.Random hand)
        {
            bool spark = false, full = false;
            int sounds = Strings(), touched = game.Keys;
            Perform(game, hand, () =>
            {
                if (!spark && Comes(game, k => k.IsSpark, 1.7)) { spark = true; full = game.Fever.IsFull; Shoot("piano_f2_chispa"); }
                return game.Fever.IsOn;
            });
            Expect(spark && full, "con la línea llena, la tecla que enciende la fiebre se ve venir");
            Expect(Player.Reads("¡Fiebre!") && IsDouble, "la fiebre se anuncia, y el ×2 está junto a los puntos");
            World.Tick(1f / 60f);
            PlayFor(game, hand, 0.2f, "piano_f3_prende");
            PlayFor(game, hand, 0.35f, "piano_f4_sube");
            int points = game.Score, keys = game.Keys;
            PlayFor(game, hand, 1.4f, "piano_f5_fiebre");
            Expect(game.Fever.IsOn && game.Score - points >= (game.Keys - keys) * 2 * PianoGame.KeyPoints, $"los puntos van dobles: {game.Score - points} con {game.Keys - keys} teclas");
            Expect(Strings() - sounds > (game.Keys - touched) * 2, "cada tecla suena también una octava más arriba");
            Perform(game, hand, () => !game.Fever.IsOn);
            Expect(game.Fever.Whole == 1 && Player.Reads("¡Completa!") && !IsDouble, "aguantarla entera se celebra, y los puntos vuelven a ser sencillos");
            PlayFor(game, hand, 0.25f, "piano_f6_completa");
        }

        /// <summary>Waits for another fever and touches where there is nothing: it pays with the fever, and not with the piece.</summary>
        private static void SpendFever(PianoGame game, System.Random hand)
        {
            int fevers = game.Fever.Count, lives = game.Lives;
            Perform(game, hand, () => game.Fever.IsOn && game.Fever.Count > fevers);
            PlayFor(game, hand, 1.5f);
            Perform(game, hand, () => game.Fever.IsOn && Free(game) >= 0);
            Expect(game.Fever.IsOn, "vuelve a haber fiebre");
            Shoot("piano_f7_antes_del_fallo");
            Finger(Free(game), 0.9);
            Expect(game.Phase == PianoPhase.Waiting && game.Lives == lives && !game.Fever.IsOn, $"un fallo con fiebre apaga la fiebre y no acaba la canción: {game.Phase}, vidas {game.Lives} de {lives}, fiebre {game.Fever.IsOn}");
            player.Wait(0.12f); Shoot("piano_f8_se_apaga");
            player.Wait(0.8f); Shoot("piano_f9_salvado");
            Expect(Player.Reads("La fiebre te ha salvado: toca y sigue"), "y se dice qué ha pasado");
        }
    }
}
