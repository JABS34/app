using System;
using System.Collections.Generic;

/// <summary>A game as the catalog shows it. Without a scene it is still only planned.</summary>
public sealed class BerneoxGame
{
    public readonly string Id;
    public readonly string Title;
    /// <summary>For narrow places.</summary>
    public readonly string ShortTitle;
    public readonly string Summary;
    public readonly string Detail;
    public readonly string Icon;
    public readonly string Scene;
    private readonly Func<bool> isReady;

    public BerneoxGame(string id, string title, string summary, string detail, string icon, string scene = null, Func<bool> isReady = null, string shortTitle = null)
    {
        Id = id;
        Title = title;
        ShortTitle = shortTitle ?? title;
        Summary = summary;
        Detail = detail;
        Icon = icon;
        Scene = scene;
        this.isReady = isReady;
    }

    public bool IsPlayable => Scene != null && (isReady == null || isReady());
}

public static class BerneoxCatalog
{
    /// <summary>The order is the one shown on screen; the first game is selected at start.</summary>
    public static readonly IReadOnlyList<BerneoxGame> Games = new[]
    {
        new BerneoxGame("zombie", "Zombie Survival", "Recolecta, construye y resiste cada horda",
            "En desarrollo. Se juega sin conexión y en horizontal.", "game_zombie", "ZombiePrototype", shortTitle: "Zombie"),
        new BerneoxGame("reflex", "Reflex", "Velocidad y precisión",
            "Toca la señal en cuanto aparezca. Sin conexión.", "game_reflex", "Reflex"),
        new BerneoxGame("memory", "Memory", "Memoria y patrones",
            "Tableros cada vez mayores. Sin conexión.", "game_memory", "Memory"),
        new BerneoxGame("trivia", "Trivia", "Preguntas para aprender",
            "Siete temas, con respuesta explicada. Sin conexión.", "game_trivia", "Trivia", () => TriviaScreen.IsReady),
        new BerneoxGame("choices", "¿Qué prefieres?", "Decisiones para compartir",
            "Dos opciones y ninguna mala. Sin conexión.", "game_choices", "Choices", () => ChoicesScreen.IsReady, "Prefieres")
    };
}
