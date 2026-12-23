using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What lives behind a flat page: two lights that wander and the drawings of the game, almost clear,
/// that rise slowly. It has a canvas of its own, so that moving it never redraws the page.
/// </summary>
public sealed class LivingBackdrop : MonoBehaviour
{
    private const int Floating = 7;
    private const float Clear = 0.075f;

    private readonly RectTransform[] drawings = new RectTransform[Floating];
    private readonly Vector3[] ways = new Vector3[Floating];
    private readonly Vector2[] places = new Vector2[Floating];
    private RectTransform canvas;
    private RectTransform high, low;
    private bool still;

    /// <param name="ground">Colour behind everything, or null when the camera already paints it.</param>
    /// <param name="icons">Drawings that float, as many as wished: they take turns.</param>
    public static LivingBackdrop Create(string name, int order, Color? ground, Color upper, Color lower, Color ink, params string[] icons)
    {
        RectTransform canvas = BerneoxUi.CreateCanvas(name, new Vector2(1080f, 1920f), false, order, false);
        LivingBackdrop backdrop = canvas.gameObject.AddComponent<LivingBackdrop>();
        backdrop.canvas = canvas;
        backdrop.still = BerneoxPreferences.ReducedMotion;
        if (ground.HasValue) BerneoxUi.CreateImage(canvas, "Ground", null, ground.Value).rectTransform.Fill();
        backdrop.high = BerneoxUi.CreateImage(canvas, "Upper Light", BerneoxUi.Soft, upper).rectTransform.Place(0.5f, 0.5f, 380f, 620f, 1500f, 1500f);
        backdrop.low = BerneoxUi.CreateImage(canvas, "Lower Light", BerneoxUi.Soft, lower).rectTransform.Place(0.5f, 0.5f, -420f, -660f, 1700f, 1700f);
        for (int i = 0; i < Floating; i++)
        {
            Image drawing = BerneoxUi.CreateImage(canvas, "Drawing", BerneoxUi.GetIcon(icons[i % icons.Length]), ink.WithAlpha(Clear));
            drawing.preserveAspect = true;
            float size = Mathf.Lerp(130f, 330f, Mathf.Repeat(i * 0.62f, 1f));
            backdrop.drawings[i] = drawing.rectTransform.Place(0.5f, 0.5f, 0f, 0f, size, size);
            // Spread evenly, so that no part of the page is left empty or crowded.
            backdrop.places[i] = new Vector2(Mathf.Repeat(i * 0.618f + 0.12f, 1f) - 0.5f, (i + 0.5f) / Floating);
            backdrop.ways[i] = new Vector3(Random.Range(0.012f, 0.026f), Random.Range(-7f, 7f), Random.Range(0f, 360f));
        }
        backdrop.Move(0f);
        return backdrop;
    }

    private void Update()
    {
        if (!still) Move(Mathf.Min(0.05f, Time.unscaledDeltaTime));
    }

    private void Move(float seconds)
    {
        float now = still ? 0f : Time.unscaledTime;
        high.anchoredPosition = new Vector2(380f + Mathf.Sin(now * 0.23f) * 170f, 620f + Mathf.Cos(now * 0.19f) * 120f);
        low.anchoredPosition = new Vector2(-420f + Mathf.Cos(now * 0.21f) * 190f, -660f + Mathf.Sin(now * 0.17f) * 130f);
        Vector2 area = canvas.rect.size;
        for (int i = 0; i < Floating; i++)
        {
            places[i].y = Mathf.Repeat(places[i].y + ways[i].x * seconds, 1f);
            ways[i].z += ways[i].y * seconds;
            // It leaves above and comes back below, always beyond the edges.
            drawings[i].anchoredPosition = new Vector2(places[i].x * area.x + Mathf.Sin(now * 0.4f + i * 1.9f) * 34f, (places[i].y - 0.5f) * (area.y + 420f));
            drawings[i].localRotation = Quaternion.Euler(0f, 0f, still ? i * 37f % 40f - 20f : Mathf.Sin((now * ways[i].y + ways[i].z) * Mathf.Deg2Rad) * 24f);
        }
    }
}
