using System;
using System.Collections.Generic;

/// <summary>A game as the start screen shows it. Without a scene it is still only planned.</summary>
public sealed class BerneoxGame
{
    public readonly string Id;
    public readonly string Title;
    public readonly string Summary;
    public readonly string Icon;
    public readonly string Scene;
    private readonly Func<bool> isReady;

    public BerneoxGame(string id, string title, string summary, string icon, string scene = null, Func<bool> isReady = null)
    {
        Id = id;
        Title = title;
        Summary = summary;
        Icon = icon;
        Scene = scene;
        this.isReady = isReady;
    }

    public bool IsPlayable => Scene != null && (isReady == null || isReady());
}

public static class BerneoxCatalog
{
    /// <summary>The order is the one around the campfire; the first game is selected at start.</summary>
    public static readonly IReadOnlyList<BerneoxGame> Games = new[]
    {
        new BerneoxGame("zombie", "Zombie Survival", "Recolecta, construye y resiste cada horda", "game_zombie", "ZombiePrototype"),
        new BerneoxGame("reflex", "Reflex", "Toca la señal en cuanto aparezca", "game_reflex", "Reflex"),
        new BerneoxGame("memory", "Memory", "Encuentra las parejas antes que el reloj", "game_memory", "Memory"),
        new BerneoxGame("trivia", "Trivia", "Diez preguntas al azar, con su explicación", "game_trivia", "Trivia", () => TriviaScreen.IsReady),
        new BerneoxGame("choices", "¿Qué prefieres?", "Dos opciones y mucho que discutir", "game_choices", "Choices", () => ChoicesScreen.IsReady)
    };

    public static BerneoxGame Find(string id)
    {
        foreach (BerneoxGame game in Games) if (game.Id == id) return game;
        return null;
    }

    public static bool IsPlayable(string id) => Find(id)?.IsPlayable == true;
}
