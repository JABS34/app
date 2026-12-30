using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public enum UiWeight
{
    Regular,
    SemiBold,
    /// <summary>Letters cut as on a camp sign, only for titles.</summary>
    Display
}

/// <summary>
/// Small toolkit behind every BERNEOX screen: two typefaces, one set of shapes and explicit
/// positions. Building interfaces from code keeps them reviewable in plain diffs.
/// </summary>
public static class BerneoxUi
{
    private const string FontFolder = "BERNEOX/Fonts/";
    private const string IconFolder = "BERNEOX/Icons/";
    private const int ShapeSize = 128;
    private const int SliceBorder = 48;

    private static readonly Dictionary<UiWeight, Font> Fonts = new Dictionary<UiWeight, Font>();
    private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
    private static Sprite roundedSprite;
    private static Sprite circleSprite;
    private static Sprite ringSprite, bandSprite;
    private static Sprite vignetteSprite;
    private static Sprite fadeSprite;
    private static Sprite softSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        Fonts.Clear();
        Icons.Clear();
        roundedSprite = circleSprite = ringSprite = bandSprite = vignetteSprite = fadeSprite = softSprite = null;
    }

    public static Sprite Circle => circleSprite != null ? circleSprite
        : circleSprite = CreateShape("Circle", 0, (x, y) => 63f - Mathf.Sqrt(x * x + y * y));

    public static Sprite Ring => ringSprite != null ? ringSprite
        : ringSprite = CreateShape("Ring", 0, (x, y) =>
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            return Mathf.Min(63f - distance, distance - 56f);
        });

    /// <summary>A thick ring, for the gauges that are drawn small.</summary>
    public static Sprite Band => bandSprite != null ? bandSprite
        : bandSprite = CreateShape("Band", 0, (x, y) =>
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            return Mathf.Min(63f - distance, distance - 40f);
        });

    /// <summary>Transparent in the middle and solid at the edges, for damage feedback.</summary>
    public static Sprite Vignette => vignetteSprite != null ? vignetteSprite
        : vignetteSprite = CreateSprite("Vignette", 0, (x, y) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, Mathf.Sqrt(x * x + y * y) / 64f)));

    /// <summary>Solid at the bottom and gone at the top, to lay text over a scene.</summary>
    public static Sprite FadeUp => fadeSprite != null ? fadeSprite
        : fadeSprite = CreateSprite("Fade", 0, (x, y) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(-63f, 63f, y)));

    /// <summary>A round light that dies towards its edge.</summary>
    public static Sprite Soft => softSprite != null ? softSprite
        : softSprite = CreateSprite("Soft", 0, (x, y) =>
        {
            float left = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) / 63f);
            return left * left * (3f - 2f * left);
        });

    private static Sprite Rounded => roundedSprite != null ? roundedSprite
        : roundedSprite = CreateShape("Rounded", SliceBorder, (x, y) =>
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - (64f - SliceBorder));
            float dy = Mathf.Max(0f, Mathf.Abs(y) - (64f - SliceBorder));
            return SliceBorder - Mathf.Sqrt(dx * dx + dy * dy);
        });

    /// <summary>Full-screen canvas where the reference always fits whole. What a longer or a wider screen has over it is more room, on an open foldable too.</summary>
    /// <param name="touches">False for a layer that is only looked at: the touches do not even search in it.</param>
    public static RectTransform CreateCanvas(string name, Vector2 reference, int order, bool touches = true)
    {
        GameObject host = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        if (touches) host.AddComponent<GraphicRaycaster>();
        Canvas canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = host.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = reference;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        EnsureEventSystem();
        return (RectTransform)host.transform;
    }

    /// <summary>
    /// Gives a part of a screen its own canvas. When anything changes, Unity joins again all that its canvas draws;
    /// this way what moves in every frame does not take with it what is still.
    /// </summary>
    /// <param name="touches">It has something that answers to the fingers.</param>
    public static RectTransform Apart(this RectTransform rect, bool touches = false)
    {
        rect.gameObject.AddComponent<Canvas>();
        if (touches) rect.gameObject.AddComponent<GraphicRaycaster>();
        return rect;
    }

    public static RectTransform CreateSafeArea(RectTransform canvas)
    {
        RectTransform safe = CreateRect(canvas, "Safe Area").Fill();
        safe.gameObject.AddComponent<BerneoxSafeArea>();
        return safe;
    }

    private static void EnsureEventSystem()
    {
        EventSystem system = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (system == null) system = new GameObject("Event System", typeof(EventSystem)).GetComponent<EventSystem>();
        if (!system.TryGetComponent(out InputSystemUIInputModule module)) module = system.gameObject.AddComponent<InputSystemUIInputModule>();
        if (module.actionsAsset == null) module.AssignDefaultActions();
    }

    // ---- Positions -----------------------------------------------------------------------

    public static RectTransform CreateRect(Transform parent, string name)
    {
        RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    /// <summary>Covers the parent, leaving the given margins.</summary>
    public static RectTransform Fill(this RectTransform rect, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        return rect;
    }

    /// <summary>
    /// Fixed size, attached to a point of the parent. The same point of the element touches it,
    /// so (1, 0) with a position of (-20, 20) means 20 units in from the bottom-right corner.
    /// </summary>
    public static RectTransform Place(this RectTransform rect, float anchorX, float anchorY, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(anchorX, anchorY);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    /// <summary>Stretches across the parent at a fixed height, measured down from its top edge.</summary>
    public static RectTransform Row(this RectTransform rect, float top, float height, float left = 0f, float right = 0f)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
        return rect;
    }

    /// <summary>
    /// Whatever turns or grows does it around its middle, however it was placed. A text grows from the side
    /// where its letters begin.
    /// </summary>
    public static void TurnFromMiddle(this RectTransform rect)
    {
        Vector2 middle = new Vector2(0.5f, 0.5f);
        if (rect.TryGetComponent(out Text text))
        {
            int side = (int)text.alignment % 3;
            middle.x = side == 0 ? 0f : side == 1 ? 0.5f : 1f;
        }
        Vector2 change = middle - rect.pivot;
        if (change == Vector2.zero) return;
        rect.pivot = middle;
        rect.anchoredPosition += Vector2.Scale(rect.sizeDelta, change);
    }

    /// <summary>One of several equal columns that fill the parent, with a gap between them.</summary>
    public static RectTransform Column(this RectTransform rect, int column, int count, float gap)
    {
        rect.anchorMin = new Vector2((float)column / count, 0f);
        rect.anchorMax = new Vector2((column + 1f) / count, 1f);
        // Each edge gives up its share of the gaps, so that every column keeps the same width.
        rect.offsetMin = new Vector2(gap * column / count, 0f);
        rect.offsetMax = new Vector2(-gap * (count - 1 - column) / count, 0f);
        return rect;
    }

    // ---- Elements ------------------------------------------------------------------------

    public static Image CreatePanel(Transform parent, string name, Color color, float radius = 18f)
    {
        Image image = CreateImage(parent, name, radius > 0f ? Rounded : null, color);
        if (radius > 0f)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = SliceBorder / radius;
        }
        image.raycastTarget = true;
        return image;
    }

    public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
    {
        Image image = CreateRect(parent, name).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Image CreateIcon(Transform parent, string icon, Color tint, bool alive = false)
    {
        Image image = CreateImage(parent, "Icon " + icon, null, tint);
        image.preserveAspect = true;
        image.SetIcon(icon);
        LiveIcon.Add(image, icon, alive);
        return image;
    }

    /// <summary>A drawing with its own colours.</summary>
    /// <param name="alive">It also moves without being touched.</param>
    public static Image CreatePicture(Transform parent, string picture, bool alive = false, float alpha = 1f) =>
        CreateIcon(parent, "pic_" + picture, Color.white.WithAlpha(alpha), alive);

    /// <summary>Swaps the picture. A missing icon hides the image instead of showing a white box.</summary>
    public static void SetIcon(this Image image, string icon)
    {
        image.sprite = GetIcon(icon);
        image.enabled = image.sprite != null;
    }

    public static Text CreateText(Transform parent, string name, string value, int size, Color color,
        TextAnchor alignment = TextAnchor.MiddleLeft, UiWeight weight = UiWeight.Regular)
    {
        Text text = CreateRect(parent, name).gameObject.AddComponent<Text>();
        text.font = GetFont(weight);
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = false;
        text.raycastTarget = false;
        text.text = Together(value);
        return text;
    }

    /// <summary>
    /// The last two words of a long text share a space that never breaks, so that no line is left with a single short word.
    /// What is written after the text was made has to ask for it.
    /// </summary>
    public static string Together(string words)
    {
        if (words == null) return words;
        if (words.IndexOf('\n') >= 0) return string.Join("\n", Array.ConvertAll(words.Split('\n'), Together));
        // A figure and its unit are read as one.
        words = words.Replace(" %", "\u00A0%").Replace(" s ", "\u00A0s ");
        if (words.Length < 30) return words;
        int last = words.LastIndexOf(' '), before = last > 0 ? words.LastIndexOf(' ', last - 1) : -1;
        // Two long words together would leave a hole in the line above.
        if (before < 0 || words.Length - last > 13 || words.Length - before > 24) return words;
        return words.Substring(0, last) + '\u00A0' + words.Substring(last + 1);
    }

    /// <summary>Makes a graphic clickable. It sinks and gets darker: the tint also works with reduced motion.</summary>
    public static Button MakeButton(Graphic surface, Action onClick)
    {
        surface.raycastTarget = true;
        Button button = surface.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        ColorBlock colors = button.colors;
        colors.normalColor = colors.selectedColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
        colors.pressedColor = new Color(0.76f, 0.74f, 0.72f, 1f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.42f);
        colors.fadeDuration = 0.07f;
        button.colors = colors;
        surface.gameObject.AddComponent<PressMotion>();
        if (onClick != null) button.onClick.AddListener(() =>
        {
            BerneoxSound.Play(Sfx.Tap, 0.5f);
            LivingBackdrop.Stir();
            onClick();
        });
        return button;
    }

    /// <summary>A finger needs some 48 dp, more than what a small control shows: this one also answers a little beyond its edge.</summary>
    public static Button Reaching(this Button button, float beyond = 16f)
    {
        button.targetGraphic.raycastPadding = new Vector4(-beyond, -beyond, -beyond, -beyond);
        return button;
    }

    public static Button CreateButton(Transform parent, string label, Color fill, Color textColor, Action onClick, int size = 26, float radius = 16f)
    {
        Image surface = CreatePanel(parent, label, fill, radius);
        CreateText(surface.transform, "Label", label, size, textColor, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill(12f, 0f, 12f, 0f);
        return MakeButton(surface, onClick);
    }

    /// <summary>Tile with a big value over its name.</summary>
    public static Image CreateFigure(Transform parent, string value, string label, BerneoxTheme theme, int size = 76)
    {
        Image tile = CreatePanel(parent, label, theme.Raised, 32f);
        tile.raycastTarget = false;
        CreateText(tile.transform, "Value", value, size, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(30f, 92f, 26f, 10f);
        CreateText(tile.transform, "Label", label, 32, theme.Dim).rectTransform.Row(128f, 60f, 26f, 10f);
        return tile;
    }

    /// <summary>Round control with an icon. The returned image is the disc that receives touches.</summary>
    public static Image CreateDisc(Transform parent, string name, string icon, Color fill, Color tint, float iconScale = 0.5f, bool alive = false)
    {
        Image disc = CreateImage(parent, name, Circle, fill);
        disc.raycastTarget = true;
        RectTransform picture = CreateIcon(disc.transform, icon, tint, alive).rectTransform;
        float inset = (1f - iconScale) * 0.5f;
        picture.anchorMin = new Vector2(inset, inset);
        picture.anchorMax = new Vector2(1f - inset, 1f - inset);
        picture.offsetMin = picture.offsetMax = Vector2.zero;
        return disc;
    }

    /// <summary>Dark cover that takes every touch, with a centred card on top.</summary>
    public static RectTransform CreateDialog(RectTransform parent, string name, float width, float height, out GameObject root, Color? fill = null)
    {
        Image cover = CreateImage(parent, name, null, BerneoxPalette.Night.WithAlpha(0.72f));
        cover.raycastTarget = true;
        // Beyond the safe area on purpose: the cover must also darken the strip beside a notch.
        cover.rectTransform.Fill(-400f, -400f, -400f, -400f);
        root = cover.gameObject;
        return CreatePanel(cover.transform, "Card", fill ?? BerneoxPalette.Night, 26f).rectTransform.Place(0.5f, 0.5f, 0f, 0f, width, height);
    }

    // ---- Resources -----------------------------------------------------------------------

    public static Sprite GetIcon(string name)
    {
        if (Icons.TryGetValue(name, out Sprite sprite)) return sprite;
        sprite = Resources.Load<Sprite>(IconFolder + name);
        if (sprite == null)
        {
            Texture2D texture = Resources.Load<Texture2D>(IconFolder + name);
            if (texture != null) sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            else Debug.LogWarning("Falta el icono " + name);
        }
        Icons[name] = sprite;
        return sprite;
    }

    /// <summary>Lets go of the drawings that no screen is showing. They are read again when needed.</summary>
    public static void ForgetIcons() => Icons.Clear();

    private static Font GetFont(UiWeight weight)
    {
        if (Fonts.TryGetValue(weight, out Font font)) return font;
        font = Resources.Load<Font>(FontFolder + (weight == UiWeight.Display ? "LondrinaSolid-Black" : "BarlowSemiCondensed-" + weight));
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Fonts[weight] = font;
        return font;
    }

    /// <param name="inside">Signed distance to the edge in pixels, positive inside the shape.</param>
    private static Sprite CreateShape(string name, int border, Func<float, float, float> inside) =>
        CreateSprite(name, border, (x, y) => Mathf.Clamp01(inside(x, y) + 0.5f));

    private static Sprite CreateSprite(string name, int border, Func<float, float, float> alpha)
    {
        Texture2D texture = new Texture2D(ShapeSize, ShapeSize, TextureFormat.RGBA32, false)
        {
            name = "Shape " + name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] pixels = new Color32[ShapeSize * ShapeSize];
        for (int y = 0; y < ShapeSize; y++)
        for (int x = 0; x < ShapeSize; x++)
        {
            float value = alpha(x - (ShapeSize - 1) * 0.5f, y - (ShapeSize - 1) * 0.5f);
            pixels[y * ShapeSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, ShapeSize, ShapeSize), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.name = name;
        return sprite;
    }
}
