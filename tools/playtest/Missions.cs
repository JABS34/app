using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Memory;
using Berneox.Pass;
using Berneox.Piano;
using Berneox.Progress;
using Berneox.Survival;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Berneox.Playtest
{
    public static partial class Program
    {
        /// <summary>Writes down games as after playing them, one by one, until the missions that are asked for are done. The start screen still has to look.</summary>
        internal static void FinishMissions(int most = Missions.PerDay)
        {
            PlayerRecords records = PlayerProgress.Load();
            foreach (MissionMark mark in PlayerProgress.LoadDaily().marks.Where(m => !m.done).Take(most))
                for (int turn = 0; turn < 60 && mark.Progress(records) < mark.Mission.Target; turn++) PlayedOnce(mark.Mission.Game, records, turn);
            BerneoxStorage.Save("berneox.zombie.records", records.Survival);
            BerneoxStorage.Save("berneox.piano.records", records.Piano);
            BerneoxStorage.Save("berneox.memory.records", records.Memory);
            BerneoxStorage.Save("berneox.trivia.records", records.Trivia);
            BerneoxStorage.Save("berneox.choices.records", records.Choices);
        }

        private static void PlayedOnce(string game, PlayerRecords records, int turn)
        {
            if (game == "zombie") records.Survival.Register(new RunResult { round = 2, hordesCleared = 1, zombiesDefeated = 9, secondsSurvived = 150, resourcesGathered = 14 });
            else if (game == "piano") records.Piano.Register(new PianoResult { song = PianoSongs.All.First().Id, keys = 90, rounds = 1, score = 300, bestStreak = 20 });
            else if (game == "memory") records.Memory.Register(new MemoryResult { level = turn / 2 + 1, timed = turn % 2 == 0, won = true, milliseconds = 30000, mistakes = 4 });
            else if (game == "choices") records.Choices.rounds++;
            else { records.Trivia.gamesPlayed++; records.Trivia.asked[0] += 10; records.Trivia.hits[0] += 6; }
        }

        /// <summary>Into a game, with this done meanwhile, and back to the first moment in which the start screen is seen.</summary>
        private static void Visit(Action played)
        {
            player.Tap("Memory"); player.Wait(0.6f); player.Tap("Jugar"); player.Wait(3f);
            played();
            player.Tap("Volver");
            for (float t = 0f; t < 4f && (World.SceneName != "BERNEOXHub" || SceneCurtain.IsBusy); t += 1f / 60f) World.Tick(1f / 60f);
        }

        private static string Row(string part) => Player.Plain(UnityEngine.Object.FindAnyObjectByType<MissionRow>().GetComponentsInChildren<UnityEngine.UI.Text>().First(t => t.name == part));

        /// <summary>
        /// The three missions of a day: their row and their page, changing one, going straight into a game, how they
        /// tick themselves and light the pass, the way of the days, and what happens on another day.
        /// </summary>
        private static void Misiones(int seed)
        {
            Arrive();
            PassState pass = BerneoxPass.Current;
            TicketWallet wallet = BerneoxWallet.Current;
            DailyState daily = PlayerProgress.LoadDaily();
            int today = PlayerProgress.Today;
            Shoot("mis_1_inicio");
            Expect(daily.marks.Select(m => m.id).SequenceEqual(Missions.For(today, BerneoxCatalog.IsPlayable).Select(m => m.Id)), "las tres de hoy son las de la fecha: " + string.Join(", ", daily.marks.Select(m => m.id)));
            Expect(Row("Count") == "0 de 3" && Row("Text") == daily.marks[0].Mission.Text, "el inicio enseña cuántas van y la primera");
            player.Tap("Misiones de hoy"); player.Wait(0.9f); Shoot("mis_2_pagina");
            Expect(MissionPage.IsOpen && daily.marks.All(m => Player.Reads(m.Mission.Text)), "la página enseña las tres");
            Expect(!Player.Shows("Comprar") && !Player.Shows("Ver el pase dorado"), "y no vende nada");

            // One of them does not suit.
            string[] old = daily.marks.Select(m => m.id).ToArray();
            player.Tap("Cambiar misión"); player.Wait(0.12f); Shoot("mis_3_cambia"); player.Wait(0.5f); Shoot("mis_4_cambiada");
            daily = PlayerProgress.LoadDaily();
            Expect(daily.changed && daily.marks.Count == 3 && daily.marks.Count(m => old.Contains(m.id)) == 2 && !Player.Shows("Cambiar misión"), "una se cambia por otra, y solo una al día: " + string.Join(", ", old) + " por " + string.Join(", ", daily.marks.Select(m => m.id)));
            Fingers.PressBack(); player.Wait(0.4f);
            Expect(!MissionPage.IsOpen && Player.Shows("Jugar") && Row("Count") == "0 de 3", "atrás vuelve al inicio");

            // The main action goes straight into the game of the next one.
            player.Tap("Misiones de hoy"); player.Wait(0.6f);
            BerneoxGame game = BerneoxCatalog.Find(daily.Next(PlayerProgress.Load()).Mission.Game);
            player.Tap("Jugar a " + game.Title); player.Wait(0.35f); Shoot("mis_5_directo"); player.Wait(3f);
            Expect(World.SceneName == game.Scene, "el botón entra en " + game.Title);
            BackToHub(); CollectGifts(false);

            // Part of one, and then the first one done: it is seen filling up and ticking itself, and nothing has to be waited for.
            int before = pass.points;
            Visit(() => FinishMissions(1));
            Expect(PlayerProgress.LoadDaily().missions == 1, "al volver, la primera está cumplida");
            Expect(pass.points >= before + PassSources.OfAMission.Points, "y sus puntos están en el pase");
            for (int i = 0; i < 12 && !Player.Shows("Recoger"); i++) { Shoot("mis_6_luz_" + (i + 1)); player.Wait(0.12f); }
            CollectGifts(false);
            Expect(Row("Count") == "1 de 3" && Player.Reads("Nivel " + pass.Level), "el inicio dice 1 de 3 y el nivel del pase");
            int points = pass.points;
            Visit(() => { }); player.Wait(2f); CollectGifts(false);
            Expect(pass.points == points && PlayerProgress.LoadDaily().missions == 1, "entrar y salir no la paga otra vez");

            // The other two at once, and the day.
            int tickets = wallet.Balance;
            string note = null;
            Visit(() => { FinishMissions(); note = PlayerProgress.PrizeNote(out _); });
            Expect(note.Contains("billete"), "el juego ya lo cuenta al terminar: «" + note + "»");
            Expect(!Player.Shows("Recoger"), "primero se ven cumplirse");
            for (int i = 0; i < 9 && !Player.Shows("Recoger"); i++) { Shoot("mis_7_tres_" + (i + 1)); player.Wait(0.2f); }
            for (float t = 0f; t < 3f && !Player.Shows("Recoger"); t += 0.1f) player.Wait(0.1f);
            player.Wait(0.8f); Shoot("mis_8_premio");
            Expect(Player.Reads("Las tres misiones del día"), "la tarjeta dice por qué");
            CollectGifts();
            daily = PlayerProgress.LoadDaily();
            Expect(daily.completed == 1 && daily.missions == 3 && wallet.Balance > tickets, "con las tres hay un día del camino y su billete");
            Shoot("mis_9_hechas");
            player.Tap("Misiones de hoy"); player.Wait(0.9f); Shoot("mis_10_hechas_pagina");
            Expect(Player.Shows("Volver al inicio") && !Player.Shows("Cambiar misión"), "no queda nada que hacer hoy");
            player.Tap("Volver al inicio"); player.Wait(0.4f);

            // The clock goes back and forward in one afternoon.
            points = pass.points; tickets = wallet.Balance;
            daily.day = today + 3; BerneoxStorage.Save("berneox.daily", daily);
            Visit(() => { }); player.Wait(2f);
            Expect(PlayerProgress.LoadDaily().IsDone && !Player.Shows("Recoger") && pass.points == points && wallet.Balance == tickets, "con el reloj hacia atrás no hay misiones otra vez");

            // Months later, on the fourth step: nothing has been lost, and the fifth gives a look that is not sold.
            daily = PlayerProgress.LoadDaily();
            daily.day = today - 90; daily.completed = 4; BerneoxStorage.Save("berneox.daily", daily);
            wallet.challenges = 4; BerneoxWallet.Save();
            Visit(() => { }); player.Wait(1.5f); CollectGifts(false); Shoot("mis_11_otro_dia");
            daily = PlayerProgress.LoadDaily();
            Expect(daily.day == today && daily.completed == 4 && daily.marks.Count == 3 && !daily.marks.Any(m => m.done), "tres meses después hay tres nuevas y el camino sigue en el día 4");
            player.Tap("Misiones de hoy"); player.Wait(0.9f); Shoot("mis_12_camino"); Fingers.PressBack(); player.Wait(0.4f);
            Visit(() => FinishMissions());
            for (float t = 0f; t < 5f && !Player.Shows("Recoger"); t += 0.1f) player.Wait(0.1f);
            player.Wait(0.8f); Shoot("mis_13_estilo");
            Expect(Player.Reads("Fuego de nieve") && !BerneoxPass.Wardrobe.Has(Looks.Find("fuego_nieve")), "el quinto día trae un estilo, que se da al recogerlo");
            CollectGifts();
            Expect(BerneoxPass.Wardrobe.Worn(LookKind.Fire).Id == "fuego_nieve" && BerneoxStorage.Load<Wardrobe>("berneox.wardrobe").owned.Contains("fuego_nieve"), "queda puesto y guardado");
            player.Tap("Zombie Survival"); player.Wait(2.5f); Shoot("mis_14_fuego");
            Visit(() => { }); player.Wait(2f);
            Expect(!Player.Shows("Recoger"), "y no se da otra vez");

            // Whoever does not want movement sees everything in its place at once.
            BerneoxPreferences.ReducedMotion = true;
            daily = PlayerProgress.LoadDaily(); daily.day = today - 1; BerneoxStorage.Save("berneox.daily", daily);
            Visit(() => { }); CollectGifts(false);
            Visit(() => FinishMissions(1)); player.Wait(0.4f); Shoot("mis_15_sin_movimiento");
            Expect(Row("Count") == "1 de 3" && !UnityEngine.Object.FindAnyObjectByType<MissionRow>().IsBusy && UnityEngine.Object.FindAnyObjectByType<MissionLight>() == null && Player.Reads("Nivel " + pass.Level), "con movimiento reducido no hay nada que esperar");
            BerneoxPreferences.ReducedMotion = false;
        }

        /// <summary>Out of whatever game this is, as it was just opened.</summary>
        private static void BackToHub()
        {
            if (World.SceneName == "ZombiePrototype")
            {
                Screen.Resize(2400, 1080, 100f); player.Wait(0.5f);
                player.Tap("Pause"); player.Wait(0.3f); player.Tap("Salir al inicio"); player.Wait(0.3f); player.Tap("Aceptar"); player.Wait(2f);
                Screen.Resize(1080, Tall, Tall == 1920 ? 0f : 90f); player.Wait(0.5f);
            }
            else { player.Tap("Volver"); player.Wait(2f); }
        }
    }
}
