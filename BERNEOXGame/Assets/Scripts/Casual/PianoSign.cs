using Berneox.Piano;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The sign of the road that says which landscape begins, or that nobody had gone so far. It gives way to any other word.</summary>
public sealed class PianoSign : MonoBehaviour
{
    private const float Seconds = 2.2f, Patience = 1.6f;

    private CanvasGroup group;
    private Text title, detail;
    private float until, waitsUntil;

    private bool IsWaiting => waitsUntil > Time.unscaledTime;

    /// <param name="top">Where it appears, from the upper edge of the page.</param>
    public static PianoSign Create(RectTransform page, BerneoxTheme theme, float top)
    {
        RectTransform layer = BerneoxUi.CreateRect(page, "Landscape Sign").Fill();
        layer.Apart();
        PianoSign sign = layer.gameObject.AddComponent<PianoSign>();
        Image panel = BerneoxUi.CreatePanel(layer, "Panel", theme.Background.WithAlpha(0.88f), 36f);
        panel.raycastTarget = false;
        panel.rectTransform.Place(0.5f, 1f, 0f, -top, 700f, 156f);
        sign.group = panel.gameObject.AddComponent<CanvasGroup>();
        sign.group.alpha = 0f;
        sign.group.blocksRaycasts = false;
        sign.title = BerneoxUi.CreateText(panel.transform, "Title", string.Empty, 56, theme.Text, TextAnchor.MiddleCenter, UiWeight.Display);
        sign.title.rectTransform.Row(18f, 70f, 24f, 24f);
        sign.detail = BerneoxUi.CreateText(panel.transform, "Detail", string.Empty, 36, theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        sign.detail.rectTransform.Row(90f, 48f, 24f, 24f);
        return sign;
    }

    /// <param name="number">Of the landscape, counting from the start of the game.</param>
    /// <param name="isNew">Nobody has seen it on this phone yet.</param>
    public void Tell(int number, bool isNew)
    {
        PianoPlace place = PianoRoute.PlaceOf(number);
        int lap = number / PianoRoute.Places + 1;
        Tell(PianoRoute.NameOf(place), isNew ? "Paisaje nuevo" : lap > 1 ? "Vuelta " + lap + " al mapa" : "Paisaje " + ((int)place + 1) + " de " + PianoRoute.Places);
    }

    public void Tell(string word, string explained)
    {
        title.text = word;
        detail.text = explained;
        waitsUntil = Time.unscaledTime + Patience;
    }

    /// <param name="isFree">No other word is on the screen. Call it in every frame of the game.</param>
    public void Follow(bool isFree)
    {
        if (!isFree) until = 0f;
        else if (IsWaiting && group.alpha <= 0f)
        {
            waitsUntil = 0f;
            until = Time.unscaledTime + Seconds;
            group.alpha = 1f;
            UiMotion.Arrive((RectTransform)group.transform, 0f, 70f, 0f);
        }
        if (group.alpha > 0f && Time.unscaledTime >= until) group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * (isFree ? 4f : 12f));
    }
}
