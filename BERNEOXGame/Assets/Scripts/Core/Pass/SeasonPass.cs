using System;
using System.Collections.Generic;

namespace Berneox.Pass
{
    /// <summary>What a level gives: billetes or a look, never both.</summary>
    public sealed class PassReward
    {
        public readonly int Level;
        /// <summary>Of the way that has to be bought.</summary>
        public readonly bool IsGold;
        public readonly int Tickets;
        public readonly Look Look;

        internal PassReward(int level, bool gold, int tickets, string look)
        {
            Level = level;
            IsGold = gold;
            Tickets = tickets;
            Look = look == null ? null : Looks.Find(look) ?? throw new ArgumentException("No existe el estilo " + look);
        }

        public string Name => Look != null ? Look.Name : Tickets == 1 ? "1 billete" : Tickets + " billetes";
        /// <summary>How it is written down once it has been collected.</summary>
        public string Key => (IsGold ? "oro-" : "libre-") + Level;
    }

    /// <summary>
    /// The pass of BERNEOX: every game gives points, the points give levels and each level gives something. There
    /// is a way for everybody and a golden one that is bought once. Everything in it is seen beforehand and nothing
    /// depends on luck. The looks only change colours, and the billetes are the same that are won by playing. It
    /// does not end on any date: whoever stops for a month finds it as it was.
    /// </summary>
    public static class SeasonPass
    {
        /// <summary>The same as the product in Google Play and in the server.</summary>
        public const string Id = "pase_1";
        public const string Name = "Noches de hoguera";
        /// <summary>What to write in Google Play to begin with, in cents of a dollar. Only whoever develops sees it.</summary>
        public const int SuggestedCents = 399;
        public const int Levels = 20;

        // Each level asks for a little more than the one before.
        private const int FirstCost = 100, CostStep = 25;

        private static readonly PassReward[] FreeWay = Way(false,
            1, "teclas_menta", null, 1, "dorso_bosque", null, 1, "chaqueta_roja", null, 2,
            null, "teclas_cielo", null, 1, "fuego_verde", null, 2, null, null, "chaqueta_azul");
        private static readonly PassReward[] GoldWay = Way(true,
            "teclas_fresa", 1, "dorso_ascua", 2, "chaqueta_bosque", 1, "teclas_lava", 2, "fuego_azul", 3,
            "dorso_luna", 1, "chaqueta_noche", 2, "teclas_aurora", 3, "dorso_oro", "teclas_oro", "fuego_violeta", "chaqueta_dorada");

        private static PassReward[] Way(bool gold, params object[] rewards)
        {
            if (rewards.Length != Levels) throw new ArgumentException("Un premio, o nada, para cada nivel");
            PassReward[] way = new PassReward[Levels];
            for (int i = 0; i < Levels; i++)
                way[i] = rewards[i] == null ? null : new PassReward(i + 1, gold, rewards[i] is int tickets ? tickets : 0, rewards[i] as string);
            return way;
        }

        /// <summary>What a level gives, or null. Levels count from 1.</summary>
        public static PassReward RewardOf(int level, bool gold) => level < 1 || level > Levels ? null : (gold ? GoldWay : FreeWay)[level - 1];

        public static IEnumerable<PassReward> Rewards(bool gold)
        {
            foreach (PassReward reward in gold ? GoldWay : FreeWay) if (reward != null) yield return reward;
        }

        /// <summary>Points from one level to the next one.</summary>
        public static int CostOf(int level) => FirstCost + CostStep * (level - 1);

        /// <summary>Points, since the beginning, that it takes to be at a level.</summary>
        public static int PointsFor(int level)
        {
            int steps = Math.Max(0, Math.Min(level, Levels));
            return steps * FirstCost + CostStep * steps * (steps - 1) / 2;
        }

        public static int LevelAt(int points)
        {
            int level = 0;
            while (level < Levels && points >= PointsFor(level + 1)) level++;
            return level;
        }

        /// <summary>How much of the way to the next level is done, from 0 to 1. At the last one it is full.</summary>
        public static float ShareAt(int points)
        {
            int level = LevelAt(points);
            return level == Levels ? 1f : (points - PointsFor(level)) / (float)CostOf(level + 1);
        }
    }
}
