using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>A button that sinks under the finger and springs back, and wakes the drawing it carries.</summary>
public sealed class PressMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private const float Sunk = 0.95f, Stiffness = 520f, Damping = 24f;

    private float scale = 1f, speed;
    private bool down;

    // It only runs while something moves.
    private void Awake() => enabled = false;

    public void OnPointerDown(PointerEventData data)
    {
        down = true;
        foreach (LiveIcon icon in GetComponentsInChildren<LiveIcon>()) icon.Play();
        enabled = !BerneoxPreferences.ReducedMotion;
    }

    public void OnPointerUp(PointerEventData data) => down = false;

    private void OnDisable()
    {
        down = false;
        speed = 0f;
        scale = 1f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        // Short steps: a slow frame must not make the spring explode.
        float left = Mathf.Min(0.05f, Time.unscaledDeltaTime), goal = down ? Sunk : 1f;
        for (; left > 0f; left -= 0.008f)
        {
            float step = Mathf.Min(0.008f, left);
            speed += ((goal - scale) * Stiffness - speed * Damping) * step;
            scale += speed * step;
        }
        transform.localScale = Vector3.one * scale;
        if (!down && Mathf.Abs(scale - 1f) < 0.002f && Mathf.Abs(speed) < 0.02f) enabled = false;
    }
}
