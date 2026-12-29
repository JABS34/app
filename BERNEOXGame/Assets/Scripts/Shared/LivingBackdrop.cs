using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What lies behind a flat page: two still lights, a fine grain and the drawings of the game, almost clear. Nothing moves by itself, so that
/// nobody has to read over it: the drawings only sway when something is touched, and come to rest again.
/// </summary>
public sealed class LivingBackdrop : MonoBehaviour
{
    private const int Drawings = 7;
    private const float Clear = 0.05f, SwaySeconds = 1.6f;

    private static float touched = -SwaySeconds;

    private readonly RectTransform[] drawings = new RectTransform[Drawings];
    private readonly float[] turns = new float[Drawings];
    private bool resting = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => touched = -SwaySeconds;

    /// <summary>Something has been touched.</summary>
    public static void Stir() => touched = Time.unscaledTime;

    /// <param name="ground">Colour behind everything, or null when the camera already paints it.</param>
    /// <param name="icons">Drawings, as many as wished: they take turns.</param>
    public static LivingBackdrop Create(string name, int order, Color? ground, Color upper, Color lower, Color ink, params string[] icons)
    {
        RectTransform canvas = BerneoxUi.CreateCanvas(name, new Vector2(1080f, 1920f), order, false);
        LivingBackdrop backdrop = canvas.gameObject.AddComponent<LivingBackdrop>();
        if (ground.HasValue) BerneoxUi.CreateImage(canvas, "Ground", null, ground.Value).rectTransform.Fill();
        BerneoxUi.CreateImage(canvas, "Upper Light", BerneoxUi.Soft, upper).rectTransform.Place(0.5f, 0.5f, 380f, 620f, 1500f, 1500f);
        BerneoxUi.CreateImage(canvas, "Lower Light", BerneoxUi.Soft, lower).rectTransform.Place(0.5f, 0.5f, -420f, -660f, 1700f, 1700f);
        UiGrain.Add(canvas, ink);
        for (int i = 0; i < Drawings; i++)
        {
            Image drawing = BerneoxUi.CreateImage(canvas, "Drawing", BerneoxUi.GetIcon(icons[i % icons.Length]), ink.WithAlpha(Clear));
            drawing.preserveAspect = true;
            float size = Mathf.Lerp(130f, 330f, Mathf.Repeat(i * 0.62f, 1f));
            // Spread evenly, so that no part of the page is left empty or crowded.
            RectTransform place = drawing.rectTransform;
            place.anchorMin = place.anchorMax = new Vector2(Mathf.Repeat(i * 0.618f + 0.12f, 1f), (i + 0.5f) / Drawings);
            place.sizeDelta = new Vector2(size, size);
            backdrop.drawings[i] = place;
            backdrop.turns[i] = i * 37f % 40f - 20f;
            place.localRotation = Quaternion.Euler(0f, 0f, backdrop.turns[i]);
        }
        return backdrop;
    }

    private void Update()
    {
        float passed = Time.unscaledTime - touched;
        bool over = passed >= SwaySeconds || BerneoxPreferences.ReducedMotion;
        if (over && resting) return;
        resting = over;
        float sway = over ? 0f : 9f * Mathf.Exp(-passed * 3f) * Mathf.Sin(passed * 8f);
        for (int i = 0; i < Drawings; i++) drawings[i].localRotation = Quaternion.Euler(0f, 0f, turns[i] + (i % 2 == 0 ? sway : -sway));
    }
}
