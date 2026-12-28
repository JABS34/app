using UnityEngine;

/// <summary>Colours of BERNEOX: a campfire at night. Each one has a single meaning.</summary>
public static class BerneoxPalette
{
    public static readonly Color Night = Hex(0x140F0B);
    public static readonly Color Raised = Hex(0x2A2019);
    public static readonly Color Selected = Hex(0x413225);
    public static readonly Color Outline = Hex(0x6B5643);
    public static readonly Color Mist = Hex(0xF1E8D8);
    public static readonly Color Dim = Hex(0xD2C4AE);
    /// <summary>Only for buttons that do the main thing, and for links. Text over it is Night.</summary>
    public static readonly Color Flame = Hex(0xD0683F);
    /// <summary>What the player can use or should do next, and what was won.</summary>
    public static readonly Color Lantern = Hex(0xFFC46B);
    /// <summary>Health, and anything that is allowed.</summary>
    public static readonly Color Moss = Hex(0x9BD48C);
    /// <summary>Strength to run and dodge.</summary>
    public static readonly Color Breath = Hex(0x8CC4C8);
    /// <summary>Danger, damage, and anything that is blocked.</summary>
    public static readonly Color Ember = Hex(0xF2555A);
    /// <summary>The same, for words: small letters need more light than a shape.</summary>
    public static readonly Color EmberInk = Hex(0xFF938E);

    public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

    public static Color Hex(int rgb) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
}
