using System;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The four helps under the answers: big, with their drawing, and always clear about which ones are left.</summary>
public sealed class TriviaHelpBar : MonoBehaviour
{
    public const float Height = 232f;
    private const float Gap = 20f;

    public static readonly string[] Names = { "50 y 50", "Otra pregunta", "Segunda oportunidad", "Vale doble" };
    public static readonly string[] Pictures = { "help_half", "help_swap", "help_again", "help_double" };
    /// <summary>What each one does, in a line.</summary>
    public static readonly string[] Meanings =
    {
        "Quita dos respuestas que no son.",
        "Cambia la pregunta por otra del mismo nivel.",
        "Un fallo no cuenta. A la segunda se gana la mitad.",
        "Se gana con tres aciertos seguidos. Una pregunta vale el doble."
    };

    private struct Tile
    {
        public Image Body, Picture, Badge;
        public LiveIcon Life;
        public Text Name;
        public Button Button;
    }

    private readonly Tile[] tiles = new Tile[TriviaGame.HelpCount];
    private readonly Image[] steps = new Image[TriviaGame.StreakForDouble];
    private BerneoxTheme theme;

    /// <param name="onTouch">Also called for the one that is still to be earned, to say how.</param>
    public static TriviaHelpBar Create(RectTransform parent, BerneoxTheme theme, float margin, float bottom, Action<TriviaHelp> onTouch)
    {
        RectTransform row = BerneoxUi.CreateRect(parent, "Helps");
        row.anchorMin = Vector2.zero;
        row.anchorMax = new Vector2(1f, 0f);
        row.pivot = new Vector2(0.5f, 0f);
        row.offsetMin = new Vector2(margin, bottom);
        row.offsetMax = new Vector2(-margin, bottom + Height);
        TriviaHelpBar bar = row.gameObject.AddComponent<TriviaHelpBar>();
        bar.theme = theme;
        for (int i = 0; i < TriviaGame.HelpCount; i++)
        {
            TriviaHelp help = (TriviaHelp)i;
            // The place is another object: the button sinks when it is touched, and the tile also pops and shakes.
            RectTransform place = BerneoxUi.CreateRect(row, "Place").Column(i, TriviaGame.HelpCount, Gap);
            Image body = BerneoxUi.CreatePanel(place, "Comodín " + Names[i], theme.Raised, 34f);
            body.rectTransform.Fill();
            // Born alive to have a canvas of its own: the one that is on moves in every frame.
            Image picture = BerneoxUi.CreatePicture(body.transform, Pictures[i], true);
            picture.rectTransform.Place(0.5f, 1f, 0f, -16f, 112f, 112f);
            Text name = BerneoxUi.CreateText(body.transform, "Name", Names[i], 34, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
            name.lineSpacing = 0.86f;
            name.rectTransform.Row(134f, 84f, 6f, 6f);
            Image badge = BerneoxUi.CreateImage(body.transform, "Badge", null, theme.Text);
            badge.preserveAspect = true;
            badge.rectTransform.Place(1f, 1f, -14f, -14f, 46f, 46f);
            Button button = BerneoxUi.MakeButton(body, () => onTouch(help));
            // Show() gives each state its colour: the button must not fade the one that is on.
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            bar.tiles[i] = new Tile { Body = body, Picture = picture, Life = picture.GetComponent<LiveIcon>(), Name = name, Badge = badge, Button = button };
        }
        for (int i = 0; i < bar.steps.Length; i++)
        {
            bar.steps[i] = BerneoxUi.CreateImage(bar.tiles[(int)TriviaHelp.Double].Body.transform, "Step", BerneoxUi.Circle, theme.Selected);
            bar.steps[i].rectTransform.Place(0.5f, 1f, (i - (bar.steps.Length - 1) * 0.5f) * 34f, -112f, 22f, 22f);
        }
        return bar;
    }

    public RectTransform TileOf(TriviaHelp help) => tiles[(int)help].Body.rectTransform;

    /// <summary>Puts every help as the game has it.</summary>
    public void Show(TriviaGame game)
    {
        for (int i = 0; i < tiles.Length; i++)
        {
            Tile tile = tiles[i];
            TriviaHelp help = (TriviaHelp)i;
            TriviaHelpState state = game.StateOf(help);
            bool isActive = state == TriviaHelpState.Active, isSpent = state == TriviaHelpState.Spent, isLocked = state == TriviaHelpState.Locked;
            bool canUse = game.CanUse(help);
            tile.Body.color = isActive ? theme.Selected : isSpent ? theme.Raised.WithAlpha(0.4f) : theme.Raised;
            tile.Picture.color = Color.white.WithAlpha(canUse || isActive ? 1f : isSpent ? 0.2f : 0.32f);
            // An active one keeps moving, so that nobody forgets that it is on.
            tile.Life.IsAlive = isActive;
            // Only the change of question can be there without being of any use.
            tile.Name.text = isActive ? "Activado" : isSpent ? "Usado" : canUse || isLocked ? Names[i] : game.HasMissed ? "Ya no se cambia" : "No hay otra";
            tile.Name.color = isActive ? theme.Highlight : canUse ? theme.Text : theme.Dim;
            tile.Badge.SetIcon(isLocked ? "lock" : "check");
            tile.Badge.enabled = isLocked || isSpent || isActive;
            tile.Badge.color = isActive ? theme.Highlight : theme.Dim;
            tile.Button.interactable = canUse || isLocked;
            tile.Body.raycastTarget = canUse || isLocked;
        }
        bool isEarned = game.StateOf(TriviaHelp.Double) != TriviaHelpState.Locked;
        for (int i = 0; i < steps.Length; i++)
        {
            steps[i].enabled = !isEarned;
            steps[i].color = i < game.Streak ? theme.Highlight : theme.Selected;
        }
    }

    /// <summary>They come up from below, and the one that has just been earned jumps in.</summary>
    public void Enter(bool isNew)
    {
        for (int i = 0; i < tiles.Length; i++)
        {
            RectTransform place = (RectTransform)tiles[i].Body.transform.parent;
            UiMotion.Arrive(place, 0f, -140f, 0.05f * i, 0.32f);
        }
        if (isNew) UiMotion.Pop(tiles[(int)TriviaHelp.Double].Picture.rectTransform, 0.3f, 0.5f);
    }
}
