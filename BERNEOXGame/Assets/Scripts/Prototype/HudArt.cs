using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// What the controls of a run are made of: domes and plates that take any colour, with a frame of bronze.
/// Drawn by art/icons/build_hud.js.
/// </summary>
public static class HudArt
{
    // Pixels, of the 256 of the drawing, from a side to where its corner ends.
    private const float PlateBorder = 84f;
    private static readonly Dictionary<string, Sprite> Plates = new Dictionary<string, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => Plates.Clear();

    /// <summary>A round control that already exists, with volume, a frame and an answer to the finger.</summary>
    public static Image Dress(Image disc)
    {
        disc.SetIcon("hud_disc");
        Image rim = Layer(disc.transform, "hud_rim");
        // Under the picture of the control and over its dome.
        rim.transform.SetSiblingIndex(0);
        return rim;
    }

    /// <summary>A gauge that fills around the frame of a round control.</summary>
    public static Image CreateGauge(Transform disc, string name, Color color)
    {
        Image gauge = Layer(disc, "hud_gauge", name);
        gauge.color = color;
        gauge.type = Image.Type.Filled;
        gauge.fillMethod = Image.FillMethod.Radial360;
        gauge.fillOrigin = (int)Image.Origin360.Top;
        return gauge;
    }

    /// <summary>A square control with volume, in any size and colour.</summary>
    public static Image CreatePlate(Transform parent, string name, Color color, float corner = 26f)
    {
        Image plate = Cut(BerneoxUi.CreateImage(parent, name, null, color), "hud_plate", corner);
        plate.raycastTarget = true;
        return plate;
    }

    /// <summary>A line of light around a plate.</summary>
    public static Image CreateEdge(Transform plate, string name, float corner = 26f)
    {
        Image edge = Cut(BerneoxUi.CreateImage(plate, name, null, Color.white), "hud_edge", corner);
        edge.rectTransform.Fill();
        return edge;
    }

    public static Image Layer(Transform parent, string drawing, string name = null)
    {
        Image layer = BerneoxUi.CreateImage(parent, name ?? drawing, null, Color.white);
        layer.SetIcon(drawing);
        layer.rectTransform.Fill();
        return layer;
    }

    private static Image Cut(Image image, string drawing, float corner)
    {
        if (!Plates.TryGetValue(drawing, out Sprite plate) || plate == null)
        {
            Sprite whole = BerneoxUi.GetIcon(drawing);
            if (whole == null) return image;
            Texture2D texture = whole.texture;
            float border = PlateBorder * texture.width / 256f;
            plate = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            Plates[drawing] = plate;
        }
        image.sprite = plate;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = plate.border.x / corner;
        return image;
    }
}

/// <summary>A ring of light that opens under the finger when a round control is pressed.</summary>
public sealed class HudRipple : MonoBehaviour, IPointerDownHandler
{
    private const float Seconds = 0.32f, Grown = 0.34f;
    private Image ring;
    private float born;

    public void Configure(Color color)
    {
        ring = BerneoxUi.CreateImage(transform, "Ripple", BerneoxUi.Ring, color.WithAlpha(0f));
        ring.rectTransform.Fill();
        ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ring.enabled = false;
        enabled = false;
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        born = Time.unscaledTime;
        ring.enabled = enabled = true;
        Update();
    }

    private void Update()
    {
        float t = (Time.unscaledTime - born) / Seconds;
        if (t >= 1f)
        {
            ring.enabled = enabled = false;
            return;
        }
        float eased = 1f - (1f - t) * (1f - t), size = 1f + Grown * eased;
        ring.rectTransform.localScale = new Vector3(size, size, 1f);
        ring.color = ring.color.WithAlpha((1f - t) * 0.75f);
    }
}
