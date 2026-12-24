using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tells how far one finger pulls something, in units of the page. What is pulled is not a touch.</summary>
public sealed class DoorPull : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    // A finger that only trembles is still a touch.
    private const float Tremble = 26f;

    private RectTransform around;
    private Vector2 start;
    private int finger = int.MinValue;
    private bool pulling;

    public event Action<Vector2> Pulled;
    public event Action<Vector2> Released;

    private void Awake() => around = (RectTransform)transform.parent;

    public void OnPointerDown(PointerEventData data)
    {
        if (finger != int.MinValue) return;
        finger = data.pointerId;
        start = Place(data);
        pulling = false;
    }

    public void OnDrag(PointerEventData data)
    {
        if (data.pointerId != finger) return;
        Vector2 way = Place(data) - start;
        if (!pulling && way.sqrMagnitude < Tremble * Tremble) return;
        pulling = true;
        data.eligibleForClick = false;
        Pulled?.Invoke(way);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.pointerId != finger) return;
        finger = int.MinValue;
        if (pulling) Released?.Invoke(Place(data) - start);
    }

    private void OnDisable() => finger = int.MinValue;

    /// <summary>Measured on the page, which stays still while the door moves under the finger.</summary>
    private Vector2 Place(PointerEventData data) =>
        RectTransformUtility.ScreenPointToLocalPointInRectangle(around, data.position, data.pressEventCamera, out Vector2 at) ? at : start;
}
