using System;
using Berneox.Pass;
using Berneox.Progress;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The page of today's missions: how each one is going, what they give and the way of the days, that waits for
/// whoever does not come. One of them can be changed for another each day. Nothing in it is sold.
/// </summary>
public sealed class MissionPage : MonoBehaviour
{
    private const float Margin = 56f;
    private const float RowsTop = 184f, RowHeight = 188f, RowGap = 16f;
    /// <summary>The mission that the main button opens takes this from each one of the others.</summary>
    private const float Taken = 24f;
    private const float TrailHeight = 462f, LooksHeight = 262f;
    /// <summary>What everything takes on the shortest phone. A longer one gives more room to the missions.</summary>
    private const float Whole = 1880f;
    private const float MostExtra = 44f;
    private const float ActionHeight = 146f;

    private static MissionPage open;

    private readonly RectTransform[] rows = new RectTransform[Missions.PerDay];
    private BerneoxTheme theme;
    private UiSparks sparks;
    private RectTransform safe, page;
    private DailyState daily;
    private PlayerRecords records;
    private Action<string> play;

    public static bool IsOpen => open != null;

    /// <param name="play">Goes straight into a game.</param>
    public static void Open(BerneoxTheme theme, UiSparks sparks, DailyState daily, PlayerRecords records, Action<string> play)
    {
        if (open != null) return;
        RectTransform canvas = BerneoxUi.CreateCanvas("Mission Page", new Vector2(1080f, 1920f), 15);
        open = canvas.gameObject.AddComponent<MissionPage>();
        open.theme = theme;
        open.sparks = sparks;
        open.daily = daily;
        open.records = records;
        open.play = play;
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, theme.Background);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        BerneoxUi.CreateImage(canvas, "Warm Light", BerneoxUi.Soft, BerneoxPalette.Flame.WithAlpha(BerneoxPreferences.DarkTheme ? 0.2f : 0.26f)).rectTransform.Place(1f, 1f, 460f, 420f, 1500f, 1500f);
        BerneoxUi.CreateImage(canvas, "Light", BerneoxUi.Soft, BerneoxPalette.Hex(0x7C53DB).WithAlpha(BerneoxPreferences.DarkTheme ? 0.26f : 0.22f)).rectTransform.Place(0f, 0f, -520f, -420f, 1400f, 1400f);
        UiGrain.Add(canvas, theme.Text);
        open.safe = BerneoxUi.CreateSafeArea(canvas);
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

    /// <summary>Another day has begun with the page open.</summary>
    public static void Renew(DailyState daily)
    {
        if (open == null) return;
        open.daily = daily;
        open.Draw();
    }

    private void OnDestroy()
    {
        if (open == this) open = null;
    }

    private void Draw()
    {
        if (page != null) Destroy(page.gameObject);
        page = BerneoxUi.CreateRect(safe, "Page").Fill();
        Button back = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(page, "Cerrar misiones", "back", theme.Raised, theme.Text), () => Close()).Reaching();
        ((RectTransform)back.transform).Place(0f, 1f, Margin - 8f, -26f, 120f, 120f);
        BerneoxUi.CreateText(page, "Title", "Misiones de hoy", 84, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 208f, Margin);

        // The canvas has no size until Unity lays it out, but the screen does.
        float tall = Screen.safeArea.height / Mathf.Min(Screen.width / 1080f, Screen.height / 1920f), spare = tall - Whole;
        float top = RowsTop, extra = Mathf.Clamp(spare / 8f, 0f, MostExtra);
        bool canChange = false;
        MissionMark next = daily.Next(records);
        for (int i = 0; i < daily.marks.Count; i++)
        {
            bool isNext = daily.marks[i] == next;
            float height = RowHeight + extra + (next == null ? 0f : isNext ? Taken * (daily.marks.Count - 1) : -Taken);
            canChange |= AddMission(i, daily.marks[i], top, height, isNext);
            top += height + RowGap;
        }
        string line = daily.IsDone ? "Hecho por hoy. Mañana habrá otras tres." : canChange ? "¿Una no te gusta? Cámbiala con su flecha. Una al día."
            : daily.changed ? "Ya has cambiado una. Mañana podrás cambiar otra." : "Cuentan solas mientras juegas.";
        BerneoxUi.CreateText(page, "Line", line, 38, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(top - 4f, 56f, Margin, Margin);
        top += 66f + extra * 0.5f;
        AddTrail(top);
        if (spare >= 0f) AddLooks(top + TrailHeight + RowGap + extra * 0.5f);
        AddAction();
    }

    /// <summary>A mission, how it is going and, while it is not done, a way to change it.</summary>
    /// <returns>Whether it can be changed.</returns>
    private bool AddMission(int index, MissionMark mark, float top, float height, bool isNext)
    {
        Mission mission = mark.Mission;
        bool changes = daily.CanChange(mark, BerneoxCatalog.IsPlayable);
        Image row = BerneoxUi.CreatePanel(page, mission.Text, theme.Raised.WithAlpha(mark.done ? 0.6f : 0.9f), 40f);
        rows[index] = row.rectTransform.Row(top, height, Margin, Margin);
        float inside = (height - RowHeight) * 0.5f;
        BerneoxUi.CreatePicture(row.transform, BerneoxCatalog.Find(mission.Game).Picture, !mark.done, mark.done ? 0.45f : 1f).rectTransform.Place(0f, 0.5f, isNext ? 14f : 22f, 0f, isNext ? 156f : 132f, isNext ? 156f : 132f);
        if (mark.done) BerneoxUi.CreateIcon(row.transform, "check", theme.Good).rectTransform.Place(0f, 0.5f, 48f, 0f, 80f, 80f);
        const float left = 180f;
        float right = changes ? 162f : 36f;
        BerneoxUi.CreateText(row.transform, "Text", mission.Text, 44, mark.done ? theme.Dim : theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(inside + 24f, 56f, left, right);
        Image track = BerneoxUi.CreatePanel(row.transform, "Track", theme.Selected, 8f);
        track.raycastTarget = false;
        track.rectTransform.Row(inside + (isNext ? 91f : 94f), isNext ? 22f : 16f, left, right);
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", mark.done ? theme.Good : theme.Gold, 8f);
        fill.raycastTarget = false;
        fill.rectTransform.Fill().anchorMax = new Vector2(Mathf.Clamp(mark.Share(records), 0.025f, 1f), 1f);
        BerneoxUi.CreateText(row.transform, "Count", mark.done ? "Cumplida" : mark.Progress(records) + " de " + mission.Target, 38, mark.done ? theme.Good : theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(inside + 120f, 48f, left, right + 260f);
        BerneoxUi.CreateText(row.transform, "Points", "+" + PassSources.OfAMission.Points + " puntos", 38, mark.done ? theme.Dim : theme.Highlight, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Row(inside + 120f, 48f, 560f, right);
        Button go = BerneoxUi.MakeButton(row, () => Play(mission.Game));
        go.interactable = !mark.done;
        if (!changes) return false;
        Button change = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(row.transform, "Cambiar misión", "rotate", theme.Selected, theme.Text), () => Change(index, mark)).Reaching(8f);
        ((RectTransform)change.transform).Place(1f, 0.5f, -20f, 0f, 120f, 120f);
        return true;
    }

    private void Change(int index, MissionMark mark)
    {
        if (!PlayerProgress.ChangeMission(daily, mark, records)) return;
        BerneoxSound.Play(Sfx.Whoosh, 0.45f, 0.05f);
        Draw();
        UiMotion.Arrive(rows[index], 240f, 0f, 0f, 0.34f);
    }

    /// <summary>The way of the days: the five steps of this card.</summary>
    private void AddTrail(float top)
    {
        int size = TicketGifts.CardSize, walked = daily.completed, first = walked - TicketGifts.Stamps(walked);
        // The card that has been filled today is still seen full.
        if (daily.IsDone && walked > 0 && walked % size == 0) first = walked - size;
        Image panel = BerneoxUi.CreatePanel(page, "Trail", theme.Raised.WithAlpha(0.7f), 40f);
        panel.raycastTarget = false;
        panel.rectTransform.Row(top, TrailHeight, Margin, Margin);
        BerneoxUi.CreateText(panel.transform, "Name", "El camino te espera", 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(22f, 58f, 36f, 300f);
        BerneoxUi.CreateText(panel.transform, "Walked", walked == 0 ? "Empieza hoy" : walked == 1 ? "1 día" : walked + " días", 40, theme.Highlight, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Row(22f, 58f, 600f, 36f);
        for (int i = 0; i < size; i++)
        {
            int step = first + i + 1;
            bool done = step <= walked, next = step == walked + 1;
            Look look = DayTrail.LookAt(step);
            float at = i / (size - 1f);
            RectTransform cell = BerneoxUi.CreateRect(panel.transform, "Step").Place(at, 1f, Mathf.Lerp(36f, -36f, at), -100f, 136f, 136f);
            if (i > 0) BerneoxUi.CreateImage(cell, "Path", null, step <= walked ? theme.Good.WithAlpha(0.6f) : theme.Selected).rectTransform.Place(0f, 0.5f, -54f, 0f, 54f, 10f);
            BerneoxUi.CreateImage(cell, "Disc", BerneoxUi.Circle, done ? theme.Good.WithAlpha(0.24f) : theme.Selected.WithAlpha(0.8f)).rectTransform.Fill();
            if (next) BerneoxUi.CreateImage(cell, "Next", BerneoxUi.Ring, theme.Gold).rectTransform.Fill();
            Image prize = BerneoxUi.CreatePicture(cell, look != null ? BerneoxPass.PictureOf(look.Kind) : TicketGifts.Worth(step) > 1 ? "ticket_pile" : "ticket", next);
            prize.color = (look != null ? BerneoxPass.Sample(look) : Color.white).WithAlpha(done ? 0.35f : 1f);
            prize.rectTransform.Fill(22f, 22f, 22f, 22f);
            if (done) BerneoxUi.CreateIcon(cell, "check", theme.Good).rectTransform.Fill(36f, 36f, 36f, 36f);
            BerneoxUi.CreateText(cell, "Day", "Día " + step, 34, next ? theme.Text : theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Place(0.5f, 0f, 0f, -48f, 170f, 44f);
        }
        int end = first + size;
        Look last = DayTrail.LookAt(end);
        AddLine(panel, 296f, "Cada día con las tres: " + BerneoxWallet.Count(TicketGifts.Daily) + " y " + PassSources.OfADay.Points + " puntos más.", theme.Text);
        AddLine(panel, 344f, "El día " + end + ": " + BerneoxWallet.Count(TicketGifts.FullCard) + (last == null ? "." : " y «" + last.Name + "»."), theme.Text);
        AddLine(panel, 396f, "Si faltas un día, o un mes, sigues donde estabas.", theme.Dim);
    }

    private void AddLine(Image panel, float top, string text, Color color) =>
        BerneoxUi.CreateText(panel.transform, "Words", text, 38, color).rectTransform.Row(top, 48f, 36f, 36f);

    /// <summary>The looks that wait at the end of the first cards. They are only won here.</summary>
    private void AddLooks(float top)
    {
        Image panel = BerneoxUi.CreatePanel(page, "Looks", theme.Raised.WithAlpha(0.7f), 40f);
        panel.raycastTarget = false;
        panel.rectTransform.Row(top, LooksHeight, Margin, Margin);
        BerneoxUi.CreateText(panel.transform, "Name", "Estilos que solo se ganan así", 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(18f, 52f, 36f, 36f);
        RectTransform strip = BerneoxUi.CreateRect(panel.transform, "Strip").Row(82f, 170f);
        int at = 0;
        foreach (Look look in DayTrail.Prizes)
        {
            int step = DayTrail.StepOf(look);
            bool has = BerneoxPass.Wardrobe.Has(look);
            RectTransform cell = BerneoxUi.CreateRect(strip, look.Name).Column(at++, DayTrail.Prizes.Count, 0f);
            Image picture = BerneoxUi.CreatePicture(cell, BerneoxPass.PictureOf(look.Kind));
            picture.color = BerneoxPass.Sample(look);
            picture.rectTransform.Place(0.5f, 1f, 0f, 0f, 112f, 112f);
            BerneoxUi.CreateText(cell, "Day", has ? "Tuyo" : "Día " + step, 36, has ? theme.Good : theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Place(0.5f, 1f, 0f, -118f, 220f, 46f);
        }
    }

    /// <summary>One action: to play what is left, or to go back when there is nothing.</summary>
    private void AddAction()
    {
        MissionMark next = daily.Next(records);
        BerneoxGame game = next == null ? null : BerneoxCatalog.Find(next.Mission.Game);
        Button action = BerneoxUi.CreateButton(page, game == null ? "Volver al inicio" : "Jugar a " + game.Title, game == null ? theme.Selected : theme.Accent, game == null ? theme.Text : theme.OnAccent,
            () => { if (game == null) Close(); else Play(game.Id); }, 54, 40f);
        RectTransform at = (RectTransform)action.transform;
        at.anchorMin = Vector2.zero;
        at.anchorMax = new Vector2(1f, 0f);
        at.pivot = new Vector2(0.5f, 0f);
        at.offsetMin = new Vector2(Margin, 56f);
        at.offsetMax = new Vector2(-Margin, 56f + ActionHeight);
        if (game != null) ButtonShine.Add(action);
    }

    private void Play(string game)
    {
        Action<string> go = play;
        Close();
        go(game);
    }
}
