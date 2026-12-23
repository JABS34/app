using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A long list that only has the rows that fit on the screen. When one leaves by an edge it is filled again
/// with other content and comes in by the other one, so the length of the list costs nothing.
/// </summary>
public sealed class RecycledList : MonoBehaviour
{
    private sealed class Row
    {
        public RectTransform Rect;
        public Action<int> Fill;
        public int Index = -1;
    }

    private readonly List<Row> rows = new List<Row>();
    private RectTransform area, page;
    private Func<RectTransform, Action<int>> build;
    private int count;
    private float height;
    /// <summary>The window has another size, or had none yet.</summary>
    private bool stale;

    /// <summary>How many rows exist, whatever the length of the list.</summary>
    public int Built => rows.Count;
    public float Position
    {
        get => page.anchoredPosition.y;
        set
        {
            page.anchoredPosition = new Vector2(0f, Mathf.Clamp(value, 0f, Mathf.Max(0f, count * height - area.rect.height)));
            Follow();
        }
    }

    /// <param name="area">The window through which the list is seen.</param>
    /// <param name="build">Makes an empty row and returns what fills it with the content of an index.</param>
    public static RecycledList Create(RectTransform area, int count, float height, Func<RectTransform, Action<int>> build)
    {
        Image surface = area.gameObject.AddComponent<Image>();
        surface.color = Color.clear;
        area.gameObject.AddComponent<RectMask2D>();
        RecycledList list = area.gameObject.AddComponent<RecycledList>();
        list.area = area;
        list.count = count;
        list.height = height;
        list.build = build;
        list.page = BerneoxUi.CreateRect(area, "Page").Row(0f, count * height);
        ScrollRect scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.content = list.page;
        scroll.viewport = area;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.onValueChanged.AddListener(_ => list.Follow());
        list.Follow();
        return list;
    }

    /// <summary>The content is not the same as before.</summary>
    public void Refresh()
    {
        foreach (Row row in rows) row.Index = -1;
        Follow();
    }

    /// <summary>The row of an index, or null when it is not in sight.</summary>
    public RectTransform Find(int index)
    {
        foreach (Row row in rows) if (row.Index == index) return row.Rect;
        return null;
    }

    // The window has no size until the canvas is laid out, and it changes when a phone is unfolded.
    private void OnRectTransformDimensionsChange() => stale = true;

    private void LateUpdate()
    {
        if (stale) Follow();
    }

    private void Follow()
    {
        float window = area.rect.height;
        stale = window <= 0f;
        if (stale) return;
        int needed = Mathf.Min(count, Mathf.CeilToInt(window / height) + 1);
        while (rows.Count < needed)
        {
            RectTransform rect = BerneoxUi.CreateRect(page, "Row");
            rows.Add(new Row { Rect = rect, Fill = build(rect) });
        }
        int first = Mathf.Clamp(Mathf.FloorToInt(page.anchoredPosition.y / height), 0, Mathf.Max(0, count - rows.Count));
        for (int i = 0; i < rows.Count; i++)
        {
            // Each index always belongs to the same row, so moving one step only fills one of them.
            int index = first + i;
            Row row = rows[index % rows.Count];
            if (row.Index == index) continue;
            row.Index = index;
            row.Rect.Row(index * height, height);
            row.Fill(index);
        }
    }
}
