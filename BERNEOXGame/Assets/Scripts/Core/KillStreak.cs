using System;

namespace Berneox.Survival
{
    /// <summary>Zombies that fall one after another. Each one is worth more than the one before.</summary>
    public sealed class KillStreak
    {
        /// <summary>Seconds to bring down the next one.</summary>
        public const float Window = 4.5f;
        /// <summary>From here on a streak is shown and gives style points.</summary>
        public const int First = 3;
        /// <summary>The most that one zombie can add, which is what it is worth by itself.</summary>
        public const int MostPerZombie = 10;

        private static readonly (int From, string Word)[] Words =
        {
            (3, "¡Bien!"), (5, "¡Racha!"), (8, "¡Imparable!"), (12, "¡Arrasas!"), (18, "¡Tormenta humana!"), (25, "¡Leyenda del bosque!")
        };

        private float left;

        public int Count { get; private set; }
        public int Best { get; private set; }
        /// <summary>Style points of the whole run.</summary>
        public int Style { get; private set; }
        public bool IsShown => Count >= First;
        /// <summary>From 1 to 0: the time left to go on with it.</summary>
        public float Remaining => Math.Max(0f, left / Window);
        public string Word
        {
            get
            {
                string word = string.Empty;
                foreach ((int from, string text) in Words) if (Count >= from) word = text;
                return word;
            }
        }

        /// <summary>Counts one more. True when it deserves a new word.</summary>
        public bool Add()
        {
            Count++;
            left = Window;
            Best = Math.Max(Best, Count);
            if (Count >= First) Style += Math.Min(MostPerZombie, Count - First + 2);
            foreach ((int from, string _) in Words) if (Count == from) return true;
            return false;
        }

        public void Tick(float delta)
        {
            if (Count == 0) return;
            left -= delta;
            if (left <= 0f) Count = 0;
        }
    }
}
