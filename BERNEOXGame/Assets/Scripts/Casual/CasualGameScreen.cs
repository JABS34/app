using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// What every quick game of the catalog shares: start page, game, pause with confirmation, results
/// and the way back. A game only draws its own pages and keeps its own rules.
/// </summary>
public abstract class CasualGameScreen : MonoBehaviour
{
    protected const float Margin = 56f;
    private const string HubScene = "BERNEOXHub";
    // Time to see how the game ended, and for a hurried finger to leave the screen.
    private const float ResultsDelay = 1f;

    private enum Stage { Start, Playing, Ending, Results }

    private RectTransform safe;
    private RectTransform page;
    private GameObject pause;
    private GameObject confirm;
    private Text confirmTitle;
    private Text confirmLabel;
    private Action pending;
    private Stage stage;
    private float resultsAt;

    protected BerneoxTheme Theme { get; private set; }
    protected abstract string Title { get; }

    protected abstract void BuildStart(RectTransform page);
    protected abstract void BuildGame(RectTransform page);
    protected abstract void BuildResults(RectTransform page);
    /// <summary>Called every frame while the game runs, never during a pause.</summary>
    protected abstract void Advance();
    /// <summary>The pause is about to cover the game: hide whatever would give an advantage.</summary>
    protected abstract void Suspend();
    /// <summary>The player leaves or starts again before the end.</summary>
    protected abstract void Abandon();

    private bool IsPaused => pause.activeSelf || confirm.activeSelf;

    protected virtual void Awake()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        Theme = BerneoxTheme.Current;
        BerneoxSound.SetLoops(BerneoxSound.HubMusic, 0.22f);

        GameObject view = new GameObject("Game Camera", typeof(Camera), typeof(AudioListener));
        view.tag = "MainCamera";
        Camera lens = view.GetComponent<Camera>();
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = Theme.Background;

        RectTransform canvas = BerneoxUi.CreateCanvas(Title, new Vector2(1080f, 1920f), false, 10);
        BerneoxUi.CreateImage(canvas, "Ground", null, Theme.Background).rectTransform.Fill();
        safe = BerneoxUi.CreateSafeArea(canvas);
        BuildDialogs();
        ShowStart();
    }

    private void Update()
    {
        // Android sends its back gesture as Escape.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) GoBack();
        if (stage == Stage.Playing && !IsPaused) Advance();
        if (stage != Stage.Ending || Time.unscaledTime < resultsAt) return;
        stage = Stage.Results;
        BuildResults(NewPage());
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && stage == Stage.Playing && !IsPaused) Pause();
    }

    private void GoBack()
    {
        if (confirm.activeSelf) confirm.SetActive(false);
        else if (pause.activeSelf) Resume();
        else if (stage == Stage.Playing) Pause();
        else if (stage == Stage.Results) ShowStart();
        else if (stage == Stage.Start) Leave();
    }

    private RectTransform NewPage()
    {
        if (page != null) Destroy(page.gameObject);
        page = BerneoxUi.CreateRect(safe, "Page").Fill();
        page.SetSiblingIndex(0);
        return page;
    }

    private void ShowStart()
    {
        stage = Stage.Start;
        RectTransform content = NewPage();
        Button back = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(content, "Volver", "back", Theme.Raised, Theme.Text), Leave);
        ((RectTransform)back.transform).Place(0f, 1f, Margin - 8f, -30f, 112f, 112f);
        BerneoxUi.CreateText(content, "Title", Title, 84, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(38f, 96f, 200f, Margin);
        BuildStart(content);
    }

    /// <summary>Draws the start page again after a choice on it.</summary>
    protected void Refresh() => ShowStart();

    protected void Begin()
    {
        stage = Stage.Playing;
        RectTransform content = NewPage();
        Button button = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(content, "Pause", "pause", Theme.Raised, Theme.Text), Pause);
        ((RectTransform)button.transform).Place(1f, 1f, 8f - Margin, -30f, 112f, 112f);
        BuildGame(content);
    }

    /// <summary>Call when the rules say that the game is over.</summary>
    protected void Finish()
    {
        stage = Stage.Ending;
        resultsAt = Time.unscaledTime + ResultsDelay;
    }

    protected void Leave() => SceneManager.LoadScene(HubScene);

    // ---- Pause ---------------------------------------------------------------------------

    private void Pause()
    {
        if (stage != Stage.Playing) return;
        Suspend();
        pause.SetActive(true);
    }

    private void Resume() => pause.SetActive(false);

    private void BuildDialogs()
    {
        RectTransform card = BerneoxUi.CreateDialog(safe, "Pause Menu", 840f, 640f, out pause, Theme.Background);
        AddCardTitle(card, "Partida en pausa");
        AddCardButton(card, 160f, "Continuar", Theme.Accent, Theme.OnAccent, Resume);
        AddCardButton(card, 314f, "Empezar de nuevo", Theme.Raised, Theme.Text, () => Ask("¿Empezar de nuevo?", "Sí, empezar de nuevo", () =>
        {
            CloseDialogs();
            Abandon();
            Begin();
        }));
        AddCardButton(card, 468f, "Salir al catálogo", Theme.Raised, Theme.Text, () => Ask("¿Salir de la partida?", "Sí, salir", () =>
        {
            Abandon();
            Leave();
        }));

        RectTransform question = BerneoxUi.CreateDialog(safe, "Confirm", 840f, 580f, out confirm, Theme.Background);
        confirmTitle = AddCardTitle(question, string.Empty);
        BerneoxUi.CreateText(question, "Detail", "La partida acaba aquí. Tus récords se guardan en este dispositivo.", 38, Theme.Dim, TextAnchor.UpperLeft)
            .rectTransform.Row(136f, 110f, 48f, 48f);
        confirmLabel = AddCardButton(question, 260f, "Aceptar", BerneoxPalette.Ember, BerneoxPalette.Night, () => pending?.Invoke()).GetComponentInChildren<Text>();
        AddCardButton(question, 414f, "Cancelar", Theme.Raised, Theme.Text, () => confirm.SetActive(false));
        CloseDialogs();
    }

    private void Ask(string title, string action, Action onAccept)
    {
        confirmTitle.text = title;
        confirmLabel.text = action;
        pending = onAccept;
        confirm.SetActive(true);
    }

    private void CloseDialogs()
    {
        pause.SetActive(false);
        confirm.SetActive(false);
    }

    private Text AddCardTitle(RectTransform card, string text)
    {
        Text title = BerneoxUi.CreateText(card, "Title", text, 60, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        title.rectTransform.Row(40f, 80f, 48f, 48f);
        return title;
    }

    private static Button AddCardButton(RectTransform card, float top, string label, Color fill, Color ink, Action action)
    {
        Button button = BerneoxUi.CreateButton(card, label, fill, ink, action, 44, 36f);
        ((RectTransform)button.transform).Row(top, 130f, 48f, 48f);
        return button;
    }

    // ---- Pieces for the pages ------------------------------------------------------------

    /// <summary>Main and secondary actions, at the bottom where the thumb reaches.</summary>
    protected void AddActions(RectTransform parent, string main, Action onMain, string secondary = null, Action onSecondary = null)
    {
        float bottom = 56f;
        if (secondary != null)
        {
            PlaceAtBottom(BerneoxUi.CreateButton(parent, secondary, Theme.Raised, Theme.Text, onSecondary, 46, 36f), bottom);
            bottom += 172f;
        }
        PlaceAtBottom(BerneoxUi.CreateButton(parent, main, Theme.Accent, Theme.OnAccent, onMain, 52, 36f), bottom);
    }

    private static void PlaceAtBottom(Button button, float bottom)
    {
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Margin, bottom);
        rect.offsetMax = new Vector2(-Margin, bottom + 148f);
    }
}
