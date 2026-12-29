using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>What a finger does over the board, in pixels of the screen. Only one finger counts at a time.</summary>
public sealed class ChessTouch : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const int Nobody = int.MinValue;

    private int finger = Nobody;

    public event Action<Vector2> Down;
    public event Action<Vector2> Moved;
    public event Action<Vector2> Up;

    public void OnPointerDown(PointerEventData data)
    {
        if (finger != Nobody) return;
        finger = data.pointerId;
        Down?.Invoke(data.position);
    }

    public void OnDrag(PointerEventData data)
    {
        if (data.pointerId == finger) Moved?.Invoke(data.position);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.pointerId != finger) return;
        finger = Nobody;
        Up?.Invoke(data.position);
    }

    private void OnDisable() => finger = Nobody;
}
