using Berneox.Memory;
using Berneox.Pass;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A card on the table of Memory. It turns by getting narrow and wide again, and travels when it is dealt, when it
/// changes places and when the board is collected. With reduced motion everything happens at once.
/// </summary>
public sealed class MemoryCardView
{
    private const float TurnSeconds = 0.2f, MarkSeconds = 1.1f;

    /// <summary>One way across the table. A card only makes one at a time.</summary>
    private struct Way
    {
        public Vector2 From, To;
        /// <summary>How far it leaves the straight line, how much it jumps and how much it comes closer to the eye.</summary>
        public float Bend, Rise, Lift;
        public float TurnFrom, TurnTo, SizeFrom, SizeTo;
        public float Seconds;
    }

    private readonly RectTransform body;
    private readonly Image surface;
    private readonly Image picture;
    private readonly LiveIcon life;
    private readonly float side;
    /// <summary>Behind the card. Few of them ever need it, so it is made the first time that something happens to one.</summary>
    private Image halo;
    private readonly BerneoxTheme theme;
    private readonly Color back;
    private readonly Vector2 home;
    private string drawing;
    private float marked;
    private MemoryCard shown = MemoryCard.Down;
    private MemoryCard wanted = MemoryCard.Down;
    // Below zero it waits for its turn, and from 1 on it is still.
    private float turn = 1f;
    private Way way;
    private float travel = 1f;

    public event System.Action Touched;
    public RectTransform Place { get; }
    /// <summary>Whether it is on its way to somewhere.</summary>
    public bool IsTravelling => travel < 1f;

    public MemoryCardView(RectTransform place, int index, float side, string drawing, BerneoxTheme theme)
    {
        Place = place;
        this.side = side;
        // Everything here turns and grows around the middle.
        place.TurnFromMiddle();
        home = place.anchoredPosition;
        this.drawing = drawing;
        this.theme = theme;
        Look worn = BerneoxPass.Worn(LookKind.Cards);
        back = worn == null ? theme.Back : BerneoxPass.ColorOf(worn);
        // The part that receives touches keeps its size while the card turns.
        Image area = BerneoxUi.CreateImage(place, "Card " + (index + 1), null, Color.clear);
        area.raycastTarget = true;
        area.rectTransform.Fill();
        area.gameObject.AddComponent<HoldButton>().Changed += down => { if (down) Touched?.Invoke(); };
        surface = BerneoxUi.CreatePanel(area.transform, "Body", theme.Selected, side * 0.14f);
        surface.raycastTarget = false;
        body = surface.rectTransform.Fill();
        picture = BerneoxUi.CreatePicture(body, "back");
        life = picture.GetComponent<LiveIcon>();
        Paint();
    }

    // ---- Faces ---------------------------------------------------------------------------

    /// <summary>A small sign of life of a card that nobody has found yet.</summary>
    public void Glint()
    {
        if (shown == MemoryCard.Down && turn >= 1f) life.Play();
    }

    /// <param name="delay">Seconds that it waits before turning, for a wave that crosses the board.</param>
    public void Turn(MemoryCard state, float delay = 0f)
    {
        wanted = state;
        // A pair keeps its face up: only the colour of the card changes.
        bool sameSide = (shown == MemoryCard.Down) == (state == MemoryCard.Down);
        if (sameSide || BerneoxPreferences.ReducedMotion) Show();
        else turn = -delay / TurnSeconds;
    }

    /// <summary>
    /// The two change places in sight of everybody. Both are face down, so only what is under them changes, and each
    /// one comes from where the other was.
    /// </summary>
    public void Swap(MemoryCardView other, float seconds)
    {
        // One of them may still be turning over, and it would show in the air what the other one hides.
        Show();
        other.Show();
        (drawing, other.drawing) = (other.drawing, drawing);
        // They go round each other, so that they can be told apart all the way, but never as far as the edge of the screen.
        float bend = Mathf.Min(0.22f, 0.42f * Place.sizeDelta.x / Mathf.Max(1f, (other.home - home).magnitude));
        Way way = new Way { From = other.home, To = home, Bend = bend, Lift = 0.16f, SizeFrom = 1f, SizeTo = 1f, Seconds = seconds };
        Go(way, 0f);
        way.From = home;
        way.To = other.home;
        other.Go(way, 0f);
    }

    /// <summary>A light around it that dies little by little.</summary>
    public void Mark(Color light)
    {
        marked = 1f;
        if (halo == null)
        {
            halo = BerneoxUi.CreatePanel(body.parent, "Halo", light, side * 0.18f);
            halo.raycastTarget = false;
            halo.rectTransform.Fill(-10f, -10f, -10f, -10f).SetSiblingIndex(0);
        }
        halo.enabled = true;
        halo.color = light;
    }

    // ---- Ways ----------------------------------------------------------------------------

    public void Deal(Vector2 deck, float delay, float seconds) =>
        Go(new Way { From = deck, To = home, Bend = 0.1f, TurnFrom = deck.x > home.x ? -70f : 70f, SizeFrom = 0.4f, SizeTo = 1f, Seconds = seconds }, delay);

    public void Hop(float delay) =>
        Go(new Way { From = home, To = home, Rise = 34f, Lift = 0.1f, SizeFrom = 1f, SizeTo = 1f, Seconds = 0.34f }, delay);

    /// <summary>It goes to the pile, where each card lies in its own way.</summary>
    public void Collect(Vector2 pile, float angle, float delay, float seconds) =>
        Go(new Way { From = home, To = pile, Bend = 0.14f, TurnTo = angle, SizeFrom = 1f, SizeTo = 0.9f, Seconds = seconds }, delay);

    /// <summary>Whoever touches a card that is still in the air finds it already in its place.</summary>
    public void Land()
    {
        if (IsTravelling) Move(travel = 1f);
    }

    private void Go(Way next, float delay)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        way = next;
        travel = -delay / next.Seconds;
        Move(Mathf.Max(0f, travel));
    }

    private void Move(float t)
    {
        // It leaves quickly and slows down as it arrives.
        float eased = 1f - (1f - t) * (1f - t), arc = Mathf.Sin(t * Mathf.PI);
        Vector2 path = way.To - way.From;
        Place.anchoredPosition = way.From + path * eased + new Vector2(-path.y, path.x) * (way.Bend * arc) + Vector2.up * (way.Rise * arc);
        Place.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(way.TurnFrom, way.TurnTo, eased));
        Place.localScale = Vector3.one * (Mathf.Lerp(way.SizeFrom, way.SizeTo, eased) + way.Lift * arc);
    }

    // ---- Every frame ---------------------------------------------------------------------

    public void Tick(float seconds)
    {
        if (marked > 0f)
        {
            marked = Mathf.Max(0f, marked - seconds / MarkSeconds);
            halo.color = halo.color.WithAlpha(marked);
            halo.enabled = marked > 0f;
        }
        if (travel < 1f)
        {
            travel = Mathf.Min(1f, travel + seconds / way.Seconds);
            if (travel > 0f) Move(travel);
        }
        if (turn >= 1f) return;
        turn = Mathf.Min(1f, turn + seconds / TurnSeconds);
        if (turn < 0f) return;
        if (turn >= 0.5f && shown != wanted) { shown = wanted; Paint(); }
        // It rises from the table while it turns.
        float lift = 1f + 0.1f * Mathf.Sin(turn * Mathf.PI);
        body.localScale = new Vector3(Mathf.Abs(1f - 2f * turn) * lift, lift, 1f);
    }

    private void Show()
    {
        shown = wanted;
        turn = 1f;
        body.localScale = Vector3.one;
        Paint();
    }

    private void Paint()
    {
        bool down = shown == MemoryCard.Down, joker = drawing == MemoryScreen.JokerPicture;
        surface.color = down ? back : shown == MemoryCard.Solved ? theme.Solved : joker ? Color.Lerp(theme.Card, BerneoxPalette.Lantern, 0.55f) : theme.Card;
        picture.SetIcon(down ? "pic_back" : drawing);
        float inset = Place.sizeDelta.x * (down ? 0.1f : 0.13f);
        picture.rectTransform.Fill(inset, inset, inset, inset);
        // A pair just found moves once and rests: if it never stopped, the whole table would be joined again in every frame.
        if (shown == MemoryCard.Solved) life.Play();
    }
}
