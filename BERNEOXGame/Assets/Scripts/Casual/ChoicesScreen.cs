using System.Collections.Generic;
using Berneox.Choices;
using UnityEngine;
using UnityEngine.UI;

/// <summary>¿Qué prefieres?: ten decisions between two options, and a summary to talk about.</summary>
public sealed class ChoicesScreen : CasualGameScreen
{
    private const string BankPath = "BERNEOX/Choices/dilemmas";
    private const string RecordsKey = "berneox.choices.records";
    private const string CategoryKey = "berneox.choices.category";
    private const float CardsTop = 300f;
    private const float CardsBottom = 240f;
    private const float CardGap = 28f;
    // Time to see what was chosen before the next decision comes.
    private const float SettleSeconds = 0.75f;
    private const float EnterSeconds = 0.22f;
    private const float ComeSeconds = 0.42f;
    // Share of the height that the chosen card takes while the other one gives way.
    private const float ChosenShare = 0.72f;

    private static List<Dilemma> available;

    private ChoicesGame game;
    private int category;
    private float changedAt;
    private RectTransform page;
    private RectTransform cards;
    private Card upper;
    private Card lower;
    private GameObject between;
    private Text number;
    private Image[] steps;

    protected override string Title => "¿Qué prefieres?";
    protected override string Picture => "choices";
    protected override Color UpperLight => BerneoxPalette.Hex(0x46B8A6);
    protected override Color LowerLight => BerneoxPalette.Hex(0xF29A3C);
    protected override string[] Floating => new[] { "game_choices", "heart", "choice_vida", "memory_star" };

    /// <summary>Decisions of this version. Drafts only come in the Editor and in development builds.</summary>
    private static List<Dilemma> Available
    {
        get
        {
            if (available != null) return available;
            available = new List<Dilemma>();
            TextAsset file = Resources.Load<TextAsset>(BankPath);
            if (file == null) return available;
            foreach (Dilemma dilemma in JsonUtility.FromJson<DilemmaBank>(file.text).dilemmas)
                if (dilemma.IsComplete && (dilemma.IsReviewed || Debug.isDebugBuild)) available.Add(dilemma);
            return available;
        }
    }

    /// <summary>Whether this version has enough decisions to play.</summary>
    public static bool IsReady => ChoicesDraw.IsEnough(Available);

    public static ChoicesRecords LoadRecords() => BerneoxStorage.Load<ChoicesRecords>(RecordsKey);

    /// <summary>How much of a category was seen, such as "12 de 30".</summary>
    public static string Progress(ChoicesRecords records, int category)
    {
        int whole = Available.FindAll(d => DilemmaCategories.IndexOf(d.category) == category).Count;
        return records.SeenIn(category, Available) + " de " + whole;
    }

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.Save();
    }

    protected override void Awake()
    {
        category = Mathf.Clamp(PlayerPrefs.GetInt(CategoryKey, DilemmaCategories.All), DilemmaCategories.All, DilemmaCategories.Count - 1);
        base.Awake();
    }

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform start)
    {
        AddRule(start, 196f, "Quédate con una", "No hay respuestas malas.", Picture);
        AddParagraph(start, 446f, 60f, "Juega a solas o pásale el móvil a quien tengas al lado.");

        AddHeading(start, 544f, "Tema");
        ChoicesRecords records = LoadRecords();
        RectTransform topics = BerneoxUi.CreateRect(start, "Topics").Row(626f, 588f, Margin, Margin);
        for (int i = DilemmaCategories.All; i < DilemmaCategories.Count; i++) AddTopic(topics, i, records);

        int drafts = Available.FindAll(d => !d.IsReviewed).Count;
        if (drafts > 0) AddParagraph(start, 1240f, 110f, "Versión de desarrollo: " + drafts + " de " + Available.Count + " decisiones están sin revisar.");
        AddHero(start, drafts > 0 ? 1350f : 1240f, 234f, Picture);
        AddActions(start, "Empezar", Begin);
    }

    private void AddTopic(RectTransform topics, int topic, ChoicesRecords records)
    {
        bool active = topic == category;
        int place = topic - DilemmaCategories.All;
        string name = topic == DilemmaCategories.All ? "Todos" : DilemmaCategories.Names[topic];
        RectTransform row = BerneoxUi.CreateRect(topics, "Row").Row(place / 2 * 204f, 180f);
        Image tile = BerneoxUi.CreatePanel(row, name, active ? Theme.Selected : Theme.Raised.WithAlpha(Glass), 36f);
        tile.rectTransform.Column(place % 2, 2, 24f);
        BerneoxUi.CreatePicture(tile.transform, PictureOf(topic), active).rectTransform.Place(0f, 0.5f, 16f, 0f, 108f, 108f);
        BerneoxUi.CreateText(tile.transform, "Name", name, 42, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(38f, 56f, 130f, 10f);
        BerneoxUi.CreateText(tile.transform, "Detail", topic == DilemmaCategories.All ? "Mezclados al azar" : "Vistas: " + Progress(records, topic), 33, Theme.Dim)
            .rectTransform.Row(96f, 46f, 130f, 10f);
        // The chosen one also carries a mark: colour alone would not be enough.
        if (active) UiMotion.Pop(BerneoxUi.CreateIcon(tile.transform, "check", Theme.Highlight).rectTransform.Place(1f, 1f, -22f, -22f, 46f, 46f));
        BerneoxUi.MakeButton(tile, () =>
        {
            category = topic;
            PlayerPrefs.SetInt(CategoryKey, topic);
            PlayerPrefs.Save();
            Refresh();
        });
    }

    private static readonly string[] Pictures = { "topic_superpoderes", "topic_viajes", "topic_comida", "topic_imposibles", "topic_vida" };
    private static string PictureOf(int topic) => topic == DilemmaCategories.All ? "topic_all" : Pictures[topic];

    // ---- Game ----------------------------------------------------------------------------

    protected override void BuildGame(RectTransform gamePage)
    {
        page = gamePage;
        cards = null;
        ChoicesRecords records = LoadRecords();
        List<Dilemma> drawn = ChoicesDraw.Draw(Available, category, records, new System.Random(System.Environment.TickCount));
        records.StartRound();
        BerneoxStorage.Save(RecordsKey, records);
        game = new ChoicesGame(drawn, System.Environment.TickCount);

        number = BerneoxUi.CreateText(page, "Number", string.Empty, 46, Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        number.rectTransform.Row(46f, 80f, Margin, 200f);
        BerneoxUi.CreateText(page, "Question", "¿Qué prefieres?", 76, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(136f, 96f, Margin, Margin);
        RectTransform track = BerneoxUi.CreateRect(page, "Steps").Row(254f, 14f, Margin, Margin);
        steps = new Image[game.Count];
        for (int i = 0; i < steps.Length; i++)
        {
            steps[i] = BerneoxUi.CreatePanel(track, "Step", Theme.Raised, 7f);
            steps[i].raycastTarget = false;
            steps[i].rectTransform.Column(i, steps.Length, 12f);
        }
        Button skip = BerneoxUi.CreateButton(page, "Saltar", Theme.Raised, Theme.Text, () => Choose(Choice.Skipped), 46, 36f);
        RectTransform place = (RectTransform)skip.transform;
        place.anchorMin = Vector2.zero;
        place.anchorMax = new Vector2(1f, 0f);
        place.offsetMin = new Vector2(Margin, 56f);
        place.offsetMax = new Vector2(-Margin, 204f);
        ShowDilemma();
    }

    private void ShowDilemma()
    {
        // A decision counts as seen when it appears, not when the round starts.
        ChoicesRecords records = LoadRecords();
        records.See(game.Current.Dilemma, Available);
        BerneoxStorage.Save(RecordsKey, records);

        if (cards != null) Destroy(cards.gameObject);
        cards = BerneoxUi.CreateRect(page, "Cards").Fill(Margin, CardsTop, Margin, CardsBottom);
        // Under the pause button and the text, so that nothing covers them while it moves.
        cards.SetSiblingIndex(0);
        string picture = PictureOf(DilemmaCategories.IndexOf(game.Current.Dilemma.category));
        upper = new Card(cards, "Upper", game.Current.Upper, picture, Theme.Cold, BerneoxPalette.Night, Theme, () => Choose(Choice.Upper));
        lower = new Card(cards, "Lower", game.Current.Lower, picture, Theme.Warm, BerneoxPalette.Night, Theme, () => Choose(Choice.Lower));
        Image disc = BerneoxUi.CreateImage(cards, "Between", BerneoxUi.Circle, Theme.Background);
        disc.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 124f, 124f);
        BerneoxUi.CreateText(disc.transform, "Or", "o", 60, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill(0f, 0f, 0f, 8f);
        between = disc.gameObject;
        UiMotion.Pop(disc.rectTransform, 0.16f);

        number.text = "Decisión " + (game.Index + 1) + " de " + game.Count;
        RefreshSteps();
        changedAt = Time.unscaledTime;
        Animate();
    }

    private void RefreshSteps()
    {
        for (int i = 0; i < steps.Length; i++)
        {
            Choice choice = game.Turns[i].Choice;
            steps[i].color = choice == Choice.Upper ? Theme.Cold : choice == Choice.Lower ? Theme.Warm : choice == Choice.Skipped ? Theme.Dim
                : i == game.Index ? Theme.Selected : Theme.Raised;
        }
    }

    private void Choose(Choice choice)
    {
        if (!game.Choose(choice)) return;
        BerneoxSound.Play(choice == Choice.Skipped ? Sfx.CardMiss : Sfx.CardPair, 0.7f);
        changedAt = Time.unscaledTime;
        between.SetActive(false);
        upper.Settle(choice == Choice.Upper);
        lower.Settle(choice == Choice.Lower);
        RefreshSteps();
        UiMotion.Beat(steps[game.Index].rectTransform, 0.5f);
        if (choice != Choice.Skipped) Sparks.BurstOver(choice == Choice.Upper ? upper.Place : lower.Place, BerneoxPalette.Mist, 26, 900f);
    }

    protected override void Advance()
    {
        if (game.Current.Choice == Choice.None) return;
        float wait = game.Current.Choice == Choice.Skipped ? SettleSeconds * 0.4f : SettleSeconds;
        if (Time.unscaledTime - changedAt < wait) return;
        game.Next();
        if (!game.IsFinished)
        {
            ShowDilemma();
            return;
        }
        ChoicesRecords records = LoadRecords();
        if (game.IsPlayed) records.rounds++;
        BerneoxStorage.Save(RecordsKey, records);
        BerneoxSound.Play(Sfx.LevelWon);
        Finish(0f);
    }

    protected override void Animate()
    {
        if (game.IsFinished) return;
        bool still = BerneoxPreferences.ReducedMotion;
        float time = still ? 1f : Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - changedAt) / EnterSeconds);
        Choice choice = game.Current.Choice;
        float share = still || choice == Choice.None || choice == Choice.Skipped ? 0.5f
            : Mathf.Lerp(0.5f, choice == Choice.Upper ? ChosenShare : 1f - ChosenShare, time);
        // Each door comes from its own side and they meet in the middle.
        float away = still || choice != Choice.None ? 0f : 1f - UiMotion.Overshoot(Mathf.Clamp01((Time.unscaledTime - changedAt) / ComeSeconds));
        upper.Stretch(1f - share, 1f, CardGap * 0.5f, 0f, -away * 1100f);
        lower.Stretch(0f, 1f - share, 0f, CardGap * 0.5f, away * 1100f);
    }

    // Nothing here depends on time, so there is no advantage to hide.
    protected override void Suspend() { }
    // Without this, the wait after a choice would have passed during the pause.
    protected override void Resumed() => changedAt = Time.unscaledTime;
    // The decisions that appeared already count as seen; a round that was not finished does not count.
    protected override void Abandon() { }

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform results)
    {
        BerneoxUi.CreateText(results, "Title", "Tus elecciones", 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(44f, 124f, Margin, Margin);
        int skipped = game.Count - game.Chosen;
        string detail = skipped == 0 ? "¿Coinciden con las de quien tienes al lado?" : !game.IsPlayed ? "Elige al menos " + game.Needed + " para que la ronda cuente."
            : "Elegiste " + game.Chosen + " y saltaste " + skipped + ".";
        BerneoxUi.CreateText(results, "Detail", detail, 42, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(160f, 60f, Margin, Margin);
        bool large = BerneoxPreferences.LargeText;
        // The list takes the height between the title and the buttons, whatever the phone.
        RectTransform list = BerneoxUi.CreateRect(results, "List").Fill(Margin, 250f, Margin, 404f);
        for (int i = 0; i < game.Count; i++)
        {
            ChoicesTurn turn = game.Turns[i];
            RectTransform row = BerneoxUi.CreateRect(list, "Row " + (i + 1));
            row.anchorMin = new Vector2(0f, 1f - (i + 1f) / game.Count);
            row.anchorMax = new Vector2(1f, 1f - (float)i / game.Count);
            row.offsetMin = row.offsetMax = Vector2.zero;
            UiMotion.Arrive(row, turn.Choice == Choice.Upper ? -140f : 140f, 0f, 0.12f + 0.05f * i);
            Image mark = BerneoxUi.CreateImage(row, "Mark", BerneoxUi.Circle, turn.Chosen == null ? Theme.Raised : turn.Choice == Choice.Upper ? Theme.Cold : Theme.Warm);
            mark.rectTransform.Place(0f, 0.5f, 0f, 0f, 64f, 64f);
            BerneoxUi.CreateIcon(mark.transform, turn.Chosen == null ? "next" : "check", turn.Chosen == null ? Theme.Dim : BerneoxPalette.Night)
                .rectTransform.Fill(17f, 17f, 17f, 17f);
            BerneoxUi.CreateText(row, "Chosen", turn.Chosen ?? turn.Upper, large ? 44 : 40, turn.Chosen == null ? Theme.Dim : Theme.Text, TextAnchor.LowerLeft, UiWeight.SemiBold)
                .rectTransform.Fill(92f, 0f, 0f, 52f);
            RectTransform other = BerneoxUi.CreateText(row, "Rejected", turn.Chosen == null ? "o " + LowerFirst(turn.Lower) : "y no " + LowerFirst(turn.Rejected),
                large ? 36 : 32, Theme.Dim, TextAnchor.UpperLeft).rectTransform;
            other.anchorMin = Vector2.zero;
            other.anchorMax = new Vector2(1f, 0f);
            other.offsetMin = new Vector2(92f, 6f);
            other.offsetMax = new Vector2(0f, 52f);
        }
        AddActions(results, "Otra ronda", Begin, "Volver al catálogo", Leave);
    }

    private static string LowerFirst(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);

    // ---- Card ----------------------------------------------------------------------------

    /// <summary>One of the two options. Both are alike until one is chosen.</summary>
    private sealed class Card
    {
        private const float PictureSize = 170f;

        private readonly Image face;
        private readonly Text label;
        private readonly Image picture;
        private readonly BerneoxTheme theme;
        private readonly Color ink;

        public RectTransform Place => face.rectTransform;

        public Card(RectTransform parent, string name, string text, string topic, Color fill, Color ink, BerneoxTheme theme, System.Action choose)
        {
            this.theme = theme;
            this.ink = ink;
            face = BerneoxUi.CreatePanel(parent, name, fill, 48f);
            // A big one, almost clear, that fills the card, and the same in its colours.
            BerneoxUi.CreateIcon(face.transform, "pic_" + topic, ink.WithAlpha(0.1f)).rectTransform.Place(1f, 0f, 90f, -90f, 520f, 520f);
            face.gameObject.AddComponent<RectMask2D>();
            picture = BerneoxUi.CreatePicture(face.transform, topic, true);
            picture.rectTransform.Place(0f, 1f, 44f, -34f, PictureSize, PictureSize);
            label = BerneoxUi.CreateText(face.transform, "Label", text, BerneoxPreferences.LargeText ? 92 : 78, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold);
            label.rectTransform.Fill(56f, PictureSize + 20f, 56f, 30f);
            BerneoxUi.MakeButton(face, choose);
        }

        public void Stretch(float from, float to, float insetBelow, float insetAbove, float aside)
        {
            RectTransform rect = face.rectTransform;
            rect.anchorMin = new Vector2(0f, from);
            rect.anchorMax = new Vector2(1f, to);
            rect.offsetMin = new Vector2(aside, insetBelow);
            rect.offsetMax = new Vector2(aside, -insetAbove);
        }

        public void Settle(bool chosen)
        {
            Object.Destroy(face.GetComponent<Button>());
            face.raycastTarget = false;
            if (chosen)
            {
                picture.GetComponent<LiveIcon>().Play();
                UiMotion.Pop(BerneoxUi.CreateIcon(face.transform, "check", ink).rectTransform.Place(1f, 0f, -50f, 46f, 120f, 120f));
                return;
            }
            face.color = theme.Raised;
            label.color = theme.Dim;
            label.fontSize = 46;
            // Its picture leaves, and the text takes the whole of what is left of the card.
            label.rectTransform.Fill(56f, 20f, 56f, 20f);
            picture.enabled = false;
        }
    }
}
