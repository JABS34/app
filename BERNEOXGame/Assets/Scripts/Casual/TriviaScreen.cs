using System.Collections.Generic;
using Berneox.Progress;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Trivia: ten questions at random, each one explained after answering.</summary>
public sealed class TriviaScreen : CasualGameScreen
{
    private const string BankPath = "BERNEOX/Trivia/questions";
    private const string RecordsKey = "berneox.trivia.records";
    private const string TimedKey = "berneox.trivia.timed";
    private const int LastSeconds = 5;
    private const float AnswerTop = 722f;
    private const float AnswerHeight = 130f;
    private const float AnswerGap = 16f;

    private static readonly string[] Difficulties = { "fácil", "media", "difícil" };
    private static List<TriviaQuestion> available;

    private TriviaGame game;
    private TriviaRecordKind beaten;
    private bool timed;
    private int shownSecond;
    private RectTransform page;
    private RectTransform card;
    private Text number;
    private Text score;
    private Text clock;
    private RectTransform timeLeft;
    /// <summary>The row of the answer that was right.</summary>
    private RectTransform celebrated;
    private StreakCheer cheer;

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

    protected override void Awake()
    {
        timed = PlayerPrefs.GetInt(TimedKey, 1) == 1;
        base.Awake();
    }

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform start)
    {
        AddRule(start, 196f, "Elige la respuesta", "Diez preguntas al azar.", Picture);
        AddParagraph(start, 446f, 60f, "Las difíciles y las rachas dan más puntos.");

        AddHeading(start, 544f, "Reloj");
        RectTransform modes = BerneoxUi.CreateRect(start, "Modes").Row(626f, 200f, Margin, Margin);
        AddChoice(modes, 0, "Con tiempo", "De " + (int)TriviaGame.MostSeconds + " a " + (int)TriviaGame.LeastSeconds + " segundos", timed, () => Choose(true));
        AddChoice(modes, 1, "Sin tiempo", "Piénsalo con calma", !timed, () => Choose(false));

        int best = LoadRecords().BestScore(timed);
        AddParagraph(start, 856f, 60f, best == 0 ? "Aún no tienes récord con esta opción." : "Tu récord: " + best + " puntos.");
        int drafts = Available.FindAll(q => !q.IsReviewed).Count;
        if (drafts > 0) AddParagraph(start, 930f, 110f, "Versión de desarrollo: " + drafts + " de " + Available.Count + " preguntas están sin revisar.");
        AddHero(start, drafts > 0 ? 1050f : 940f, 234f, Picture);
        AddActions(start, "Empezar", Begin);
    }

    private void Choose(bool withClock)
    {
        timed = withClock;
        PlayerPrefs.SetInt(TimedKey, withClock ? 1 : 0);
        PlayerPrefs.Save();
    }

    // ---- Game ----------------------------------------------------------------------------

    protected override void BuildGame(RectTransform gamePage)
    {
        page = gamePage;
        card = null;
        TriviaRecords records = LoadRecords();
        List<TriviaQuestion> drawn = TriviaDraw.Draw(Available, records.recent, new System.Random(System.Environment.TickCount));
        records.Remember(drawn);
        BerneoxStorage.Save(RecordsKey, records);
        game = new TriviaGame(drawn, timed, System.Environment.TickCount);

        number = BerneoxUi.CreateText(page, "Number", string.Empty, 52, Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        number.rectTransform.Row(46f, 80f, Margin, 200f);
        score = BerneoxUi.CreateText(page, "Score", string.Empty, 72, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        score.rectTransform.Row(140f, 96f, Margin, 300f);
        clock = BerneoxUi.CreateText(page, "Clock", string.Empty, 72, Theme.Text, TextAnchor.MiddleRight, UiWeight.SemiBold);
        clock.rectTransform.Row(140f, 96f, 700f, Margin);
        cheer = StreakCheer.Create(page, Sparks, 420f);
        timeLeft = null;
        if (timed)
        {
            Image track = BerneoxUi.CreatePanel(page, "Track", Theme.Raised, 7f);
            track.raycastTarget = false;
            track.rectTransform.Row(254f, 14f, Margin, Margin);
            Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", Theme.Highlight, 7f);
            fill.raycastTarget = false;
            timeLeft = fill.rectTransform.Fill();
        }
        ShowQuestion();
    }

    protected override void Advance()
    {
        if (game.Phase != TriviaPhase.Asking) return;
        game.Tick(Time.unscaledDeltaTime);
        RefreshClock();
        if (game.Phase == TriviaPhase.Asking) return;
        BerneoxSound.Play(Sfx.TimeUp);
        ShowQuestion();
        cheer.Follow(game.Streak, Streaks.Trivia);
    }

    // Without this, a pause would be free time to think.
    protected override void Suspend() => card.gameObject.SetActive(false);
    protected override void Resumed() => card.gameObject.SetActive(true);
    // A game that was not finished leaves no record.
    protected override void Abandon() { }

    private void Answer(int option)
    {
        if (!game.Answer(option)) return;
        BerneoxSound.Play(game.WasRight ? Sfx.CardPair : Sfx.CardMiss);
        celebrated = null;
        ShowQuestion();
        if (celebrated != null) Sparks.BurstOver(celebrated, Theme.Good, 24, 820f);
        cheer.transform.SetAsLastSibling();
        cheer.Follow(game.Streak, Streaks.Trivia);
    }

    private void GoOn()
    {
        game.Next();
        if (game.Phase != TriviaPhase.Finished)
        {
            ShowQuestion();
            return;
        }
        TriviaRecords records = LoadRecords();
        beaten = records.Register(game);
        BerneoxStorage.Save(RecordsKey, records);
        BerneoxSound.Play(Sfx.LevelWon);
        Finish(0f);
    }

    /// <summary>Draws the question, or its explanation once it is answered.</summary>
    private void ShowQuestion()
    {
        if (card != null) Destroy(card.gameObject);
        card = BerneoxUi.CreateRect(page, "Card").Fill();
        bool large = BerneoxPreferences.LargeText;
        TriviaQuestion question = game.Question;
        number.text = "Pregunta " + (game.Index + 1) + " de " + game.Count;
        score.text = game.Score + " puntos";
        shownSecond = -1;
        RefreshClock();

        string subject = TriviaCategories.Names[TriviaCategories.IndexOf(question.category)] + ", " + Difficulties[question.difficulty - 1]
            + ": " + TriviaGame.PointsFor(question.difficulty) + " puntos";
        BerneoxUi.CreateText(card, "Subject", question.IsReviewed ? subject : subject + ". Sin revisar", 40, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(296f, 54f, Margin, Margin);
        BerneoxUi.CreateText(card, "Question", question.question, large ? 68 : 56, Theme.Text, TextAnchor.UpperLeft, UiWeight.SemiBold)
            .rectTransform.Row(362f, 340f, Margin, Margin);
        for (int i = 0; i < game.Answers.Count; i++) AddAnswer(i, large ? 54 : 44);
        if (game.Phase != TriviaPhase.Explaining)
        {
            // The owl waits for the answer below, and the next question comes from the side.
            AddHero(card, 1316f, 46f, Picture);
            for (int i = 0; i < card.childCount; i++) UiMotion.Arrive((RectTransform)card.GetChild(i), 170f, 0f, 0.03f * i, 0.32f);
            return;
        }
        // It comes closer to look at what was answered.
        Image owl = BerneoxUi.CreatePicture(card, Picture, true);
        owl.rectTransform.Place(0.5f, 1f, 60f, -36f, 200f, 200f);
        if (game.WasRight) owl.GetComponent<LiveIcon>().Play();
        else UiMotion.Shake(owl.rectTransform, 14f);

        string verdict = game.WasRight ? "¡Correcto! +" + game.LastPoints + " puntos" : game.ChosenAnswer < 0 ? "Se acabó el tiempo" : "No es correcto";
        BerneoxUi.CreateText(card, "Verdict", verdict, 48, game.WasRight ? Theme.Good : Theme.Alert, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(1312f, 62f, Margin, Margin);
        BerneoxUi.CreateText(card, "Explanation", question.explanation, large ? 48 : 40, Theme.Text, TextAnchor.UpperLeft)
            .rectTransform.Row(1384f, 300f, Margin, Margin);
        AddActions(card, game.Index + 1 == game.Count ? "Ver resultados" : "Siguiente", GoOn);
    }

    private void AddAnswer(int option, int size)
    {
        bool asking = game.Phase == TriviaPhase.Asking;
        bool right = !asking && option == game.RightAnswer;
        bool mistaken = !asking && !right && option == game.ChosenAnswer;
        Color ink = right ? BerneoxTheme.Light.Text : asking || mistaken ? Theme.Text : Theme.Dim;
        Image row = BerneoxUi.CreatePanel(card, "Answer " + (option + 1), right ? Theme.Solved : Theme.Raised.WithAlpha(Glass), 32f);
        row.rectTransform.Row(AnswerTop + option * (AnswerHeight + AnswerGap), AnswerHeight, Margin, Margin);
        BerneoxUi.CreateText(row.transform, "Label", game.Answers[option], size, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(40f, 0f, 130f, 0f);
        // Each result has its own symbol: colour alone would not be enough.
        if (right || mistaken)
            BerneoxUi.CreateIcon(row.transform, right ? "check" : "close", right ? BerneoxTheme.Light.Good : Theme.Alert).rectTransform.Place(1f, 0.5f, -36f, 0f, 68f, 68f);
        if (asking)
        {
            BerneoxUi.MakeButton(row, () => Answer(option)).Reaching(AnswerGap * 0.5f);
            return;
        }
        row.raycastTarget = false;
        if (mistaken) UiMotion.Shake(row.rectTransform);
        if (!right) return;
        UiMotion.Beat(row.rectTransform, 0.04f, 0.34f);
        if (game.WasRight) celebrated = row.rectTransform;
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

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform results)
    {
        BerneoxUi.CreateText(results, "Title", game.Hits + " de " + game.Count + (game.Hits == 1 ? " acierto" : " aciertos"), 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display)
            .rectTransform.Row(84f, 124f, Margin, Margin);
        BerneoxUi.CreateText(results, "Detail", timed ? "Partida con tiempo" : "Partida sin tiempo", 48, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(204f, 64f, Margin, Margin);
        RectTransform figures = BerneoxUi.CreateRect(results, "Figures").Row(330f, 230f, Margin, Margin);
        AddFigure(figures, 0, game.Score.ToString(), "Puntos", beaten.HasFlag(TriviaRecordKind.Score));
        AddFigure(figures, 1, game.BestStreak.ToString(), "Mejor racha", beaten.HasFlag(TriviaRecordKind.Streak));
        AddPrizeNote(results, 600f);
        AddHero(results, 720f, 404f, beaten == TriviaRecordKind.None ? Picture : "crown");
        AddActions(results, "Jugar otra vez", Begin, "Volver al catálogo", Leave);
    }
}
