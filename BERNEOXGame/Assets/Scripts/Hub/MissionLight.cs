using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A light that goes from what has just been done to where it counts, with a short tail behind it.</summary>
public sealed class MissionLight : MonoBehaviour
{
    private const int Tail = 8;
    private const float Seconds = 0.55f, Behind = 0.03f, Size = 96f;

    private readonly RectTransform[] dots = new RectTransform[Tail];
    private Vector2 from, to;
    private float began;
    private Action arrived;

    /// <param name="layer">Covers the screen; the two places are measured from its middle.</param>
    public static void Go(RectTransform layer, Vector2 from, Vector2 to, Color color, Action arrived)
    {
        if (BerneoxPreferences.ReducedMotion)
        {
            arrived();
            return;
        }
        MissionLight light = BerneoxUi.CreateRect(layer, "Mission Light").Fill().Apart().gameObject.AddComponent<MissionLight>();
        light.from = from;
        light.to = to;
        light.arrived = arrived;
        light.began = Time.unscaledTime;
        for (int i = 0; i < Tail; i++)
        {
            float size = Size * (1f - 0.09f * i);
            Image dot = BerneoxUi.CreateImage(light.transform, "Dot", BerneoxUi.Soft, Color.Lerp(Color.white, color, 0.4f + 0.2f * i).WithAlpha(1f - 0.11f * i));
            light.dots[i] = dot.rectTransform.Place(0.5f, 0.5f, from.x, from.y, size, size);
        }
    }

    private void Update()
    {
        float time = Time.unscaledTime - began;
        // It falls a little first, over the clearing, as something that is thrown from below.
        Vector2 way = to - from, aside = new Vector2(0f, -1f) * Mathf.Min(240f, way.magnitude * 0.45f);
        for (int i = 0; i < Tail; i++)
        {
            float t = Mathf.Clamp01((time - Behind * i) / Seconds), eased = t * t * (3f - 2f * t);
            dots[i].anchoredPosition = from + way * eased + aside * Mathf.Sin(eased * Mathf.PI);
            dots[i].localScale = Vector3.one * (i > 0 && t >= 1f ? 0f : 1f - 0.3f * t);
        }
        if (time < Seconds) return;
        if (arrived != null)
        {
            Action told = arrived;
            arrived = null;
            dots[0].gameObject.SetActive(false);
            told();
        }
        if (time > Seconds + Behind * Tail) Destroy(gameObject);
    }
}
