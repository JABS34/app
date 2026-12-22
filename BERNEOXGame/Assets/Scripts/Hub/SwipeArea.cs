using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tells how far a finger drags sideways over it, as a share of the width of the screen.</summary>
public sealed class SwipeArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private float start;
    private int finger = int.MinValue;

    public event Action<float> Dragged;
    public event Action<float> Released;

    public void OnPointerDown(PointerEventData data)
    {
        if (finger != int.MinValue) return;
        finger = data.pointerId;
        start = data.position.x;
    }

    public void OnDrag(PointerEventData data)
    {
        if (data.pointerId == finger) Dragged?.Invoke(Share(data));
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.pointerId != finger) return;
        finger = int.MinValue;
        Released?.Invoke(Share(data));
    }

    private void OnDisable()
    {
        if (finger == int.MinValue) return;
        finger = int.MinValue;
        Released?.Invoke(0f);
    }

    private float Share(PointerEventData data) => (data.position.x - start) / Mathf.Max(1, Screen.width);
}
