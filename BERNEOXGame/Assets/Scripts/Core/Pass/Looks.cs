using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Device;

namespace Berneox.Pass
{
    /// <summary>What can change its colours. The order is saved on the phone: new ones go at the end.</summary>
    public enum LookKind
    {
        /// <summary>The keys of Piano.</summary>
        Keys,
        /// <summary>The back of the cards of Memory.</summary>
        Cards,
        /// <summary>The jacket of the survivor.</summary>
        Jacket,
        /// <summary>The campfire of the start screen.</summary>
        Fire
    }

    /// <summary>Another set of colours for something that is seen while playing. It never helps to win.</summary>
    public sealed class Look
    {
        public readonly string Id;
        public readonly LookKind Kind;
        public readonly string Name;
        /// <summary>
        /// As 0xRRGGBB. Keys: above, below, front and mark. Cards: back. Jacket: cloth. Fire: flame and light.
        /// The one that everybody has from the first day carries none: each screen knows its own.
        /// </summary>
        public readonly IReadOnlyList<int> Colors;

        public Look(string id, LookKind kind, string name, params int[] colors)
        {
            Id = id;
            Kind = kind;
            Name = name;
            Colors = colors;
        }

        public bool IsFirst => Colors.Count == 0;
    }

    public static class Looks
    {
        public static readonly IReadOnlyList<Look> All = new[]
        {
            new Look("teclas_marfil", LookKind.Keys, "Teclas de marfil"),
            new Look("teclas_menta", LookKind.Keys, "Teclas de menta", 0xD9FFF0, 0x7FDDBB, 0x3E8F78, 0x146B55),
            new Look("teclas_cielo", LookKind.Keys, "Teclas de cielo", 0xE3F4FF, 0x86C1F2, 0x4577AE, 0x1C4F8A),
            new Look("teclas_fresa", LookKind.Keys, "Teclas de fresa", 0xFFE4EC, 0xF58FB0, 0xAD4A6E, 0x8E1F4B),
            new Look("teclas_lava", LookKind.Keys, "Teclas de lava", 0xFFD98A, 0xF0643A, 0x8C2A1E, 0x5A1210),
            new Look("teclas_aurora", LookKind.Keys, "Teclas de aurora", 0xB8FFE6, 0x9A7BFF, 0x4A3AA0, 0x2B1D73),
            new Look("teclas_oro", LookKind.Keys, "Teclas de oro", 0xFFF3C0, 0xE8B23A, 0x94681A, 0x6B4408),
            new Look("teclas_luciernaga", LookKind.Keys, "Teclas de luciérnaga", 0xFAFFC9, 0xC4DE4A, 0x6F8A24, 0x43580E),

            new Look("dorso_violeta", LookKind.Cards, "Cartas violetas"),
            new Look("dorso_bosque", LookKind.Cards, "Cartas del bosque", 0x2F7A55),
            new Look("dorso_ascua", LookKind.Cards, "Cartas de ascua", 0xB2452F),
            new Look("dorso_luna", LookKind.Cards, "Cartas de luna", 0x3A5FA8),
            new Look("dorso_oro", LookKind.Cards, "Cartas de oro", 0xB98524),
            new Look("dorso_mora", LookKind.Cards, "Cartas de mora", 0x8E2F6B),

            new Look("chaqueta_violeta", LookKind.Jacket, "Chaqueta violeta"),
            new Look("chaqueta_roja", LookKind.Jacket, "Chaqueta roja", 0xC8412F),
            new Look("chaqueta_azul", LookKind.Jacket, "Chaqueta azul", 0x2F7FD0),
            new Look("chaqueta_bosque", LookKind.Jacket, "Chaqueta del bosque", 0x4E8F3C),
            new Look("chaqueta_noche", LookKind.Jacket, "Chaqueta de noche", 0x3A4152),
            new Look("chaqueta_dorada", LookKind.Jacket, "Chaqueta dorada", 0xE0A62A),
            new Look("chaqueta_nieve", LookKind.Jacket, "Chaqueta de nieve", 0xD5DEE6),

            new Look("fuego_brasa", LookKind.Fire, "Fuego de siempre"),
            new Look("fuego_verde", LookKind.Fire, "Fuego verde", 0x58E08A, 0x6CF09A),
            new Look("fuego_azul", LookKind.Fire, "Fuego azul", 0x4CA8FF, 0x6FB8FF),
            new Look("fuego_violeta", LookKind.Fire, "Fuego violeta", 0xB27CFF, 0xB98CFF),
            new Look("fuego_nieve", LookKind.Fire, "Fuego de nieve", 0xDDF4FF, 0xC9E6FF)
        };

        public static readonly int Kinds = Enum.GetValues(typeof(LookKind)).Length;

        public static Look Find(string id) => All.FirstOrDefault(l => l.Id == id);
        public static IEnumerable<Look> Of(LookKind kind) => All.Where(l => l.Kind == kind);
        public static Look First(LookKind kind) => All.First(l => l.Kind == kind && l.IsFirst);
    }

    /// <summary>The looks that this player has, and the ones being worn. They stay on the phone.</summary>
    [Serializable]
    public sealed class Wardrobe : ISaved
    {
        public List<string> owned = new List<string>();
        /// <summary>One for each kind, or empty for the first one.</summary>
        public string[] worn = new string[Looks.Kinds];

        public void Check()
        {
            owned = Saved.Names(owned, Looks.All.Count);
            owned.RemoveAll(id => Looks.Find(id) == null);
            string[] whole = new string[Looks.Kinds];
            for (int i = 0; i < whole.Length; i++)
            {
                Look look = worn != null && i < worn.Length ? Looks.Find(worn[i]) : null;
                whole[i] = look != null && (int)look.Kind == i && Has(look) ? look.Id : string.Empty;
            }
            worn = whole;
        }

        public bool Has(Look look) => look != null && (look.IsFirst || owned.Contains(look.Id));
        public Look Worn(LookKind kind) => Looks.Find(worn[(int)kind]) ?? Looks.First(kind);

        /// <summary>A new one is put on at once: nobody wants to look for it.</summary>
        public void Add(Look look)
        {
            if (look == null) return;
            if (!Has(look)) owned.Add(look.Id);
            Wear(look);
        }

        public bool Wear(Look look)
        {
            if (!Has(look)) return false;
            worn[(int)look.Kind] = look.Id;
            return true;
        }
    }
}
