using System;
using System.Collections.Generic;
using System.Linq;

namespace Berneox.Progress
{
    /// <summary>A personal goal measured from the records on this device. It never grants COINS.</summary>
    public sealed class Medal
    {
        private readonly Func<PlayerRecords, int> measure;

        public readonly string Game;
        public readonly string Title;
        public readonly string Detail;
        public readonly string Icon;
        public readonly int Target;

        public Medal(string game, string icon, string title, string detail, int target, Func<PlayerRecords, int> measure)
        {
            Game = game;
            Icon = icon;
            Title = title;
            Detail = detail;
            Target = target;
            this.measure = measure;
        }

        public int Progress(PlayerRecords records) => Math.Max(0, Math.Min(Target, measure(records)));
        public bool IsWon(PlayerRecords records) => Progress(records) >= Target;
    }

    /// <summary>Five medals for each game, from the easiest to the hardest.</summary>
    public static class Medals
    {
        public const int PerGame = 5;
        private const int QuickReaction = 450;
        private const int SteadyAccuracy = 95;
        // 4 x 4, so that luck on the smallest boards is not enough.
        private const int CleanSize = 2;

        public static readonly IReadOnlyList<Medal> All = new[]
        {
            new Medal("zombie", "moon", "Primera noche", "Juega una partida", 1, r => r.Survival.runsPlayed),
            new Medal("zombie", "memory_cabin", "Refugio firme", "Supera 3 hordas en una partida", 3, r => r.Survival.bestHordesCleared),
            new Medal("zombie", "attack", "Guardia nocturna", "Derrota a 100 zombis en total", 100, r => r.Survival.totalZombies),
            new Medal("zombie", "backpack", "Manos ocupadas", "Reúne 300 recursos en total", 300, r => r.Survival.totalResources),
            new Medal("zombie", "boss", "Cae el Coloso", "Supera 5 hordas en una partida", 5, r => r.Survival.bestHordesCleared),

            new Medal("reflex", "reflex_signal", "Primer destello", "Juega una partida", 1, r => r.ReflexGames),
            new Medal("reflex", "fire", "En racha", "Encadena 15 aciertos", 15, r => r.ReflexModes.Max(m => m.bestStreak)),
            new Medal("reflex", "marker", "Pulso firme", "Termina con el 95 % de precisión", SteadyAccuracy, r => r.ReflexModes.Max(m => m.bestAccuracy)),
            new Medal("reflex", "memory_bolt", "Relámpago", "Baja de 450 ms de reacción media", 1, r => r.ReflexModes.Any(m => m.bestReactionMs > 0 && m.bestReactionMs < QuickReaction) ? 1 : 0),
            new Medal("reflex", "clock", "Costumbre", "Juega 25 partidas", 25, r => r.ReflexGames),

            new Medal("memory", "game_memory", "Primeras parejas", "Resuelve un tablero", 1, r => r.BoardsSolved),
            new Medal("memory", "check", "Ni un fallo", "Resuelve sin fallos uno de 4 × 4 o mayor", 1, r => r.SolvedCleanly(CleanSize) ? 1 : 0),
            new Medal("memory", "clock", "Contra el reloj", "Llega al nivel 6 con límite", 6, r => r.Memory.timed.highestLevel),
            new Medal("memory", "memory_mushroom", "Cabeza llena", "Resuelve 30 tableros", 30, r => r.BoardsSolved),
            new Medal("memory", "memory_crown", "Memoria de elefante", "Llega al nivel 12 con límite", 12, r => r.Memory.timed.highestLevel),

            new Medal("trivia", "game_trivia", "Primera ronda", "Termina una partida", 1, r => r.Trivia.gamesPlayed),
            new Medal("trivia", "fire", "De carrerilla", "Acierta 8 seguidas", 8, r => r.Trivia.bestStreak),
            new Medal("trivia", "memory_leaf", "De todo un poco", "Acierta en los siete temas", 7, r => r.Trivia.hits.Count(h => h > 0)),
            new Medal("trivia", "memory_star", "Buena cabeza", "Acierta 50 preguntas en total", 50, r => r.RightAnswers),
            new Medal("trivia", "memory_crown", "Biblioteca andante", "Acierta 200 preguntas en total", 200, r => r.RightAnswers),

            new Medal("choices", "game_choices", "Primera decisión", "Termina una ronda", 1, r => r.Choices.rounds),
            new Medal("choices", "check", "Las ideas claras", "Termina 10 rondas", 10, r => r.Choices.rounds),
            new Medal("choices", "choice_vida", "Tema agotado", "Ve entero un tema", 1, r => r.TopicsCompleted),
            new Medal("choices", "fire", "Alma de la hoguera", "Termina 30 rondas", 30, r => r.Choices.rounds),
            new Medal("choices", "heart", "Sin dudas", "Ve enteros los cinco temas", 5, r => r.TopicsCompleted)
        };

        public static IEnumerable<Medal> Of(string game) => All.Where(m => m.Game == game);
        public static int Won(PlayerRecords records) => All.Count(m => m.IsWon(records));
        public static int Won(PlayerRecords records, string game) => Of(game).Count(m => m.IsWon(records));
    }
}
