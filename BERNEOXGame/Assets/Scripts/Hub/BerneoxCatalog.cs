using System;
using System.Collections.Generic;

/// <summary>A game as the start screen shows it. Without a scene it is still only planned.</summary>
public sealed class BerneoxGame
{
    public readonly string Id;
    public readonly string Title;
    public readonly string Summary;
    /// <summary>What it is, in a word, for a list.</summary>
    public readonly string Word;
    public readonly string Scene;
    private readonly Func<bool> isReady;

    public BerneoxGame(string id, string title, string word, string summary, string scene = null, Func<bool> isReady = null)
    {
        Id = id;
        Title = title;
        Word = word;
        Summary = summary;
        Scene = scene;
        this.isReady = isReady;
    }

    /// <summary>The drawing of the game, with its own colours.</summary>
    public string Picture => Id;
    public bool IsPlayable => Scene != null && (isReady == null || isReady());
}

public static class BerneoxCatalog
{
    /// <summary>The order is the one around the campfire; the first game is selected at start.</summary>
    public static readonly IReadOnlyList<BerneoxGame> Games = new[]
    {
        new BerneoxGame("zombie", "Zombie Survival", "zombis", "Recolecta, construye y resiste cada horda", "ZombiePrototype"),
        new BerneoxGame("piano", "Piano", "piano", "Toca las teclas mientras pasa la música", "Piano"),
        new BerneoxGame("memory", "Memory", "parejas", "Encuentra las parejas antes que el reloj", "Memory"),
        new BerneoxGame("trivia", "Trivia", "preguntas", "Diez preguntas al azar, con su explicación", "Trivia", () => TriviaScreen.IsReady),
        new BerneoxGame("choices", "¿Qué prefieres?", "decisiones", "Dos opciones y mucho que discutir", "Choices", () => ChoicesScreen.IsReady)
    };

    public static BerneoxGame Find(string id)
    {
        foreach (BerneoxGame game in Games) if (game.Id == id) return game;
        return null;
    }

    public static bool IsPlayable(string id) => Find(id)?.IsPlayable == true;
}
