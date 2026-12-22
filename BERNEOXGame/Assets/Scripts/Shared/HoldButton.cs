using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reports press and release, for controls that act while the finger stays down.</summary>
public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private const float PressedScale = 0.93f;
    private bool pressed;

    public event Action<bool> Changed;

    public void OnPointerDown(PointerEventData data) => Set(true);
    public void OnPointerUp(PointerEventData data) => Set(false);
    private void OnDisable() => Set(false);

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) Set(false);
    }

    private void Set(bool value)
    {
        if (pressed == value) return;
        pressed = value;
        transform.localScale = Vector3.one * (value ? PressedScale : 1f);
        Changed?.Invoke(value);
    }
}
