using System.Collections.Generic;
using System.Linq;
using Berneox.Duels;
using Berneox.Progress;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Trivia: ten questions at random, each one explained after answering. There is one help of each kind and, three
/// times per game, two books to choose the subject from.
/// </summary>
public sealed partial class TriviaScreen : CasualGameScreen
{
    private const string BankPath = "BERNEOX/Trivia/questions";
    private const string RecordsKey = "berneox.trivia.records";
    private const string TimedKey = "berneox.trivia.timed";
    private const int LastSeconds = 5;
    private const float AnswerTop = 722f;
    private const float AnswerHeight = 130f;
    private const float AnswerGap = 16f;
    /// <summary>Where the answers end and the owl begins.</summary>
    private const float OwlTop = 1306f;
    private const float ActionRoom = 214f;
    private const float LeaveSeconds = 0.16f, OpenSeconds = 0.38f, FallSeconds = 0.55f, FlySeconds = 0.5f;
    /// <summary>The helps come up where «Siguiente» was, and the answers under the books: a finger that taps twice must not spend or answer anything.</summary>
    private const float SettleSeconds = 0.25f;

    private static readonly string[] Difficulties = { "fácil", "media", "difícil" };
    /// <summary>Drawing and cover of each subject, in the order of <see cref="TriviaCategories"/>. The covers are dark enough to write on them in both themes.</summary>
    private static readonly string[] Emblems =
    {
        "subject_cultura", "subject_tecnologia", "subject_ciencia", "subject_historia", "subject_entretenimiento", "subject_videojuegos", "subject_deportes"
    };
    private static readonly Color[] Covers =
    {
        BerneoxPalette.Hex(0x1F6670), BerneoxPalette.Hex(0x2C5488), BerneoxPalette.Hex(0x3A6634), BerneoxPalette.Hex(0x84491A),
        BerneoxPalette.Hex(0x8E2D58), BerneoxPalette.Hex(0x5036A0), BerneoxPalette.Hex(0x9E3F18)
    };
    private static readonly string[] Praises = { "¡Correcto!", "¡Eso es!", "¡Exacto!", "¡Muy bien!", "¡La sabías!" };
    /// <summary>What the owl says when there is nothing better to say.</summary>
    private static readonly string[] Sayings =
    {
        "Lee las cuatro respuestas antes de elegir.", "Si dudas entre dos, piensa en la que no puede ser.", "A veces la respuesta está escondida en la pregunta.",
        "La primera corazonada suele ser buena.", "Fallar también enseña: mira siempre la explicación."
    };
    private static List<TriviaQuestion> available;

    /// <summary>The row of an answer. What is written on it can fall and leave its place empty.</summary>
    private struct AnswerRow
    {
        public Image Body;
        public RectTransform Inside;
        public CanvasGroup Group;
        public Text Label;
        /// <summary>When it begins to fall, or a negative number if it stays.</summary>
        public float FallsAt;
    }

    private TriviaGame game;
    private TriviaRecordKind beaten;
    private int bestBefore;
    private bool timed;
    private int shownSecond;
    private RectTransform page;
    /// <summary>All that a pause hides: the question, the owl and the helps.</summary>
    private RectTransform table;
    private RectTransform card;
    private Text score;
    private Text clock;
    /// <summary>The clock and the strip under it.</summary>
    private GameObject timer;
    private RectTransform timeLeft;
    private Text worth;
    private TriviaChain chain;
    private TriviaHelpBar helps;
    private TriviaOwl owl;
    private StreakCheer cheer;
    private readonly AnswerRow[] rows = new AnswerRow[4];
    private readonly RectTransform[] bookCovers = new RectTransform[2];
    private int saying;

    // What moves by itself: the card that leaves, the points that fly to the counter and the counter that climbs.
    private RectTransform leaving;
    private CanvasGroup leavingGroup;
    private RectTransform openedBook;
    private float leftAt;
    private float settledAt;
    private Text points;
    private float flewAt;
    private float flyFrom;
    private float shownScore;

    protected override string Title => "Trivia";
    protected override string Picture => "trivia";
    protected override Color UpperLight => BerneoxPalette.Hex(0x4FA3C7);
    protected override Color LowerLight => BerneoxPalette.Lantern;
    protected override string[] Floating => new[] { "game_trivia", "memory_star", "memory_leaf", "clock" };

    /// <summary>Questions of this version. Drafts only come in the Editor and in development builds.</summary>
    private static List<TriviaQuestion> Available
    {
        get
        {
            if (available != null) return available;
            available = new List<TriviaQuestion>();
            TextAsset file = Resources.Load<TextAsset>(BankPath);
            if (file == null) return available;
            foreach (TriviaQuestion question in JsonUtility.FromJson<TriviaBank>(file.text).questions)
                if (question.IsComplete && (question.IsReviewed || Debug.isDebugBuild)) available.Add(question);
            return available;
        }
    }

    /// <summary>Whether this version has enough questions to play.</summary>
    public static bool IsReady => TriviaDraw.IsEnough(Available);

    public static TriviaRecords LoadRecords() => BerneoxStorage.Load<TriviaRecords>(RecordsKey);

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.Save();
    }

    // ---- Against a friend ------------------------------------------------------------------

    protected override DuelGame Kind => DuelGame.Trivia;
    public static int Edition => Challenge.EditionOf(Available.Select(q => q.id));
    public static Challenge NextDuel(int seed) => Challenge.OfTrivia(IsTimed, seed, Edition);
    private static bool IsTimed => PlayerPrefs.GetInt(TimedKey, 1) == 1;
    protected override void Recall() => timed = IsTimed;
    protected override void Adopt(Challenge duel) => timed = duel.Timed;
    protected override int Steps => game.Count;
    /// <summary>The questions of a usual game are those that this player had not seen for a while.</summary>
    protected override bool NeedsItsOwnGame => true;
    protected override Challenge? Played => IsDuel ? Challenge.OfTrivia(timed, Seed, Edition, game.Score) : (Challenge?)null;

    protected override void HowFar(out int step, out int mark)
    {
        step = game.Index + (game.Phase == TriviaPhase.Asking || game.Phase == TriviaPhase.Choosing ? 0 : 1);
        mark = game.Score;
    }

    private static string SubjectOf(TriviaQuestion question) => TriviaCategories.Names[TriviaCategories.IndexOf(question.category)];
    private static string EmblemOf(TriviaQuestion question) => Emblems[TriviaCategories.IndexOf(question.category)];

    // ---- Game ----------------------------------------------------------------------------

    protected override void BuildGame(RectTransform gamePage)
    {
        page = gamePage;
        card = leaving = openedBook = null;
        saying = Random.Range(0, Sayings.Length);
        TriviaRecords records = LoadRecords();
        bestBefore = records.BestScore(timed);
        // In a duel nothing depends on who plays: neither what they have seen nor what they should practise.
        TriviaHand hand = TriviaDraw.Deal(Available, IsDuel ? new List<string>() : records.recent, new System.Random(Seed));
        records.Remember(hand.Questions);
        BerneoxStorage.Save(RecordsKey, records);
        game = new TriviaGame(hand.Questions, timed, Seed, hand.Spares, IsDuel ? -1 : records.SubjectToPractise());

        chain = TriviaChain.Create(page, Theme, Margin, 54f, game.Count);
        score = BerneoxUi.CreateText(page, "Score", "0 puntos", 72, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        score.rectTransform.Row(140f, 96f, Margin, 300f);
        shownScore = 0f;
        // The seconds change the clock and its strip all the time: apart, the rest of the page is not drawn again with them.
        RectTransform time = BerneoxUi.CreateRect(page, "Time").Row(140f, 128f, Margin, Margin).Apart();
        clock = BerneoxUi.CreateText(time, "Clock", string.Empty, 72, Theme.Text, TextAnchor.MiddleRight, UiWeight.SemiBold);
        clock.rectTransform.Row(0f, 96f, 640f, 0f);
        timer = time.gameObject;
        timer.SetActive(timed);
        Image strip = BerneoxUi.CreatePanel(time, "Track", Theme.Raised, 7f);
        strip.raycastTarget = false;
        strip.rectTransform.Row(114f, 14f);
        Image fill = BerneoxUi.CreatePanel(strip.transform, "Fill", Theme.Gold, 7f);
        fill.raycastTarget = false;
        timeLeft = fill.rectTransform.Fill();

        table = BerneoxUi.CreateRect(page, "Table").Fill();
        owl = new TriviaOwl(table, Theme, Picture, Chat);
        helps = TriviaHelpBar.Create(table, Theme, Margin, 56f, TouchHelp);
        points = BerneoxUi.CreateText(BerneoxUi.CreateRect(page, "Flying Points").Fill().Apart(), "Points", string.Empty, 72, Theme.Good, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        points.enabled = false;
        cheer = StreakCheer.Create(page, Sparks, 420f);
        ShowPlace();
    }

    protected override void Advance()
    {
        if (game.Phase != TriviaPhase.Asking) return;
        bool hadMissed = game.HasMissed;
        game.Tick(Time.unscaledDeltaTime);
        RefreshClock();
        if (game.Phase != TriviaPhase.Asking)
        {
            BerneoxSound.Play(Sfx.TimeUp);
            Reveal();
        }
        else if (game.HasMissed && !hadMissed)
        {
            BerneoxSound.Play(Sfx.GoOn);
            Forgiven("Se acabó el tiempo, pero no cuenta. Tienes unos segundos más.");
        }
    }

    // Without this, a pause would be free time to think.
    protected override void Suspend() => table.gameObject.SetActive(false);
    protected override void Resumed() => table.gameObject.SetActive(true);
    // A game that was not finished leaves no record.
    protected override void Abandon() { }

    private void Answer(int option)
    {
        if (Time.unscaledTime < settledAt || !game.Answer(option)) return;
        if (game.Phase == TriviaPhase.Asking)
        {
            BerneoxSound.Play(Sfx.CardMiss);
            Cross(option);
            Forgiven("Esa no era, pero no cuenta. Prueba otra.");
            return;
        }
        BerneoxSound.Play(game.WasRight ? Sfx.CardPair : Sfx.CardMiss, game.WasRight ? 0.7f : 1f);
        Reveal();
    }

    /// <summary>The second chance has saved the question, which goes on for half of its points.</summary>
    private void Forgiven(string words)
    {
        helps.Show(game);
        ShowWorth();
        owl.Say(words);
        owl.React(false);
    }

    private void TouchHelp(TriviaHelp help)
    {
        if (Time.unscaledTime < settledAt) return;
        if (game.StateOf(help) == TriviaHelpState.Locked)
        {
            int missing = TriviaGame.StreakForDouble - game.Streak;
            UiMotion.Shake(helps.TileOf(help), 12f);
            owl.Say(missing == 1 ? "Acierta esta y «Vale doble» es tuyo." : "«Vale doble» se gana con " + missing + " aciertos seguidos.");
            return;
        }
        if (!game.Use(help)) return;
        helps.Show(game);
        Sparks.BurstOver(helps.TileOf(help), Theme.Gold, 16, 560f);
        switch (help)
        {
            case TriviaHelp.Half:
                BerneoxSound.Play(Sfx.Wings);
                float now = Time.unscaledTime;
                for (int i = 0, fallen = 0; i < rows.Length; i++)
                    if (game.IsRemoved(i) && rows[i].FallsAt < 0f && i != game.MissedAnswer) Drop(i, now + 0.12f * fallen++);
                owl.Say(game.HasMissed ? "Fuera otra. Solo quedan dos." : "Fuera dos. Es una de las que quedan.");
                owl.React(true);
                break;
            case TriviaHelp.Swap:
                RememberChange();
                ShowPlace();
                owl.Say("Aquí tienes otra del mismo nivel.");
                owl.React(true);
                break;
            case TriviaHelp.SecondChance:
                BerneoxSound.Play(Sfx.Perfect, 0.7f);
                owl.Say("El primer fallo no cuenta. Prueba sin miedo.");
                break;
            default:
                BerneoxSound.Play(Sfx.Boon, 0.7f);
                ShowWorth();
                Sparks.BurstOver(worth.rectTransform, Theme.Gold, 20, 620f);
                owl.Say("Esta pregunta vale el doble. ¡A por ella!");
                break;
        }
    }

    private void OpenBook(int side)
    {
        RectTransform cover = bookCovers[side];
        if (!game.OpenBook(side)) return;
        RememberChange();
        BerneoxSound.Play(Sfx.Rustle);
        Sparks.BurstOver(cover, Theme.Gold, 26, 900f);
        ShowPlace(cover);
    }

    /// <summary>The questions of this game are not the same: those that were read must not come back soon.</summary>
    private void RememberChange()
    {
        TriviaRecords records = LoadRecords();
        records.RememberAgain(game.Seen);
        BerneoxStorage.Save(RecordsKey, records);
    }

    private void GoOn()
    {
        // Two fingers may come up at once, and a game is written down once.
        if (game.Phase != TriviaPhase.Explaining) return;
        game.Next();
        if (game.Phase != TriviaPhase.Finished)
        {
            ShowPlace();
            return;
        }
        beaten = TriviaRecordKind.None;
        if (Counts)
        {
            TriviaRecords records = LoadRecords();
            beaten = records.Register(game);
            BerneoxStorage.Save(RecordsKey, records);
        }
        BerneoxSound.Play(Sfx.LevelWon);
        Finish(0f);
    }

    /// <summary>Whoever pokes the owl gets another piece of advice.</summary>
    private void Chat()
    {
        BerneoxSound.Play(Sfx.Owl, 0.4f);
        Sparks.BurstOver(owl.Picture, UpperLight, 14, 560f);
        if (game.Phase != TriviaPhase.Asking) return;
        saying = (saying + 1) % Sayings.Length;
        owl.Say(Sayings[saying]);
    }

    // ---- What is on the table ------------------------------------------------------------

    /// <summary>Clears the table and puts on it the next question, or the two books when they come.</summary>
    /// <param name="opened">The cover of the book that the question comes out of, if there is one.</param>
    private void ShowPlace(RectTransform opened = null)
    {
        SendAway(opened);
        cheer.Hush();
        settledAt = Time.unscaledTime + SettleSeconds;
        card = BerneoxUi.CreateRect(table, "Card").Fill();
        // Under the owl and the helps, which stay. It arrives over the card that leaves, but from behind the open book.
        card.SetSiblingIndex(leaving == null || openedBook != null ? 0 : 1);
        if (leaving != null && openedBook != null) leaving.SetAsLastSibling();
        shownSecond = -1;
        chain.Show(game);
        bool isAsking = game.Phase == TriviaPhase.Asking;
        timer.SetActive(timed && isAsking);
        helps.gameObject.SetActive(isAsking);
        if (isAsking) ShowQuestion();
        else ShowBooks();
        // What leaves goes first: two questions at once could not be read. And nothing sets off from outside the screen.
        float wait = leaving == null ? 0f : openedBook != null ? OpenSeconds * 0.6f : LeaveSeconds * 0.7f;
        for (int i = 0; i < card.childCount; i++)
            UiMotion.Arrive((RectTransform)card.GetChild(i), isAsking ? Margin - 8f : 0f, isAsking ? 0f : -160f, wait + (isAsking ? 0.03f : 0.07f) * i, 0.28f);
    }

    private void ShowQuestion()
    {
        bool large = BerneoxPreferences.LargeText;
        TriviaQuestion question = game.Question;
        RefreshClock();
        BerneoxSound.Play(Sfx.CardFlip, 0.6f);

        RectTransform line = BerneoxUi.CreateRect(card, "Subject").Row(286f, 72f, Margin, Margin);
        BerneoxUi.CreatePicture(line, EmblemOf(question)).rectTransform.Place(0f, 0.5f, 0f, 0f, 72f, 72f);
        string subject = SubjectOf(question) + ", " + Difficulties[question.difficulty - 1];
        BerneoxUi.CreateText(line, "Name", question.IsReviewed ? subject : subject + ". Sin revisar", 40, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Fill(88f, 0f, 230f, 0f);
        worth = BerneoxUi.CreateText(line, "Worth", string.Empty, 44, Theme.Text, TextAnchor.MiddleRight, UiWeight.SemiBold);
        worth.rectTransform.Place(1f, 0.5f, 0f, 0f, 230f, 60f);
        ShowWorth();
        BerneoxUi.CreateText(card, "Question", question.question, large ? 68 : 56, Theme.Text, TextAnchor.UpperLeft, UiWeight.SemiBold)
            .rectTransform.Row(370f, 336f, Margin, Margin);
        for (int i = 0; i < rows.Length; i++) rows[i] = AddAnswer(i, large ? 54 : 44);

        helps.Show(game);
        helps.Enter(game.StateOf(TriviaHelp.Double) == TriviaHelpState.Ready && WasJustEarned());
        owl.Room.Fill(Margin, OwlTop, Margin, 56f + TriviaHelpBar.Height + 10f);
        owl.Say(Greeting());
    }

    /// <summary>«Vale doble» was won with the answer before this one, with or without books in between.</summary>
    private bool WasJustEarned() => game.Streak == TriviaGame.StreakForDouble && game.MarkOf(game.Index) == TriviaMark.None;

    /// <summary>What the owl says when a question arrives: how to play at first, and later what the moment asks for.</summary>
    private string Greeting()
    {
        if (game.Index == 0) return "Tienes tres comodines, uno de cada. Úsalos cuando dudes.";
        if (game.Index + 1 == game.Count) return game.HelpsLeft > 0 ? "La última. Si guardas algún comodín, este es su momento." : "La última. ¡Tú puedes!";
        if (WasJustEarned() && game.StateOf(TriviaHelp.Double) == TriviaHelpState.Ready) return "«Vale doble» es tuyo. Guárdalo para una que te sepas.";
        if (game.StateOf(TriviaHelp.Double) == TriviaHelpState.Locked && game.Streak == TriviaGame.StreakForDouble - 1) return "Acierta esta y ganas «Vale doble».";
        if (game.MarkOf(game.Index - 1) == TriviaMark.Wrong) return "Aquella ya pasó. A por esta.";
        saying = (saying + 1) % Sayings.Length;
        return Sayings[saying];
    }

    private void ShowWorth()
    {
        string now = game.Worth + " puntos";
        if (worth.text == now) return;
        bool changes = worth.text.Length > 0;
        worth.text = now;
        worth.color = game.StateOf(TriviaHelp.Double) == TriviaHelpState.Active ? Theme.Highlight : Theme.Text;
        if (changes) UiMotion.Beat(worth.rectTransform, 0.3f, 0.4f);
    }

    private AnswerRow AddAnswer(int option, int size)
    {
        Image body = BerneoxUi.CreatePanel(card, "Answer " + (option + 1), Theme.Raised.WithAlpha(Glass), 32f);
        body.rectTransform.Row(AnswerTop + option * (AnswerHeight + AnswerGap), AnswerHeight, Margin, Margin);
        RectTransform inside = BerneoxUi.CreateRect(body.transform, "Inside").Fill();
        Image disc = BerneoxUi.CreateImage(inside, "Letter", BerneoxUi.Circle, Theme.Selected);
        disc.rectTransform.Place(0f, 0.5f, 26f, 0f, 76f, 76f);
        BerneoxUi.CreateText(disc.transform, "Name", ((char)('A' + option)).ToString(), 44, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        Text label = BerneoxUi.CreateText(inside, "Label", game.Answers[option], size, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        label.rectTransform.Fill(126f, 0f, 116f, 0f);
        BerneoxUi.MakeButton(body, () => Answer(option)).Reaching(AnswerGap * 0.5f);
        return new AnswerRow { Body = body, Inside = inside, Group = inside.gameObject.AddComponent<CanvasGroup>(), Label = label, FallsAt = -1f };
    }

    /// <summary>What is written on an answer lets go like a leaf, and its place stays empty.</summary>
    private void Drop(int option, float when)
    {
        Close(option);
        rows[option].Body.color = Theme.Raised.WithAlpha(0.3f);
        rows[option].FallsAt = when;
        if (BerneoxPreferences.ReducedMotion) rows[option].Inside.gameObject.SetActive(false);
    }

    /// <summary>The answer that failed, with its cross. It cannot be touched again.</summary>
    private void Cross(int option)
    {
        Close(option);
        rows[option].Label.color = Theme.Dim;
        UiMotion.Pop(BerneoxUi.CreateIcon(rows[option].Body.transform, "close", Theme.Alert).rectTransform.Place(1f, 0.5f, -36f, 0f, 68f, 68f));
        UiMotion.Shake(rows[option].Body.rectTransform);
    }

    private void Close(int option)
    {
        // Without its button, and not with it disabled: that would fade the row, and here each one has its own colour.
        rows[option].Body.GetComponent<Button>().enabled = false;
        rows[option].Body.raycastTarget = false;
    }

    // ---- After the answer ----------------------------------------------------------------

    /// <summary>The answer is in: the right one lights up, the owl explains it and the points go to the counter.</summary>
    private void Reveal()
    {
        bool isRight = game.WasRight;
        for (int i = 0; i < rows.Length; i++)
        {
            Close(i);
            if (i == game.RightAnswer)
            {
                rows[i].Body.color = Theme.Solved;
                rows[i].Label.color = BerneoxTheme.Light.Text;
                UiMotion.Pop(BerneoxUi.CreateIcon(rows[i].Body.transform, "check", BerneoxTheme.Light.Good).rectTransform.Place(1f, 0.5f, -36f, 0f, 68f, 68f));
                UiMotion.Beat(rows[i].Body.rectTransform, 0.04f, 0.34f);
            }
            else if (i == game.ChosenAnswer) Cross(i);
            else rows[i].Label.color = Theme.Dim;
        }
        RectTransform lantern = chain.Light(game);
        helps.gameObject.SetActive(false);
        timer.SetActive(false);
        owl.Room.Fill(Margin, OwlTop, Margin, ActionRoom);
        owl.Explain(Verdict(), isRight ? Theme.Good : Theme.Alert, game.Question.explanation, Footnote(out Color ink), ink);
        owl.React(isRight);
        AddActions(card, game.Index + 1 == game.Count ? "Ver resultados" : "Siguiente", GoOn);
        if (isRight)
        {
            Sparks.BurstOver(rows[game.RightAnswer].Body.rectTransform, Theme.Good, 24, 820f);
            Sparks.BurstOver(lantern, TriviaChain.HeatOf(game.Streak), 10 + 2 * game.Streak, 460f);
            Fly("+" + game.LastPoints, game.RightAnswer);
        }
        if (game.HasJustEarned) BerneoxSound.Play(Sfx.BoonTaken, 0.7f);
        // An answer that was right at the second time leaves the streak as it was: there is nothing new to cheer.
        if (game.MarkOf(game.Index) != TriviaMark.RightAtSecond) cheer.Follow(game.Streak, Streaks.Trivia);
    }

    private string Verdict()
    {
        if (!game.WasRight) return game.ChosenAnswer < 0 ? "Se acabó el tiempo" : "No era esa";
        return (game.HasMissed ? "¡A la segunda!" : Praises[game.Index % Praises.Length]) + " +" + game.LastPoints + " puntos";
    }

    /// <summary>The last line of the owl: what has just been won, or where the points or the answer come from.</summary>
    private string Footnote(out Color ink)
    {
        ink = Theme.Highlight;
        if (game.HasJustEarned) return "Has ganado «Vale doble»";
        ink = Theme.Dim;
        if (game.LastStreakPoints > 0) return game.LastPoints - game.LastStreakPoints + " y " + game.LastStreakPoints + " más por la racha";
        return string.IsNullOrEmpty(game.Question.source) ? null : "Fuente: " + game.Question.source;
    }

    private void Fly(string text, int option)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        points.text = text;
        points.color = Theme.Good;
        points.rectTransform.Place(0f, 1f, 0f, 0f, 360f, 96f);
        flyFrom = AnswerTop + option * (AnswerHeight + AnswerGap) + 17f;
        flewAt = Time.unscaledTime;
        points.enabled = true;
        MovePoints(0f);
    }

    // ---- What moves ----------------------------------------------------------------------

    /// <summary>The card on the table leaves to one side, unless a book has been opened: then its cover turns over first.</summary>
    private void SendAway(RectTransform opened)
    {
        FinishLeaving();
        if (card == null) return;
        openedBook = opened;
        leaving = card;
        card = null;
        if (BerneoxPreferences.ReducedMotion)
        {
            FinishLeaving();
            return;
        }
        leavingGroup = leaving.gameObject.AddComponent<CanvasGroup>();
        leavingGroup.blocksRaycasts = false;
        leavingGroup.interactable = false;
        foreach (Graphic each in leaving.GetComponentsInChildren<Graphic>()) each.raycastTarget = false;
        leftAt = Time.unscaledTime;
    }

    private void FinishLeaving()
    {
        if (leaving != null) Destroy(leaving.gameObject);
        leaving = null;
        openedBook = null;
    }

    protected override void Animate()
    {
        float now = Time.unscaledTime;
        if (leaving != null)
        {
            float t = (now - leftAt) / (openedBook == null ? LeaveSeconds : OpenSeconds);
            if (t >= 1f) FinishLeaving();
            else
            {
                if (openedBook == null)
                {
                    leavingGroup.alpha = 1f - t * t;
                    leaving.anchoredPosition = new Vector2((8f - Margin) * t, 0f);
                }
                else
                {
                    leavingGroup.alpha = Mathf.Min(1f, (1f - t) * 2.2f);
                    openedBook.localScale = new Vector3(Mathf.Cos(Mathf.Min(1f, t * 1.5f) * Mathf.PI * 0.5f), 1f, 1f);
                }
            }
        }
        for (int i = 0; i < rows.Length; i++) MoveRow(ref rows[i], now);
        if (points.enabled)
        {
            float t = (now - flewAt) / FlySeconds;
            if (t < 1f) MovePoints(t);
            else
            {
                points.enabled = false;
                UiMotion.Beat(score.rectTransform, 0.12f);
            }
        }
        // The counter waits for the points that are still flying.
        else if (shownScore < game.Score)
        {
            shownScore = BerneoxPreferences.ReducedMotion ? game.Score : Mathf.MoveTowards(shownScore, game.Score, Mathf.Max(240f, (game.Score - shownScore) * 7f) * Time.unscaledDeltaTime);
            score.text = Mathf.RoundToInt(shownScore) + " puntos";
        }
    }

    private static void MoveRow(ref AnswerRow row, float now)
    {
        if (row.FallsAt < 0f || now < row.FallsAt || row.Inside == null || !row.Inside.gameObject.activeSelf) return;
        float t = (now - row.FallsAt) / FallSeconds;
        if (t >= 1f)
        {
            row.Inside.gameObject.SetActive(false);
            return;
        }
        row.Inside.anchoredPosition = new Vector2(Mathf.Sin(t * 7f) * 46f, -190f * t * t);
        row.Inside.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 7f);
        row.Group.alpha = 1f - t * t;
    }

    private void MovePoints(float t)
    {
        float eased = t * t * (3f - 2f * t);
        points.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(560f, Margin, eased) + Mathf.Sin(t * Mathf.PI) * 90f, -Mathf.Lerp(flyFrom, 140f, eased));
        points.color = Theme.Good.WithAlpha(Mathf.Min(1f, (1f - t) * 5f));
    }

    private void RefreshClock()
    {
        if (!timed) return;
        timeLeft.anchorMax = new Vector2((float)(game.SecondsLeft / game.SecondsAllowed), 1f);
        int second = Mathf.CeilToInt((float)game.SecondsLeft);
        if (second == shownSecond) return;
        shownSecond = second;
        bool hurry = second <= LastSeconds;
        if (hurry && second > 0 && game.Phase == TriviaPhase.Asking)
        {
            BerneoxSound.Play(Sfx.Tick, 0.5f, 0f);
            UiMotion.Beat(clock.rectTransform, 0.1f);
        }
        clock.text = second + " s";
        clock.color = hurry ? Theme.Alert : Theme.Text;
    }
}
