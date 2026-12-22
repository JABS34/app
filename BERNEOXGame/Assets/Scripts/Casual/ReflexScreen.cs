using Berneox.Reflex;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reflex: touch the signal as soon as it appears and let the other symbols pass.</summary>
public sealed class ReflexScreen : CasualGameScreen
{
    private const string RecordsKey = "berneox.reflex.records";
    private const string ModeKey = "berneox.reflex.mode";
    private const int Columns = 3;
    private const float CellGap = 24f;
    private const float BoardBottom = 96f;
    // Shorter than the pause between groups, so a mark never hides a new symbol.
    private const float MarkSeconds = 0.4f;

    private readonly Cell[] cells = new Cell[ReflexGame.CellCount];
    private readonly Image[] hearts = new Image[ReflexGame.StartingLives];
    private ReflexGame game;
    private ReflexMode mode;
    private ReflexRecordKind beaten;
    private int shownLevel;
    private Text score;
    private Text pace;
    private Text streak;

    protected override string Title => "Reflex";

    public static ReflexRecords LoadRecords() => BerneoxStorage.Load<ReflexRecords>(RecordsKey);

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.Save();
    }

    public static string Name(ReflexMode mode) => mode == ReflexMode.Calm ? "Tranquilo" : "Normal";

    protected override void Awake()
    {
        mode = PlayerPrefs.GetInt(ModeKey, 0) == 1 ? ReflexMode.Calm : ReflexMode.Normal;
        base.Awake();
    }

    private Color SignalColor => BerneoxPreferences.DarkTheme ? BerneoxPalette.Lantern : BerneoxPalette.Hex(0xA34F00);

    private static string Icon(ReflexSymbol symbol) => "reflex_" + symbol.ToString().ToLowerInvariant();

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform page)
    {
        AddRule(page, 196f, "Toca la señal", "Cuanto antes, más puntos.", SignalColor, Icon(ReflexSymbol.Signal));
        AddRule(page, 446f, "Deja pasar el resto", "Son señales falsas.", ColorOf(ReflexSymbol.Cross),
            Icon(ReflexSymbol.Triangle), Icon(ReflexSymbol.Cross), Icon(ReflexSymbol.Square));
        AddParagraph(page, 700f, 110f, "Tienes 3 vidas. Con 10 aciertos seguidos, los puntos valen el doble.");

        AddHeading(page, 838f, "Ritmo");
        RectTransform modes = BerneoxUi.CreateRect(page, "Modes").Row(920f, 200f, Margin, Margin);
        AddChoice(modes, 0, Name(ReflexMode.Normal), "Cada vez más rápido", mode == ReflexMode.Normal, () => Choose(ReflexMode.Normal));
        AddChoice(modes, 1, Name(ReflexMode.Calm), "Más tiempo, sin acelerar", mode == ReflexMode.Calm, () => Choose(ReflexMode.Calm));

        ReflexModeRecords best = LoadRecords().For(mode);
        AddParagraph(page, 1146f, 60f, best.gamesPlayed == 0 ? "Aún no has jugado con este ritmo."
            : "Tu récord: " + best.bestScore + " puntos" + (best.bestReactionMs > 0 ? ", " + best.bestReactionMs + " ms de media." : "."));
        AddActions(page, "Empezar", Begin);
    }

    private void Choose(ReflexMode option)
    {
        mode = option;
        PlayerPrefs.SetInt(ModeKey, option == ReflexMode.Calm ? 1 : 0);
        PlayerPrefs.Save();
    }

    private Color ColorOf(ReflexSymbol symbol) => symbol == ReflexSymbol.Signal ? SignalColor : Theme.AccentText;

    // ---- Game ----------------------------------------------------------------------------

    protected override void BuildGame(RectTransform page)
    {
        game = new ReflexGame(mode, System.Environment.TickCount);
        game.WaveShown += ShowSymbols;
        game.WaveEnded += OnWaveEnded;
        shownLevel = 0;

        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i] = BerneoxUi.CreateIcon(page, "heart", BerneoxPalette.Ember);
            hearts[i].rectTransform.Place(0f, 1f, Margin + i * 84f, -52f, 68f, 68f);
        }
        score = BerneoxUi.CreateText(page, "Score", "0", 150, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        score.rectTransform.Row(162f, 184f, Margin, 340f);
        pace = BerneoxUi.CreateText(page, "Level", string.Empty, 46, Theme.Dim, TextAnchor.LowerRight, UiWeight.SemiBold);
        pace.rectTransform.Row(240f, 70f, 640f, Margin);
        streak = BerneoxUi.CreateText(page, "Streak", string.Empty, 44, Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        streak.rectTransform.Row(346f, 60f, Margin, Margin);

        RectTransform board = BerneoxUi.CreateRect(page, "Board");
        const float size = 1080f - Margin * 2f;
        board.Place(0.5f, 0f, 0f, BoardBottom, size, size);
        const float side = (size - CellGap * (Columns - 1)) / Columns;
        for (int i = 0; i < cells.Length; i++)
        {
            Image surface = BerneoxUi.CreatePanel(board, "Cell " + (i + 1), Theme.Raised, 44f);
            surface.rectTransform.Place(0f, 1f, i % Columns * (side + CellGap), -(i / Columns) * (side + CellGap), side, side);
            cells[i] = new Cell(surface, Theme);
            int index = i;
            // On contact, not on release: the time until the finger lifts is not a reaction.
            surface.gameObject.AddComponent<HoldButton>().Changed += down => { if (down) Touch(index); };
        }
        RefreshFigures();
    }

    protected override void Advance()
    {
        foreach (Cell cell in cells) cell.Tick();
        game.Tick(Time.unscaledTimeAsDouble);
    }

    protected override void Suspend()
    {
        game.Suspend();
        ShowSymbols();
    }

    protected override void Abandon()
    {
        if (game.Hits + game.Mistakes > 0) Register();
    }

    private void Touch(int index) => game.Touch(index, Time.unscaledTimeAsDouble);

    private void ShowSymbols()
    {
        for (int i = 0; i < cells.Length; i++) cells[i].Show(game[i] == ReflexSymbol.None ? null : Icon(game[i]), ColorOf(game[i]));
    }

    private void OnWaveEnded(ReflexOutcome outcome, int index)
    {
        ShowSymbols();
        switch (outcome)
        {
            case ReflexOutcome.Hit:
                cells[index].Mark("+" + game.LastPoints, Theme.Good);
                BerneoxSound.Play(game.Level > shownLevel && mode == ReflexMode.Normal ? Sfx.ReflexLevel : Sfx.ReflexGood);
                break;
            case ReflexOutcome.WrongSymbol:
                cells[index].Mark("Falsa", BerneoxPalette.Ember);
                BerneoxSound.Play(Sfx.ReflexWrong);
                break;
            case ReflexOutcome.TooLate:
                cells[index].Mark("Tarde", BerneoxPalette.Ember);
                BerneoxSound.Play(Sfx.ReflexLate);
                break;
        }
        shownLevel = game.Level;
        RefreshFigures();
        if (game.Phase != ReflexPhase.Finished) return;
        beaten = Register();
        BerneoxSound.Play(Sfx.ReflexEnd);
        Finish();
    }

    private void RefreshFigures()
    {
        for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < game.Lives ? BerneoxPalette.Ember : Theme.Raised;
        score.text = game.Score.ToString();
        pace.text = mode == ReflexMode.Calm ? Name(mode) : "Nivel " + (game.Level + 1);
        streak.text = game.IsDoubling ? "Racha de " + game.Streak + ", puntos dobles" : game.Streak > 1 ? "Racha de " + game.Streak : string.Empty;
        streak.color = game.IsDoubling ? Theme.AccentText : Theme.Dim;
    }

    private ReflexRecordKind Register()
    {
        ReflexRecords records = LoadRecords();
        ReflexRecordKind kind = records.Register(game.Result);
        BerneoxStorage.Save(RecordsKey, records);
        return kind;
    }

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform page)
    {
        ReflexResult result = game.Result;
        string title = result.hits == 0 ? "Esta vez no hubo aciertos" : result.hits == 1 ? "1 acierto" : result.hits + " aciertos";
        BerneoxUi.CreateText(page, "Title", title, 84, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(96f, 100f, Margin, Margin);
        string points = result.score + " puntos, ritmo " + Name(result.mode).ToLowerInvariant();
        BerneoxUi.CreateText(page, "Score", points, 48, Theme.AccentText, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(204f, 64f, Margin, Margin);
        if (beaten.HasFlag(ReflexRecordKind.Score))
            BerneoxUi.CreateText(page, "Best", "Es tu mejor puntuación en este dispositivo.", 38, Theme.Text).rectTransform.Row(272f, 56f, Margin, Margin);

        RectTransform upper = BerneoxUi.CreateRect(page, "Upper").Row(372f, 230f, Margin, Margin);
        RectTransform lower = BerneoxUi.CreateRect(page, "Lower").Row(626f, 230f, Margin, Margin);
        AddFigure(upper, 0, result.hits == 0 ? "–" : result.averageReactionMs + " ms", "Reacción media", beaten.HasFlag(ReflexRecordKind.Reaction));
        AddFigure(upper, 1, result.Accuracy + " %", "Precisión", beaten.HasFlag(ReflexRecordKind.Accuracy));
        AddFigure(lower, 0, result.bestStreak.ToString(), "Mejor racha", beaten.HasFlag(ReflexRecordKind.Streak));
        AddFigure(lower, 1, result.mistakes.ToString(), "Fallos", false);
        AddCoinsNote(page, 894f);
        AddActions(page, "Jugar otra vez", Begin, "Volver al catálogo", Leave);
    }

    /// <summary>One square of the board: a symbol, or for a moment what just happened there.</summary>
    private sealed class Cell
    {
        private readonly Image surface;
        private readonly Image symbol;
        private readonly Text mark;
        private readonly Color rest;
        private float clearAt = -1f;

        public Cell(Image surface, BerneoxTheme theme)
        {
            this.surface = surface;
            rest = theme.Raised;
            symbol = BerneoxUi.CreateImage(surface.transform, "Symbol", null, Color.white);
            symbol.preserveAspect = true;
            symbol.rectTransform.Fill(54f, 54f, 54f, 54f);
            symbol.enabled = false;
            mark = BerneoxUi.CreateText(surface.transform, "Mark", string.Empty, 72, theme.Background, TextAnchor.MiddleCenter, UiWeight.SemiBold);
            mark.rectTransform.Fill();
        }

        public void Show(string icon, Color color)
        {
            Clear();
            symbol.enabled = false;
            if (icon == null) return;
            symbol.SetIcon(icon);
            symbol.color = color;
        }

        public void Mark(string text, Color color)
        {
            mark.text = text;
            surface.color = color;
            clearAt = Time.unscaledTime + MarkSeconds;
        }

        public void Tick()
        {
            if (clearAt >= 0f && Time.unscaledTime >= clearAt) Clear();
        }

        private void Clear()
        {
            clearAt = -1f;
            surface.color = rest;
            mark.text = string.Empty;
        }
    }
}
