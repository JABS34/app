using UnityEngine;
using UnityEngine.UI;

/// <summary>Now and then a light crosses the main button of the screen: it says where to go without a word.</summary>
public sealed class ButtonShine : MonoBehaviour
{
    private const float Every = 4.2f, Seconds = 0.85f;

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
        shine.started = Time.unscaledTime - Every + 1.1f;
    }

    private void Update()
    {
        float t = (Time.unscaledTime - started) / Seconds;
        if (t >= Every / Seconds) started = Time.unscaledTime;
        bool crossing = t >= 0f && t < 1f;
        if (light.enabled != crossing) light.enabled = crossing;
        if (crossing) beam.anchoredPosition = new Vector2(Mathf.Lerp(-260f, area.rect.width + 60f, t * t * (3f - 2f * t)), 0f);
    }
}
