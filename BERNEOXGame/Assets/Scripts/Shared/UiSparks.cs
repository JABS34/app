using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Points of light over the interface: a burst for what goes well, and slow motes that keep a page alive.
/// All of them are squares of one mesh, on a canvas of their own, so moving them never redraws the page.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiSparks : MaskableGraphic
{
    private const int Limit = 150;

    private struct Spark
    {
        public Vector2 Position, Velocity;
        public Color32 Color;
        public float Age, Life, Size, Weight, Stretch, Sway;
    }

    private readonly Spark[] sparks = new Spark[Limit];
    private int live;
    private float nextMote;
    private Color[] moteColors;
    private float moteEvery;
    private bool rises;

    public override Texture mainTexture => BerneoxUi.Soft.texture;

    /// <summary>A layer over a screen. It never takes a touch.</summary>
    public static UiSparks Create(string name, Vector2 reference, int order)
    {
        RectTransform canvas = BerneoxUi.CreateCanvas(name, reference, order, false);
        UiSparks layer = BerneoxUi.CreateRect(canvas, "Sparks").Fill().gameObject.AddComponent<UiSparks>();
        layer.raycastTarget = false;
        return layer;
    }

    /// <summary>Motes that cross the page by themselves: they rise like embers or drift like dust.</summary>
    public void SetMotes(float every, bool rising, params Color[] colors)
    {
        moteEvery = BerneoxPreferences.ReducedMotion ? 0f : every;
        rises = rising;
        moteColors = colors;
        nextMote = 0f;
    }

    /// <param name="at">Middle of something on the page, in units of this layer from its middle.</param>
    public void Burst(Vector2 at, Color color, int count = 18, float power = 620f)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        for (int i = 0; i < count; i++)
        {
            float angle = (i + Random.value) / count * Mathf.PI * 2f, speed = power * Random.Range(0.35f, 1f);
            Add(at, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, i % 3 == 0 ? Color.Lerp(color, Color.white, 0.6f) : color,
                Random.Range(0.35f, 0.75f), Random.Range(9f, 20f), 900f, 0.045f);
        }
    }

    /// <summary>The same burst, over something of a page.</summary>
    public void BurstOver(RectTransform target, Color color, int count = 18, float power = 620f) => Burst(PlaceOf(target), color, count, power);

    /// <summary>Where something of another canvas falls on this layer.</summary>
    public Vector2 PlaceOf(RectTransform target)
    {
        Vector3 middle = target.TransformPoint(target.rect.center);
        // Both canvases cover the screen, so what they share are its pixels.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, middle, null, out Vector2 local);
        return local;
    }

    /// <summary>Light that comes from beyond the edges and dies when it reaches a point.</summary>
    public void Gather(Vector2 center, Color color, int count, float seconds)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        float far = rectTransform.rect.size.magnitude * 0.55f;
        for (int i = 0; i < count; i++)
        {
            float angle = (i + Random.value * 0.8f) / count * Mathf.PI * 2f, life = seconds * Random.Range(0.75f, 1f);
            Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Add(center + way * far, -way * (far / life), Color.Lerp(color, Color.white, Random.value * 0.5f), life, Random.Range(10f, 24f), 0f, 0.09f);
        }
    }

    private void Add(Vector2 position, Vector2 velocity, Color color, float life, float size, float weight, float stretch, float sway = 0f)
    {
        if (live >= Limit) return;
        sparks[live++] = new Spark { Position = position, Velocity = velocity, Color = color, Life = life, Size = size, Weight = weight, Stretch = stretch, Sway = sway };
    }

    private void Update()
    {
        float delta = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        if (moteEvery > 0f && Time.unscaledTime >= nextMote)
        {
            nextMote = Time.unscaledTime + moteEvery * Random.Range(0.6f, 1.4f);
            Rect area = rectTransform.rect;
            Vector2 at = new Vector2(Random.Range(area.xMin, area.xMax), rises ? area.yMin - 20f : Random.Range(area.yMin, area.yMax));
            Add(at, rises ? new Vector2(Random.Range(-20f, 20f), Random.Range(70f, 190f)) : new Vector2(Random.Range(-26f, 26f), Random.Range(-8f, 26f)),
                moteColors[Random.Range(0, moteColors.Length)], rises ? Random.Range(6f, 13f) : Random.Range(4f, 8f), Random.Range(5f, 15f), 0f, 0f, Random.Range(8f, 34f));
        }
        if (live == 0) return;
        for (int i = live - 1; i >= 0; i--)
        {
            ref Spark s = ref sparks[i];
            s.Age += delta;
            if (s.Age >= s.Life) { s = sparks[--live]; continue; }
            s.Velocity.y -= s.Weight * delta;
            s.Position += (s.Velocity + Vector2.right * (Mathf.Sin(s.Age * 1.7f + s.Size) * s.Sway)) * delta;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int i = 0; i < live; i++)
        {
            Spark s = sparks[i];
            float t = s.Age / s.Life;
            Color32 color = s.Color;
            color.a = (byte)(color.a * Mathf.Min(1f, t * 6f) * Mathf.Min(1f, (1f - t) * 3f));
            float speed = s.Velocity.magnitude;
            // Fast ones leave a trail; slow ones are just a dot.
            Vector2 along = speed > 1f ? s.Velocity / speed : Vector2.up, side = new Vector2(-along.y, along.x) * s.Size;
            along *= s.Size + speed * s.Stretch;
            Quad(mesh, s.Position, side, along, color);
        }
    }

    private static void Quad(VertexHelper mesh, Vector2 at, Vector2 side, Vector2 along, Color32 color)
    {
        int first = mesh.currentVertCount;
        UIVertex corner = UIVertex.simpleVert;
        corner.color = color;
        corner.position = at - side - along; corner.uv0 = new Vector2(0f, 0f); mesh.AddVert(corner);
        corner.position = at - side + along; corner.uv0 = new Vector2(0f, 1f); mesh.AddVert(corner);
        corner.position = at + side + along; corner.uv0 = new Vector2(1f, 1f); mesh.AddVert(corner);
        corner.position = at + side - along; corner.uv0 = new Vector2(1f, 0f); mesh.AddVert(corner);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
