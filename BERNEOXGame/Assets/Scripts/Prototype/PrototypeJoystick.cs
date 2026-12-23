using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Movement pad of the HUD. It lives in the interface, so menus cover it and a pause
/// always releases it.
/// </summary>
public sealed class PrototypeJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float DeadZone = 0.12f;
    private const float ReturnSeconds = 0.14f;

    private RectTransform area;
    private RectTransform knob;
    private float radius;
    private Image heading, glow;
    private Vector2 returning;
    private float released;
    private bool gliding;
    private int activePointer = int.MinValue;

    public static Vector2 Value { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetValue() => Value = Vector2.zero;

    /// <param name="light">It turns towards where the thumb pushes, and shines as hard as it does.</param>
    public void Configure(RectTransform knobTransform, float travel, Image light, Image halo)
    {
        area = (RectTransform)transform;
        knob = knobTransform;
        radius = travel;
        heading = light;
        glow = halo;
        Show(Vector2.zero);
    }

    /// <summary>Only the way back of the knob, which is quick but not a jump.</summary>
    private void Update()
    {
        if (!gliding) return;
        float t = (Time.unscaledTime - released) / ReturnSeconds;
        gliding = t < 1f;
        Show(gliding ? returning * ((1f - t) * (1f - t)) : Vector2.zero);
    }

    private void Show(Vector2 offset)
    {
        if (knob == null) return;
        knob.anchoredPosition = glow.rectTransform.anchoredPosition = offset;
        float strength = offset.magnitude / radius;
        heading.color = heading.color.WithAlpha(Mathf.InverseLerp(DeadZone, 0.7f, strength));
        glow.color = glow.color.WithAlpha(0.5f * strength);
        if (strength > 0.01f) heading.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-offset.x, offset.y) * Mathf.Rad2Deg);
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
        gliding = false;
        Show(offset);
        Vector2 value = offset / radius;
        Value = value.magnitude < DeadZone ? Vector2.zero : value;
    }

    private void Release()
    {
        activePointer = int.MinValue;
        Value = Vector2.zero;
        if (knob == null) return;
        returning = knob.anchoredPosition;
        released = Time.unscaledTime;
        gliding = isActiveAndEnabled && !BerneoxPreferences.ReducedMotion;
        if (!gliding) Show(Vector2.zero);
    }
}
