using UnityEngine;
using UnityEngine.UI;

/// <summary>A light crosses the main button of a page once, when the page has settled: it says where to go without a word, and then it lets read.</summary>
public sealed class ButtonShine : MonoBehaviour
{
    private const float Wait = 1.1f, Seconds = 0.85f;

    private RectTransform area;
    private RectTransform beam;
    private Image light;
    private float started;

    public static void Add(Button button)
    {
        if (BerneoxPreferences.ReducedMotion || !button.interactable) return;
        // Inside the round corners, so that the light never leaves the button.
        // On its own: while it crosses, only the light is joined again and not the whole page.
        RectTransform window = BerneoxUi.CreateRect(button.transform, "Shine").Fill(10f, 6f, 10f, 6f).Apart();
        window.gameObject.AddComponent<RectMask2D>();
        window.SetSiblingIndex(0);
        ButtonShine shine = window.gameObject.AddComponent<ButtonShine>();
        shine.area = window;
        shine.light = BerneoxUi.CreateImage(window, "Beam", BerneoxUi.Soft, Color.white.WithAlpha(0.42f));
        shine.beam = shine.light.rectTransform.Place(0f, 0.5f, 0f, 0f, 190f, 620f);
        shine.beam.localRotation = Quaternion.Euler(0f, 0f, -24f);
        shine.light.enabled = false;
        shine.started = Time.unscaledTime + Wait;
    }

    private void Update()
    {
        float t = (Time.unscaledTime - started) / Seconds;
        if (t < 0f) return;
        light.enabled = t < 1f;
        // It does not come back: from here on the button only answers to the finger.
        if (t >= 1f) enabled = false;
        else beam.anchoredPosition = new Vector2(Mathf.Lerp(-260f, area.rect.width + 60f, t * t * (3f - 2f * t)), 0f);
    }
}
