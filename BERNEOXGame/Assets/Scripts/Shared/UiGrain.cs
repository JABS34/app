using Berneox.Device;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A still grain over the ground of a flat page, like fine sand. It is one small square of noise, repeated, so it costs a
/// single sheet of the screen. It also hides the steps that a soft light shows on a cheap screen. The plainest picture goes without it.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiGrain : MaskableGraphic
{
    private const int Size = 128;
    /// <summary>Units of the page that each dot of the square takes.</summary>
    private const float Dot = 2f;

    private static Texture2D sand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => sand = null;

    public override Texture mainTexture => sand != null ? sand : sand = Make();

    /// <param name="ink">The colour of the writing: grains are light at night and dark by day.</param>
    public static void Add(Transform page, Color ink)
    {
        if (PictureLook.Detail == PictureDetail.Light) return;
        UiGrain grain = BerneoxUi.CreateRect(page, "Grain").Fill().gameObject.AddComponent<UiGrain>();
        grain.raycastTarget = false;
        grain.color = ink.WithAlpha(BerneoxPreferences.DarkTheme ? 0.07f : 0.08f);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect area = rectTransform.rect;
        Vector2 times = area.size / (Size * Dot);
        mesh.AddVert(new Vector3(area.xMin, area.yMin), color, new Vector2(0f, 0f));
        mesh.AddVert(new Vector3(area.xMin, area.yMax), color, new Vector2(0f, times.y));
        mesh.AddVert(new Vector3(area.xMax, area.yMax), color, new Vector2(times.x, times.y));
        mesh.AddVert(new Vector3(area.xMax, area.yMin), color, new Vector2(times.x, 0f));
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
    }

    /// <summary>Two sizes of the same noise, over wide and faint drifts. The far side goes on where the near one begins.</summary>
    private static Texture2D Make()
    {
        System.Random random = new System.Random(7);
        float[] fine = Dots(random), wide = Dots(random);
        Color32[] pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float grain = fine[y * Size + x], clump = At(wide, x / 2f, y / 2f, Size / 2), drift = At(wide, x / 16f + 40f, y / 16f + 40f, Size / 16, 40);
            float value = (0.62f * grain * grain + 0.38f * clump) * (0.55f + 0.9f * drift);
            pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f));
        }
        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static float[] Dots(System.Random random)
    {
        float[] dots = new float[Size * Size];
        for (int i = 0; i < dots.Length; i++) dots[i] = (float)random.NextDouble();
        return dots;
    }

    /// <summary>The noise between its dots, which begins again after so many of them.</summary>
    private static float At(float[] dots, float x, float y, int turn, int from = 0)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
        float u = Ease(x - i), v = Ease(y - j);
        float Dot(int a, int b) => dots[(from + (b - from) % turn) * Size + from + (a - from) % turn];
        return Mathf.Lerp(Mathf.Lerp(Dot(i, j), Dot(i + 1, j), u), Mathf.Lerp(Dot(i, j + 1), Dot(i + 1, j + 1), u), v);
    }

    private static float Ease(float t) => t * t * (3f - 2f * t);
}
