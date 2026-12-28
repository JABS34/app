using UnityEngine;

/// <summary>
/// Colours of the portrait screens in the dark and light themes. The words reach 7 to 1 over Background, Raised and, in the
/// dark theme, Selected: tools/playtest/contrast.js measures it over what is really drawn.
/// </summary>
public sealed class BerneoxTheme
{
    /// <summary>Accent is only for the main button of each screen and for links.</summary>
    public Color Accent, OnAccent;
    /// <summary>Words that stand out without being a button: a figure, a streak, something that was won.</summary>
    public Color Highlight;
    /// <summary>The same for shapes (stars, bars, rings), which need less contrast than letters and can be more golden.</summary>
    public Color Gold;
    public Color Background, Raised, Selected, Text, Dim, Good, Alert;
    /// <summary>Links are smaller than buttons and need more contrast in the light theme.</summary>
    public Color Link;
    /// <summary>The two doors of ¿Qué prefieres? Night is the text over both.</summary>
    public Color Warm, Cold;
    /// <summary>Face of a playing card, and the same once it is solved. Both are pale in both themes.</summary>
    public Color Card, Solved;
    /// <summary>Back of a playing card.</summary>
    public Color Back;

    public static BerneoxTheme Current => BerneoxPreferences.DarkTheme ? Dark : Light;

    public static readonly BerneoxTheme Dark = new BerneoxTheme
    {
        Accent = BerneoxPalette.Flame,
        OnAccent = BerneoxPalette.Night,
        Link = BerneoxPalette.Hex(0xF0A37F),
        Highlight = BerneoxPalette.Lantern,
        Gold = BerneoxPalette.Lantern,
        Background = BerneoxPalette.Night,
        Raised = BerneoxPalette.Raised,
        Selected = BerneoxPalette.Selected,
        Text = BerneoxPalette.Mist,
        Dim = BerneoxPalette.Dim,
        Good = BerneoxPalette.Moss,
        Alert = BerneoxPalette.EmberInk,
        Warm = BerneoxPalette.Lantern,
        Cold = BerneoxPalette.Hex(0x86D6C6),
        Card = BerneoxPalette.Mist,
        Solved = BerneoxPalette.Hex(0xC6DFB2),
        Back = BerneoxPalette.Hex(0x46338F)
    };

    public static readonly BerneoxTheme Light = new BerneoxTheme
    {
        Accent = BerneoxPalette.Flame,
        OnAccent = BerneoxPalette.Night,
        Link = BerneoxPalette.Hex(0x6B260D),
        Highlight = BerneoxPalette.Hex(0x643304),
        Gold = BerneoxPalette.Hex(0xA9630F),
        Background = BerneoxPalette.Mist,
        Raised = BerneoxPalette.Hex(0xE2D5BE),
        Selected = BerneoxPalette.Hex(0xD6C6AA),
        Text = BerneoxPalette.Night,
        Dim = BerneoxPalette.Hex(0x403327),
        Good = BerneoxPalette.Hex(0x264520),
        Alert = BerneoxPalette.Hex(0x7C120C),
        Warm = BerneoxPalette.Hex(0xF2B65C),
        Cold = BerneoxPalette.Hex(0x7CC7B8),
        Card = BerneoxPalette.Hex(0xFFFBF2),
        Solved = BerneoxPalette.Hex(0xD0E3BE),
        Back = BerneoxPalette.Hex(0x6B52C8)
    };
}
