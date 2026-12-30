using System;
using System.Collections;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// What every quick game of the catalog shares: start page, game, pause with confirmation, results
/// and the way back. A game only draws its own pages and keeps its own rules.
/// </summary>
public abstract partial class CasualGameScreen : MonoBehaviour
{
    protected const float Margin = 56f;
    private const string HubScene = "BERNEOXHub";
    // Time to see how the game ended, and for a hurried finger to leave the screen.
    private const float ResultsDelay = 1f;
    /// <summary>Panels let a little of what moves behind them through.</summary>
    protected const float Glass = 0.84f;

    private enum Stage { Start, Meeting, Playing, Ending, Offer, Verdict, Results }

    private RectTransform safe;
    private RectTransform page;
    private GameObject pause;
    private GameObject confirm;
    private Text pauseTitle, confirmTitle, confirmNote;
    private Text confirmLabel;
    private Button restart, exit;
    private Action pending;
    private Stage stage;
    private float resultsAt;
    /// <summary>What there is to go on with, in this game and no other.</summary>
    private SecondChance chance = new SecondChance();
    private GoOnOffer lost;
    private GoOnPanel offered;
    /// <summary>Bursts over everything.</summary>
    protected UiSparks Sparks { get; private set; }

    protected BerneoxTheme Theme { get; private set; }
    protected abstract string Title { get; }
    /// <summary>Picture that stands for the game.</summary>
    protected abstract string Picture { get; }
    /// <summary>Colours of the two lights that wander behind the pages.</summary>
    protected abstract Color UpperLight { get; }
    protected abstract Color LowerLight { get; }
    /// <summary>Drawings that float behind the pages.</summary>
    protected abstract string[] Floating { get; }

    protected abstract void BuildStart(RectTransform page);
    protected abstract void BuildGame(RectTransform page);
    protected abstract void BuildResults(RectTransform page);
    /// <summary>Called every frame while the game runs, never during a pause.</summary>
    protected abstract void Advance();
    /// <summary>Called every frame until the results appear, so that the last movement can end.</summary>
    protected virtual void Animate() { }
    /// <summary>Called every frame while the results are in sight.</summary>
    protected virtual void Linger() { }
    /// <summary>The pause is about to cover the game: hide whatever would give an advantage.</summary>
    protected abstract void Suspend();
    /// <summary>The pause is over and the game is in sight again.</summary>
    protected virtual void Resumed() { }
    /// <summary>The player leaves or starts again before the end.</summary>
    protected abstract void Abandon();
    /// <summary>The way back of Android first closes whatever a game has open over its page. False if there is nothing.</summary>
    protected virtual bool CloseInside() => false;

    private bool IsPaused => pause.activeSelf || confirm.activeSelf;

    /// <summary>What is told to whoever is about to leave.</summary>
    protected virtual string LeaveNote => "La partida acaba aquí. Tus récords se guardan en este dispositivo.";

    /// <summary>Whether it may be drawn less often while nobody touches it.</summary>
    protected virtual bool Rests => true;
    /// <summary>Whether there is a landscape behind the game, and not only interface.</summary>
    protected virtual bool HasScenery => false;
    protected Camera View { get; private set; }
    private GameObject backdrop;
    private Duel opening;

    protected virtual void Awake()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        FramePace.Begin(Rests, HasScenery);
        Time.timeScale = 1f;
        Theme = BerneoxTheme.Current;
        BerneoxSound.SetLoops(BerneoxSound.HubMusic, 0.22f);

        GameObject view = new GameObject("Game Camera", typeof(Camera), typeof(AudioListener));
        view.tag = "MainCamera";
        Camera lens = view.GetComponent<Camera>();
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = Theme.Background;
        View = lens;

        Vector2 reference = new Vector2(1080f, 1920f);
        float light = BerneoxPreferences.DarkTheme ? 0.16f : 0.2f;
        backdrop = LivingBackdrop.Create("Backdrop", 1, null, UpperLight.WithAlpha(light), LowerLight.WithAlpha(light), Theme.Text, Floating).gameObject;
        RectTransform canvas = BerneoxUi.CreateCanvas(Title, reference, 10);
        Sparks = UiSparks.Create("Bursts", reference, 20);
        safe = BerneoxUi.CreateSafeArea(canvas);
        BuildDialogs();
        Recall();
        Duel brought = BerneoxDuels.Take(Kind);
        if (brought == null) ShowStart(true);
        else opening = brought;
    }

    /// <summary>A game finishes getting ready in its own Awake. The page of a duel waits for it.</summary>
    protected virtual void Start()
    {
        if (opening != null) ShowDuel(opening);
        opening = null;
    }

    protected virtual void OnDestroy()
    {
        if (!takesRoom) DuelLink.Leave();
    }

    /// <summary>A landscape takes the place of the drawings that float behind the pages.</summary>
    protected void ShowBackdrop(bool shown) => backdrop.SetActive(shown);

    private void Update()
    {
        // Android sends its back gesture as Escape.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) GoBack();
        if (stage == Stage.Meeting && IsLive) WaitForRival();
        else if (stage == Stage.Verdict && IsLive) WaitForTheEnd();
        if (stage == Stage.Playing && !IsPaused) Advance();
        if (stage == Stage.Playing) ShowRace();
        if (stage == Stage.Playing || stage == Stage.Ending) Animate();
        else if (stage == Stage.Results) Linger();
        if (stage != Stage.Ending || Time.unscaledTime < resultsAt) return;
        if (lost != null && chance.HasOffer(RewardedAds.IsReady, BerneoxWallet.Current.Balance))
        {
            stage = Stage.Offer;
            offered = GoOnPanel.Open(safe, lost, chance, Theme, Sparks);
            lost = null;
            return;
        }
        lost = null;
        if (IsDuel && !IsMatch) ShowEnd();
        else ShowResults();
    }

    private void ShowResults()
    {
        stage = Stage.Results;
        RectTransform results = NewPage();
        BuildResults(results);
        Enter(results);
    }

    private void OnApplicationPause(bool paused)
    {
        // A match has no clock, and the other one can move meanwhile: there is nothing to stop.
        if (paused && stage == Stage.Playing && !IsPaused && !IsMatch) Pause();
    }

    private void GoBack()
    {
        // Behind the curtain the game has already been left.
        if (SceneCurtain.IsBusy || DuelPage.Back() || LegalPage.Back() || TicketShop.Close() || DuelCard.Close() || CloseInside()) return;
        if (confirm.activeSelf) confirm.SetActive(false);
        else if (pause.activeSelf) Resume();
        else if (stage == Stage.Offer) offered.GiveUp();
        else if (stage == Stage.Playing) Pause();
        else if (stage == Stage.Results) ShowStart(true);
        else if (stage == Stage.Verdict) ShowResults();
        else if (stage == Stage.Meeting && IsLive) Leave();
        else if (stage == Stage.Meeting) ShowStart(true);
        else if (stage == Stage.Start) Leave();
    }

    private RectTransform NewPage()
    {
        if (page != null) Destroy(page.gameObject);
        page = BerneoxUi.CreateRect(safe, "Page").Fill();
        page.SetSiblingIndex(0);
        return page;
    }

    /// <param name="arriving">False when a choice on the page only draws it again.</param>
    private void ShowStart(bool arriving = false)
    {
        stage = Stage.Start;
        ForgetDuel();
        RectTransform content = NewPage();
        Button back = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(content, "Volver", "back", Theme.Raised, Theme.Text), Leave).Reaching();
        ((RectTransform)back.transform).Place(0f, 1f, Margin - 8f, -30f, 112f, 112f);
        BerneoxUi.CreateText(content, "Title", Title, 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 200f, Margin);
        BuildStart(content);
        if (arriving) Enter(content);
    }

    /// <summary>The pieces of a page come up one after the other.</summary>
    private static void Enter(RectTransform content)
    {
        for (int i = 0; i < content.childCount; i++) UiMotion.Arrive((RectTransform)content.GetChild(i), 0f, -90f, 0.05f + 0.035f * i);
    }

    /// <summary>Draws the start page again after a choice on it.</summary>
    protected void Refresh() => ShowStart();

    protected void Begin()
    {
        ForgetDuel();
        StartGame();
    }

    /// <summary>From here on the player plays their own game again.</summary>
    private void ForgetDuel()
    {
        if (duel == null) return;
        duel = null;
        DuelLink.Leave();
        Recall();
    }

    private void StartGame()
    {
        stage = Stage.Playing;
        Seed = duel == null ? BerneoxDuels.NewSeed() : duel.Game.Seed;
        track = null;
        chance = new SecondChance();
        RewardedAds.Prepare();
        RectTransform content = NewPage();
        Button button = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(content, "Pause", "pause", Theme.Raised, Theme.Text), Pause).Reaching();
        ((RectTransform)button.transform).Place(1f, 1f, 8f - Margin, -30f, 112f, 112f);
        BuildGame(content);
    }

    /// <summary>Call when the rules say that the game is over.</summary>
    protected void Finish(float delay = ResultsDelay)
    {
        stage = Stage.Ending;
        resultsAt = Time.unscaledTime + delay;
        TellTheEnd();
    }

    /// <summary>
    /// Call when the game has been lost and could go on. If there is something to offer, the player is asked;
    /// if not, or if they say no, the results come.
    /// </summary>
    /// <param name="share">How much of the way to the next prize was done.</param>
    protected void Lose(string title, string detail, float share, Action goOn, float delay = ResultsDelay)
    {
        // Nobody pays to win against somebody else.
        if (IsDuel)
        {
            Finish(delay);
            return;
        }
        lost = new GoOnOffer
        {
            Title = title, Detail = detail, Picture = "heart", Share = Mathf.Clamp01(share),
            GoOn = () =>
            {
                stage = Stage.Playing;
                goOn();
            },
            GiveUp = () =>
            {
                stage = Stage.Ending;
                resultsAt = Time.unscaledTime;
            }
        };
        Finish(delay);
    }

    protected string GoneOn => GoOnPanel.Told(chance);

    protected void Leave()
    {
        if (!SceneCurtain.IsBusy) SceneCurtain.Go(HubScene, BerneoxPalette.Night);
    }

    // ---- Pause ---------------------------------------------------------------------------

    private void Pause()
    {
        if (stage != Stage.Playing) return;
        Suspend();
        // In a duel there is no starting again: the questions and the cards would be known.
        restart.gameObject.SetActive(!IsDuel);
        ((RectTransform)pause.transform.GetChild(0)).sizeDelta = new Vector2(840f, IsDuel ? 492f : 640f);
        pauseTitle.text = IsMatch ? "La partida sigue" : "Partida en pausa";
        ((RectTransform)exit.transform).Row(IsDuel ? 314f : 468f, 130f, 48f, 48f);
        pause.SetActive(true);
        UiMotion.Pop((RectTransform)pause.transform.GetChild(0), 0f, 0.24f);
    }

    private void Resume()
    {
        pause.SetActive(false);
        Resumed();
    }

    private void BuildDialogs()
    {
        RectTransform card = BerneoxUi.CreateDialog(safe, "Pause Menu", 840f, 640f, out pause, Theme.Background);
        pauseTitle = AddCardTitle(card, "Partida en pausa");
        AddCardButton(card, 160f, "Continuar", Theme.Accent, Theme.OnAccent, Resume);
        restart = AddCardButton(card, 314f, "Empezar de nuevo", Theme.Raised, Theme.Text, () => Ask("¿Empezar de nuevo?", "Sí, empezar de nuevo", "La partida acaba aquí. Tus récords se guardan en este dispositivo.", () =>
        {
            CloseDialogs();
            Abandon();
            Begin();
        }));
        exit = AddCardButton(card, 468f, "Salir al inicio", Theme.Raised, Theme.Text, () => Ask("¿Salir de la partida?", "Sí, salir", LeaveNote, () =>
        {
            // Two fingers may come up at once, and a game is written down once.
            if (SceneCurtain.IsBusy) return;
            Abandon();
            Leave();
        }));

        RectTransform question = BerneoxUi.CreateDialog(safe, "Confirm", 840f, 580f, out confirm, Theme.Background);
        confirmTitle = AddCardTitle(question, string.Empty);
        confirmNote = BerneoxUi.CreateText(question, "Detail", string.Empty, 38, Theme.Dim, TextAnchor.UpperLeft);
        confirmNote.rectTransform.Row(136f, 110f, 48f, 48f);
        confirmLabel = AddCardButton(question, 260f, "Aceptar", BerneoxPalette.Ember, BerneoxPalette.Night, () => pending?.Invoke()).GetComponentInChildren<Text>();
        AddCardButton(question, 414f, "Cancelar", Theme.Raised, Theme.Text, () => confirm.SetActive(false));
        CloseDialogs();
    }

    /// <summary>Asks before something that cannot be undone. Whoever accepts closes the question.</summary>
    protected void Ask(string title, string action, string note, Action onAccept)
    {
        confirmNote.text = note;
        confirmTitle.text = title;
        confirmLabel.text = action;
        pending = onAccept;
        confirm.SetActive(true);
        UiMotion.Pop((RectTransform)confirm.transform.GetChild(0), 0f, 0.24f);
    }

    protected void CloseDialogs()
    {
        pause.SetActive(false);
        confirm.SetActive(false);
    }

    private Text AddCardTitle(RectTransform card, string text)
    {
        Text title = BerneoxUi.CreateText(card, "Title", text, 70, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display);
        title.rectTransform.Row(40f, 80f, 48f, 48f);
        return title;
    }

    private static Button AddCardButton(RectTransform card, float top, string label, Color fill, Color ink, Action action)
    {
        Button button = BerneoxUi.CreateButton(card, label, fill, ink, action, 50, 36f);
        ((RectTransform)button.transform).Row(top, 130f, 48f, 48f);
        return button;
    }

    // ---- Pieces for the pages ------------------------------------------------------------

    protected void AddHeading(RectTransform parent, float top, string text) =>
        BerneoxUi.CreateText(parent, "Heading " + text, text, 48, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(top, 62f, Margin, Margin);

    protected void AddParagraph(RectTransform parent, float top, float height, string text) =>
        BerneoxUi.CreateText(parent, "Paragraph", text, 38, Theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(top, height, Margin, Margin);

    /// <summary>A rule in words with the pictures it talks about.</summary>
    protected void AddRule(RectTransform parent, float top, string title, string detail, params string[] pictures)
    {
        RectTransform row = BerneoxUi.CreatePanel(parent, title, Theme.Raised.WithAlpha(Glass), 36f).rectTransform.Row(top, 226f, Margin, Margin);
        BerneoxUi.CreateText(row, "Title", title, 48, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(54f, 60f, 40f, 440f);
        BerneoxUi.CreateText(row, "Detail", detail, 36, Theme.Dim).rectTransform.Row(118f, 50f, 40f, 440f);
        float size = pictures.Length == 1 ? 178f : 118f;
        for (int i = 0; i < pictures.Length; i++)
            BerneoxUi.CreatePicture(row, pictures[i], true).rectTransform.Place(1f, 0.5f, -34f - (pictures.Length - 1 - i) * (size + 14f), 0f, size, size);
        // Whoever pokes the pictures gets an answer.
        row.gameObject.AddComponent<PressMotion>();
    }

    /// <summary>The picture of the game, big and alive, in the room that a page leaves free.</summary>
    protected void AddHero(RectTransform parent, float top, float bottom, string picture)
    {
        RectTransform room = BerneoxUi.CreateRect(parent, "Hero").Fill(Margin, top, Margin, bottom);
        // Never bigger than it was drawn, whatever the phone.
        RectTransform frame = BerneoxUi.CreateRect(room, "Frame").Fill(200f, 20f, 200f, 20f);
        Image drawing = BerneoxUi.CreatePicture(frame, picture, true);
        drawing.rectTransform.Fill();
        Image touch = BerneoxUi.CreateImage(room, "Touch", null, Color.clear);
        touch.rectTransform.Fill(200f, 20f, 200f, 20f);
        BerneoxUi.MakeButton(touch, () =>
        {
            drawing.GetComponent<LiveIcon>().Play();
            Sparks.BurstOver(drawing.rectTransform, UpperLight, 14, 560f);
        });
    }

    /// <summary>One of two ways to play. Choosing it draws the start page again.</summary>
    protected void AddChoice(RectTransform row, int column, string name, string detail, bool active, Action choose)
    {
        Image tile = BerneoxUi.CreatePanel(row, name, active ? Theme.Selected : Theme.Raised.WithAlpha(Glass), 36f);
        tile.rectTransform.Column(column, 2, 24f);
        BerneoxUi.CreateText(tile.transform, "Name", name, 46, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(38f, 58f, 34f, 100f);
        BerneoxUi.CreateText(tile.transform, "Detail", detail, 34, Theme.Dim).rectTransform.Row(102f, 48f, 34f, 10f);
        // The chosen one also carries a mark: colour alone would not be enough.
        if (active) UiMotion.Pop(BerneoxUi.CreateIcon(tile.transform, "check", Theme.Highlight).rectTransform.Place(1f, 1f, -30f, -36f, 60f, 60f));
        BerneoxUi.MakeButton(tile, () =>
        {
            choose();
            ShowStart();
        });
    }

    protected void AddFigure(RectTransform row, int column, string value, string label, bool isRecord)
    {
        Image tile = BerneoxUi.CreateFigure(row, value, label, Theme);
        tile.rectTransform.Column(column, 2, 24f);
        Text figure = tile.transform.GetChild(0).GetComponent<Text>();
        // Only plain figures climb: a time or a percentage is read better already written.
        if (int.TryParse(value, out int amount)) UiMotion.Count(figure, amount, "", 0.3f);
        if (!isRecord) return;
        Text record = BerneoxUi.CreateText(tile.transform, "Record", "Récord", 34, Theme.Good, TextAnchor.MiddleRight, UiWeight.SemiBold);
        record.rectTransform.Row(140f, 50f, 260f, 30f);
        UiMotion.Pop(BerneoxUi.CreatePicture(tile.transform, "crown", true).rectTransform.Place(1f, 1f, -26f, -22f, 104f, 104f), 0.55f);
        StartCoroutine(Celebrate(tile.rectTransform));
    }

    private IEnumerator Celebrate(RectTransform tile)
    {
        yield return new WaitForSecondsRealtime(0.6f);
        if (tile != null) Sparks.BurstOver(tile, Theme.Gold, 26, 760f);
    }

    /// <summary>What the game has given: billetes that wait on the start screen, and points of the pass.</summary>
    protected void AddPrizeNote(RectTransform parent, float top)
    {
        string prize = PlayerProgress.PrizeNote(out string picture);
        // Nothing is said of what there is not: Ajustes explains the COINS to whoever looks for them.
        if (prize.Length == 0) return;
        RectTransform row = BerneoxUi.CreateRect(parent, "Prize").Row(top - 6f, 110f, Margin, Margin);
        RectTransform ticket = BerneoxUi.CreatePicture(row, picture, true).rectTransform.Place(0f, 0.5f, 0f, 0f, 104f, 104f);
        BerneoxUi.CreateText(row, "Text", prize, 44, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Fill(124f, 0f, 0f, 0f);
        UiMotion.Pop(ticket, 0.7f, 0.4f);
    }

    /// <summary>Main and secondary actions, at the bottom where the thumb reaches.</summary>
    /// <param name="sends">On the page of results, whether the game can also be sent to a friend from here.</param>
    /// <returns>The main one.</returns>
    protected Button AddActions(RectTransform parent, string main, Action onMain, string secondary = null, Action onSecondary = null, bool sends = true)
    {
        float bottom = 56f;
        if (secondary != null)
        {
            Button other = BerneoxUi.CreateButton(parent, secondary, Theme.Raised, Theme.Text, onSecondary, 46, 36f);
            PlaceAtBottom(other, bottom);
            Action challenge = sends && stage == Stage.Results ? WayToChallenge() : null;
            if (challenge != null)
            {
                Button send = BerneoxUi.CreateButton(parent, "Retar a un amigo", Theme.Raised, Theme.Text, challenge, 44, 36f);
                PlaceAtBottom(send, bottom);
                ((RectTransform)send.transform).anchorMax = new Vector2(0.5f, 0f);
                ((RectTransform)send.transform).offsetMax = new Vector2(-12f, bottom + 148f);
                ((RectTransform)other.transform).anchorMin = new Vector2(0.5f, 0f);
                ((RectTransform)other.transform).offsetMin = new Vector2(12f, bottom);
            }
            bottom += 172f;
        }
        Button action = BerneoxUi.CreateButton(parent, main, Theme.Accent, Theme.OnAccent, onMain, 52, 36f);
        PlaceAtBottom(action, bottom);
        ButtonShine.Add(action);
        return action;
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
