using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>A personal goal measured from the records on this device. It never grants COINS.</summary>
    public sealed class LocalAchievement
    {
        private readonly Func<RunRecords, int> measure;

        public readonly string Title;
        public readonly string Detail;
        public readonly int Target;

        public LocalAchievement(string title, string detail, int target, Func<RunRecords, int> measure)
        {
            Title = title;
            Detail = detail;
            Target = target;
            this.measure = measure;
        }

        public int Progress(RunRecords records) => Math.Max(0, Math.Min(Target, measure(records)));
        public bool IsComplete(RunRecords records) => Progress(records) >= Target;
    }

    public static class LocalAchievements
    {
        public static readonly IReadOnlyList<LocalAchievement> All = new[]
        {
            new LocalAchievement("Primera noche", "Juega una partida", 1, r => r.runsPlayed),
            new LocalAchievement("Refugio firme", "Supera 3 hordas en una partida", 3, r => r.bestHordesCleared),
            new LocalAchievement("Quince minutos", "Aguanta 15 minutos en una partida", 15, r => r.bestSeconds / 60),
            new LocalAchievement("Manos ocupadas", "Reúne 300 recursos en total", 300, r => r.totalResources),
            new LocalAchievement("Guardia nocturna", "Derrota a 100 zombis en total", 100, r => r.totalZombies)
        };
    }
}
