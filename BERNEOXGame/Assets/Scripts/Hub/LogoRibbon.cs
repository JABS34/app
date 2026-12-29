using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A band along a curve. With a picture it paints that picture as it advances, like a brush that uncovers
/// it; without one it is a trail of light that thins out behind its head.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class LogoRibbon : MaskableGraphic
{
    private const int Steps = 12;

    private readonly List<Vector2> points = new List<Vector2>();
    private readonly List<float> reach = new List<float>();
    private Texture picture;
    private float half;
    private float from, to;

    public override Texture mainTexture => picture != null ? picture : BerneoxUi.Soft.texture;

    /// <param name="corners">Points that the curve follows, in units of the rectangle from its middle.</param>
    public static LogoRibbon Create(Transform parent, string name, Texture picture, float half, Color color, params Vector2[] corners)
    {
        LogoRibbon ribbon = BerneoxUi.CreateRect(parent, name).Fill().gameObject.AddComponent<LogoRibbon>();
        ribbon.raycastTarget = false;
        ribbon.color = color;
        ribbon.picture = picture;
        ribbon.half = half;
        ribbon.Trace(corners);
        return ribbon;
    }

    /// <summary>The part of the curve that is seen, as shares of its length.</summary>
    public void Show(float start, float end)
    {
        start = Mathf.Clamp01(start);
        end = Mathf.Clamp01(end);
        if (start == from && end == to) return;
        from = start;
        to = end;
        SetVerticesDirty();
    }

    /// <summary>A soft curve through every corner (Catmull-Rom).</summary>
    private void Trace(Vector2[] corners)
    {
        points.Clear();
        reach.Clear();
        for (int i = 0; i < corners.Length - 1; i++)
        {
            Vector2 a = corners[Mathf.Max(0, i - 1)], b = corners[i], c = corners[i + 1], d = corners[Mathf.Min(corners.Length - 1, i + 2)];
            for (int k = i == 0 ? 0 : 1; k <= Steps; k++)
            {
                float t = k / (float)Steps, t2 = t * t, t3 = t2 * t;
                points.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
            }
        }
        for (int i = 0; i < points.Count; i++) reach.Add(i == 0 ? 0f : reach[i - 1] + Vector2.Distance(points[i - 1], points[i]));
    }

    /// <summary>The share of its length at which the curve goes through one of its corners.</summary>
    public float ShareOf(int corner) => reach[Mathf.Min(reach.Count - 1, corner * Steps)] / reach[reach.Count - 1];

    private Vector2 Sample(float length, out Vector2 way)
    {
        int next = 1;
        while (next < points.Count - 1 && reach[next] < length) next++;
        Vector2 a = points[next - 1], b = points[next];
        way = (b - a).normalized;
        return Vector2.Lerp(a, b, Mathf.InverseLerp(reach[next - 1], reach[next], length));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (to - from < 0.0005f || points.Count < 2) return;
        const int parts = 40;
        float whole = reach[reach.Count - 1];
        Rect area = rectTransform.rect;
        UIVertex corner = UIVertex.simpleVert;
        for (int i = 0; i <= parts; i++)
        {
            float t = i / (float)parts, along = Mathf.Lerp(from, to, t) * whole;
            Vector2 at = Sample(along, out Vector2 way), side = new Vector2(-way.y, way.x);
            float wide = half, light = 1f;
            // The brush has a round tip; the trail grows from nothing towards its head.
            if (picture != null) wide *= Mathf.Sqrt(Mathf.Clamp01((to * whole - along) / half + 0.02f));
            else { wide *= t; light = t * t; }
            Color tint = color;
            tint.a *= light;
            corner.color = tint;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 place = at + side * (wide * s);
                corner.position = place;
                corner.uv0 = picture != null ? new Vector2((place.x - area.xMin) / area.width, (place.y - area.yMin) / area.height) : new Vector2(0.5f + 0.5f * s, 0.5f + 0.5f * Mathf.Max(0f, t * 12f - 11f));
                mesh.AddVert(corner);
            }
            if (i == 0) continue;
            int first = mesh.currentVertCount - 4;
            mesh.AddTriangle(first, first + 1, first + 3);
            mesh.AddTriangle(first, first + 3, first + 2);
        }
    }
}
