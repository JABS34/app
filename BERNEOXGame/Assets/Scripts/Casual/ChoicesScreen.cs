using System.Collections.Generic;
using System.Linq;
using Berneox.Choices;
using Berneox.Duels;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ¿Qué prefieres?: ten decisions between two options. Alone, with a summary to talk about; or for two with one
/// phone, where one chooses in secret and the other one guesses it (ChoicesScreen.Pair.cs).
/// </summary>
public sealed partial class ChoicesScreen : CasualGameScreen
{
    private const string BankPath = "BERNEOX/Choices/dilemmas";
    private const string RecordsKey = "berneox.choices.records";
    private const string CategoryKey = "berneox.choices.category";
    private const string PairKey = "berneox.choices.pair";
    // What the doors leave free below them for a button, and when there is none.
    private const float WithButton = 240f, WithoutButton = 70f;
    // Time to see what was chosen before the next decision comes.
    private const float SettleSeconds = 0.72f;
    // The second tap of a finger in a hurry falls on whatever has just come: it does not choose without having seen it.
    private const float SeeSeconds = 0.35f;

    private static List<Dilemma> available;

    /// <summary>The round of somebody who plays alone, or null.</summary>
    private ChoicesGame game;
    private int category;
    private float changedAt;
    /// <summary>When the current decision came, to know how long the choice takes.</summary>
    private float cameAt;
    /// <summary>When the pause began, or nothing if there is none.</summary>
    private float? stoppedAt;
    private RectTransform page;
    private ChoiceDoors doors;
    /// <summary>The door that is opening, with the next decision behind it.</summary>
    private ChoiceDoors opening;
    private Text number;
    private Text question;
    private Image[] steps;
    private float covered;
    private Color noteColor;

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

    // ---- Against a friend ------------------------------------------------------------------

    protected override DuelGame Kind => DuelGame.Choices;
    public static int Edition => Challenge.EditionOf(Available.Select(d => d.id));
    public static Challenge NextDuel(int seed) => Challenge.OfChoices(ChosenCategory, seed, Edition);
    private static int ChosenCategory => Mathf.Clamp(PlayerPrefs.GetInt(CategoryKey, DilemmaCategories.All), DilemmaCategories.All, DilemmaCategories.Count - 1);

    protected override void Recall()
    {
        category = ChosenCategory;
        forTwo = PlayerPrefs.GetInt(PairKey, 0) == 1;
    }

    protected override void Adopt(Challenge duel)
    {
        category = duel.Category;
        forTwo = false;
    }

    protected override int Steps => game.Count;
    /// <summary>The decisions of a usual round are those that this player had not seen.</summary>
    protected override bool NeedsItsOwnGame => pair == null;
    protected override Challenge? Played => IsDuel ? Challenge.OfChoices(category, Seed, Edition, DuelAnswers.Write(game.Turns)) : (Challenge?)null;

    protected override void HowFar(out int step, out int mark)
    {
        step = game.Index + (game.Current.Choice == Choice.None ? 0 : 1);
        // What somebody answers is only told at the end, all of it.
        mark = game.IsFinished ? DuelAnswers.Write(game.Turns) : 0;
    }

    /// <summary>The ten decisions with what each one chose. Where they agree there is a mark; where they do not, something to talk about.</summary>
    protected override bool BuildComparison(RectTransform room, int mine, int theirs)
    {
        Choice[] others = DuelAnswers.Read(theirs);
        bool large = BerneoxPreferences.LargeText;
        for (int i = 0; i < game.Count; i++)
        {
            ChoicesTurn turn = game.Turns[i];
            RectTransform row = BerneoxUi.CreateRect(room, "Row " + (i + 1));
            row.anchorMin = new Vector2(0f, 1f - (i + 1f) / game.Count);
            row.anchorMax = new Vector2(1f, 1f - (float)i / game.Count);
            row.offsetMin = row.offsetMax = Vector2.zero;
            string their = others[i] == Choice.Upper ? turn.Upper : others[i] == Choice.Lower ? turn.Lower : null;
            bool same = turn.Chosen != null && turn.Choice == others[i], apart = turn.Chosen != null && their != null && !same;
            Image mark = BerneoxUi.CreateImage(row, "Mark", BerneoxUi.Circle, same ? Theme.Good : apart ? Theme.Warm : Theme.Raised);
            mark.rectTransform.Place(0f, 0.5f, 0f, 0f, 64f, 64f);
            BerneoxUi.CreateIcon(mark.transform, same ? "heart" : apart ? "close" : "next", same || apart ? BerneoxPalette.Night : Theme.Dim).rectTransform.Fill(16f, 16f, 16f, 16f);
            BerneoxUi.CreateText(row, "Mine", turn.Chosen ?? "La saltaste", large ? 42 : 38, turn.Chosen == null ? Theme.Dim : Theme.Text, TextAnchor.LowerLeft, UiWeight.SemiBold).rectTransform.Fill(92f, 0f, 0f, 48f);
            RectTransform other = BerneoxUi.CreateText(row, "Theirs", same ? "Los dos igual" : their == null ? "Tu rival la saltó" : "Tu rival: " + LowerFirst(their), large ? 35 : 32, Theme.Dim, TextAnchor.UpperLeft).rectTransform;
            other.anchorMin = Vector2.zero;
            other.anchorMax = new Vector2(1f, 0f);
            other.offsetMin = new Vector2(92f, 4f);
            other.offsetMax = new Vector2(0f, 48f);
            UiMotion.Arrive(row, same ? -120f : 120f, 0f, 0.2f + 0.05f * i);
        }
        return true;
    }

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform start)
    {
        startPage = start;
        RectTransform modes = BerneoxUi.CreateRect(start, "Modes").Row(196f, 176f, Margin, Margin);
        AddChoice(modes, 0, "A solas", "Diez decisiones", !forTwo, () => PlayFor(false));
        AddChoice(modes, 1, "Para dos", "¿Cuánto me conoces?", forTwo, () => PlayFor(true));
        if (forTwo) AddPlayers(start, 396f);
        else AddRule(start, 396f, "Quédate con una", "Tócala, o tira de la puerta.", Picture);

        AddHeading(start, 650f, "Tema");
        ChoicesRecords records = LoadRecords();
        RectTransform topics = BerneoxUi.CreateRect(start, "Topics").Row(728f, 588f, Margin, Margin);
        for (int i = DilemmaCategories.All; i < DilemmaCategories.Count; i++) AddTopic(topics, i, records);

        int drafts = Available.FindAll(d => !d.IsReviewed).Count;
        if (drafts > 0) AddParagraph(start, 1336f, 100f, "Versión de desarrollo: " + drafts + " de " + Available.Count + " decisiones están sin revisar.");
        AddHero(start, drafts > 0 ? 1440f : 1336f, 224f, Picture);
        AddActions(start, "Empezar", Begin);
    }

    private void PlayFor(bool two)
    {
        forTwo = two;
        PlayerPrefs.SetInt(PairKey, two ? 1 : 0);
        PlayerPrefs.Save();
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
        doors = opening = null;
        stoppedAt = null;
        covered = 0f;
        noteColor = Theme.Dim;
        if (forTwo)
        {
            game = null;
            BuildPair();
            return;
        }
        pair = null;
        game = new ChoicesGame(Draw(0), Seed);
        BuildHeader(game.Count, 0f);
        question.text = "¿Qué prefieres?";
        PlaceBelow(BerneoxUi.CreateButton(page, "Saltar", Theme.Raised, Theme.Text, () => { if (IsSeen) Choose(Choice.Skipped); }, 46, 36f));
        ShowDilemma();
    }

    /// <summary>The decisions of a new game, with some more for those that get swapped.</summary>
    private List<Dilemma> Draw(int spares)
    {
        ChoicesRecords records = LoadRecords();
        // In a duel both get the same ones, whatever each has already seen.
        List<Dilemma> drawn = ChoicesDraw.Draw(Available, category, IsDuel ? new ChoicesRecords() : records, new System.Random(Seed), spares);
        records.StartRound();
        BerneoxStorage.Save(RecordsKey, records);
        return drawn;
    }

    /// <summary>A decision counts as seen when it appears, not when the round starts.</summary>
    private static void See(Dilemma shown)
    {
        ChoicesRecords records = LoadRecords();
        records.See(shown, Available);
        BerneoxStorage.Save(RecordsKey, records);
    }

    /// <param name="inset">Room for a drawing before the text.</param>
    private void BuildHeader(int count, float inset)
    {
        number = BerneoxUi.CreateText(page, "Number", string.Empty, 46, Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        number.rectTransform.Row(46f, 80f, Margin + inset, 200f);
        question = BerneoxUi.CreateText(page, "Question", string.Empty, 76, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        question.rectTransform.Row(136f, 96f, Margin + inset, inset > 0f ? 30f : Margin);
        RectTransform track = BerneoxUi.CreateRect(page, "Steps").Row(254f, 14f, Margin, Margin);
        steps = new Image[count];
        for (int i = 0; i < steps.Length; i++)
        {
            steps[i] = BerneoxUi.CreatePanel(track, "Step", Theme.Raised, 7f);
            steps[i].raycastTarget = false;
            steps[i].rectTransform.Column(i, steps.Length, 12f);
        }
    }

    private static void PlaceBelow(Button button)
    {
        RectTransform place = (RectTransform)button.transform;
        place.anchorMin = Vector2.zero;
        place.anchorMax = new Vector2(1f, 0f);
        place.offsetMin = new Vector2(Margin, 56f);
        place.offsetMax = new Vector2(-Margin, 204f);
    }

    private void ShowDilemma()
    {
        See(game.Current.Dilemma);
        NewDoors(WithButton, game.Current.Upper, game.Current.Lower, game.Current.Dilemma, Choose);
        number.text = "Decisión " + (game.Index + 1) + " de " + game.Count;
        RefreshSteps();
    }

    /// <summary>Two doors with a decision. If another one covers the page, it opens and they are behind it.</summary>
    private void NewDoors(float bottom, string upper, string lower, Dilemma dilemma, System.Action<Choice> choose)
    {
        OpenDoor();
        doors = ChoiceDoors.Create(page, Theme, bottom, upper, lower, PictureOf(DilemmaCategories.IndexOf(dilemma.category)),
            choice => { if (IsSeen) choose(choice); });
        changedAt = cameAt = Time.unscaledTime;
    }

    private void OpenDoor()
    {
        if (doors == null) return;
        opening = doors;
        doors = null;
        opening.Open();
    }

    /// <summary>How long the current decision has been in sight, without the pauses.</summary>
    private double Thought => Time.unscaledTime - cameAt;
    /// <summary>Whether somebody can already mean what they touch. A finger that lifts during a pause does not.</summary>
    private bool IsSeen => !stoppedAt.HasValue && Thought >= SeeSeconds;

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
        if (!game.Choose(choice, Thought)) return;
        BerneoxSound.Play(choice == Choice.Skipped ? Sfx.CardMiss : Sfx.CardPair, 0.7f);
        changedAt = Time.unscaledTime;
        doors.Settle(choice);
        RefreshSteps();
        UiMotion.Beat(steps[game.Index].rectTransform, 0.5f);
        if (choice != Choice.Skipped) Sparks.BurstOver(doors.Of(choice), BerneoxPalette.Mist, 26, 900f);
    }

    protected override void Advance()
    {
        if (pair != null)
        {
            AdvancePair();
            return;
        }
        if (game.Current.Choice == Choice.None) return;
        float wait = game.Current.Choice == Choice.Skipped ? SettleSeconds * 0.4f : SettleSeconds;
        if (Time.unscaledTime - changedAt < wait) return;
        game.Next();
        if (!game.IsFinished)
        {
            ShowDilemma();
            return;
        }
        EndRound(game.IsPlayed && Counts);
    }

    private void EndRound(bool counts)
    {
        ChoicesRecords records = LoadRecords();
        if (counts) records.rounds++;
        BerneoxStorage.Save(RecordsKey, records);
        BerneoxSound.Play(Sfx.LevelWon);
        Finish(0f);
    }

    protected override void Animate()
    {
        // Over a door of any colour, the text of the page is dark.
        float cover = opening != null ? opening.Cover : doors != null ? doors.Cover : 0f;
        if (cover != covered)
        {
            covered = cover;
            number.color = Color.Lerp(noteColor, BerneoxPalette.Night, cover);
            question.color = Color.Lerp(Theme.Text, BerneoxPalette.Night, cover);
        }
        if (pair != null) AnimatePair();
    }

    protected override void Suspend() => stoppedAt = Time.unscaledTime;

    /// <summary>The time of the pause does not count, neither to go on nor to know how long a choice took.</summary>
    protected override void Resumed()
    {
        if (!stoppedAt.HasValue) return;
        float gone = Time.unscaledTime - stoppedAt.Value;
        changedAt += gone;
        cameAt += gone;
        stoppedAt = null;
    }

    // The decisions that appeared already count as seen; a round that was not finished does not count.
    protected override void Abandon() { }

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform results)
    {
        if (pair != null)
        {
            BuildPairResults(results);
            return;
        }
        BerneoxUi.CreateText(results, "Title", "Tus elecciones", 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(44f, 124f, Margin, Margin);
        int skipped = game.Count - game.Chosen;
        string detail = skipped == 0 ? "¿Coinciden con las de quien tienes al lado?" : !game.IsPlayed ? "Elige al menos " + game.Needed + " para que la ronda cuente."
            : "Elegiste " + game.Chosen + " y saltaste " + skipped + ".";
        BerneoxUi.CreateText(results, "Detail", detail, 42, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(160f, 60f, Margin, Margin);
        bool large = BerneoxPreferences.LargeText;
        ChoicesPortrait portrait = new ChoicesPortrait(game.Turns);
        float told = AddPortrait(results, 240f, portrait);
        // The list takes the height that is left above the buttons, whatever the phone.
        RectTransform list = BerneoxUi.CreateRect(results, "List").Fill(Margin, told > 0f ? 240f + told + 16f : 250f, Margin, 400f);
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
        AddActions(results, "Jugar otra vez", Begin, "Volver al inicio", Leave);
    }

    /// <summary>How the round was, only with what was chosen and the time it took. Returns the height that it takes.</summary>
    private float AddPortrait(RectTransform results, float top, ChoicesPortrait portrait)
    {
        if (portrait.IsEmpty) return 0f;
        bool timed = portrait.Quickest != null;
        // With large text the list needs the room of the sentence.
        bool told = portrait.Detail != null && !(timed && BerneoxPreferences.LargeText);
        float height = !timed ? 160f : told ? 284f : 232f;
        Image tile = BerneoxUi.CreatePanel(results, "Portrait", Theme.Raised.WithAlpha(Glass), 36f);
        tile.raycastTarget = false;
        tile.rectTransform.Row(top, height, Margin, Margin);
        if (timed)
        {
            AddMoment(tile.rectTransform, 20f, "bolt", "Lo más rápido", portrait.Quickest);
            AddMoment(tile.rectTransform, 118f, "moon", "Lo más pensado", portrait.Slowest);
            if (told) BerneoxUi.CreateText(tile.transform, "Detail", portrait.Detail, Fit(portrait.Detail, 900f, 36), Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold)
                .rectTransform.Row(222f, 48f, 30f, 20f);
            return height;
        }
        BerneoxUi.CreatePicture(tile.transform, Picture, true).rectTransform.Place(0f, 0.5f, 28f, 0f, 116f, 116f);
        BerneoxUi.CreateText(tile.transform, "Detail", portrait.Detail, 42, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(172f, 0f, 30f, 0f);
        return height;
    }

    private void AddMoment(RectTransform tile, float top, string picture, string name, ChoicesTurn turn)
    {
        RectTransform row = BerneoxUi.CreateRect(tile, name).Row(top, 92f, 28f, 28f);
        BerneoxUi.CreatePicture(row, picture, true).rectTransform.Place(0f, 0.5f, 0f, 0f, 80f, 80f);
        BerneoxUi.CreateText(row, "Time", name + ": " + PairLines.Spell(turn.Seconds), 32, Theme.Dim).rectTransform.Row(0f, 40f, 104f);
        BerneoxUi.CreateText(row, "Chosen", turn.Chosen, Fit(turn.Chosen, 800f, 42), Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(40f, 50f, 104f);
    }

    /// <summary>The greatest size with which a text fits in one line.</summary>
    private static int Fit(string text, float width, int most) => Mathf.Min(most, (int)(width / (Mathf.Max(1, text.Length) * 0.48f)));

    private static string LowerFirst(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);
}
