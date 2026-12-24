using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Progress;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Today's missions in one row of the start screen: a token for each one, with its ring, and the words of the one
/// that is nearest to its end. What has moved since the last time fills up in sight, ticks itself and sends its
/// light to the pass. It never makes anybody wait: everything can be touched meanwhile.
/// </summary>
public sealed class MissionRow : MonoBehaviour
{
    public const float Height = 124f;
    private const float Token = 92f, Step = 100f, First = 18f;
    private const float RingSeconds = 0.45f, Gap = 0.24f;

    /// <summary>How each ring was the last time that it was seen, also in another scene.</summary>
    private static readonly Dictionary<string, float> LastSeen = new Dictionary<string, float>();

    private struct Mark
    {
        public Image Ring, Picture, Check;
        public RectTransform Token;
        public float From, To, Start;
        public bool Done, Ticks;
    }

    private readonly Mark[] marks = new Mark[Missions.PerDay];
    private int count;
    private BerneoxTheme theme;
    private UiSparks sparks;
    private Action<RectTransform, bool> light;

    /// <summary>Something still has to be seen filling up.</summary>
    public bool IsBusy { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => LastSeen.Clear();

    /// <param name="waits">There is something to celebrate as soon as the page can be seen: until then it stays as it was.</param>
    /// <param name="light">A mission has just ticked itself: from where its light comes out, and whether it is the last thing to move.</param>
    public static MissionRow Create(RectTransform parent, DailyState daily, PlayerRecords records, BerneoxTheme theme, UiSparks sparks, bool waits, Action<RectTransform, bool> light, Action open)
    {
        Image panel = BerneoxUi.CreatePanel(parent, "Misiones de hoy", theme.Raised.WithAlpha(0.86f), 32f);
        MissionRow row = panel.gameObject.AddComponent<MissionRow>();
        row.theme = theme;
        row.sparks = sparks;
        row.light = light;
        row.count = daily.marks.Count;
        for (int i = 0; i < row.count; i++) row.AddToken(i, daily.marks[i], records, waits);

        MissionMark next = daily.Next(records);
        float left = First + Step * row.count + 8f;
        BerneoxUi.CreateText(panel.transform, "Name", "Misiones de hoy", 36, theme.Dim).rectTransform.Row(16f, 44f, left, 190f);
        BerneoxUi.CreateText(panel.transform, "Text", next == null ? "Hecho. Mañana habrá otras" : next.Mission.Text, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(58f, 52f, left, 62f);
        BerneoxUi.CreateText(panel.transform, "Count", daily.marks.Count(m => m.done) + " de " + row.count, 36, next == null ? theme.Good : theme.Dim, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Row(16f, 44f, 700f, 62f);
        BerneoxUi.CreateIcon(panel.transform, "next", theme.Dim).rectTransform.Place(1f, 0.5f, -16f, 0f, 38f, 38f);
        BerneoxUi.MakeButton(panel, open).Reaching(10f);
        return row;
    }

    private void AddToken(int index, MissionMark each, PlayerRecords records, bool waits)
    {
        Mark mark = new Mark { To = each.Share(records), Done = each.done };
        // The first time that it is seen, what was there is not news, unless it has been done with the app closed.
        if (!LastSeen.TryGetValue(each.id, out mark.From)) mark.From = waits && each.done ? 0f : mark.To;
        if (!waits || mark.From > mark.To || BerneoxPreferences.ReducedMotion) mark.From = mark.To;
        mark.Ticks = mark.Done && mark.From < 1f;
        LastSeen[each.id] = mark.To;

        RectTransform token = mark.Token = BerneoxUi.CreateRect(transform, "Token").Place(0f, 0.5f, First + Step * index, 0f, Token, Token);
        BerneoxUi.CreateImage(token, "Rim", BerneoxUi.Ring, theme.Selected).rectTransform.Fill();
        mark.Picture = BerneoxUi.CreatePicture(token, BerneoxCatalog.Find(each.Mission.Game).Picture);
        mark.Picture.rectTransform.Fill(16f, 16f, 16f, 16f);
        mark.Ring = BerneoxUi.CreateImage(token, "Done", BerneoxUi.Ring, theme.Highlight);
        mark.Ring.rectTransform.Fill();
        mark.Ring.type = Image.Type.Filled;
        mark.Ring.fillMethod = Image.FillMethod.Radial360;
        mark.Ring.fillOrigin = (int)Image.Origin360.Top;
        mark.Ring.fillAmount = mark.From;
        mark.Check = BerneoxUi.CreateIcon(token, "check", theme.Good);
        mark.Check.rectTransform.Fill(20f, 20f, 20f, 20f);
        if (mark.Done && !mark.Ticks) Tick(mark);
        else mark.Check.enabled = false;
        IsBusy |= mark.From < mark.To;
        marks[index] = mark;
        enabled = false;
    }

    private void Tick(Mark mark)
    {
        mark.Picture.color = Color.white.WithAlpha(0.26f);
        mark.Ring.color = theme.Good;
        mark.Ring.fillAmount = 1f;
        mark.Check.enabled = true;
    }

    /// <summary>The page can be seen: what was waiting begins to move, one after the other.</summary>
    public void Begin()
    {
        if (!IsBusy || enabled) return;
        float start = Time.unscaledTime + 0.25f;
        for (int i = 0; i < count; i++)
        {
            if (marks[i].From >= marks[i].To) continue;
            marks[i].Start = start;
            start += Gap;
        }
        enabled = true;
    }

    private bool IsMoving
    {
        get
        {
            for (int i = 0; i < count; i++) if (marks[i].From < marks[i].To) return true;
            return false;
        }
    }

    private void Update()
    {
        for (int i = 0; i < count; i++)
        {
            Mark mark = marks[i];
            if (mark.From >= mark.To) continue;
            float t = Mathf.Clamp01((Time.unscaledTime - mark.Start) / RingSeconds);
            mark.Ring.fillAmount = Mathf.Lerp(mark.From, mark.To, 1f - (1f - t) * (1f - t));
            if (t < 1f) continue;
            marks[i].From = mark.To;
            if (!mark.Ticks) continue;
            Tick(mark);
            UiMotion.Pop(mark.Check.rectTransform, 0f, 0.34f);
            UiMotion.Beat(mark.Token, 0.2f, 0.34f);
            sparks.BurstOver(mark.Token, theme.Good, 16, 520f);
            BerneoxSound.Play(Sfx.CardPair, 0.5f, 0.04f);
            light(mark.Token, !IsMoving);
        }
        if (IsMoving) return;
        IsBusy = false;
        enabled = false;
    }
}
