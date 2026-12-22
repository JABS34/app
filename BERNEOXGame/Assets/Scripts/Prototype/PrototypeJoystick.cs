using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Movement pad of the HUD. It lives in the interface, so menus cover it and a pause
/// always releases it.
/// </summary>
public sealed class PrototypeJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float DeadZone = 0.12f;

    private RectTransform area;
    private RectTransform knob;
    private float radius;
    private int activePointer = int.MinValue;

    public static Vector2 Value { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetValue() => Value = Vector2.zero;

    public void Configure(RectTransform knobTransform, float travel)
    {
        area = (RectTransform)transform;
        knob = knobTransform;
        radius = travel;
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (activePointer != int.MinValue) return;
        activePointer = data.pointerId;
        Move(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (data.pointerId == activePointer) Move(data);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.pointerId == activePointer) Release();
    }

    private void OnDisable() => Release();

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) Release();
    }

    private void Move(PointerEventData data)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out Vector2 local)) return;
        Vector2 offset = Vector2.ClampMagnitude(local - area.rect.center, radius);
        knob.anchoredPosition = offset;
        Vector2 value = offset / radius;
        Value = value.magnitude < DeadZone ? Vector2.zero : value;
    }

    private void Release()
    {
        activePointer = int.MinValue;
        Value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }
}
