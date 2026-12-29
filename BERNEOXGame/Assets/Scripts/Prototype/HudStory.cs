using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The story on the screen: who speaks, what they offer, where to go and the end of a chapter. While somebody
/// speaks or offers something the time stands still, and one touch goes on.
/// </summary>
public sealed class HudStory : IDisposable
{
    private const int PinCount = 4;
    private const float PinNear = 4.5f, PinHeight = 2.3f, PinSide = 74f, PinTop = 214f, PinBottom = 190f;
    // A touch that was meant for the fight does not skip the first words.
    private const float DeafSeconds = 0.35f;

    private readonly SurvivalSession session;
    private readonly HudWorld world;
    private readonly RectTransform parent;
    private readonly Action next, leave;
    private readonly GameObject talk;
    private readonly RectTransform card;
    private readonly Image portrait;
    private readonly Text speaker, words;
    private readonly GameObject skip;
    private readonly RectTransform pinArea;
    private readonly RectTransform[] pins = new RectTransform[PinCount];
    private readonly Text[] distances = new Text[PinCount];
    private IReadOnlyList<StoryLine> lines;
    private Action after;
    private int line;
    private float openedAt;
    private GameObject offer, end;
    private Action refuse;
    private bool ended, first;
    private Camera view;

    /// <summary>Something of it is on the screen and everything else waits.</summary>
    public bool IsOpen => lines != null || offer != null || end != null;
    /// <summary>There is something to say as soon as nothing else is open.</summary>
    public bool IsDue => lines == null && (session.Words.Count > 0 || ended && end == null);

    /// <param name="next">Goes on to the next chapter.</param>
    public HudStory(RectTransform parent, SurvivalSession session, HudWorld world, Action next, Action leave)
    {
        this.parent = parent;
        this.session = session;
        this.world = world;
        this.next = next;
        this.leave = leave;

        pinArea = BerneoxUi.CreateRect(parent, "Goals").Fill().Apart();
        pinArea.SetSiblingIndex(1);
        for (int i = 0; i < PinCount; i++)
        {
            pins[i] = BerneoxUi.CreateRect(pinArea, "Goal").Place(0.5f, 0.5f, 0f, 0f, 90f, 74f);
            BerneoxUi.CreateIcon(pins[i], "goal", BerneoxPalette.Flame).rectTransform.Place(0.5f, 1f, 0f, 0f, 46f, 46f);
            distances[i] = BerneoxUi.CreateText(pins[i], "Distance", string.Empty, 21, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold);
            distances[i].rectTransform.Place(0.5f, 0f, 0f, 0f, 90f, 28f);
            Outline outline = distances[i].gameObject.AddComponent<Outline>();
            outline.effectColor = BerneoxPalette.Night.WithAlpha(0.9f);
            outline.effectDistance = new Vector2(1.6f, -1.6f);
            pins[i].gameObject.SetActive(false);
        }

        Image cover = BerneoxUi.CreateImage(parent, "Talk", null, BerneoxPalette.Night.WithAlpha(0.42f));
        cover.raycastTarget = true;
        cover.rectTransform.Fill(-400f, -400f, -400f, -400f);
        BerneoxUi.MakeButton(cover, GoOn);
        talk = cover.gameObject;
        RectTransform room = BerneoxUi.CreateRect(cover.transform, "Room").Fill(400f, 400f, 400f, 400f);
        Image panel = BerneoxUi.CreatePanel(room, "Card", BerneoxPalette.Night.WithAlpha(0.95f), 26f);
        panel.raycastTarget = false;
        card = panel.rectTransform.Place(0.5f, 0f, 0f, 26f, 940f, 184f);
        Image frame = BerneoxUi.CreatePanel(card, "Frame", BerneoxPalette.Raised, 24f);
        frame.raycastTarget = false;
        frame.rectTransform.Place(0f, 0f, 16f, 16f, 172f, 196f);
        portrait = BerneoxUi.CreateIcon(frame.transform, "Portrait_Me", Color.white);
        portrait.rectTransform.Fill(4f, 4f, 4f, 0f);
        portrait.preserveAspect = true;
        speaker = BerneoxUi.CreateText(card, "Speaker", string.Empty, 29, BerneoxPalette.Lantern, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        speaker.rectTransform.Row(16f, 38f, 212f, 80f);
        words = BerneoxUi.CreateText(card, "Words", string.Empty, 28, BerneoxPalette.Mist, TextAnchor.UpperLeft);
        words.rectTransform.Fill(212f, 58f, 74f, 12f);
        BerneoxUi.CreateIcon(card, "next", BerneoxPalette.Lantern).rectTransform.Place(1f, 0f, -22f, 22f, 34f, 34f);
        Button all = BerneoxUi.CreateButton(room, "Saltar", BerneoxPalette.Night.WithAlpha(0.8f), BerneoxPalette.Mist, Skip, 24);
        ((RectTransform)all.transform).Place(1f, 1f, -24f, -20f, 132f, 64f);
        skip = all.gameObject;
        talk.SetActive(false);

        session.Asked += OnAsked;
        if (session.Story != null) session.Story.Ended += OnEnded;
    }

    public void Dispose()
    {
        session.Asked -= OnAsked;
        if (session.Story != null) session.Story.Ended -= OnEnded;
    }

    /// <summary>The name of the chapter, once, as soon as the land is seen.</summary>
    public void Announce()
    {
        if (session.Story == null) return;
        StoryChapter chapter = session.Story.Chapter;
        world.Announce(chapter.Title, "Capítulo " + chapter.Number + " de " + StoryBook.Count, BerneoxPalette.Lantern);
    }

    public void Tick() => RefreshPins();

    /// <summary>Opens what was waiting. Only when nothing else covers the land.</summary>
    public void OpenNext()
    {
        if (world.IsAnnouncing) return;
        if (session.Words.Count > 0)
        {
            (lines, after) = session.Words.Dequeue();
            line = 0;
            openedAt = Time.unscaledTime;
            Time.timeScale = 0f;
            talk.SetActive(true);
            UiMotion.Arrive(card, 0f, -60f, 0f, 0.24f);
            ShowLine();
        }
        else if (ended && end == null) ShowEnd();
    }

    public void GoBack()
    {
        if (lines != null) GoOn();
        else if (offer != null) refuse();
        else if (end != null) leave();
    }

    // ---- Somebody speaks ------------------------------------------------------------------------------

    private void ShowLine()
    {
        StoryLine now = lines[line];
        speaker.text = now.Who.HasValue ? StoryBook.NameOf(now.Who.Value) : "Tú";
        speaker.color = now.Who.HasValue ? BerneoxPalette.Lantern : BerneoxPalette.Dim;
        portrait.SetIcon("Portrait_" + (now.Who.HasValue ? now.Who.Value.ToString() : "Me"));
        words.text = now.Text;
        skip.SetActive(line < lines.Count - 1);
        BerneoxSound.Play(Sfx.Tap, 0.35f);
    }

    private void GoOn()
    {
        if (lines == null || Time.unscaledTime - openedAt < DeafSeconds) return;
        if (++line < lines.Count) ShowLine();
        else CloseTalk();
    }

    private void Skip()
    {
        if (lines != null) CloseTalk();
    }

    private void CloseTalk()
    {
        Action then = after;
        lines = null;
        after = null;
        talk.SetActive(false);
        Time.timeScale = 1f;
        then?.Invoke();
        // One conversation after another without the time running between them.
        if (session.Words.Count > 0 || ended) OpenNext();
    }

    // ---- Somebody offers something --------------------------------------------------------------------

    private void OnAsked(FavourOffer asked)
    {
        if (IsOpen) return;
        Time.timeScale = 0f;
        RectTransform sheet = BerneoxUi.CreateDialog(parent, "Offer", 720f, 344f, out offer);
        refuse = CloseOffer;
        float left = 34f;
        if (asked.Who.HasValue)
        {
            Image frame = BerneoxUi.CreatePanel(sheet, "Frame", BerneoxPalette.Raised, 24f);
            frame.rectTransform.Place(0f, 1f, 26f, -26f, 160f, 184f);
            Image face = BerneoxUi.CreateIcon(frame.transform, "Portrait_" + asked.Who.Value, Color.white);
            face.rectTransform.Fill(4f, 4f, 4f, 0f);
            face.preserveAspect = true;
            left = 210f;
        }
        BerneoxUi.CreateText(sheet, "Name", asked.Name, 34, BerneoxPalette.Lantern, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(24f, 44f, left, 34f);
        BerneoxUi.CreateText(sheet, "Line", asked.Line, 26, BerneoxPalette.Mist, TextAnchor.UpperLeft).rectTransform.Row(74f, 72f, left, 34f);
        string problem = session.FavoursDone.Problem(asked);
        string detail = asked.Who.HasValue ? asked.Favour.Detail : string.Empty;
        if (problem != null) detail = detail.Length > 0 ? detail + " " + problem : problem;
        BerneoxUi.CreateText(sheet, "Detail", detail, 23, problem != null ? BerneoxPalette.EmberInk : BerneoxPalette.Dim, TextAnchor.UpperLeft).rectTransform.Row(148f, 58f, left, 34f);
        Button no = BerneoxUi.CreateButton(sheet, "Ahora no", BerneoxPalette.Raised, BerneoxPalette.Mist, CloseOffer, 27);
        if (problem != null)
        {
            ((RectTransform)no.transform).Place(0.5f, 0f, 0f, 26f, 300f, 82f);
            no.GetComponentInChildren<Text>().text = "Entendido";
        }
        else
        {
            ((RectTransform)no.transform).Place(1f, 0f, -34f, 26f, 240f, 82f);
            Button yes = BerneoxUi.CreateButton(sheet, asked.Favour.Verb, BerneoxPalette.Flame, BerneoxPalette.Night, () =>
            {
                CloseOffer();
                session.FavoursDone.Accept(asked);
            }, 32);
            ((RectTransform)yes.transform).Place(0f, 0f, 34f, 26f, 390f, 82f);
            ButtonShine.Add(yes);
        }
        UiMotion.Pop(sheet, 0f, 0.24f);
    }

    private void CloseOffer()
    {
        if (offer == null) return;
        UnityEngine.Object.Destroy(offer);
        offer = null;
        Time.timeScale = 1f;
    }

    // ---- The end of a chapter ---------------------------------------------------------------------------

    private void OnEnded(bool isFirst)
    {
        ended = true;
        first = isFirst;
    }

    private void ShowEnd()
    {
        Time.timeScale = 0f;
        RunResult run = session.CurrentResult();
        session.FinishRun();
        string prize = PlayerProgress.PrizeNote(out _);
        StoryChapter chapter = session.Story.Chapter;
        bool last = chapter.Number == StoryBook.Count;
        RectTransform sheet = BerneoxUi.CreateDialog(parent, "Chapter End", 820f, 540f, out end);
        BerneoxUi.CreatePicture(sheet, last ? "crown" : "star", true).rectTransform.Place(1f, 1f, -34f, -20f, 128f, 128f);
        BerneoxUi.CreateText(sheet, "Chapter", last ? "Fin de la historia" : "Capítulo " + chapter.Number + " superado", 28, BerneoxPalette.Lantern, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(28f, 38f, 40f, 180f);
        BerneoxUi.CreateText(sheet, "Title", chapter.Title, 54, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(66f, 66f, 40f, 180f);
        AddFigure(sheet, 0, "clock", HudFormat.Clock(run.secondsSurvived), "Tiempo");
        AddFigure(sheet, 1, "attack", run.zombiesDefeated.ToString(), "Zombis");
        AddFigure(sheet, 2, "backpack", run.resourcesGathered.ToString(), "Recursos");
        string news = last ? first ? "Valle Claro está a salvo. En el modo Sin fin los encontrarás a todos en la comunidad." : "La cura existe gracias a ti."
            : "Sigue: " + StoryBook.Chapters[chapter.Number].Title + ". " + StoryBook.Chapters[chapter.Number].Summary;
        BerneoxUi.CreateText(sheet, "News", news, 26, BerneoxPalette.Mist, TextAnchor.UpperLeft).rectTransform.Row(312f, 68f, 40f, 40f);
        if (prize.Length > 0) BerneoxUi.CreateText(sheet, "Prize", prize.Replace('\n', ' '), 22, BerneoxPalette.Lantern, TextAnchor.UpperLeft).rectTransform.Row(382f, 34f, 40f, 40f);
        Button go = BerneoxUi.CreateButton(sheet, last ? "Jugar sin fin" : "Siguiente capítulo", BerneoxPalette.Flame, BerneoxPalette.Night, next, 33);
        ((RectTransform)go.transform).Place(0f, 0f, 40f, 32f, 410f, 88f);
        ButtonShine.Add(go);
        ((RectTransform)BerneoxUi.CreateButton(sheet, "Volver al inicio", BerneoxPalette.Raised, BerneoxPalette.Mist, leave, 27).transform).Place(1f, 0f, -40f, 32f, 300f, 88f);
        UiMotion.Pop(sheet, 0f, 0.3f);
        BerneoxSound.Play(Sfx.LevelWon, 0.8f);
    }

    private static void AddFigure(RectTransform sheet, int column, string icon, string value, string label)
    {
        Image tile = BerneoxUi.CreatePanel(sheet, label, BerneoxPalette.Raised, 18f);
        tile.raycastTarget = false;
        tile.rectTransform.Place(0f, 1f, 40f + column * 252f, -156f, 236f, 132f);
        BerneoxUi.CreateIcon(tile.transform, icon, BerneoxPalette.Dim).rectTransform.Place(0f, 1f, 18f, -18f, 38f, 38f);
        BerneoxUi.CreateText(tile.transform, "Value", value, 44, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(14f, 50f, 74f, 8f);
        BerneoxUi.CreateText(tile.transform, "Label", label, 24, BerneoxPalette.Dim).rectTransform.Row(82f, 34f, 18f, 8f);
    }

    // ---- Where to go --------------------------------------------------------------------------------------

    /// <summary>The goal over the land, or at the edge of the screen on its side, with how far it is.</summary>
    private void RefreshPins()
    {
        if (view == null) view = Camera.main;
        IReadOnlyList<Vector3> goals = session.Story != null ? session.Story.Pins : null;
        for (int i = 0; i < PinCount; i++)
        {
            bool used = goals != null && view != null && i < goals.Count && !session.Shelter.IsBuilding;
            float distance = 0f;
            if (used)
            {
                Vector3 offset = goals[i] - session.Player.transform.position;
                offset.y = 0f;
                distance = offset.magnitude;
                used = distance > PinNear;
            }
            if (pins[i].gameObject.activeSelf != used) pins[i].gameObject.SetActive(used);
            if (!used) continue;
            pins[i].anchoredPosition = OnScreen(goals[i] + Vector3.up * PinHeight);
            string metres = Mathf.RoundToInt(distance) + " m";
            if (distances[i].text != metres) distances[i].text = metres;
        }
    }

    private Vector2 OnScreen(Vector3 point)
    {
        Vector2 half = pinArea.rect.size * 0.5f;
        Vector3 local = view.transform.InverseTransformPoint(point);
        float tall = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = tall * view.aspect;
        // Behind the camera it goes to the side where one has to turn.
        float depth = Mathf.Max(0.05f, Mathf.Abs(local.z));
        Vector2 at = new Vector2(local.x / (depth * wide) * half.x, local.y / (depth * tall) * half.y);
        if (local.z < 0f) at = new Vector2(local.x >= 0f ? half.x * 4f : -half.x * 4f, -half.y * 0.2f);
        return new Vector2(Mathf.Clamp(at.x, -half.x + PinSide, half.x - PinSide), Mathf.Clamp(at.y, -half.y + PinBottom, half.y - PinTop));
    }
}
