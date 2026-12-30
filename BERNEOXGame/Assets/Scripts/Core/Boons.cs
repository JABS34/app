using System;
using System.Collections.Generic;

namespace Berneox.Survival
{
    /// <summary>
    /// What a survivor gets better at during a run: tricks, clothes and habits, never magic. They are forgotten
    /// when it ends. The numbers are kept with a run that is left halfway, so the order does not change.
    /// </summary>
    public enum BoonId
    {
        Edge, QuickHands, LongArm, Boots, Endurance, Breath, SureBlow, Caltrops, Cook, Shove, LegBlow, ThickClothes,
        FirstAid, LastBreath, Fox, Adrenaline, KeenEye, Gatherer, PickUp,
        // Two others that have grown enough, put together.
        MasterBlow, TrapMaster, BearStrength, FieldMedic
    }

    public enum BoonRarity { Common, Rare, Epic, Combined }

    /// <summary>One boon: its name, what each level does, and what it is made of if it is a combined one.</summary>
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

        internal BoonInfo(BoonId id, string name, BoonId first, int firstLevel, BoonId second, int secondLevel, string text) : this(id, name, BoonRarity.Combined, true, text)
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
            new BoonInfo(BoonId.LongArm, "Buen alcance", BoonRarity.Common, false, "Tus golpes llegan un poco más lejos.", "Tus golpes llegan más lejos.", "Tus golpes llegan mucho más lejos."),
            new BoonInfo(BoonId.Boots, "Botas ligeras", BoonRarity.Common, false, "Corres un 6 % más.", "Corres un 12 % más.", "Corres un 18 % más."),
            new BoonInfo(BoonId.Endurance, "Aguante", BoonRarity.Common, false, "20 puntos más de vida, y te curas.", "40 puntos más de vida, y te curas.", "60 puntos más de vida, y te curas."),
            new BoonInfo(BoonId.Breath, "Buen fondo", BoonRarity.Common, false, "Correr y rodar cansan un 20 % menos.", "Correr y rodar cansan un 40 % menos.", "Correr y rodar cansan un 60 % menos."),
            new BoonInfo(BoonId.SureBlow, "Golpe certero", BoonRarity.Epic, true, "Uno de cada 6 golpes hace el doble de daño.", "Uno de cada 5 golpes hace más del doble.", "Uno de cada 4 golpes hace casi el triple."),
            new BoonInfo(BoonId.Caltrops, "Abrojos", BoonRarity.Rare, true, "Al rodar dejas clavos que hieren al pisarlos.", "Los clavos hieren más y duran más.", "Los clavos hieren mucho más."),
            new BoonInfo(BoonId.Cook, "Cocina de campaña", BoonRarity.Common, false, "La comida cura un 30 % más.", "La comida cura un 60 % más.", "La comida cura el doble."),
            new BoonInfo(BoonId.Shove, "Empujón", BoonRarity.Rare, true, "Los golpes fuertes apartan a los que tienes cerca.", "Apartas a más zombis y les haces más daño.", "Apartas a todos los que te rodean."),
            new BoonInfo(BoonId.LegBlow, "Golpe a las piernas", BoonRarity.Rare, true, "A quien golpeas camina un 30 % más lento.", "A quien golpeas camina un 42 % más lento.", "A quien golpeas camina un 55 % más lento."),
            new BoonInfo(BoonId.ThickClothes, "Ropa gruesa", BoonRarity.Rare, false, "Recibes un 10 % menos de daño.", "Recibes un 18 % menos de daño.", "Recibes un 26 % menos de daño."),
            new BoonInfo(BoonId.FirstAid, "Primeros auxilios", BoonRarity.Common, false, "Entre hordas recuperas vida poco a poco.", "Entre hordas recuperas vida más rápido.", "Entre hordas recuperas vida mucho más rápido."),
            new BoonInfo(BoonId.LastBreath, "Último aliento", BoonRarity.Epic, false, "Una vez por partida, en lugar de caer resistes."),
            new BoonInfo(BoonId.Fox, "Amigo zorro", BoonRarity.Epic, true, "Un zorro te sigue y muerde a quien se acerca.", "El zorro muerde más fuerte.", "El zorro muerde mucho más fuerte."),
            new BoonInfo(BoonId.Adrenaline, "Sangre caliente", BoonRarity.Rare, false, "La adrenalina sube antes y dura 1,5 s más.", "La adrenalina sube antes y dura 3 s más.", "La adrenalina sube antes y dura 4,5 s más."),
            new BoonInfo(BoonId.KeenEye, "Buen ojo", BoonRarity.Common, false, "Los zombis dejan más cosas a veces.", "Los zombis dejan más cosas a menudo.", "Los zombis dejan más cosas casi siempre."),
            new BoonInfo(BoonId.Gatherer, "Recolector", BoonRarity.Common, false, "Sacas 1 más cada vez que recoges material.", "Sacas 2 más cada vez que recoges material.", "Sacas 3 más cada vez que recoges material."),
            new BoonInfo(BoonId.PickUp, "Recoger al paso", BoonRarity.Common, true, "Recoges sin parar lo que hay a 2 metros.", "Recoges sin parar lo que hay a 3 metros.", "Recoges sin parar lo que hay a 4 metros."),
            new BoonInfo(BoonId.MasterBlow, "Golpe maestro", BoonId.SureBlow, 3, BoonId.QuickHands, 2, "Uno de cada 3 golpes hace el triple y derriba."),
            new BoonInfo(BoonId.TrapMaster, "Maestro de trampas", BoonId.Caltrops, 3, BoonId.LegBlow, 2, "Los clavos hieren el doble y dejan cojo a quien los pisa."),
            new BoonInfo(BoonId.BearStrength, "Fuerza de oso", BoonId.Shove, 2, BoonId.Endurance, 2, "El empujón llega lejos y tumba a todos."),
            new BoonInfo(BoonId.FieldMedic, "Médico de campaña", BoonId.FirstAid, 2, BoonId.Cook, 2, "Te recuperas también en plena horda.")
        };

        public static int Count => All.Length;
        public static BoonInfo Get(BoonId id) => All[(int)id];
    }

    /// <summary>
    /// The improvements of one run. Everything that is done gives experience, and every time there is enough the
    /// player chooses one out of three. The choice is always made between things that are seen, so nothing here
    /// is a surprise box, and nothing can be paid for.
    /// </summary>
    public sealed class BoonSet
    {
        /// <summary>Different improvements that one survivor can carry. The combined ones take no place.</summary>
        public const int Places = 6;
        public const int Cards = 3;
        /// <summary>When there is nothing left to learn it heals instead.</summary>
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

        /// <summary>Experience since the last choice, and how much the next one takes.</summary>
        public int Experience { get; private set; }
        public int Needed => FirstCost + CostStep * Filled;
        /// <summary>Times that there has been enough.</summary>
        public int Filled { get; private set; }
        /// <summary>Choices that have not been made yet.</summary>
        public int Owed { get; private set; }
        public bool CanChange => !hasChanged && offer.Count > 0;
        /// <summary>In the order in which they were learned. The combined ones are included.</summary>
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
        /// <summary>One has been learned, or has grown.</summary>
        public event Action<BoonId> Learned;

        public int LevelOf(BoonId id) => levels[(int)id];
        public bool Has(BoonId id) => levels[(int)id] > 0;

        /// <summary>Experience of finishing a tree, a rock or a wreck, and of a place seen for the first time.</summary>
        public const int OfWork = 1, OfPlace = 3;

        public static int ExperienceOf(ZombieKind kind)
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

        public void AddExperience(int amount)
        {
            if (amount <= 0) return;
            Experience += amount;
            while (Experience >= Needed)
            {
                Experience -= Needed;
                Filled++;
                Owed++;
            }
            Changed?.Invoke();
        }

        /// <summary>One choice as a gift.</summary>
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
                    // The next one takes as much as it did.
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

        /// <summary>The combined one that it can still be a half of, or null.</summary>
        public BoonInfo PartnerOf(BoonId id)
        {
            for (int i = 0; i < BoonCatalog.Count; i++)
            {
                BoonInfo joined = BoonCatalog.Get((BoonId)i);
                if (joined.Rarity != BoonRarity.Combined || Has(joined.Id) || joined.First != id && joined.Second != id) continue;
                // Without a place left for the half that is missing it would be a promise that cannot be kept.
                if (PlacesTaken + (Has(joined.First) ? 0 : 1) + (Has(joined.Second) ? 0 : 1) <= Places) return joined;
            }
            return null;
        }

        public bool CanLearn(BoonId id)
        {
            BoonInfo info = BoonCatalog.Get(id);
            if (LevelOf(id) >= info.Levels) return false;
            if (info.Rarity == BoonRarity.Combined) return LevelOf(info.First) >= info.FirstLevel && LevelOf(info.Second) >= info.SecondLevel;
            return Has(id) || PlacesTaken < Places;
        }

        private int PlacesTaken
        {
            get
            {
                int taken = 0;
                foreach (BoonId id in carried) if (BoonCatalog.Get(id).Rarity != BoonRarity.Combined) taken++;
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
                // A combined one that is ready is always on the table.
                if (BoonCatalog.Get(id).Rarity == BoonRarity.Combined && offer.Count < Cards) offer.Add(id);
                else if (seen == null || !seen.Contains(id)) candidates.Add(id);
            }
            // The first ones have to be seen working: at least one that shows in the fight.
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

        /// <summary>Damage of everything that is done, with what has been learned.</summary>
        public float Power => 1f + 0.15f * LevelOf(BoonId.Edge);
        public float CooldownShare => 1f - 0.1f * LevelOf(BoonId.QuickHands);
        public float ExtraReach => 0.22f * LevelOf(BoonId.LongArm);
        public float PaceShare => 1f + 0.06f * LevelOf(BoonId.Boots);
        public float ExtraHealth => 20f * LevelOf(BoonId.Endurance);
        public float EffortShare => 1f - 0.2f * LevelOf(BoonId.Breath);
        /// <summary>Share of the damage of a zombie that arrives.</summary>
        public float DamageTaken => 1f - Pick(BoonId.ThickClothes, 0.1f, 0.18f, 0.26f);

        /// <summary>Blows that have to land for one to be a sure one. Zero without it.</summary>
        public int SureEvery => Has(BoonId.MasterBlow) ? 3 : Has(BoonId.SureBlow) ? 7 - LevelOf(BoonId.SureBlow) : 0;
        /// <summary>What a sure blow is worth, in blows.</summary>
        public float SureShare => Has(BoonId.MasterBlow) ? 3f : 1f + Pick(BoonId.SureBlow, 1f, 1.35f, 1.75f);

        public float NailDamage => Pick(BoonId.Caltrops, 7f, 11f, 16f) * (Has(BoonId.TrapMaster) ? 2f : 1f) * Power;
        public float NailSeconds => 5f + 2f * LevelOf(BoonId.Caltrops);

        public float FoodShare => 1f + Pick(BoonId.Cook, 0.3f, 0.6f, 1f);

        public float ShoveRadius => Has(BoonId.BearStrength) ? 4.6f : Pick(BoonId.Shove, 2.4f, 2.9f, 3.4f);
        public float ShoveDamage => (Has(BoonId.BearStrength) ? 26f : Pick(BoonId.Shove, 8f, 12f, 17f)) * Power;

        /// <summary>Share of its pace that whoever has been hit in the legs keeps.</summary>
        public float LimpPace => Has(BoonId.LegBlow) ? Pick(BoonId.LegBlow, 0.7f, 0.58f, 0.45f) : 1f;

        /// <summary>Health that comes back every second between hordes, and in the middle of one.</summary>
        public float RestHealing => Pick(BoonId.FirstAid, 0.35f, 0.6f, 0.9f);
        public float FightHealing => Has(BoonId.FieldMedic) ? RestHealing : 0f;

        public float FoxBite => Pick(BoonId.Fox, 9f, 15f, 22f) * Power;
        public float FurySeconds => FuryMeter.Seconds + 1.5f * LevelOf(BoonId.Adrenaline);
        public float FuryGain => 1f + 0.2f * LevelOf(BoonId.Adrenaline);
        public float LootChance => Pick(BoonId.KeenEye, 0.35f, 0.6f, 0.9f);
        /// <summary>Added to every handful of wood, stone, fibre or scrap that is worked for.</summary>
        public int ExtraGathered => LevelOf(BoonId.Gatherer);
        public float PickUpRadius => Pick(BoonId.PickUp, 2f, 3f, 4f);

        private float Pick(BoonId id, float first, float second, float third)
        {
            int level = LevelOf(id);
            return level == 0 ? 0f : level == 1 ? first : level == 2 ? second : third;
        }
    }
}
