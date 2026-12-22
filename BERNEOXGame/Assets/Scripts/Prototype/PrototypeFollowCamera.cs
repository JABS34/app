using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>Third-person orbit camera with touch look, smoothing, and obstacle clearance.</summary>
public sealed class PrototypeFollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0.25f)] private float distance = 5.8f;
    [SerializeField, Min(0.5f)] private float focusHeight = 1.45f;
    [SerializeField, Range(8f, 35f)] private float pitch = 19f;
    // Degrees turned when a finger crosses the full height of the screen, whatever its resolution.
    private const float TouchDegrees = 170f;
    private static readonly RaycastHit[] Hits = new RaycastHit[16];
    [SerializeField, Range(0.03f, 0.35f)] private float mouseSensitivity = 0.12f;
    [SerializeField, Range(0f, 89f)] private float minimumPitch = 8f;
    [SerializeField, Range(0f, 89f)] private float maximumPitch = 48f;
    [SerializeField, Min(0.1f)] private float followSmooth = 12f;
    [SerializeField, Min(0.1f)] private float lookSmooth = 15f;
    [SerializeField, Min(0.05f)] private float collisionRadius = 0.25f;
    [SerializeField, Min(0f)] private float collisionPadding = 0.18f;

    // At night it comes closer: less forest in sight and more of what comes out of it.
    private const float NightDistance = 0.9f;
    private const float ShakeSeconds = 0.32f;
    private static float shake;

    private float yaw;
    private float targetYaw;
    private float targetPitch;
    private Vector3 followVelocity;
    private int activeFinger = -1;
    private Vector2 previousMousePosition;
    private bool mouseDragging;

    /// <summary>A short knock, in metres. It does nothing for whoever asked for less motion.</summary>
    public static void Shake(float strength)
    {
        if (!BerneoxPreferences.ReducedMotion) shake = Mathf.Max(shake, strength);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
        {
            targetYaw = target.eulerAngles.y;
            yaw = targetYaw;
        }
    }

    private void Awake()
    {
        shake = 0f;
        if (target == null)
        {
            PrototypePlayerController player = FindAnyObjectByType<PrototypePlayerController>();
            if (player != null) SetTarget(player.transform);
        }
        else SetTarget(target);
        targetPitch = Mathf.Clamp(pitch, minimumPitch, maximumPitch);
        if (target == null) return;
        Vector3 focus = target.position + Vector3.up * focusHeight;
        transform.position = focus + Quaternion.Euler(targetPitch, yaw, 0f) * Vector3.back * distance;
        transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
    }

    private void LateUpdate()
    {
        if (target == null || Time.timeScale <= 0f) return;
        ReadLookInput();
        yaw = Mathf.LerpAngle(yaw, targetYaw, 1f - Mathf.Exp(-lookSmooth * Time.deltaTime));
        pitch = Mathf.Lerp(pitch, targetPitch, 1f - Mathf.Exp(-lookSmooth * Time.deltaTime));

        Vector3 focus = target.position + Vector3.up * focusHeight;
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 direction = orbit * Vector3.back;
        float safeDistance = FindClearDistance(focus, direction);
        Vector3 desired = focus + direction * safeDistance;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref followVelocity,
            1f / Mathf.Max(0.1f, followSmooth));
        Vector3 aim = focus - transform.position;
        if (aim.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
        if (shake <= 0.001f) return;
        // Only the look is moved: the position keeps following the survivor.
        float time = Time.time * 31f;
        transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(time, 0.2f) - 0.5f) * shake * 16f, (Mathf.PerlinNoise(0.7f, time) - 0.5f) * shake * 16f, 0f);
        shake = Mathf.MoveTowards(shake, 0f, shake * Time.deltaTime / ShakeSeconds * 3f);
    }

    private float FindClearDistance(Vector3 origin, Vector3 direction)
    {
        float result = distance * Mathf.Lerp(1f, NightDistance, ForestSky.Night);
        int count = Physics.SphereCastNonAlloc(origin, collisionRadius, direction, Hits, result,
            Physics.DefaultRaycastLayers & ~(1 << ForestGround.WaterLayer), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (BlocksView(Hits[i].collider))
                result = Mathf.Min(result, Mathf.Max(0.65f, Hits[i].distance - collisionPadding));
        return result;
    }

    /// <summary>Characters and thin trunks would only make it jump; shelter pieces turn invisible instead.</summary>
    private static bool BlocksView(Collider item) =>
        !(item is CharacterController) && item.GetComponentInParent<SurvivalInteractable>() == null;

    private static bool IsDown(Touchscreen touchscreen, int finger)
    {
        foreach (var touch in touchscreen.touches)
            if (touch.touchId.ReadValue() == finger && touch.press.isPressed) return true;
        return false;
    }

    private static bool IsOverUi(int finger) =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(finger);

    private void ReadLookInput()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            // Checked here because a finger may be lifted while a pause stops this method.
            if (activeFinger >= 0 && !IsDown(touchscreen, activeFinger)) activeFinger = -1;
            foreach (var touch in touchscreen.touches)
            {
                int id = touch.touchId.ReadValue();
                Vector2 screenPosition = touch.position.ReadValue();
                bool onLookSide = screenPosition.x > Screen.width * 0.42f;
                if (touch.press.wasPressedThisFrame && activeFinger < 0 && onLookSide && !IsOverUi(id))
                    activeFinger = id;
                if (id != activeFinger) continue;
                if (touch.press.isPressed) ApplyLookDelta(touch.delta.ReadValue(),
                    TouchDegrees / Screen.height * BerneoxPreferences.CameraSensitivity);
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        if (mouse.rightButton.wasPressedThisFrame)
        {
            mouseDragging = true;
            previousMousePosition = mouse.position.ReadValue();
        }
        if (mouse.rightButton.wasReleasedThisFrame) mouseDragging = false;
        if (mouseDragging && mouse.rightButton.isPressed)
        {
            Vector2 current = mouse.position.ReadValue();
            ApplyLookDelta(current - previousMousePosition, mouseSensitivity);
            previousMousePosition = current;
        }
    }

    private void ApplyLookDelta(Vector2 delta, float sensitivity)
    {
        targetYaw += delta.x * sensitivity;
        targetPitch = Mathf.Clamp(targetPitch - delta.y * sensitivity, minimumPitch, maximumPitch);
    }
}
