using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>What the lantern can teach the survivor during a run. They are forgotten when it ends.</summary>
    public enum BoonId
    {
        Edge, QuickHands, LongArm, Boots, Endurance, Breath, Lightning, FireTrail, Fireflies, Shockwave, Frost, Bark,
        Sap, LastBreath, Fox, LongFury, KeenEye, Seeds, Magnet,
        // Born from two others that have grown enough.
        Storm, Wisps, Avalanche, ChainReaction
    }

    public enum BoonRarity { Common, Rare, Epic, Secret }

    /// <summary>One boon: its name, what each level does, and what it is born from if it is a secret one.</summary>
    public sealed class BoonInfo
    {
        public readonly BoonId Id;
        public readonly string Name;
        public readonly BoonRarity Rarity;
        /// <summary>It changes what is seen on the screen, not only a figure.</summary>
        public readonly bool IsShowy;
        public readonly BoonId First, Second;
        public readonly int FirstLevel, SecondLevel;
        private readonly string[] texts;

        public int Levels => texts.Length;
        public string Text(int level) => texts[Math.Max(1, Math.Min(Levels, level)) - 1];

        internal BoonInfo(BoonId id, string name, BoonRarity rarity, bool showy, params string[] texts)
        {
            Id = id;
            Name = name;
            Rarity = rarity;
            IsShowy = showy;
            this.texts = texts;
        }

        internal BoonInfo(BoonId id, string name, BoonId first, int firstLevel, BoonId second, int secondLevel, string text) : this(id, name, BoonRarity.Secret, true, text)
        {
            First = first;
            FirstLevel = firstLevel;
            Second = second;
            SecondLevel = secondLevel;
        }
    }

    public static class BoonCatalog
    {
        private static readonly BoonInfo[] All =
        {
            new BoonInfo(BoonId.Edge, "Filo", BoonRarity.Common, false, "Todo lo que haces daña un 15 % más.", "Todo lo que haces daña un 30 % más.", "Todo lo que haces daña un 45 % más."),
            new BoonInfo(BoonId.QuickHands, "Manos rápidas", BoonRarity.Rare, false, "Golpeas un 10 % más deprisa.", "Golpeas un 20 % más deprisa.", "Golpeas un 30 % más deprisa."),
            new BoonInfo(BoonId.LongArm, "Brazo largo", BoonRarity.Common, false, "Tus golpes llegan un poco más lejos.", "Tus golpes llegan más lejos.", "Tus golpes llegan mucho más lejos."),
            new BoonInfo(BoonId.Boots, "Botas ligeras", BoonRarity.Common, false, "Corres un 6 % más.", "Corres un 12 % más.", "Corres un 18 % más."),
            new BoonInfo(BoonId.Endurance, "Aguante", BoonRarity.Common, false, "20 puntos más de vida, y te curas.", "40 puntos más de vida, y te curas.", "60 puntos más de vida, y te curas."),
            new BoonInfo(BoonId.Breath, "Respiro", BoonRarity.Common, false, "Correr y rodar cansan un 20 % menos.", "Correr y rodar cansan un 40 % menos.", "Correr y rodar cansan un 60 % menos."),
            new BoonInfo(BoonId.Lightning, "Rayo", BoonRarity.Epic, true, "Cada 6 golpes, un rayo salta entre 2 zombis.", "Cada 5 golpes, un rayo salta entre 3 zombis.", "Cada 4 golpes, un rayo salta entre 4 zombis."),
            new BoonInfo(BoonId.FireTrail, "Estela de fuego", BoonRarity.Rare, true, "Al rodar dejas brasas que queman.", "Las brasas queman más y duran más.", "Las brasas queman mucho más."),
            new BoonInfo(BoonId.Fireflies, "Luciérnagas", BoonRarity.Epic, true, "2 luciérnagas giran a tu alrededor y golpean.", "3 luciérnagas giran a tu alrededor.", "4 luciérnagas giran a tu alrededor."),
            new BoonInfo(BoonId.Shockwave, "Onda", BoonRarity.Rare, true, "Los golpes fuertes lanzan una onda alrededor.", "La onda llega más lejos y hace más daño.", "La onda llega aún más lejos."),
            new BoonInfo(BoonId.Frost, "Escarcha", BoonRarity.Rare, true, "A quien golpeas camina un 30 % más lento.", "A quien golpeas camina un 42 % más lento.", "A quien golpeas camina un 55 % más lento."),
            new BoonInfo(BoonId.Bark, "Corteza", BoonRarity.Rare, false, "Recibes un 10 % menos de daño y lo devuelves.", "Recibes un 18 % menos y devuelves más.", "Recibes un 26 % menos y devuelves mucho más."),
            new BoonInfo(BoonId.Sap, "Savia", BoonRarity.Common, false, "Cada 10 zombis recuperas 4 de vida.", "Cada 8 zombis recuperas 5 de vida.", "Cada 6 zombis recuperas 6 de vida."),
            new BoonInfo(BoonId.LastBreath, "Último aliento", BoonRarity.Epic, false, "Una vez por partida, en lugar de caer resistes."),
            new BoonInfo(BoonId.Fox, "Amigo zorro", BoonRarity.Epic, true, "Un zorro del bosque pelea a tu lado.", "El zorro muerde más fuerte.", "El zorro muerde mucho más fuerte."),
            new BoonInfo(BoonId.LongFury, "Furia larga", BoonRarity.Rare, false, "La furia se llena antes y dura 1,5 s más.", "La furia se llena antes y dura 3 s más.", "La furia se llena antes y dura 4,5 s más."),
            new BoonInfo(BoonId.KeenEye, "Buen ojo", BoonRarity.Common, false, "Los zombis dejan más cosas a veces.", "Los zombis dejan más cosas a menudo.", "Los zombis dejan más cosas casi siempre."),
            new BoonInfo(BoonId.Seeds, "Semillas", BoonRarity.Epic, true, "Los zombis que caen estallan en esporas.", "El estallido hace más daño y llega más lejos.", "El estallido hace mucho más daño."),
            new BoonInfo(BoonId.Magnet, "Imán", BoonRarity.Common, true, "Lo que hay cerca en el suelo viene a ti.", "Viene a ti lo que hay a 6 metros.", "Viene a ti lo que hay a 10 metros."),
            new BoonInfo(BoonId.Storm, "Tormenta", BoonId.Lightning, 3, BoonId.QuickHands, 2, "Cada 3 golpes cae un rayo doble que salta entre 6 zombis."),
            new BoonInfo(BoonId.Wisps, "Fuegos fatuos", BoonId.Fireflies, 3, BoonId.FireTrail, 2, "Las luciérnagas son 6, arden y dejan fuego a su paso."),
            new BoonInfo(BoonId.Avalanche, "Avalancha", BoonId.Shockwave, 2, BoonId.Endurance, 2, "La onda es enorme y deja aturdidos a todos."),
            new BoonInfo(BoonId.ChainReaction, "Reacción en cadena", BoonId.Seeds, 2, BoonId.Edge, 3, "Los estallidos son el doble de grandes.")
        };

        public static int Count => All.Length;
        public static BoonInfo Get(BoonId id) => All[(int)id];
    }

    /// <summary>
    /// The boons of one run. Zombies leave embers, embers feed the lantern, and every time it is full the
    /// player chooses one boon out of three. The choice is always made between things that are seen, so
    /// nothing here is a surprise box, and nothing can be paid for.
    /// </summary>
    public sealed class BoonSet
    {
        /// <summary>Different boons that one survivor can carry. The secret ones take no place.</summary>
        public const int Places = 6;
        public const int Cards = 3;
        /// <summary>When there is nothing left to learn the lantern heals instead.</summary>
        public const float HealingWithoutBoons = 25f;
        private const int FirstCost = 6, CostStep = 3;
        private const int CommonWeight = 10, RareWeight = 7, EpicWeight = 4;
        // Something already begun comes up more often, so that a plan can be finished.
        private const float KnownWeight = 1.8f;

        private readonly Random random;
        private readonly int[] levels = new int[BoonCatalog.Count];
        private readonly List<BoonId> carried = new List<BoonId>();
        private readonly List<BoonId> offer = new List<BoonId>(Cards);
        private readonly List<BoonId> candidates = new List<BoonId>(BoonCatalog.Count);
        private bool hasChanged;

        public BoonSet(Random random) => this.random = random;

        /// <summary>Embers inside the lantern, and how many it holds.</summary>
        public int Embers { get; private set; }
        public int Needed => FirstCost + CostStep * Filled;
        /// <summary>Times that it has been full.</summary>
        public int Filled { get; private set; }
        /// <summary>Choices that have not been made yet.</summary>
        public int Owed { get; private set; }
        public bool CanChange => !hasChanged && offer.Count > 0;
        /// <summary>In the order in which they were learned. The secret ones are included.</summary>
        public IReadOnlyList<BoonId> Carried => carried;
        /// <summary>The cards on the table. Asking again shows the same ones until one is chosen.</summary>
        public IReadOnlyList<BoonId> Offer
        {
            get
            {
                if (Owed > 0 && offer.Count == 0) Draw();
                return offer;
            }
        }

        public event Action Changed;
        /// <summary>A boon has been learned, or has grown.</summary>
        public event Action<BoonId> Learned;

        public int LevelOf(BoonId id) => levels[(int)id];
        public bool Has(BoonId id) => levels[(int)id] > 0;

        /// <summary>Embers inside a tree, a rock or a wreck, and in a corner of the forest seen for the first time.</summary>
        public const int EmbersOfWork = 1, EmbersOfPlace = 3;

        public static int EmbersOf(ZombieKind kind)
        {
            switch (kind)
            {
                case ZombieKind.Colossus: return 20;
                case ZombieKind.Brute: return 5;
                case ZombieKind.Screamer: return 3;
                case ZombieKind.Runner:
                case ZombieKind.Bloater:
                case ZombieKind.Armed: return 2;
                default: return 1;
            }
        }

        public void AddEmbers(int amount)
        {
            if (amount <= 0) return;
            Embers += amount;
            while (Embers >= Needed)
            {
                Embers -= Needed;
                Filled++;
                Owed++;
            }
            Changed?.Invoke();
        }

        /// <summary>One choice without having to fill the lantern.</summary>
        public void Grant()
        {
            Owed++;
            Changed?.Invoke();
        }

        /// <summary>Other three cards, once in each run.</summary>
        public bool Change()
        {
            if (!CanChange) return false;
            hasChanged = true;
            var seen = new List<BoonId>(offer);
            offer.Clear();
            Draw(seen);
            Changed?.Invoke();
            return true;
        }

        public bool Take(BoonId id)
        {
            if (Owed == 0 || !offer.Contains(id)) return false;
            Owed--;
            offer.Clear();
            if (levels[(int)id]++ == 0) carried.Add(id);
            Learned?.Invoke(id);
            Changed?.Invoke();
            return true;
        }

        private const int LevelBase = 16;

        /// <summary>What has been learned, in order, as numbers that can be kept.</summary>
        public List<int> Written()
        {
            var all = new List<int>();
            foreach (BoonId id in carried) all.Add((int)id * LevelBase + LevelOf(id));
            return all;
        }

        /// <summary>Learns again what was written. Whatever could not have been learned in a run is left out.</summary>
        public void Recall(IReadOnlyList<int> written)
        {
            foreach (int entry in written)
            {
                int kind = entry / LevelBase, level = entry % LevelBase;
                if (entry < 0 || kind >= BoonCatalog.Count) continue;
                for (int i = 0; i < level && CanLearn((BoonId)kind); i++)
                {
                    if (levels[kind]++ == 0) carried.Add((BoonId)kind);
                    // The lantern asks for as much as it did.
                    Filled++;
                    Learned?.Invoke((BoonId)kind);
                }
            }
            Changed?.Invoke();
        }

        /// <summary>The player prefers to go on as it is.</summary>
        public bool Pass()
        {
            if (Owed == 0) return false;
            Owed--;
            offer.Clear();
            Changed?.Invoke();
            return true;
        }

        /// <summary>There is nothing left to learn: true once for each choice, and the survivor heals.</summary>
        public bool TryHealInstead()
        {
            if (Owed == 0 || Offer.Count > 0) return false;
            Owed--;
            Changed?.Invoke();
            return true;
        }

        /// <summary>The secret one that it can still be a half of, or null.</summary>
        public BoonInfo PartnerOf(BoonId id)
        {
            for (int i = 0; i < BoonCatalog.Count; i++)
            {
                BoonInfo secret = BoonCatalog.Get((BoonId)i);
                if (secret.Rarity != BoonRarity.Secret || Has(secret.Id) || secret.First != id && secret.Second != id) continue;
                // Without a place left for the half that is missing it would be a promise that cannot be kept.
                if (PlacesTaken + (Has(secret.First) ? 0 : 1) + (Has(secret.Second) ? 0 : 1) <= Places) return secret;
            }
            return null;
        }

        public bool CanLearn(BoonId id)
        {
            BoonInfo info = BoonCatalog.Get(id);
            if (LevelOf(id) >= info.Levels) return false;
            if (info.Rarity == BoonRarity.Secret) return LevelOf(info.First) >= info.FirstLevel && LevelOf(info.Second) >= info.SecondLevel;
            return Has(id) || PlacesTaken < Places;
        }

        private int PlacesTaken
        {
            get
            {
                int taken = 0;
                foreach (BoonId id in carried) if (BoonCatalog.Get(id).Rarity != BoonRarity.Secret) taken++;
                return taken;
            }
        }

        private void Draw(List<BoonId> seen = null)
        {
            candidates.Clear();
            for (int i = 0; i < BoonCatalog.Count; i++)
            {
                var id = (BoonId)i;
                if (!CanLearn(id)) continue;
                // A secret that is ready is always on the table.
                if (BoonCatalog.Get(id).Rarity == BoonRarity.Secret && offer.Count < Cards) offer.Add(id);
                else if (seen == null || !seen.Contains(id)) candidates.Add(id);
            }
            // The first ones have to be seen working: at least one that lights up the forest.
            if (carried.Count < 2 && offer.Count < Cards) Pick(true);
            while (offer.Count < Cards && candidates.Count > 0) Pick(false);
            // With almost everything learned, what was seen before is better than an empty place.
            for (int i = 0; seen != null && i < seen.Count && offer.Count < Cards; i++) if (!offer.Contains(seen[i])) offer.Add(seen[i]);
        }

        private void Pick(bool showy)
        {
            float total = 0f;
            foreach (BoonId id in candidates) total += WeightOf(id, showy);
            if (total <= 0f) return;
            float left = (float)random.NextDouble() * total;
            for (int i = 0; i < candidates.Count; i++)
            {
                float weight = WeightOf(candidates[i], showy);
                left -= weight;
                if (weight <= 0f || left > 0f && i < candidates.Count - 1) continue;
                offer.Add(candidates[i]);
                candidates.RemoveAt(i);
                return;
            }
        }

        private float WeightOf(BoonId id, bool showy)
        {
            BoonInfo info = BoonCatalog.Get(id);
            if (showy && !info.IsShowy) return 0f;
            float weight = info.Rarity == BoonRarity.Epic ? EpicWeight : info.Rarity == BoonRarity.Rare ? RareWeight : CommonWeight;
            return Has(id) ? weight * KnownWeight : weight;
        }

        // ---- What they do -----------------------------------------------------------------------

        /// <summary>Damage of a blow, a bolt or a burst with everything that has been learned.</summary>
        public float Power => 1f + 0.15f * LevelOf(BoonId.Edge);
        public float CooldownShare => 1f - 0.1f * LevelOf(BoonId.QuickHands);
        public float ExtraReach => 0.22f * LevelOf(BoonId.LongArm);
        public float PaceShare => 1f + 0.06f * LevelOf(BoonId.Boots);
        public float ExtraHealth => 20f * LevelOf(BoonId.Endurance);
        public float EffortShare => 1f - 0.2f * LevelOf(BoonId.Breath);
        /// <summary>Share of the damage of a zombie that arrives.</summary>
        public float DamageTaken => 1f - Pick(BoonId.Bark, 0.1f, 0.18f, 0.26f);
        public float DamageReturned => Pick(BoonId.Bark, 6f, 10f, 16f) * Power;

        /// <summary>Blows that have to land for a bolt to fall. Zero without it.</summary>
        public int BoltEvery => Has(BoonId.Storm) ? 3 : Has(BoonId.Lightning) ? 7 - LevelOf(BoonId.Lightning) : 0;
        public int BoltJumps => Has(BoonId.Storm) ? 6 : 1 + LevelOf(BoonId.Lightning);
        public float BoltDamage => (Has(BoonId.Storm) ? 26f : Pick(BoonId.Lightning, 9f, 13f, 18f)) * Power;

        public float TrailDamage => Pick(BoonId.FireTrail, 4f, 6f, 9f) * Power;
        public float TrailSeconds => 1.8f + 0.5f * LevelOf(BoonId.FireTrail);

        public int FireflyCount => Has(BoonId.Wisps) ? 6 : Has(BoonId.Fireflies) ? 1 + LevelOf(BoonId.Fireflies) : 0;
        public float FireflyDamage => (Has(BoonId.Wisps) ? 14f : Pick(BoonId.Fireflies, 5f, 7f, 9f)) * Power;

        public float WaveRadius => Has(BoonId.Avalanche) ? 5f : Pick(BoonId.Shockwave, 2.4f, 2.9f, 3.4f);
        public float WaveDamage => (Has(BoonId.Avalanche) ? 26f : Pick(BoonId.Shockwave, 8f, 12f, 17f)) * Power;

        /// <summary>Share of its pace that whoever has been hit keeps.</summary>
        public float FrostPace => Has(BoonId.Frost) ? Pick(BoonId.Frost, 0.7f, 0.58f, 0.45f) : 1f;

        public int SapEvery => Has(BoonId.Sap) ? 12 - 2 * LevelOf(BoonId.Sap) : 0;
        public float SapHealing => 3f + LevelOf(BoonId.Sap);
        public float FoxBite => Pick(BoonId.Fox, 9f, 15f, 22f) * Power;
        public float FurySeconds => FuryMeter.Seconds + 1.5f * LevelOf(BoonId.LongFury);
        public float FuryGain => 1f + 0.2f * LevelOf(BoonId.LongFury);
        public float LootChance => Pick(BoonId.KeenEye, 0.35f, 0.6f, 0.9f);
        public float SeedRadius => Has(BoonId.ChainReaction) ? 4.2f : Pick(BoonId.Seeds, 1.8f, 2.1f, 2.4f);
        public float SeedDamage => (Has(BoonId.ChainReaction) ? 30f : Pick(BoonId.Seeds, 9f, 14f, 21f)) * Power;
        public float MagnetRadius => Pick(BoonId.Magnet, 3.5f, 6f, 10f);

        private float Pick(BoonId id, float first, float second, float third)
        {
            int level = LevelOf(id);
            return level == 0 ? 0f : level == 1 ? first : level == 2 ? second : third;
        }
    }
}
