using UnityEngine;

/// <summary>Keeps its content clear of notches, rounded corners and system bars.</summary>
public sealed class BerneoxSafeArea : MonoBehaviour
{
    private Rect applied;
    private Vector2Int screen;

    private void OnEnable() => Apply();
    private void Update() => Apply();

    private void Apply()
    {
        Vector2Int size = new Vector2Int(Screen.width, Screen.height);
        if (size.x <= 0 || size.y <= 0 || Screen.safeArea == applied && size == screen) return;
        applied = Screen.safeArea;
        screen = size;
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(applied.xMin / size.x, applied.yMin / size.y);
        rect.anchorMax = new Vector2(applied.xMax / size.x, applied.yMax / size.y);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
