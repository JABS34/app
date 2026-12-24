using System;
using Berneox.Choices;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The two options of a decision as two doors. One is chosen with a touch or by pulling it: to either side, or
/// over the other one, and it grows under the finger. Then it takes the whole screen and opens, and whatever
/// comes next is behind it.
/// </summary>
public sealed class ChoiceDoors : MonoBehaviour
{
    /// <summary>What the doors leave free above them, for the text of the page.</summary>
    public const float Top = 300f;
    private const float Side = 56f, Gap = 28f;
    // How far past the edges of the page the chosen one goes, under the camera and the bar of Android too.
    private const float Beyond = 230f;
    private const float ComeSeconds = 0.42f, FloodSeconds = 0.3f, OpenSeconds = 0.36f;
    // How much of the height has to change hands for a pull to choose, and the most that it can move.
    private const float Enough = 0.16f, Most = 0.3f;
    // A pull to one side that is worth the same.
    private const float EnoughAside = 220f;

    private RectTransform area;
    private BerneoxTheme theme;
    private Action<Choice> choose;
    private Card upper, lower;
    private RectTransform between;
    private float bottom;
    private float born, settledAt, openedAt = -1f;
    private Choice chosen;
    /// <summary>It answers no more. Another finger may still lift in the same frame.</summary>
    private bool closed;
    /// <summary>Which one is under the finger.</summary>
    private Choice held;
    /// <summary>How much the upper one has grown at the expense of the lower one, and how far aside the one that is held is.</summary>
    private float pull, aside;
    private float pullFrom, asideFrom;

    /// <summary>How much of the page the chosen one covers, from 0 to 1: the text over it needs another colour.</summary>
    public float Cover { get; private set; }

    /// <param name="bottom">What the doors leave free below them.</param>
    public static ChoiceDoors Create(RectTransform page, BerneoxTheme theme, float bottom, string upper, string lower, string picture, Action<Choice> choose)
    {
        RectTransform area = BerneoxUi.CreateRect(page, "Cards").Fill(Side, Top, Side, bottom);
        // Below the pause button and the text, so that nothing covers them while it moves.
        area.SetSiblingIndex(0);
        area.Apart(true);
        ChoiceDoors doors = area.gameObject.AddComponent<ChoiceDoors>();
        doors.area = area;
        doors.theme = theme;
        doors.bottom = bottom;
        doors.choose = choice => { if (!doors.closed) choose(choice); };
        doors.upper = new Card(area, "Upper", upper, picture, theme.Cold, theme, () => doors.choose(Choice.Upper));
        doors.lower = new Card(area, "Lower", lower, picture, theme.Warm, theme, () => doors.choose(Choice.Lower));
        doors.Listen(doors.upper, Choice.Upper);
        doors.Listen(doors.lower, Choice.Lower);
        Image disc = BerneoxUi.CreateImage(area, "Between", BerneoxUi.Circle, theme.Background);
        doors.between = disc.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 124f, 124f);
        BerneoxUi.CreateText(disc.transform, "Or", "o", 60, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill(0f, 0f, 0f, 8f);
        UiMotion.Pop(disc.rectTransform, 0.16f);
        doors.born = Time.unscaledTime;
        doors.Update();
        return doors;
    }

    /// <summary>The door of a choice, to burst over it.</summary>
    public RectTransform Of(Choice choice) => choice == Choice.Upper ? upper.Place : lower.Place;

    // ---- The finger ----------------------------------------------------------------------

    private void Listen(Card card, Choice which)
    {
        card.Handle.Pulled += way => Pull(which, way);
        card.Handle.Released += _ => LetGo(which);
    }

    private void Pull(Choice which, Vector2 way)
    {
        if (chosen != Choice.None || held != Choice.None && held != which) return;
        held = which;
        bool ready = Mathf.Abs(pull) >= Enough;
        if (Mathf.Abs(way.x) > Mathf.Abs(way.y))
        {
            // To either side: what is being pulled is the one that is wanted.
            float share = Mathf.Min(Most, Mathf.Abs(way.x) / EnoughAside * Enough);
            pull = which == Choice.Upper ? share : -share;
            aside = way.x * 0.4f;
        }
        else
        {
            // Over the other one: the edge between them goes with the finger.
            pull = Mathf.Clamp(-way.y / Mathf.Max(1f, area.rect.height), -Most, Most);
            aside = 0f;
        }
        if (!ready && Mathf.Abs(pull) >= Enough) BerneoxSound.Play(Sfx.Tick, 0.4f);
        Mark();
        enabled = true;
    }

    private void LetGo(Choice which)
    {
        if (held != which) return;
        held = Choice.None;
        enabled = true;
        if (chosen == Choice.None && Mathf.Abs(pull) >= Enough) choose(pull > 0f ? Choice.Upper : Choice.Lower);
    }

    /// <summary>The one that is growing shows its mark, and the other one goes out.</summary>
    private void Mark()
    {
        float done = Mathf.Clamp01(Mathf.Abs(pull) / Enough);
        upper.Show(pull > 0f ? done : 0f, pull < 0f ? done * 0.8f : 0f);
        lower.Show(pull < 0f ? done : 0f, pull > 0f ? done * 0.8f : 0f);
    }

    // ---- What becomes of them ------------------------------------------------------------

    /// <summary>One has been chosen, or none if it was skipped.</summary>
    public void Settle(Choice choice)
    {
        Close();
        chosen = choice;
        settledAt = Time.unscaledTime;
        pullFrom = pull;
        asideFrom = aside;
        between.gameObject.SetActive(false);
        upper.Settle(choice == Choice.Upper, choice == Choice.Skipped);
        lower.Settle(choice == Choice.Lower, choice == Choice.Skipped);
        enabled = !BerneoxPreferences.ReducedMotion;
        if (!enabled) Place(0f, 0f);
    }

    /// <summary>A choice that nobody must see: both are alike again and none of them answers.</summary>
    public void Seal()
    {
        Close();
        pull = aside = 0f;
        Mark();
        Place(0f, 0f);
        enabled = false;
    }

    /// <summary>The chosen one, which covers the page, opens and goes away.</summary>
    public void Open()
    {
        if (BerneoxPreferences.ReducedMotion || chosen != Choice.Upper && chosen != Choice.Lower)
        {
            Cover = 0f;
            closed = true;
            Destroy(gameObject);
            return;
        }
        // The place is measured from the hinges, so it is worked out again once they have moved.
        Of(chosen).pivot = new Vector2(0f, 0.5f);
        Grow(1f);
        openedAt = Time.unscaledTime;
        enabled = true;
        BerneoxSound.Play(Sfx.Whoosh, 0.3f);
    }

    private void Close()
    {
        held = Choice.None;
        closed = true;
        upper.Close();
        lower.Close();
    }

    // ---- Movement ------------------------------------------------------------------------

    // It only runs while something moves.
    private void Update()
    {
        float now = Time.unscaledTime;
        if (openedAt >= 0f) TurnOpen((now - openedAt) / OpenSeconds);
        else if (chosen != Choice.None) Grow((now - settledAt) / FloodSeconds);
        else Come(now);
    }

    /// <summary>Each door comes from its own side, and they meet in the middle.</summary>
    private void Come(float now)
    {
        float come = BerneoxPreferences.ReducedMotion ? 1f : Mathf.Clamp01((now - born) / ComeSeconds);
        if (held == Choice.None && pull != 0f)
        {
            pull = Mathf.MoveTowards(pull, 0f, Time.unscaledDeltaTime * 1.6f);
            aside = pull == 0f ? 0f : Mathf.MoveTowards(aside, 0f, Time.unscaledDeltaTime * 1400f);
            Mark();
        }
        // With reduced motion the doors keep their size, and the mark says which one is being chosen.
        Place(BerneoxPreferences.ReducedMotion ? 0f : pull, (1f - UiMotion.Overshoot(come)) * 1100f);
        enabled = come < 1f || held == Choice.None && pull != 0f;
    }

    private void Place(float grown, float apart)
    {
        float edge = 0.5f - grown;
        upper.Stretch(edge, 1f, Gap * 0.5f, 0f, pull > 0f ? aside - apart : -apart, 0f, bottom);
        lower.Stretch(0f, edge, 0f, Gap * 0.5f, pull < 0f ? aside + apart : apart, 0f, bottom);
        between.anchorMin = between.anchorMax = new Vector2(0.5f, edge);
    }

    private void Grow(float t)
    {
        float done = Mathf.SmoothStep(0f, 1f, t);
        if (chosen == Choice.Skipped)
        {
            // Nobody wanted them: they go away the way they came.
            upper.Stretch(0.5f, 1f, Gap * 0.5f, 0f, -done * done * 1300f, 0f, bottom);
            lower.Stretch(0f, 0.5f, 0f, Gap * 0.5f, done * done * 1300f, 0f, bottom);
        }
        else
        {
            bool up = chosen == Choice.Upper;
            float edge = Mathf.Lerp(0.5f - pullFrom, up ? 0f : 1f, done), away = asideFrom * (1f - done);
            upper.Stretch(edge, 1f, Gap * 0.5f, 0f, up ? away : 0f, up ? done : 0f, bottom);
            lower.Stretch(0f, edge, 0f, Gap * 0.5f, up ? 0f : away, up ? 0f : done, bottom);
            (up ? lower : upper).Fade(done);
            Cover = done;
        }
        if (t >= 1f) enabled = false;
    }

    /// <summary>A door that turns on its hinges, seen from the front.</summary>
    private void TurnOpen(float t)
    {
        if (t >= 1f)
        {
            Cover = 0f;
            Destroy(gameObject);
            return;
        }
        float turned = t * t;
        Cover = 1f - turned;
        (chosen == Choice.Upper ? upper : lower).Turn(turned);
    }

    // ---- Card ----------------------------------------------------------------------------

    /// <summary>One of the two options. Both are alike until one is chosen.</summary>
    private sealed class Card
    {
        private const float PictureSize = 170f;

        private readonly Image face;
        private readonly RectTransform inner;
        private readonly Text label;
        private readonly Image picture;
        private readonly RectTransform check;
        private readonly CanvasGroup whole;
        private readonly CanvasGroup content;
        private readonly BerneoxTheme theme;
        private readonly Color fill;

        public RectTransform Place => face.rectTransform;
        public DoorPull Handle { get; }

        public Card(RectTransform parent, string name, string text, string topic, Color fill, BerneoxTheme theme, Action choose)
        {
            this.theme = theme;
            this.fill = fill;
            Color ink = BerneoxPalette.Night;
            face = BerneoxUi.CreatePanel(parent, name, fill, 48f);
            // A big one, almost clear, that fills the card, and the same in its colours.
            BerneoxUi.CreateIcon(face.transform, "pic_" + topic, ink.WithAlpha(0.1f)).rectTransform.Place(1f, 0f, 90f, -90f, 520f, 520f);
            face.gameObject.AddComponent<RectMask2D>();
            whole = face.gameObject.AddComponent<CanvasGroup>();
            // The text keeps its place and its lines while the card grows around it.
            inner = BerneoxUi.CreateRect(face.transform, "Inner").Fill();
            content = inner.gameObject.AddComponent<CanvasGroup>();
            content.blocksRaycasts = false;
            picture = BerneoxUi.CreatePicture(inner, topic, true);
            picture.rectTransform.Place(0f, 1f, 44f, -34f, PictureSize, PictureSize);
            label = BerneoxUi.CreateText(inner, "Label", text, BerneoxPreferences.LargeText ? 92 : 78, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold);
            label.rectTransform.Fill(56f, PictureSize + 20f, 56f, 30f);
            check = BerneoxUi.CreateIcon(inner, "check", ink).rectTransform.Place(1f, 1f, -50f, -50f, 120f, 120f);
            check.TurnFromMiddle();
            check.localScale = Vector3.zero;
            // Before the button, which adds its own answer to the finger.
            Handle = face.gameObject.AddComponent<DoorPull>();
            BerneoxUi.MakeButton(face, choose);
        }

        /// <param name="flood">How much it goes over the edges of the page, from 0 to 1.</param>
        /// <param name="bottom">What there is below the doors.</param>
        public void Stretch(float from, float to, float below, float above, float aside, float flood, float bottom)
        {
            float wide = flood * (Side + Beyond), high = flood * (Top + Beyond), low = flood * (bottom + Beyond), left = 1f - flood;
            RectTransform rect = face.rectTransform;
            rect.anchorMin = new Vector2(0f, from);
            rect.anchorMax = new Vector2(1f, to);
            rect.offsetMin = new Vector2(aside - wide, below * left - low);
            rect.offsetMax = new Vector2(aside + wide, high - above * left);
            inner.offsetMin = new Vector2(wide, low);
            inner.offsetMax = new Vector2(-wide, -high);
        }

        /// <param name="wanted">How close it is to being chosen.</param>
        /// <param name="gone">How much it has gone out.</param>
        public void Show(float wanted, float gone)
        {
            check.localScale = Vector3.one * wanted;
            face.color = Color.Lerp(fill, theme.Raised, gone);
            content.alpha = 1f - gone * 0.4f;
            // As it gets smaller, its picture leaves the room to the text.
            picture.color = Color.white.WithAlpha(1f - gone);
            label.rectTransform.offsetMax = new Vector2(-56f, -Mathf.Lerp(PictureSize + 20f, 20f, gone));
        }

        /// <summary>The one that is left behind has gone long before there is no room for its text.</summary>
        public void Fade(float gone) => whole.alpha = Mathf.Clamp01(1f - gone * 2.4f);

        /// <summary>It stops answering to the fingers.</summary>
        public void Close()
        {
            UnityEngine.Object.Destroy(face.GetComponent<Button>());
            Handle.enabled = false;
            face.raycastTarget = false;
        }

        public void Settle(bool wanted, bool skipped)
        {
            if (wanted)
            {
                picture.GetComponent<LiveIcon>().Play();
                Show(1f, 0f);
                UiMotion.Pop(check);
                return;
            }
            // The one that is left behind goes out little by little, or at once when nothing moves.
            if (BerneoxPreferences.ReducedMotion) Show(0f, 1f);
            else if (!skipped) check.localScale = Vector3.zero;
        }

        public void Turn(float turned)
        {
            face.rectTransform.localScale = new Vector3(Mathf.Cos(turned * Mathf.PI * 0.5f), 1f, 1f);
            face.color = Color.Lerp(fill, BerneoxPalette.Night, turned * 0.45f);
        }
    }
}
