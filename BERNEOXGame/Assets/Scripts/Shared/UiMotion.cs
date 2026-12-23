using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Short movements of the interface: things that arrive, answer a touch or complain. One object moves
/// them all and sleeps when nothing moves. With reduced motion everything is in its place at once.
/// </summary>
public sealed class UiMotion : MonoBehaviour
{
    private enum Kind { Pop, Arrive, Slide, Shake, Beat, Count }

    private struct Move
    {
        public RectTransform Rect;
        public CanvasGroup Group;
        public Text Label;
        public Kind Kind;
        public float Start, Length, Amount;
        public Vector2 Rest, From;
        public string Ending;
    }

    private static UiMotion instance;
    private readonly List<Move> moves = new List<Move>(32);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => instance = null;

    private static UiMotion Instance => instance != null ? instance : instance = new GameObject("Interface Motion").AddComponent<UiMotion>();

    public static bool IsMoving => instance != null && instance.moves.Count > 0;

    // ---- What a screen asks for ------------------------------------------------------------------

    /// <summary>Grows into its place and goes a little too far.</summary>
    public static void Pop(RectTransform rect, float delay = 0f, float length = 0.36f) =>
        Add(new Move { Rect = rect, Kind = Kind.Pop, Length = length }, delay);

    /// <summary>Comes from one side while it appears.</summary>
    public static void Arrive(RectTransform rect, float x, float y, float delay = 0f, float length = 0.38f)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        if (!rect.TryGetComponent(out CanvasGroup group)) group = rect.gameObject.AddComponent<CanvasGroup>();
        Add(new Move { Rect = rect, Group = group, Kind = Kind.Arrive, Length = length, Rest = rect.anchoredPosition, From = new Vector2(x, y) }, delay);
    }

    /// <summary>Comes to its place from another one, always in sight.</summary>
    public static void Slide(RectTransform rect, float x, float y, float length = 0.2f) =>
        Add(new Move { Rect = rect, Kind = Kind.Slide, Length = length, Rest = rect.anchoredPosition, From = new Vector2(x, y) }, 0f);

    /// <summary>Says no from side to side.</summary>
    public static void Shake(RectTransform rect, float amount = 22f) =>
        Add(new Move { Rect = rect, Kind = Kind.Shake, Length = 0.36f, Amount = amount, Rest = rect.anchoredPosition }, 0f);

    /// <summary>One heartbeat.</summary>
    public static void Beat(RectTransform rect, float amount = 0.16f, float length = 0.3f) =>
        Add(new Move { Rect = rect, Kind = Kind.Beat, Length = length, Amount = amount }, 0f);

    /// <summary>A figure that climbs from zero.</summary>
    public static void Count(Text label, int amount, string ending = "", float delay = 0f, float length = 0.7f)
    {
        label.text = amount + ending;
        if (amount > 0) Add(new Move { Rect = label.rectTransform, Label = label, Kind = Kind.Count, Length = length, Amount = amount, Ending = ending }, delay);
    }

    private static void Add(Move move, float delay)
    {
        if (BerneoxPreferences.ReducedMotion) return;
        List<Move> all = Instance.moves;
        // The place where it rests is measured again if the point that holds it changes.
        Vector2 held = move.Rect.anchoredPosition;
        move.Rect.TurnFromMiddle();
        move.Rest += move.Rect.anchoredPosition - held;
        // Two movements of the same kind over the same thing would pull it out of its place.
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i].Rect != move.Rect || Family(all[i].Kind) != Family(move.Kind)) continue;
            move.Rest = all[i].Rest;
            if (all[i].Group != null) all[i].Group.alpha = 1f;
            all.RemoveAt(i);
        }
        move.Start = Time.unscaledTime + delay;
        all.Add(move);
        Apply(move, delay > 0f ? 0f : 0.0001f);
        instance.enabled = true;
    }

    private static int Family(Kind kind) => kind == Kind.Pop || kind == Kind.Beat ? 0 : kind == Kind.Count ? 2 : 1;

    private void Update()
    {
        float now = Time.unscaledTime;
        for (int i = moves.Count - 1; i >= 0; i--)
        {
            Move move = moves[i];
            if (move.Rect == null) { moves.RemoveAt(i); continue; }
            float t = (now - move.Start) / move.Length;
            if (t < 0f) continue;
            Apply(move, Mathf.Min(1f, t));
            if (t >= 1f) moves.RemoveAt(i);
        }
        if (moves.Count == 0) enabled = false;
    }

    private static void Apply(Move move, float t)
    {
        switch (move.Kind)
        {
            case Kind.Pop:
                move.Rect.localScale = Vector3.one * Mathf.Max(0.001f, Overshoot(t));
                break;
            case Kind.Beat:
                move.Rect.localScale = Vector3.one * (1f + move.Amount * Mathf.Sin(t * Mathf.PI));
                break;
            case Kind.Arrive:
                float left = (1f - t) * (1f - t) * (1f - t);
                move.Rect.anchoredPosition = move.Rest + move.From * left;
                move.Group.alpha = t >= 1f ? 1f : Mathf.Clamp01(t * 2f);
                break;
            case Kind.Slide:
                move.Rect.anchoredPosition = move.Rest + move.From * ((1f - t) * (1f - t));
                break;
            case Kind.Shake:
                move.Rect.anchoredPosition = move.Rest + Vector2.right * (Mathf.Sin(t * 22f) * move.Amount * (1f - t));
                break;
            default:
                move.Label.text = Mathf.RoundToInt(move.Amount * (1f - (1f - t) * (1f - t))) + move.Ending;
                break;
        }
    }

    /// <summary>From 0 to 1, passing over it on the way.</summary>
    public static float Overshoot(float t)
    {
        const float back = 1.9f;
        float u = t - 1f;
        return 1f + (back + 1f) * u * u * u + back * u * u;
    }
}
