using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;
using Berneox.Progress;
using Berneox.Wallet;

namespace Berneox.Pass
{
    /// <summary>Something that gives points for the pass each time that it is done so many times.</summary>
    public sealed class PassSource
    {
        private readonly Func<PlayerRecords, DailyState, int> total;

        /// <summary>The game, or an empty text for what is not of any of them.</summary>
        public readonly string Game;
        public readonly string Text;
        public readonly int Every;
        public readonly int Points;

        internal PassSource(string game, string text, int every, int points, Func<PlayerRecords, DailyState, int> total)
        {
            Game = game;
            Text = text;
            Every = every;
            Points = points;
            this.total = total;
        }

        /// <summary>A total that only grows while playing.</summary>
        public int Total(PlayerRecords records, DailyState daily) => total(records, daily);
    }

    public static class PassSources
    {
        public static readonly PassSource
            OfADay = new PassSource(string.Empty, "Cumplir las tres misiones de hoy", 1, 120, (_, daily) => daily.completed),
            OfAMission = new PassSource(string.Empty, "Cumplir una misión de hoy", 1, 30, (_, daily) => daily.missions);

        /// <summary>Their order is saved on the phone: new ones go at the end. A minute of any game gives more or less the same.</summary>
        public static readonly IReadOnlyList<PassSource> All = new[]
        {
            OfADay,
            new PassSource("zombie", "Aguantar un minuto en el bosque", 60, 14, (r, _) => r.Survival.totalSeconds),
            new PassSource("zombie", "Derrotar a un zombi", 1, 4, (r, _) => r.Survival.totalZombies),
            new PassSource("piano", "Tocar 10 teclas", 10, 2, (r, _) => r.Piano.totalKeys),
            new PassSource("memory", "Cada pareja de un tablero resuelto", 1, 3, (r, _) => r.PairsSolved),
            new PassSource("chess", "Hacer 5 jugadas en el tablero", 5, 12, (r, _) => r.Chess.movesMade),
            OfAMission,
            new PassSource("chess", "Resolver un mate", 1, 10, (r, _) => r.Chess.matesSolved),
            new PassSource("zombie", "Terminar un capítulo de la historia", 1, 60, (r, _) => r.Story.done)
        };
    }

    /// <summary>How the pass of this player is going. Whether the golden way is theirs is not here: it is with what was paid for.</summary>
    [Serializable]
    public sealed class PassState : ISaved
    {
        public int points;
        /// <summary>How much of each source has been turned into points.</summary>
        public int[] seen = new int[PassSources.All.Count];
        public List<string> collected = new List<string>();

        public int Level => SeasonPass.LevelAt(points);

        public void Check()
        {
            points = Saved.Count(points);
            seen = Saved.Counts(seen, PassSources.All.Count);
            collected = Saved.Names(collected, SeasonPass.Levels * 2);
        }

        /// <summary>Turns what has been played since the last time into points. Calling it twice gives nothing twice.</summary>
        /// <returns>How many more there are.</returns>
        public int Gain(PlayerRecords records, DailyState daily) => Gain(records, daily, out _);

        /// <param name="changed">There is something to save, although it may give no points.</param>
        public int Gain(PlayerRecords records, DailyState daily, out bool changed)
        {
            int before = points;
            changed = false;
            for (int i = 0; i < PassSources.All.Count; i++)
            {
                PassSource source = PassSources.All[i];
                int total = source.Total(records, daily);
                // The records were deleted: it counts from there, and nothing is taken away.
                if (total < seen[i])
                {
                    seen[i] = total;
                    changed = true;
                }
                int times = (total - seen[i]) / source.Every;
                changed |= times > 0;
                seen[i] += times * source.Every;
                points = (int)Math.Min(Saved.Most, points + (long)times * source.Points);
            }
            return points - before;
        }

        public bool HasCollected(PassReward reward) => collected.Contains(reward.Key);
        public bool CanCollect(PassReward reward, bool ownsGold) =>
            reward != null && reward.Level <= Level && (!reward.IsGold || ownsGold) && !HasCollected(reward);

        /// <summary>Everything that waits to be collected, in the order of the levels.</summary>
        public List<PassReward> Pending(bool ownsGold)
        {
            List<PassReward> waiting = new List<PassReward>();
            for (int level = 1; level <= Level; level++)
            {
                PassReward free = SeasonPass.RewardOf(level, false), gold = SeasonPass.RewardOf(level, true);
                if (CanCollect(free, ownsGold)) waiting.Add(free);
                if (CanCollect(gold, ownsGold)) waiting.Add(gold);
            }
            return waiting;
        }

        /// <summary>Gives a reward once. Returns false when it cannot be given.</summary>
        public bool TryCollect(PassReward reward, TicketWallet wallet, Wardrobe wardrobe)
        {
            if (!CanCollect(reward, wallet.OwnsPass)) return false;
            collected.Add(reward.Key);
            if (reward.Look != null) wardrobe.Add(reward.Look);
            else wallet.Give(reward.Tickets);
            return true;
        }

        /// <summary>
        /// The account remembers more than this phone, because the pass was played on another one. Its looks can
        /// be collected here too; its billetes were already given there.
        /// </summary>
        public void Remember(int elsewhere)
        {
            int before = Level;
            points = Math.Max(points, Saved.Count(elsewhere));
            for (int level = before + 1; level <= Level; level++)
                foreach (bool gold in new[] { false, true })
                {
                    PassReward reward = SeasonPass.RewardOf(level, gold);
                    if (reward != null && reward.Tickets > 0 && !HasCollected(reward)) collected.Add(reward.Key);
                }
        }
    }
}
