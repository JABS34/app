using Berneox.Memory;
using Berneox.Pass;
using Berneox.Progress;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Memory: find the pairs on boards that grow, and from the sixth level against the clock.</summary>
public sealed class MemoryScreen : CasualGameScreen
{
    private const string RecordsKey = "berneox.memory.records";
    private const string TimedKey = "berneox.memory.timed";
    private const float CardGap = 20f;
    private const float LargestCard = 290f;
    private const float BoardBottom = 72f;
    private const int LastSeconds = 10;

    private static readonly string[] Drawings =
    {
        "moon", "star", "fir", "mushroom", "flame", "key", "leaf", "fish", "cabin", "cloud", "umbrella", "bell", "bolt", "crown", "cat"
    };
    // Now and then a wave crosses the cards that are still face down.
    private const float WaveEvery = 5f, WaveStep = 0.07f;
    private const float MoveSeconds = 0.5f;

    private MemoryGame game;
    private Card[] cards;
    private GameObject board;
    private bool timed;
    private int level;
    private int shownSecond, shownPairs, shownMistakes;
    private MemoryRecordKind beaten;
    private Text clock;
    private Text pairs;
    private Text mistakes;
    private StreakCheer cheer;
    private float waveStart;
    private int waveAt;

    protected override string Title => "Memory";
    protected override string Picture => "memory";
    protected override Color UpperLight => BerneoxPalette.Hex(0x8D63E6);
    protected override Color LowerLight => BerneoxPalette.Hex(0x3FA79A);
    protected override string[] Floating => new[] { "memory_moon", "memory_star", "memory_leaf", "memory_crown", "memory_bolt" };

    public static MemoryRecords LoadRecords() => BerneoxStorage.Load<MemoryRecords>(RecordsKey);

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.Save();
    }

    public static string Mistakes(int count) => count == 0 ? "Sin fallos" : count == 1 ? "1 fallo" : count + " fallos";
    public static string Clock(int milliseconds) => HudFormat.Clock(milliseconds / 1000f);

    protected override void Awake()
    {
        timed = PlayerPrefs.GetInt(TimedKey, 1) == 1;
        level = LoadRecords().For(timed).NextLevel;
        base.Awake();
    }

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform page)
    {
        MemoryModeRecords records = LoadRecords().For(timed);
        AddRule(page, 196f, "Encuentra las parejas", "Toca dos cartas iguales.", "moon", "moon");
        AddParagraph(page, 446f, 60f, "Equivocarte solo cuenta si ya habías visto la carta.");

        AddHeading(page, 544f, "Reloj");
        RectTransform modes = BerneoxUi.CreateRect(page, "Modes").Row(626f, 200f, Margin, Margin);
        AddChoice(modes, 0, "Con límite", "Desde el nivel " + MemoryLevels.FirstTimedLevel, timed, () => Choose(true));
        AddChoice(modes, 1, "Sin límite", "A tu ritmo, siempre", !timed, () => Choose(false));

        AddHeading(page, 862f, "Nivel");
        RectTransform row = BerneoxUi.CreatePanel(page, "Level", Theme.Raised, 36f).rectTransform.Row(944f, 180f, Margin, Margin);
        AddStep(row, 0f, "Nivel anterior", "back", -1, level > 1);
        AddStep(row, 1f, "Nivel siguiente", "next", 1, level < records.NextLevel);
        BerneoxUi.CreateText(row, "Number", "Nivel " + level, 54, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(28f, 66f, 170f, 170f);
        BerneoxUi.CreateText(row, "Board", DescribeLevel(level), 36, Theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(98f, 50f, 170f, 170f);

        MemorySizeRecord best = records.sizes[MemoryLevels.SizeIndex(level, timed)];
        AddParagraph(page, 1150f, 60f, best.timesSolved == 0 ? "Aún no has resuelto este tablero."
            : "Tu mejor tiempo: " + Clock(best.bestMilliseconds) + ". Tu mejor partida: " + Mistakes(best.fewestMistakes).ToLowerInvariant() + ".");
        bool moving = MemoryLevels.MovesEvery(level) > 0;
        if (moving) AddParagraph(page, 1206f, 60f, MovingNote);
        AddHero(page, moving ? 1280f : 1220f, moving ? 190f : 234f, Picture);
        AddActions(page, "Empezar", Begin);
    }

    private const string MovingNote = "Atención: cada pocos fallos, dos cartas cambian de sitio.";

    private string DescribeLevel(int number)
    {
        double? limit = MemoryLevels.LimitOf(number, timed);
        return "Tablero de " + MemoryLevels.SizeOf(number, timed) + (limit.HasValue ? ", tienes " + HudFormat.Clock((float)limit.Value) : string.Empty);
    }

    private void AddStep(RectTransform row, float side, string name, string icon, int change, bool available)
    {
        Button step = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(row, name, icon, Theme.Selected, Theme.Text), () =>
        {
            // Two fingers at once are two steps, and the second one may lead nowhere.
            level = Mathf.Clamp(level + change, 1, LoadRecords().For(timed).NextLevel);
            Refresh();
        }).Reaching();
        ((RectTransform)step.transform).Place(side, 0.5f, side > 0f ? -34f : 34f, 0f, 116f, 116f);
        step.interactable = available;
    }

    private void Choose(bool withLimit)
    {
        timed = withLimit;
        PlayerPrefs.SetInt(TimedKey, withLimit ? 1 : 0);
        PlayerPrefs.Save();
        level = LoadRecords().For(timed).NextLevel;
    }

    // ---- Game ----------------------------------------------------------------------------

    protected override void BuildGame(RectTransform page)
    {
        game = new MemoryGame(level, timed, System.Environment.TickCount);
        game.CardChanged += OnCardChanged;
        game.PairTried += OnPairTried;
        game.CardsMoved += OnCardsMoved;
        shownSecond = shownPairs = shownMistakes = -1;
        waveStart = Time.unscaledTime + 2f;
        waveAt = 0;

        BerneoxUi.CreateText(page, "Level", "Nivel " + level, 60, Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(46f, 80f, Margin, 200f);
        clock = BerneoxUi.CreateText(page, "Clock", string.Empty, 130, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        clock.rectTransform.Row(140f, 160f, Margin, 520f);
        pairs = BerneoxUi.CreateText(page, "Pairs", string.Empty, 46, Theme.Text, TextAnchor.MiddleRight, UiWeight.SemiBold);
        pairs.rectTransform.Row(168f, 60f, 520f, Margin);
        mistakes = BerneoxUi.CreateText(page, "Mistakes", string.Empty, 44, Theme.Dim, TextAnchor.MiddleRight);
        mistakes.rectTransform.Row(230f, 58f, 520f, Margin);

        MemorySize size = game.Size;
        const float width = 1080f - Margin * 2f;
        float side = Mathf.Min(LargestCard, (width - CardGap * (size.Columns - 1)) / size.Columns);
        RectTransform area = BerneoxUi.CreateRect(page, "Board").Place(0.5f, 0f, 0f, BoardBottom,
            size.Columns * (side + CardGap) - CardGap, size.Rows * (side + CardGap) - CardGap);
        board = area.gameObject;
        cards = new Card[size.Cards];
        for (int i = 0; i < cards.Length; i++)
        {
            int drawing = game.DrawingOf(i);
            RectTransform place = BerneoxUi.CreateRect(area, "Place").Place(0f, 1f, i % size.Columns * (side + CardGap), -(i / size.Columns) * (side + CardGap), side, side);
            cards[i] = new Card(place, i, side, "pic_" + Drawings[drawing], Theme);
            // They are dealt one by one.
            UiMotion.Pop(place, 0.4f * i / cards.Length, 0.3f);
            int index = i;
            cards[i].Touched += () =>
            {
                if (game.Touch(index)) BerneoxSound.Play(Sfx.CardFlip, 0.6f, 0.08f);
            };
        }
        cheer = StreakCheer.Create(page, Sparks, 330f);
        RefreshFigures();
    }

    private void OnCardChanged(int index)
    {
        cards[index].Turn(game[index]);
        if (game[index] != MemoryCard.Solved) return;
        UiMotion.Beat(cards[index].Place, 0.12f, 0.36f);
        Sparks.BurstOver(cards[index].Place, Theme.Highlight, 14, 520f);
    }

    private void OnPairTried(bool pair)
    {
        cheer.Follow(game.Streak, Streaks.Memory);
        BerneoxSound.Play(pair ? Sfx.CardPair : Sfx.CardMiss, 0.7f);
        if (pair) return;
        for (int i = 0; i < cards.Length; i++)
            if (game[i] == MemoryCard.Up) UiMotion.Shake(cards[i].Place, 12f);
    }

    /// <summary>Two cards change places. They are followed with the eye, and a light stays a moment on both.</summary>
    private void OnCardsMoved(int a, int b)
    {
        BerneoxSound.Play(Sfx.CardFlip, 0.8f, 0.05f);
        cards[a].Swap(cards[b]);
        Vector2 way = cards[b].Place.anchoredPosition - cards[a].Place.anchoredPosition;
        foreach ((Card card, Vector2 from) in new[] { (cards[a], way), (cards[b], -way) })
        {
            card.Place.SetAsLastSibling();
            card.Mark(Theme.Highlight);
            if (!BerneoxPreferences.ReducedMotion) UiMotion.Slide(card.Place, from.x, from.y, MoveSeconds);
        }
    }

    protected override void Advance()
    {
        game.Tick(Time.unscaledDeltaTime);
        RefreshFigures();
        if (!game.IsOver) return;
        beaten = MemoryRecordKind.None;
        if (game.Phase == MemoryPhase.Won)
        {
            MemoryRecords records = LoadRecords();
            beaten = records.Register(game.Result);
            BerneoxStorage.Save(RecordsKey, records);
        }
        BerneoxSound.Play(game.Phase == MemoryPhase.Won ? Sfx.LevelWon : Sfx.TimeUp);
        int left = game.Size.Pairs - game.PairsFound;
        if (game.Phase == MemoryPhase.Won || game.PairsFound == 0) Finish();
        else Lose("Se acabó el tiempo", (left == 1 ? "Falta 1 pareja. " : "Faltan " + left + " parejas. ") + "Sigue con " + game.MoreTime + " segundos más.", (float)game.PairsFound / game.Size.Pairs, () => game.GoOn());
    }

    protected override void Animate()
    {
        foreach (Card card in cards) card.Tick(Time.unscaledDeltaTime);
        while (waveAt < cards.Length && Time.unscaledTime >= waveStart + waveAt * WaveStep) cards[waveAt++].Glint();
        if (waveAt < cards.Length || Time.unscaledTime < waveStart + WaveEvery) return;
        waveStart = Time.unscaledTime;
        waveAt = 0;
    }

    // Without this, a pause would be free time to learn the cards that are up.
    protected override void Suspend() => board.SetActive(false);
    protected override void Resumed() => board.SetActive(true);
    // A level that was not solved leaves no record.
    protected override void Abandon() { }

    private void RefreshFigures()
    {
        double seconds = game.Limit.HasValue ? game.Limit.Value - game.Elapsed : game.Elapsed;
        int second = game.Limit.HasValue ? Mathf.CeilToInt((float)seconds) : Mathf.FloorToInt((float)seconds);
        if (second != shownSecond)
        {
            bool hurry = game.Limit.HasValue && second <= LastSeconds;
            if (hurry && second > 0)
            {
                BerneoxSound.Play(Sfx.Tick, 0.5f, 0f);
                UiMotion.Beat(clock.rectTransform, 0.08f);
            }
            shownSecond = second;
            clock.text = HudFormat.Clock(second);
            clock.color = hurry ? Theme.Alert : Theme.Text;
        }
        // Texts only when they change: this goes in every frame.
        if (game.PairsFound != shownPairs) pairs.text = (shownPairs = game.PairsFound) + " de " + game.Size.Pairs + " parejas";
        if (game.Mistakes != shownMistakes) mistakes.text = Mistakes(shownMistakes = game.Mistakes);
    }

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform page)
    {
        MemoryResult result = game.Result;
        BerneoxUi.CreateText(page, "Title", result.won ? "Nivel " + level + " superado" : "Se acabó el tiempo", 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display)
            .rectTransform.Row(84f, 124f, Margin, Margin);
        string detail = result.won
            ? "Tablero de " + game.Size + (timed ? ", con límite" : ", sin límite")
            : "Encontraste " + game.PairsFound + " de " + game.Size.Pairs + " parejas";
        if (GoneOn.Length > 0) detail = GoneOn + detail;
        BerneoxUi.CreateText(page, "Detail", detail, 48, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(204f, 64f, Margin, Margin);

        RectTransform figures = BerneoxUi.CreateRect(page, "Figures").Row(330f, 230f, Margin, Margin);
        AddFigure(figures, 0, Clock(result.milliseconds), "Tiempo", beaten.HasFlag(MemoryRecordKind.Time));
        AddFigure(figures, 1, result.mistakes.ToString(), "Fallos", beaten.HasFlag(MemoryRecordKind.Mistakes));
        if (result.won) level++;
        AddParagraph(page, 600f, 60f, (result.won ? "Siguiente: " : "Otra vez: ") + LowerFirst(DescribeLevel(level)) + (MemoryLevels.MovesEvery(level) > 0 ? ". Hay cartas que se mueven." : "."));
        AddPrizeNote(page, 690f);
        AddHero(page, 810f, 404f, result.won ? beaten == MemoryRecordKind.None ? Picture : "crown" : "moon");
        AddActions(page, result.won ? "Siguiente nivel" : "Repetir nivel", Begin, "Volver al catálogo", Leave);
    }

    private static string LowerFirst(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);

    /// <summary>A card on the table. It turns by getting narrow and wide again, or at once with reduced motion.</summary>
    private sealed class Card
    {
        private const float TurnSeconds = 0.2f, MarkSeconds = 1.1f;

        private readonly RectTransform body;
        private readonly Image surface;
        private readonly Image picture;
        private readonly LiveIcon life;
        private readonly Image halo;
        private readonly BerneoxTheme theme;
        private readonly Color back;
        private string drawing;
        private float marked;
        private MemoryCard shown = MemoryCard.Down;
        private MemoryCard wanted = MemoryCard.Down;
        private float turn = 1f;

        public event System.Action Touched;
        public RectTransform Place { get; }

        public Card(RectTransform place, int index, float side, string drawing, BerneoxTheme theme)
        {
            Place = place;
            this.drawing = drawing;
            this.theme = theme;
            Look worn = BerneoxPass.Worn(LookKind.Cards);
            back = worn == null ? theme.Back : BerneoxPass.ColorOf(worn);
            // The part that receives touches keeps its size while the card turns.
            Image area = BerneoxUi.CreateImage(place, "Card " + (index + 1), null, Color.clear);
            area.raycastTarget = true;
            area.rectTransform.Fill();
            area.gameObject.AddComponent<HoldButton>().Changed += down => { if (down) Touched?.Invoke(); };
            // Behind the card, and only seen when it has just changed places.
            halo = BerneoxUi.CreatePanel(area.transform, "Halo", Color.clear, side * 0.18f);
            halo.raycastTarget = false;
            halo.rectTransform.Fill(-10f, -10f, -10f, -10f);
            surface = BerneoxUi.CreatePanel(area.transform, "Body", theme.Selected, side * 0.14f);
            surface.raycastTarget = false;
            body = surface.rectTransform.Fill();
            picture = BerneoxUi.CreatePicture(body, "back");
            life = picture.GetComponent<LiveIcon>();
            Paint();
        }

        /// <summary>A small sign of life of a card that nobody has found yet.</summary>
        public void Glint()
        {
            if (shown == MemoryCard.Down && turn >= 1f) life.Play();
        }

        /// <summary>Both are face down, so only what is under them changes.</summary>
        public void Swap(Card other)
        {
            // One of them may still be turning over, and it would show in the air what the other one hides.
            Show();
            other.Show();
            (drawing, other.drawing) = (other.drawing, drawing);
        }

        public void Mark(Color light)
        {
            marked = 1f;
            halo.color = light;
        }

        public void Turn(MemoryCard state)
        {
            wanted = state;
            // A pair keeps its face up: only the colour of the card changes.
            bool sameSide = (shown == MemoryCard.Down) == (state == MemoryCard.Down);
            if (sameSide || BerneoxPreferences.ReducedMotion) Show();
            else turn = 0f;
        }

        public void Tick(float seconds)
        {
            if (marked > 0f)
            {
                marked = Mathf.Max(0f, marked - seconds / MarkSeconds);
                halo.color = halo.color.WithAlpha(marked);
            }
            if (turn >= 1f) return;
            turn = Mathf.Min(1f, turn + seconds / TurnSeconds);
            if (turn >= 0.5f && shown != wanted) { shown = wanted; Paint(); }
            // It rises from the table while it turns.
            float lift = 1f + 0.1f * Mathf.Sin(turn * Mathf.PI);
            body.localScale = new Vector3(Mathf.Abs(1f - 2f * turn) * lift, lift, 1f);
        }

        private void Show()
        {
            shown = wanted;
            turn = 1f;
            body.localScale = Vector3.one;
            Paint();
        }

        private void Paint()
        {
            bool down = shown == MemoryCard.Down;
            surface.color = down ? back : shown == MemoryCard.Solved ? theme.Solved : theme.Card;
            picture.SetIcon(down ? "pic_back" : drawing);
            float inset = Place.sizeDelta.x * (down ? 0.1f : 0.13f);
            picture.rectTransform.Fill(inset, inset, inset, inset);
            // The pairs already found keep breathing on the table.
            life.IsAlive = shown == MemoryCard.Solved;
        }
    }
}
