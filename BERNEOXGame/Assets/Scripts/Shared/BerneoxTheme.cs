using UnityEngine;

/// <summary>Colours of the portrait screens in the dark and light themes.</summary>
public sealed class BerneoxTheme
{
    public Color Background, Raised, Selected, Text, Dim, Accent, AccentText, OnAccent, OnStage, Good, Alert;
    /// <summary>Face of a playing card, and the same once it is solved. Both are pale in both themes.</summary>
    public Color Card, Solved;

    public static BerneoxTheme Current => BerneoxPreferences.DarkTheme ? Dark : Light;

    public static readonly BerneoxTheme Dark = new BerneoxTheme
    {
        Background = BerneoxPalette.Night,
        Raised = BerneoxPalette.Raised,
        Selected = BerneoxPalette.Hex(0x44307A),
        Text = BerneoxPalette.Mist,
        Dim = BerneoxPalette.Dim,
        Accent = BerneoxPalette.VioletDeep,
        AccentText = BerneoxPalette.Hex(0xB79BFF),
        OnAccent = BerneoxPalette.Mist,
        OnStage = BerneoxPalette.Mist,
        Good = BerneoxPalette.Moss,
        Alert = BerneoxPalette.Ember,
        Card = BerneoxPalette.Mist,
        Solved = BerneoxPalette.Hex(0xBFE0B4)
    };

    public static readonly BerneoxTheme Light = new BerneoxTheme
    {
        Background = BerneoxPalette.Hex(0xF5F1FC),
        Raised = BerneoxPalette.Hex(0xE6DDF6),
        Selected = BerneoxPalette.Hex(0xCDBBF0),
        Text = BerneoxPalette.Hex(0x261A3D),
        Dim = BerneoxPalette.Hex(0x5A4C74),
        Accent = BerneoxPalette.VioletDeep,
        AccentText = BerneoxPalette.VioletDeep,
        OnAccent = BerneoxPalette.Hex(0xFFFFFF),
        OnStage = BerneoxPalette.Hex(0x261A3D),
        Good = BerneoxPalette.Hex(0x3E6B33),
        Alert = BerneoxPalette.Hex(0xB3261E),
        Card = BerneoxPalette.Hex(0xFFFFFF),
        Solved = BerneoxPalette.Hex(0xD3EBCB)
    };
}
