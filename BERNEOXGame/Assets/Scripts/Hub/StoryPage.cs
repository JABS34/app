using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What there is in Zombie Survival: the story, chapter by chapter, and the run without an end.</summary>
public sealed class StoryPage : MonoBehaviour
{
    private const float Margin = 56f, Gap = 16f, ListTop = 176f, ListBottom = 404f;

    // Whoever is remembered of each chapter.
    private static readonly string[] Faces = { "Me", "Nora", "Bruno", "Marta", "Salas", "Lia" };

    private static StoryPage open;

    private BerneoxTheme theme;
    private RectTransform page, list;
    private Action play;

    public static bool IsOpen => open != null;

    /// <param name="play">Goes into the game with what has been chosen.</param>
    public static void Open(BerneoxTheme theme, Action play)
    {
        if (open != null) return;
        RectTransform canvas = BerneoxUi.CreateCanvas("Story Page", new Vector2(1080f, 1920f), 15);
        open = canvas.gameObject.AddComponent<StoryPage>();
        open.theme = theme;
        open.play = play;
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, theme.Background);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        BerneoxUi.CreateImage(canvas, "Warm Light", BerneoxUi.Soft, BerneoxPalette.Flame.WithAlpha(BerneoxPreferences.DarkTheme ? 0.2f : 0.26f)).rectTransform.Place(0f, 1f, -460f, 420f, 1500f, 1500f);
        UiGrain.Add(canvas, theme.Text);
        open.page = BerneoxUi.CreateSafeArea(canvas);
        open.Draw();
        for (int i = 0; i < open.page.childCount; i++) UiMotion.Arrive((RectTransform)open.page.GetChild(i), 0f, -90f, 0.03f + 0.03f * i);
    }

    /// <returns>False when it was not open.</returns>
    public static bool Close()
    {
        if (open == null) return false;
        Destroy(open.gameObject);
        open = null;
        return true;
    }

    private void OnDestroy()
    {
        if (open == this) open = null;
    }

    private void Draw()
    {
        StoryRecords records = BerneoxStory.Load();
        Button back = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(page, "Cerrar historia", "back", theme.Raised, theme.Text), () => Close()).Reaching();
        ((RectTransform)back.transform).Place(0f, 1f, Margin - 8f, -26f, 120f, 120f);
        BerneoxUi.CreateText(page, "Title", "Historia", 92, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 208f, 300f);
        Text far = BerneoxUi.CreateText(page, "Far", records.done + " de " + StoryBook.Count, 42, theme.Dim, TextAnchor.MiddleRight, UiWeight.SemiBold);
        far.rectTransform.Row(40f, 92f, 700f, Margin);
        // The chapters share whatever the screen leaves them.
        list = BerneoxUi.CreateRect(page, "Chapters").Fill(Margin, ListTop, Margin, ListBottom);
        for (int i = 0; i < StoryBook.Count; i++) AddChapter(records, i);

        Image endless = BerneoxUi.CreatePanel(page, "Sin fin", theme.Raised.WithAlpha(0.9f), 40f);
        PlaceAtBottom(endless.rectTransform, 236f, 140f);
        BerneoxUi.CreateText(endless.transform, "Title", "Sin fin", 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(16f, 58f, 40f, 140f);
        BerneoxUi.CreateText(endless.transform, "Detail", "Campamento, refugio y hordas hasta que caigas", 35, theme.Dim, TextAnchor.MiddleLeft).rectTransform.Row(74f, 48f, 40f, 140f);
        BerneoxUi.CreateIcon(endless.transform, "moon", theme.Gold).rectTransform.Place(1f, 0.5f, -36f, 0f, 70f, 70f);
        BerneoxUi.MakeButton(endless, () => Go(BerneoxStory.PlayEndless));

        string what = records.IsOver ? "Repetir el final" : records.HasBegun ? "Continuar capítulo " + (records.Next + 1) : "Empezar la historia";
        Button go = BerneoxUi.CreateButton(page, what, theme.Accent, theme.OnAccent, () => Go(BerneoxStory.GoOn), 54, 40f);
        PlaceAtBottom((RectTransform)go.transform, 56f, 150f);
        ButtonShine.Add(go);
    }

    private void AddChapter(StoryRecords records, int index)
    {
        StoryChapter chapter = StoryBook.Chapters[index];
        bool done = index < records.done, now = !records.IsOver && index == records.Next, closed = !done && !now;
        Image row = BerneoxUi.CreatePanel(list, "Capítulo " + chapter.Number, now ? theme.Selected : theme.Raised.WithAlpha(closed ? 0.42f : 0.85f), 36f);
        RectTransform place = row.rectTransform;
        place.anchorMin = new Vector2(0f, 1f - (index + 1f) / StoryBook.Count);
        place.anchorMax = new Vector2(1f, 1f - (float)index / StoryBook.Count);
        place.offsetMin = new Vector2(0f, Gap * 0.5f);
        place.offsetMax = new Vector2(0f, -Gap * 0.5f);
        RectTransform words = BerneoxUi.CreateRect(row.transform, "Words");
        words.anchorMin = new Vector2(0f, 0.5f);
        words.anchorMax = new Vector2(1f, 0.5f);
        words.offsetMin = new Vector2(184f, -74f);
        words.offsetMax = new Vector2(-116f, 74f);
        Image disc = BerneoxUi.CreateImage(row.transform, "Face", BerneoxUi.Circle, theme.Background.WithAlpha(closed ? 0.4f : 0.75f));
        disc.rectTransform.Place(0f, 0.5f, 22f, 0f, 132f, 132f);
        if (closed) BerneoxUi.CreateIcon(disc.transform, "lock", theme.Dim).rectTransform.Fill(38f, 38f, 38f, 38f);
        else
        {
            disc.gameObject.AddComponent<Mask>();
            BerneoxUi.CreateIcon(disc.transform, "Portrait_" + Faces[index], Color.white).rectTransform.Fill(4f, 8f, 4f, 0f);
        }
        Color ink = closed ? theme.Dim : theme.Text;
        BerneoxUi.CreateText(words, "Title", chapter.Number + ". " + chapter.Title, 45, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(4f, 58f);
        string detail = now && records.goal > 0 ? "Vas por: " + chapter.Goals[records.goal].Title : closed ? "Termina el capítulo " + index + " para abrirlo" : chapter.Summary;
        BerneoxUi.CreateText(words, "Detail", detail, 35, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(62f, 86f);
        if (closed) return;
        BerneoxUi.CreateIcon(row.transform, done ? "check" : "play", done ? theme.Dim : theme.Gold).rectTransform.Place(1f, 0.5f, -34f, 0f, 58f, 58f);
        BerneoxUi.MakeButton(row, () => Go(() => { if (now) BerneoxStory.GoOn(); else BerneoxStory.PlayAgain(index); }));
    }

    private void Go(Action choose)
    {
        choose();
        Action way = play;
        Close();
        way();
    }

    private static void PlaceAtBottom(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Margin, bottom);
        rect.offsetMax = new Vector2(-Margin, bottom + height);
    }
}
