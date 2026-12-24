using System.Collections.Generic;
using System.Text;
using Berneox.Trivia;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The pages of Trivia around its questions: how to play, the two books and what is left of a game.</summary>
public sealed partial class TriviaScreen
{
    private const float BooksTop = 494f, BooksHeight = 700f;
    private const float ReviewTop = 672f, ReviewHeight = 140f, ReviewGap = 16f;
    private const int ReviewColumns = 5;

    private Text helpMeaning;
    /// <summary>The ones that can be touched on the page of results to read them again.</summary>
    private readonly List<Image> reviewed = new List<Image>();

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform start)
    {
        AddRule(start, 196f, "Elige la respuesta", "Diez preguntas al azar.", Picture);
        AddParagraph(start, 446f, 60f, "Las difíciles y las rachas dan más puntos.");

        AddHeading(start, 534f, "Reloj");
        RectTransform modes = BerneoxUi.CreateRect(start, "Modes").Row(610f, 190f, Margin, Margin);
        AddChoice(modes, 0, "Con tiempo", "De " + (int)TriviaGame.MostSeconds + " a " + (int)TriviaGame.LeastSeconds + " segundos", timed, () => Choose(true));
        AddChoice(modes, 1, "Sin tiempo", "Piénsalo con calma", !timed, () => Choose(false));

        AddHeading(start, 836f, "Comodines");
        RectTransform shelf = BerneoxUi.CreateRect(start, "Helps").Row(912f, 206f, Margin, Margin);
        for (int i = 0; i < TriviaGame.HelpCount; i++) AddHelp(shelf, i);
        helpMeaning = BerneoxUi.CreateText(start, "Meaning", "Uno de cada por partida. Toca uno para ver qué hace.", 38, Theme.Dim, TextAnchor.UpperLeft);
        helpMeaning.rectTransform.Row(1132f, 96f, Margin, Margin);

        int best = LoadRecords().BestScore(timed);
        AddParagraph(start, 1240f, 50f, best == 0 ? "Aún no tienes récord con esta opción." : "Tu récord: " + best + " puntos.");
        int drafts = Available.FindAll(q => !q.IsReviewed).Count;
        if (drafts > 0) AddParagraph(start, 1300f, 100f, "Versión de desarrollo: " + drafts + " de " + Available.Count + " preguntas están sin revisar.");
        AddHero(start, drafts > 0 ? 1410f : 1310f, 234f, Picture);
        AddActions(start, "Empezar", Begin);
    }

    private void Choose(bool withClock)
    {
        timed = withClock;
        PlayerPrefs.SetInt(TimedKey, withClock ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void AddHelp(RectTransform shelf, int help)
    {
        Image tile = BerneoxUi.CreatePanel(shelf, "Ver " + TriviaHelpBar.Names[help], Theme.Raised.WithAlpha(Glass), 34f);
        tile.rectTransform.Column(help, TriviaGame.HelpCount, 20f);
        BerneoxUi.CreatePicture(tile.transform, TriviaHelpBar.Pictures[help]).rectTransform.Place(0.5f, 1f, 0f, -14f, 100f, 100f);
        Text name = BerneoxUi.CreateText(tile.transform, "Name", TriviaHelpBar.Names[help], 34, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        name.lineSpacing = 0.86f;
        name.rectTransform.Row(118f, 80f, 6f, 6f);
        BerneoxUi.MakeButton(tile, () =>
        {
            helpMeaning.text = TriviaHelpBar.Meanings[help];
            helpMeaning.color = Theme.Highlight;
            UiMotion.Arrive(helpMeaning.rectTransform, -40f, 0f, 0f, 0.24f);
        });
    }

    // ---- The two books -------------------------------------------------------------------

    private void ShowBooks()
    {
        bool isLast = game.Index + 1 == game.Count;
        BerneoxSound.Play(Sfx.Discover, 0.6f);
        BerneoxUi.CreateText(card, "Title", isLast ? "El último libro" : "Elige un libro", 92, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(286f, 110f, Margin, Margin);
        BerneoxUi.CreateText(card, "Detail", "Cada uno guarda una pregunta. Tú decides el tema.", 40, Theme.Dim).rectTransform.Row(402f, 56f, Margin, Margin);
        RectTransform shelf = BerneoxUi.CreateRect(card, "Shelf").Row(BooksTop, BooksHeight, Margin, Margin);
        for (int side = 0; side < bookCovers.Length; side++) bookCovers[side] = AddBook(shelf, side);
        owl.Room.Fill(Margin, BooksTop + BooksHeight + 30f, Margin, 60f);
        owl.Say(BookAdvice(isLast));
    }

    private string BookAdvice(bool isLast)
    {
        for (int side = 0; side < bookCovers.Length; side++)
            if (game.IsPractice(side)) return SubjectOf(game.Book(side)) + " se te resiste. Su libro te da " + TriviaGame.PracticePoints + " puntos más.";
        if (game.Book(0).difficulty != game.Book(1).difficulty) return isLast ? "¿El que mejor te sabes o el que da más puntos?" : "El más difícil da más puntos. El otro es más seguro.";
        return "Valen lo mismo: elige el tema que más te guste.";
    }

    /// <summary>A closed book: its pages, a cover of the colour of the subject, and on it all that can be known before opening it. Gives back the cover.</summary>
    private RectTransform AddBook(RectTransform shelf, int side)
    {
        TriviaQuestion question = game.Book(side);
        Color ink = BerneoxPalette.Mist;
        RectTransform book = BerneoxUi.CreateRect(shelf, "Book").Column(side, 2, 30f);
        Image back = BerneoxUi.CreatePanel(book, "Back", Color.Lerp(Covers[TriviaCategories.IndexOf(question.category)], BerneoxPalette.Night, 0.45f), 26f);
        back.raycastTarget = false;
        back.rectTransform.Fill(12f, 16f);
        Image leaves = BerneoxUi.CreatePanel(book, "Pages", BerneoxTheme.Dark.Card, 16f);
        leaves.raycastTarget = false;
        leaves.rectTransform.Fill(14f, 12f, 8f, 10f);
        Image cover = BerneoxUi.CreatePanel(book, "Libro " + (side + 1), Covers[TriviaCategories.IndexOf(question.category)], 26f);
        // It turns over its spine when it is opened.
        cover.rectTransform.pivot = new Vector2(0f, 0.5f);
        cover.rectTransform.Fill(0f, 0f, 22f, 26f);
        RectTransform fold = BerneoxUi.CreateImage(cover.transform, "Fold", null, BerneoxPalette.Night.WithAlpha(0.28f)).rectTransform.Fill();
        fold.anchorMax = new Vector2(0f, 1f);
        fold.offsetMin = new Vector2(34f, 0f);
        fold.offsetMax = new Vector2(44f, 0f);
        Image halo = BerneoxUi.CreateImage(cover.transform, "Halo", BerneoxUi.Soft, BerneoxPalette.Lantern.WithAlpha(0.45f));
        halo.rectTransform.Place(0.5f, 1f, 16f, 0f, 390f, 390f);
        BerneoxUi.CreatePicture(cover.transform, EmblemOf(question), true).rectTransform.Place(0.5f, 1f, 16f, -78f, 230f, 230f);
        BerneoxUi.CreateText(cover.transform, "Name", SubjectOf(question), 54, ink, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(352f, 70f, 50f, 14f);
        BerneoxUi.CreateText(cover.transform, "Level", "Pregunta " + Difficulties[question.difficulty - 1], 38, ink.WithAlpha(0.86f), TextAnchor.MiddleCenter).rectTransform.Row(422f, 50f, 50f, 14f);
        BerneoxUi.CreateText(cover.transform, "Points", game.BookPoints(side).ToString(), 112, BerneoxPalette.Lantern, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(472f, 138f, 50f, 14f);
        BerneoxUi.CreateText(cover.transform, "Unit", "puntos", 38, ink, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(602f, 50f, 50f, 14f);
        BerneoxUi.MakeButton(cover, () => OpenBook(side));
        if (!game.IsPractice(side)) return cover.rectTransform;
        Image ribbon = BerneoxUi.CreatePanel(cover.transform, "Ribbon", BerneoxPalette.Lantern, 26f);
        ribbon.raycastTarget = false;
        ribbon.rectTransform.Row(22f, 58f, 66f, 30f);
        BerneoxUi.CreateText(ribbon.transform, "Label", "+" + TriviaGame.PracticePoints + " por repasar", 38, BerneoxPalette.Night, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        return cover.rectTransform;
    }

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform results)
    {
        BerneoxUi.CreateText(results, "Title", game.Hits + " de " + game.Count + (game.Hits == 1 ? " acierto" : " aciertos"), 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display)
            .rectTransform.Row(74f, 124f, Margin, Margin);
        BerneoxUi.CreateText(results, "Detail", timed ? "Partida con tiempo" : "Partida sin tiempo", 48, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(190f, 64f, Margin, Margin);
        RectTransform figures = BerneoxUi.CreateRect(results, "Figures").Row(286f, 212f, Margin, Margin);
        AddFigure(figures, 0, game.Score.ToString(), "Puntos", beaten.HasFlag(TriviaRecordKind.Score));
        AddFigure(figures, 1, game.BestStreak.ToString(), "Mejor racha", beaten.HasFlag(TriviaRecordKind.Streak));
        AddPrizeNote(results, 536f);

        RectTransform review = BerneoxUi.CreateRect(results, "Review").Row(ReviewTop, ReviewHeight * 2f + ReviewGap, Margin, Margin);
        reviewed.Clear();
        for (int i = 0; i < game.Count; i++) AddReviewed(review, i);
        owl = new TriviaOwl(results, Theme, Picture, () =>
        {
            BerneoxSound.Play(Sfx.Owl, 0.4f);
            Sparks.BurstOver(owl.Picture, UpperLight, 14, 560f);
            ShowAdvice();
        });
        owl.Room.Fill(Margin, ReviewTop + ReviewHeight * 2f + ReviewGap + 16f, Margin, 392f);
        ShowAdvice();
        AddActions(results, "Jugar otra vez", Begin, "Volver al catálogo", Leave);
    }

    /// <summary>One of the ten, with its subject and how it ended. Touching it brings it back with its right answer.</summary>
    private void AddReviewed(RectTransform review, int place)
    {
        RectTransform row = place % ReviewColumns == 0 ? BerneoxUi.CreateRect(review, "Row").Row(place / ReviewColumns * (ReviewHeight + ReviewGap), ReviewHeight) : (RectTransform)review.GetChild(place / ReviewColumns);
        Image tile = BerneoxUi.CreatePanel(row, "Pregunta " + (place + 1), Theme.Raised.WithAlpha(Glass), 30f);
        tile.rectTransform.Column(place % ReviewColumns, ReviewColumns, ReviewGap);
        TriviaMark mark = game.MarkOf(place);
        bool isRight = mark != TriviaMark.Wrong;
        BerneoxUi.CreatePicture(tile.transform, EmblemOf(game.Questions[place]), false, isRight ? 1f : 0.55f).rectTransform.Place(0.5f, 0.5f, 0f, 16f, 88f, 88f);
        BerneoxUi.CreateText(tile.transform, "Number", (place + 1).ToString(), 34, Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Place(0f, 0f, 14f, 6f, 50f, 40f);
        BerneoxUi.CreateIcon(tile.transform, isRight ? "check" : "close", isRight ? Theme.Good : Theme.Alert).rectTransform.Place(1f, 0f, -10f, 8f, 52f, 52f);
        BerneoxUi.MakeButton(tile, () => Reread(place)).Reaching(ReviewGap * 0.5f);
        reviewed.Add(tile);
        UiMotion.Pop(tile.rectTransform, 0.35f + 0.05f * place, 0.3f);
    }

    private void Reread(int place)
    {
        TriviaQuestion question = game.Questions[place];
        for (int i = 0; i < reviewed.Count; i++) reviewed[i].color = i == place ? Theme.Selected : Theme.Raised.WithAlpha(Glass);
        owl.Explain("Pregunta " + (place + 1) + ": " + SubjectOf(question), Theme.Highlight, question.question, "Respuesta: " + question.answers[0], Theme.Good);
    }

    /// <summary>What could go better next time. There is never a word of blame in it.</summary>
    private void ShowAdvice()
    {
        for (int i = 0; i < reviewed.Count; i++) reviewed[i].color = Theme.Raised.WithAlpha(Glass);
        StringBuilder words = new StringBuilder();
        foreach (TriviaAdvice each in TriviaAdvice.For(game, bestBefore, LoadRecords().SubjectToPractise()))
        {
            if (words.Length > 0) words.Append('\n');
            words.Append(Tell(each));
        }
        if (words.Length == 0) words.Append("Buena partida. Cada una trae preguntas nuevas.");
        owl.Explain("Para la próxima", Theme.Highlight, words.ToString(), "Toca una pregunta para repasarla", Theme.Dim);
    }

    private static string Tell(TriviaAdvice advice)
    {
        int n = advice.Number;
        switch (advice.Kind)
        {
            case TriviaAdviceKind.PerfectAlone: return "Todo bien y sin comodines. ¡De leyenda!";
            case TriviaAdviceKind.Perfect: return "Todo bien con " + n + (n == 1 ? " comodín" : " comodines") + ". ¿Y con uno menos?";
            case TriviaAdviceKind.NearRecord: return "Te faltaron " + n + " puntos para tu récord.";
            case TriviaAdviceKind.HelpsLeft: return (n == 1 ? "Te quedó un comodín" : "Te quedaron " + n + " comodines") + " sin usar. Úsalos si dudas.";
            case TriviaAdviceKind.Practice: return "El libro de " + TriviaCategories.Names[n] + " te dará " + TriviaGame.PracticePoints + " puntos más.";
            default: return "Tu mejor racha se cortó en la " + n + ". Repásala.";
        }
    }
}
