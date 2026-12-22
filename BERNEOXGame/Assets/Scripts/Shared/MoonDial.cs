using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lit part of a moon. It waxes from nothing to full, so the time left can be read at a
/// glance and without relying on colour.
/// </summary>
public sealed class MoonDial : MaskableGraphic
{
    private const int Bands = 28;
    private float phase;

    /// <summary>0 is a new moon and 1 is a full one.</summary>
    public float Phase
    {
        get => phase;
        set
        {
            float next = Mathf.Clamp01(value);
            if (Mathf.Abs(next - phase) < 0.002f && next != 0f && next != 1f) return;
            phase = next;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (phase <= 0.001f) return;
        Rect area = rectTransform.rect;
        float radius = Mathf.Min(area.width, area.height) * 0.5f;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = color;
        for (int i = 0; i <= Bands; i++)
        {
            float angle = Mathf.PI * (i / (float)Bands - 0.5f);
            float limb = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;
            vertex.position = area.center + new Vector2(limb * (1f - 2f * phase), y);
            mesh.AddVert(vertex);
            vertex.position = area.center + new Vector2(limb, y);
            mesh.AddVert(vertex);
            if (i == 0) continue;
            int at = i * 2;
            mesh.AddTriangle(at - 2, at, at + 1);
            mesh.AddTriangle(at - 2, at + 1, at - 1);
        }
    }
}
