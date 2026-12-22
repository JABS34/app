using UnityEngine;

/// <summary>Colours of BERNEOX. Violet belongs to the brand; the rest carry one meaning each.</summary>
public static class BerneoxPalette
{
    public static readonly Color Night = Hex(0x17122B);
    public static readonly Color Raised = Hex(0x2A2144);
    public static readonly Color Outline = Hex(0x4A3E72);
    public static readonly Color Mist = Hex(0xEFEAFA);
    public static readonly Color Dim = Hex(0xBDB2DB);
    public static readonly Color Violet = Hex(0x8B5CF6);
    public static readonly Color VioletDeep = Hex(0x6E35DD);
    /// <summary>What the player can use or should do next.</summary>
    public static readonly Color Lantern = Hex(0xFFC46B);
    /// <summary>Health, and anything that is allowed.</summary>
    public static readonly Color Moss = Hex(0x9BD48C);
    /// <summary>Danger, damage, and anything that is blocked.</summary>
    public static readonly Color Ember = Hex(0xFF6B66);

    public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

    public static Color Hex(int rgb) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
}
