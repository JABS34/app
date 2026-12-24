using Berneox.Piano;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What is read and heard of the fever over the board: its word, the mark of the double points beside the score, and a
/// run of the hand over the chord that the song has at that moment, up when it catches and down when it is put out.
/// </summary>
public sealed class PianoFeverShow : MonoBehaviour
{
    private const float WordSeconds = 1f, RunGap = 0.042f, RunVolume = 0.3f;

    private readonly int[] run = new int[10];
    private PianoVoices voices;
    private UiSparks sparks;
    private Text word, detail;
    private CanvasGroup group;
    private RectTransform badge;
    private float until, noteAt;
    private int note, last, way;

    /// <summary>The word is on the screen: nothing else should shout at the same time.</summary>
    public bool IsTalking => group.alpha > 0f;

    /// <param name="top">Where the word appears, from the upper edge of the page.</param>
    public static PianoFeverShow Create(RectTransform page, PianoVoices voices, UiSparks sparks, float top)
    {
        RectTransform layer = BerneoxUi.CreateRect(page, "Fever").Fill();
        layer.Apart();
        PianoFeverShow show = layer.gameObject.AddComponent<PianoFeverShow>();
        show.voices = voices;
        show.sparks = sparks;
        RectTransform told = BerneoxUi.CreateRect(layer, "Told").Row(top, 300f, 20f, 20f);
        show.group = told.gameObject.AddComponent<CanvasGroup>();
        show.group.alpha = 0f;
        show.group.blocksRaycasts = false;
        show.word = Write(told, "Word", 190, UiWeight.Display, 0f, 230f);
        show.detail = Write(told, "Detail", 60, UiWeight.SemiBold, 218f, 78f);

        Image pill = BerneoxUi.CreatePanel(layer, "Double", BerneoxPalette.Lantern, 34f);
        pill.raycastTarget = false;
        show.badge = pill.rectTransform.Place(0.5f, 1f, 226f, -52f, 108f, 68f);
        BerneoxUi.CreateText(pill.transform, "Text", "×" + PianoFever.Times, 48, BerneoxPalette.Night, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        pill.gameObject.SetActive(false);
        return show;
    }

    private static Text Write(RectTransform parent, string name, int size, UiWeight weight, float top, float height)
    {
        Text text = BerneoxUi.CreateText(parent, name, string.Empty, size, BerneoxPalette.Lantern, TextAnchor.MiddleCenter, weight);
        text.rectTransform.Row(top, height);
        Outline edge = text.gameObject.AddComponent<Outline>();
        edge.effectColor = BerneoxPalette.Night.WithAlpha(0.8f);
        edge.effectDistance = new Vector2(5f, -5f);
        return text;
    }

    public void Begin(PianoSong song, double place)
    {
        Tell("¡Fiebre!", "Puntos dobles", WordSeconds);
        badge.gameObject.SetActive(true);
        UiMotion.Pop(badge, 0.12f, 0.4f);
        Run(song, place, 1);
    }

    /// <param name="whole">It has lasted to its end, and no slip has put it out.</param>
    public void End(PianoSong song, double place, bool whole)
    {
        badge.gameObject.SetActive(false);
        Run(song, place, whole ? 1 : -1);
        if (!whole)
        {
            // What there is to read then is what to do next, and the page says it.
            until = 0f;
            return;
        }
        Tell("¡Completa!", "+" + PianoFever.WholePoints + " puntos", WordSeconds * 0.8f);
        sparks.BurstOver(word.rectTransform, BerneoxPalette.Lantern, 24, 820f);
        BerneoxSound.Play(Sfx.PianoStar, 0.45f, 0f);
    }

    private void Tell(string text, string below, float seconds)
    {
        word.text = text;
        detail.text = below;
        group.alpha = 1f;
        until = Time.unscaledTime + seconds;
        UiMotion.Pop(word.rectTransform, 0f, 0.36f);
        UiMotion.Pop(detail.rectTransform, 0.14f, 0.3f);
    }

    private void Run(PianoSong song, double place, int direction)
    {
        int count = song.Run(place, run);
        way = direction;
        note = way > 0 ? 0 : count - 1;
        last = way > 0 ? count : -1;
        noteAt = Time.unscaledTime + RunGap;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (group.alpha > 0f && now >= until) group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 5f);
        // As much as one note for each frame: a slow one must not make a cluster of them.
        if (note == last || now < noteAt) return;
        voices.Play(run[note], RunVolume, true);
        note += way;
        noteAt = now + RunGap;
    }
}
