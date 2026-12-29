using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What jumps, flies and opens over the table of Memory: threads of light between cards, powers on their way and the
/// look of the eye. Everything is made once and used again, over the same layer as the sparks.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MemoryEffects : MaskableGraphic
{
    private const int Threads = 6, Knots = 10, Flights = 4;
    private const float GrowSeconds = 0.09f, JumpEvery = 0.055f, FlightSeconds = 0.62f, LookSeconds = 0.7f;

    private struct Thread
    {
        public Vector2 From, To;
        public Color Color;
        public float Start, Seconds, Width, Jag;
        public int Seed;
    }

    private struct Flight
    {
        public Image Picture;
        public Vector2 From, To;
        public float Start, SizeFrom, SizeTo;
        public bool IsLive;
        public Action Landed;
    }

    private readonly Thread[] threads = new Thread[Threads];
    private readonly Flight[] flights = new Flight[Flights];
    private UiSparks layer;
    private Image look;
    private Color lookColor;
    private float lookStart, lookSize;
    private int live;

    public override Texture mainTexture => BerneoxUi.Soft.texture;

    public static MemoryEffects Create(UiSparks sparks)
    {
        // Inside of the layer of the sparks, so that both measure from the same middle.
        MemoryEffects effects = BerneoxUi.CreateRect(sparks.transform, "Memory Effects").Fill().gameObject.AddComponent<MemoryEffects>();
        effects.layer = sparks;
        effects.raycastTarget = false;
        effects.look = BerneoxUi.CreateImage(effects.transform, "Look", BerneoxUi.Ring, Color.clear);
        effects.look.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 10f, 10f);
        effects.look.enabled = false;
        for (int i = 0; i < effects.flights.Length; i++)
        {
            Image picture = BerneoxUi.CreatePicture(effects.transform, "back");
            picture.raycastTarget = false;
            picture.enabled = false;
            effects.flights[i].Picture = picture;
        }
        effects.enabled = false;
        return effects;
    }

    /// <summary>Nothing of the board that has just been left goes on over the next one.</summary>
    public void Clear()
    {
        live = 0;
        look.enabled = false;
        for (int i = 0; i < flights.Length; i++) End(i);
        SetVerticesDirty();
    }

    /// <summary>Light that jumps from one thing to another.</summary>
    /// <param name="jag">How broken its way is: 0 is a thread and 1 a bolt.</param>
    public void Join(RectTransform from, RectTransform to, Color color, float jag, float seconds = 0.42f, float delay = 0f)
    {
        if (BerneoxPreferences.ReducedMotion || live >= threads.Length) return;
        threads[live++] = new Thread
        {
            From = layer.PlaceOf(from), To = layer.PlaceOf(to), Color = color, Start = Time.unscaledTime + delay, Seconds = seconds,
            Width = 15f + 15f * jag, Jag = 12f + 62f * jag, Seed = UnityEngine.Random.Range(1, 10000)
        };
        enabled = true;
    }

    /// <summary>A picture goes to its place, along a curve. With reduced motion it is there at once.</summary>
    public void Fly(string picture, RectTransform from, RectTransform to, float sizeFrom, float sizeTo, Action landed)
    {
        int free = Array.FindIndex(flights, f => !f.IsLive);
        if (BerneoxPreferences.ReducedMotion || free < 0)
        {
            landed();
            return;
        }
        ref Flight flight = ref flights[free];
        flight.Picture.SetIcon("pic_" + picture);
        flight.From = layer.PlaceOf(from);
        flight.To = layer.PlaceOf(to);
        flight.SizeFrom = sizeFrom;
        flight.SizeTo = sizeTo;
        flight.Start = Time.unscaledTime;
        flight.IsLive = true;
        flight.Landed = landed;
        flight.Picture.rectTransform.Place(0.5f, 0.5f, flight.From.x, flight.From.y, sizeFrom, sizeFrom);
        enabled = true;
    }

    /// <summary>A ring that opens over the board, as if somebody opened an eye.</summary>
    public void Look(RectTransform over, Color color)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        look.rectTransform.anchoredPosition = layer.PlaceOf(over);
        lookSize = Mathf.Max(over.rect.width, over.rect.height) * 1.5f;
        lookColor = color;
        lookStart = Time.unscaledTime;
        look.enabled = enabled = true;
    }

    private void End(int flight)
    {
        flights[flight].IsLive = false;
        flights[flight].Picture.enabled = false;
        flights[flight].Landed = null;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        bool busy = false;
        for (int i = live - 1; i >= 0; i--)
            if (now >= threads[i].Start + threads[i].Seconds) threads[i] = threads[--live];
        if (look.enabled)
        {
            float t = (now - lookStart) / LookSeconds;
            look.enabled = t < 1f;
            look.color = lookColor.WithAlpha(0.75f * (1f - t));
            look.rectTransform.sizeDelta = Vector2.one * (lookSize * (1f - (1f - t) * (1f - t)));
            busy |= look.enabled;
        }
        for (int i = 0; i < flights.Length; i++)
        {
            if (!flights[i].IsLive) continue;
            busy = true;
            float t = (now - flights[i].Start) / FlightSeconds;
            if (t >= 1f)
            {
                Action landed = flights[i].Landed;
                End(i);
                landed();
                continue;
            }
            // First it jumps out towards the eye, and then it falls into its place.
            Vector2 way = flights[i].To - flights[i].From;
            float eased = t * t * (3f - 2f * t), size = Mathf.Lerp(flights[i].SizeFrom, flights[i].SizeTo, eased) * (1f + 0.55f * Mathf.Sin(t * Mathf.PI));
            RectTransform rect = flights[i].Picture.rectTransform;
            rect.anchoredPosition = flights[i].From + way * eased + new Vector2(way.y > 0f ? -1f : 1f, 0.4f) * (120f * Mathf.Sin(t * Mathf.PI));
            rect.sizeDelta = Vector2.one * size;
            rect.localRotation = Quaternion.Euler(0f, 0f, 360f * eased);
        }
        SetVerticesDirty();
        if (live == 0 && !busy) enabled = false;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float now = Time.unscaledTime;
        for (int i = 0; i < live; i++)
        {
            Thread thread = threads[i];
            float age = now - thread.Start, t = age / thread.Seconds;
            if (t < 0f || t >= 1f) continue;
            float alpha = 1f - t * t, reach = Mathf.Min(1f, age / GrowSeconds);
            // The colour is wide and what burns in the middle is thin.
            Draw(mesh, thread, age, reach, thread.Width * 2.6f, thread.Color.WithAlpha(0.6f * alpha));
            Draw(mesh, thread, age, reach, thread.Width, Color.Lerp(thread.Color, Color.white, 0.8f).WithAlpha(alpha));
        }
    }

    private static void Draw(VertexHelper mesh, Thread thread, float age, float reach, float width, Color32 color)
    {
        Vector2 way = (thread.To - thread.From) * reach, across = new Vector2(-way.y, way.x).normalized;
        int jump = (int)(age / JumpEvery);
        Vector2 last = thread.From;
        for (int k = 1; k < Knots; k++)
        {
            float share = k / (Knots - 1f);
            Vector2 at = thread.From + way * share + across * (Noise(thread.Seed + k * 31 + jump * 977) * thread.Jag * Mathf.Sin(share * Mathf.PI));
            Quad(mesh, last, at, width, color);
            last = at;
        }
    }

    /// <summary>From -1 to 1, the same for the same number.</summary>
    private static float Noise(int number)
    {
        uint mixed = (uint)number * 2654435761u;
        return ((mixed >> 12) & 1023) / 511.5f - 1f;
    }

    private static void Quad(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color32 color)
    {
        Vector2 along = (to - from).normalized, side = new Vector2(-along.y, along.x) * (width * 0.5f);
        // A little longer than its piece, so that the corners are not seen.
        along *= width * 0.18f;
        int first = mesh.currentVertCount;
        UIVertex corner = UIVertex.simpleVert;
        corner.color = color;
        // Only the middle line of the round light is used: it dies to the sides and not along the way.
        corner.position = from - along - side; corner.uv0 = new Vector2(0.5f, 0f); mesh.AddVert(corner);
        corner.position = from - along + side; corner.uv0 = new Vector2(0.5f, 1f); mesh.AddVert(corner);
        corner.position = to + along + side; corner.uv0 = new Vector2(0.5f, 1f); mesh.AddVert(corner);
        corner.position = to + along - side; corner.uv0 = new Vector2(0.5f, 0f); mesh.AddVert(corner);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
