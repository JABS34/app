using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The outline of the screen that is about to arrive, with a shine that runs over it, for when loading takes
/// long enough to be noticed. It has the places of the real buttons, so nothing jumps when they come. A
/// single mesh without pictures: it never waits for anything itself.
/// </summary>
public sealed class UiSkeleton : MaskableGraphic
{
    // A short wait does not need explaining, and something that only blinks would be worse than nothing.
    private const float Delay = 0.45f, FadeSeconds = 0.22f;
    private const float ShineSeconds = 1.5f, ShineWidth = 0.22f;
    private const float Pale = 0.1f, Bright = 0.24f;
    private const int CornerSteps = 7;
    private const float Feather = 1.5f;

    /// <summary>A block, placed like the real one: the same point of it touches that point of the screen.</summary>
    private readonly struct Bone
    {
        public readonly float AnchorX, AnchorY, X, Y, Width, Height, Radius;

        public Bone(float anchorX, float anchorY, float x, float y, float width, float height, float radius)
        {
            AnchorX = anchorX;
            AnchorY = anchorY;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Radius = Mathf.Min(radius, Mathf.Min(width, height) * 0.5f);
        }
    }

    private const float Round = 1000f;

    /// <summary>Health and materials, the moon, the map, the joystick, the actions and the bar of tools.</summary>
    private static readonly Bone[] Survival =
    {
        new Bone(0f, 1f, 24f, -20f, 32f, 32f, Round), new Bone(0f, 1f, 64f, -24f, 250f, 24f, Round), new Bone(0f, 1f, 64f, -63f, 190f, 10f, Round), new Bone(0f, 1f, 24f, -88f, 366f, 46f, 14f),
        new Bone(0f, 1f, 24f, -140f, 186f, 186f, Round),
        new Bone(0.5f, 1f, -66f, -14f, 84f, 84f, Round), new Bone(0.5f, 1f, 50f, -24f, 118f, 30f, 12f), new Bone(0.5f, 1f, 66f, -66f, 150f, 16f, Round), new Bone(0.5f, 1f, 0f, -112f, 300f, 20f, Round),
        new Bone(1f, 1f, -24f, -20f, 76f, 76f, Round), new Bone(1f, 1f, -112f, -20f, 172f, 76f, 24f), new Bone(1f, 1f, -292f, -20f, 170f, 76f, 24f),
        new Bone(0f, 0f, 28f, 24f, 228f, 228f, Round),
        new Bone(1f, 0f, -24f, 24f, 144f, 144f, Round), new Bone(1f, 0f, -184f, 26f, 98f, 98f, Round), new Bone(1f, 0f, -26f, 178f, 98f, 98f, Round),
        new Bone(0.5f, 0f, -266f, 22f, 78f, 78f, 20f), new Bone(0.5f, 0f, -180f, 22f, 78f, 78f, 20f), new Bone(0.5f, 0f, -94f, 22f, 78f, 78f, 20f), new Bone(0.5f, 0f, -8f, 22f, 78f, 78f, 20f),
        new Bone(0.5f, 0f, 78f, 22f, 78f, 78f, 20f), new Bone(0.5f, 0f, 164f, 22f, 78f, 78f, 20f), new Bone(0.5f, 0f, 250f, 22f, 78f, 78f, 20f)
    };

    /// <summary>The way back, the title, the rule, the two ways to play, the drawing of the game and the main button.</summary>
    private static readonly Bone[] Casual =
    {
        new Bone(0f, 1f, 48f, -30f, 112f, 112f, Round), new Bone(0f, 1f, 200f, -48f, 420f, 76f, 24f),
        new Bone(0.5f, 1f, 0f, -196f, 968f, 226f, 36f), new Bone(0f, 1f, 56f, -458f, 720f, 34f, Round), new Bone(0f, 1f, 56f, -556f, 190f, 42f, Round),
        new Bone(0f, 1f, 56f, -626f, 474f, 200f, 36f), new Bone(1f, 1f, -56f, -626f, 474f, 200f, 36f), new Bone(0f, 1f, 56f, -868f, 600f, 34f, Round),
        new Bone(0.5f, 0f, 0f, 440f, 380f, 380f, Round), new Bone(0.5f, 0f, 0f, 56f, 968f, 156f, 40f)
    };

    /// <summary>The way back, the title, the two ways to play, the rule, the six topics and the main button.</summary>
    private static readonly Bone[] Choices =
    {
        new Bone(0f, 1f, 48f, -30f, 112f, 112f, Round), new Bone(0f, 1f, 200f, -48f, 560f, 76f, 24f),
        new Bone(0f, 1f, 56f, -196f, 472f, 176f, 36f), new Bone(1f, 1f, -56f, -196f, 472f, 176f, 36f),
        new Bone(0.5f, 1f, 0f, -396f, 968f, 226f, 36f), new Bone(0f, 1f, 56f, -660f, 130f, 42f, Round),
        new Bone(0f, 1f, 56f, -728f, 472f, 180f, 36f), new Bone(1f, 1f, -56f, -728f, 472f, 180f, 36f),
        new Bone(0f, 1f, 56f, -932f, 472f, 180f, 36f), new Bone(1f, 1f, -56f, -932f, 472f, 180f, 36f),
        new Bone(0f, 1f, 56f, -1136f, 472f, 180f, 36f), new Bone(1f, 1f, -56f, -1136f, 472f, 180f, 36f),
        new Bone(0.5f, 0f, 0f, 56f, 968f, 148f, 36f)
    };

    /// <summary>The way back, the title, the rule, the two paces, the albums, the first songs and the main button.</summary>
    private static readonly Bone[] Piano =
    {
        new Bone(0f, 1f, 48f, -30f, 112f, 112f, Round), new Bone(0f, 1f, 200f, -48f, 240f, 76f, 24f), new Bone(1f, 1f, -56f, -54f, 130f, 62f, 22f),
        new Bone(0f, 1f, 56f, -196f, 900f, 34f, Round), new Bone(0f, 1f, 56f, -246f, 560f, 34f, Round),
        new Bone(0f, 1f, 56f, -316f, 474f, 200f, 36f), new Bone(1f, 1f, -56f, -316f, 474f, 200f, 36f),
        new Bone(0f, 1f, 56f, -538f, 334f, 112f, Round), new Bone(0f, 1f, 404f, -538f, 254f, 112f, Round), new Bone(0f, 1f, 672f, -538f, 276f, 112f, Round),
        new Bone(0.5f, 1f, 0f, -674f, 968f, 148f, 36f), new Bone(0.5f, 1f, 0f, -838f, 968f, 148f, 36f), new Bone(0.5f, 1f, 0f, -1002f, 968f, 148f, 36f),
        new Bone(0.5f, 1f, 0f, -1166f, 968f, 148f, 36f), new Bone(0.5f, 0f, 0f, 56f, 968f, 156f, 40f)
    };

    /// <summary>The name, the pass, the billetes, the challenge of the day, the chosen game, the main button and the five tokens.</summary>
    private static readonly Bone[] Hub =
    {
        new Bone(0f, 1f, 56f, -42f, 300f, 66f, 22f), new Bone(1f, 1f, -56f, -18f, 184f, 112f, Round), new Bone(1f, 1f, -256f, -18f, 268f, 112f, Round), new Bone(0.5f, 1f, 0f, -140f, 968f, 124f, 36f),
        new Bone(0f, 0f, 56f, 702f, 620f, 120f, 34f), new Bone(0f, 0f, 56f, 618f, 760f, 38f, Round), new Bone(0f, 0f, 56f, 562f, 520f, 34f, Round),
        new Bone(0.5f, 0f, 0f, 360f, 968f, 156f, 40f),
        new Bone(0f, 0f, 56f, 188f, 132f, 132f, Round), new Bone(0.5f, 0f, -209f, 188f, 132f, 132f, Round), new Bone(0.5f, 0f, 0f, 188f, 132f, 132f, Round), new Bone(0.5f, 0f, 209f, 188f, 132f, 132f, Round), new Bone(1f, 0f, -56f, 188f, 132f, 132f, Round),
        new Bone(0f, 0f, 110f, 40f, 200f, 90f, 30f), new Bone(0.5f, 0f, 0f, 40f, 200f, 90f, 30f), new Bone(1f, 0f, -110f, 40f, 200f, 90f, 30f)
    };

    private readonly List<Vector2> outline = new List<Vector2>();
    private Bone[] bones;
    private bool wide, wanted;
    private float shown, waited, shine;

    public static UiSkeleton Create(RectTransform canvas)
    {
        UiSkeleton skeleton = BerneoxUi.CreateRect(BerneoxUi.CreateSafeArea(canvas), "Skeleton").Fill().gameObject.AddComponent<UiSkeleton>();
        skeleton.raycastTarget = false;
        skeleton.enabled = false;
        return skeleton;
    }

    /// <summary>From now on somebody waits for that scene, over a screen of that colour.</summary>
    public void Await(string scene, Color behind)
    {
        wide = scene == "ZombiePrototype";
        bones = wide ? Survival : scene == "BERNEOXHub" ? Hub : scene == "Piano" ? Piano : scene == "Choices" ? Choices : Casual;
        color = behind;
        wanted = enabled = true;
        waited = shown = shine = 0f;
    }

    /// <summary>The real screen is there.</summary>
    public void Leave() => wanted = false;

    private void Update()
    {
        // While a scene wakes up the clock jumps, and that is not a reason to hurry.
        float step = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        waited += step;
        // On its side only once the phone has turned the picture.
        bool fits = wide == Screen.width > Screen.height;
        shown = Mathf.MoveTowards(shown, wanted && fits && waited > Delay ? 1f : 0f, step / FadeSeconds);
        if (!wanted && shown <= 0f)
        {
            enabled = false;
            return;
        }
        if (shown <= 0f) return;
        shine = BerneoxPreferences.ReducedMotion ? 0.5f : (shine + step / ShineSeconds) % 1f;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (bones == null || shown <= 0f) return;
        Rect area = rectTransform.rect, whole = ((RectTransform)canvas.transform).rect;
        // Each screen has its own measure, and it fits whole as in its own canvas.
        float unit = wide ? Mathf.Min(whole.width / 1280f, whole.height / 720f) : Mathf.Min(whole.width / 1080f, whole.height / 1920f);
        foreach (Bone bone in bones)
        {
            float width = bone.Width * unit, height = bone.Height * unit;
            Vector2 corner = new Vector2(area.xMin + area.width * bone.AnchorX + bone.X * unit - width * bone.AnchorX, area.yMin + area.height * bone.AnchorY + bone.Y * unit - height * bone.AnchorY);
            Draw(mesh, new Rect(corner.x, corner.y, width, height), bone.Radius * unit, area);
        }
    }

    /// <summary>A rounded block cut into columns, close together where it bends and where the light passes.</summary>
    private void Draw(VertexHelper mesh, Rect block, float radius, Rect area)
    {
        outline.Clear();
        for (int i = 0; i <= CornerSteps; i++) outline.Add(Bend(i, radius));
        int middle = Mathf.CeilToInt((block.width - radius * 2f) / (area.width * 0.05f));
        for (int i = 1; i < middle; i++) outline.Add(new Vector2(Mathf.Lerp(radius, block.width - radius, i / (float)middle), 0f));
        for (int i = CornerSteps; i >= 0; i--)
        {
            Vector2 bend = Bend(i, radius);
            outline.Add(new Vector2(block.width - bend.x, bend.y));
        }
        for (int i = 0; i < outline.Count; i++)
        {
            float x = block.xMin + outline[i].x, low = block.yMin + outline[i].y, high = block.yMax - outline[i].y;
            Color bottom = Tone(x, low, area), top = Tone(x, high, area);
            int first = mesh.currentVertCount;
            Corner(mesh, x, low - Feather, bottom, 0f);
            Corner(mesh, x, low, bottom, 1f);
            Corner(mesh, x, high, top, 1f);
            Corner(mesh, x, high + Feather, top, 0f);
            if (i == 0) continue;
            for (int k = 0; k < 3; k++)
            {
                mesh.AddTriangle(first - 4 + k, first - 3 + k, first + 1 + k);
                mesh.AddTriangle(first - 4 + k, first + 1 + k, first + k);
            }
        }
    }

    /// <summary>How far from the side and from the end is each step of a corner.</summary>
    private static Vector2 Bend(int step, float radius)
    {
        float angle = step * Mathf.PI * 0.5f / CornerSteps;
        return new Vector2(radius * (1f - Mathf.Cos(angle)), radius * (1f - Mathf.Sin(angle)));
    }

    /// <summary>A little lighter than the screen, and more where the shine is passing now.</summary>
    private Color Tone(float x, float y, Rect area)
    {
        float along = (x - area.xMin + (y - area.yMin) * 0.35f) / (area.width + area.height * 0.35f);
        float light = BerneoxPreferences.ReducedMotion ? 0f : Mathf.Clamp01(1f - Mathf.Abs(along - Mathf.Lerp(-ShineWidth, 1f + ShineWidth, shine)) / ShineWidth);
        return Color.Lerp(color, Color.white, Mathf.Lerp(Pale, Bright, light * light * (3f - 2f * light)));
    }

    private void Corner(VertexHelper mesh, float x, float y, Color tone, float cover)
    {
        UIVertex corner = UIVertex.simpleVert;
        corner.position = new Vector3(x, y, 0f);
        tone.a = cover * shown;
        corner.color = tone;
        mesh.AddVert(corner);
    }
}
