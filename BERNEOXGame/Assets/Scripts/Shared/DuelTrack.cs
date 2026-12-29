using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The race of a duel, in the narrow strip that every game leaves free at the top: a line on which the cat is who plays and
/// the fish is the other one. It has no words, so that nobody takes their eyes off the game.
/// </summary>
public sealed class DuelTrack : MonoBehaviour
{
    public const string MyFace = "cat", TheirFace = "fish";
    private const float Height = 46f, Face = 58f;
    /// <summary>Whole lines that a face goes over in a second.</summary>
    private const float Pace = 0.5f;

    private RectTransform mine, theirs, fill;
    private Image theirFace;
    private float mineAt, theirsAt, mineGoal, theirsGoal;
    private bool isAway;

    public static DuelTrack Create(RectTransform page, BerneoxTheme theme, float left, float right, float top)
    {
        // The faces move all the time: apart, the page is not drawn again with them.
        RectTransform room = BerneoxUi.CreateRect(page, "Duel Track").Row(top, Height, left, right).Apart();
        DuelTrack track = room.gameObject.AddComponent<DuelTrack>();
        Image line = BerneoxUi.CreatePanel(room, "Line", theme.Raised, 5f);
        line.raycastTarget = false;
        line.rectTransform.Fill(Face * 0.5f, 18f, Face * 0.5f, 18f);
        Image done = BerneoxUi.CreatePanel(line.transform, "Mine", theme.Gold, 5f);
        done.raycastTarget = false;
        track.fill = done.rectTransform.Fill();
        track.theirFace = Runner(line.transform, TheirFace, BerneoxPalette.Hex(0x3F7FA8));
        track.theirs = (RectTransform)track.theirFace.transform.parent;
        track.mine = (RectTransform)Runner(line.transform, MyFace, BerneoxPalette.Flame).transform.parent;
        track.Move();
        return track;
    }

    private static Image Runner(Transform line, string face, Color color)
    {
        Image disc = BerneoxUi.CreateImage(line, face, BerneoxUi.Circle, color);
        disc.rectTransform.Place(0f, 0.5f, 0f, 0f, Face, Face);
        disc.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        Image picture = BerneoxUi.CreatePicture(disc.transform, face);
        picture.rectTransform.Fill(6f, 6f, 6f, 6f);
        return picture;
    }

    /// <param name="my">From 0 to 1.</param>
    /// <param name="away">The other one is not being heard of.</param>
    public void Show(float my, float their, bool away)
    {
        mineGoal = Mathf.Clamp01(my);
        theirsGoal = Mathf.Clamp01(their);
        if (away == isAway) return;
        isAway = away;
        theirFace.color = Color.white.WithAlpha(away ? 0.35f : 1f);
    }

    private void Update()
    {
        if (mineAt == mineGoal && theirsAt == theirsGoal) return;
        float step = BerneoxPreferences.ReducedMotion ? 1f : Pace * Mathf.Min(0.1f, Time.unscaledDeltaTime);
        mineAt = Mathf.MoveTowards(mineAt, mineGoal, step);
        theirsAt = Mathf.MoveTowards(theirsAt, theirsGoal, step);
        Move();
    }

    private void Move()
    {
        fill.anchorMax = new Vector2(mineAt, 1f);
        mine.anchorMin = mine.anchorMax = new Vector2(mineAt, 0.5f);
        theirs.anchorMin = theirs.anchorMax = new Vector2(theirsAt, 0.5f);
        mine.anchoredPosition = theirs.anchoredPosition = Vector2.zero;
    }
}
