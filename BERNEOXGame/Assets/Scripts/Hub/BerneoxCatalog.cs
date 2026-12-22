using System.Collections.Generic;

/// <summary>A game as the catalog shows it. Without a scene it is still only planned.</summary>
public sealed class BerneoxGame
{
    public readonly string Id;
    public readonly string Title;
    public readonly string Summary;
    public readonly string Detail;
    public readonly string Icon;
    public readonly string Scene;

    public BerneoxGame(string id, string title, string summary, string detail, string icon, string scene = null)
    {
        Id = id;
        Title = title;
        Summary = summary;
        Detail = detail;
        Icon = icon;
        Scene = scene;
    }

    public bool IsPlayable => Scene != null;
}

public static class BerneoxCatalog
{
    /// <summary>The order is the one shown on screen; the first game is selected at start.</summary>
    public static readonly IReadOnlyList<BerneoxGame> Games = new[]
    {
        new BerneoxGame("zombie", "Zombie Survival", "Recolecta, construye y resiste cada horda",
            "En desarrollo. Se juega sin conexión y en horizontal.", "game_zombie", "ZombiePrototype"),
        new BerneoxGame("reflex", "Reflex", "Velocidad y precisión",
            "Toca la señal en cuanto aparezca. Sin conexión.", "game_reflex", "Reflex"),
        new BerneoxGame("memory", "Memory", "Memoria y patrones",
            "Encuentra las parejas en tableros cada vez mayores.", "game_memory"),
        new BerneoxGame("trivia", "Trivia", "Preguntas para aprender",
            "Preguntas con respuesta explicada, por temas.", "game_trivia"),
        new BerneoxGame("choices", "¿Qué prefieres?", "Decisiones para compartir",
            "Elige entre dos opciones y comenta el resultado.", "game_choices")
    };
}
