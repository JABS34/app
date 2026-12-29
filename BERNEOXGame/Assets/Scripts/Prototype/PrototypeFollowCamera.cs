using Berneox.Survival;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// The camera of the run: from behind the survivor, with smoothing and clear of obstacles, or through its eyes.
/// The same finger turns both.
/// </summary>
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

    // Whoever stands almost against the face makes the head go back a little, so nobody is ever seen from inside.
    private const float CrowdGap = 0.7f, CrowdStep = 0.24f;
    private const float EyeSmooth = 30f, DodgePitch = 9f, LandPitch = 3.5f, EyeShake = 0.6f;

    private Camera lens;
    private PrototypePlayerController movement;
    private PrototypePlayerHealth health;
    private SurvivorModelView body;
    private float yaw;
    private float targetYaw;
    // Degrees under the horizon of the look, the same in both views, so that changing between them never makes it jump.
    private float gaze;
    private float targetGaze;
    private Vector3 followVelocity;
    private Vector3 behind;
    private int activeFinger = -1;
    private Vector2 previousMousePosition;
    private bool mouseDragging;
    private float share, farField, farNear, runField, stepsShare, crowd;
    private float upAt = -1f;

    /// <summary>The camera of the run, or null outside it.</summary>
    public static PrototypeFollowCamera Current { get; private set; }
    /// <summary>The forest is being seen through the eyes of the survivor, or is about to be: the look decides where the body faces.</summary>
    public static bool IsFirstPerson => Current != null && Current.IsInside;
    /// <summary>The hands are on the screen, and the body is not.</summary>
    public static bool ShowsHands => Current != null && Current.share >= FirstPerson.HandsFrom;

    public bool IsInside { get; private set; }
    /// <summary>The way between both views, from 0 behind the survivor to 1 in its eyes.</summary>
    public float Share => share;
    /// <summary>Degrees that the eyes look down. Up is negative.</summary>
    public float Gaze => gaze;
    /// <summary>Where the middle of the screen points, without the shaking.</summary>
    public Vector3 Look => Quaternion.Euler(gaze, yaw, 0f) * Vector3.forward;
    /// <summary>Strides walked, for whatever moves with them.</summary>
    public float Strides { get; private set; }
    /// <summary>How much the steps are noticed now, from 0 standing to 1 at a run.</summary>
    public float StepsShare => stepsShare;

    /// <summary>A short knock, in metres. It does nothing for whoever asked for less motion.</summary>
    public static void Shake(float strength)
    {
        if (!BerneoxPreferences.ReducedMotion) shake = Mathf.Max(shake, strength);
    }

    /// <summary>From one view to the other. It is remembered for the next run.</summary>
    public static void Swap()
    {
        BerneoxPreferences.FirstPerson = !BerneoxPreferences.FirstPerson;
        BerneoxPreferences.KnowsViews = true;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target == null) return;
        targetYaw = target.eulerAngles.y;
        yaw = targetYaw;
        movement = target.GetComponent<PrototypePlayerController>();
        health = target.GetComponent<PrototypePlayerHealth>();
        body = target.GetComponent<SurvivorModelView>();
    }

    private void Awake()
    {
        Current = this;
        shake = 0f;
        lens = GetComponent<Camera>();
        if (GetComponent<FirstPersonHands>() == null) gameObject.AddComponent<FirstPersonHands>();
        farField = lens.fieldOfView;
        farNear = lens.nearClipPlane;
        if (target == null)
        {
            PrototypePlayerController player = FindAnyObjectByType<PrototypePlayerController>();
            if (player != null) SetTarget(player.transform);
        }
        else SetTarget(target);
        targetGaze = gaze = Mathf.Clamp(pitch, minimumPitch, maximumPitch) - FirstPerson.LookFromBehind;
        if (target == null) return;
        // Whoever left the last run in first person begins this one in it, without the way between both views.
        IsInside = BerneoxPreferences.FirstPerson;
        share = IsInside ? 1f : 0f;
        StandBehind();
        Show();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void LateUpdate()
    {
        if (target == null || Time.timeScale <= 0f) return;
        // Behind the curtain nobody sees it move, so it is already in its place when the land appears.
        if (SceneCurtain.IsBusy)
        {
            indoors = ForestRooms.Inside != null ? PitchIndoors : 0f;
            StandBehind();
        }
        bool wasInside = IsInside;
        IsInside = BerneoxPreferences.FirstPerson && IsStanding();
        if (!wasInside && share <= 0f || share >= 1f && !IsInside) StandBehind();
        share = FirstPerson.Glide(share, IsInside, Time.deltaTime, BerneoxPreferences.ReducedMotion);
        targetGaze = FirstPerson.ClampLook(targetGaze, IsInside, minimumPitch, maximumPitch);
        ReadLookInput();
        float ease = 1f - Mathf.Exp(-(IsInside ? EyeSmooth : lookSmooth) * Time.deltaTime);
        yaw = Mathf.LerpAngle(yaw, targetYaw, ease);
        gaze = Mathf.Lerp(gaze, targetGaze, ease);
        // The body always faces where the eyes look: it walks sideways and backwards, and strikes ahead.
        if (IsInside) target.rotation = Quaternion.Euler(0f, yaw, 0f);
        CountSteps();
        if (share < 1f) Follow();
        Show();
        if (shake <= 0.001f) return;
        // Only the look is moved: the position keeps following the survivor.
        float time = Time.time * 31f, knock = shake * 16f * Mathf.Lerp(1f, EyeShake, share);
        transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(time, 0.2f) - 0.5f) * knock, (Mathf.PerlinNoise(0.7f, time) - 0.5f) * knock, 0f);
        shake = Mathf.MoveTowards(shake, 0f, shake * Time.deltaTime / ShakeSeconds * 3f);
    }

    /// <summary>A fall and getting up again are seen from outside.</summary>
    private bool IsStanding()
    {
        if (health == null) return true;
        if (!health.IsAlive) upAt = Time.time + PrototypePlayerHealth.GettingUpSeconds;
        return Time.time >= upAt;
    }

    // ---- From behind ----------------------------------------------------------------------------

    // Inside a house it looks over the walls, and goes up and down little by little.
    private const float PitchIndoors = 40f, HighestIndoors = 62f, RisePerSecond = 90f;
    private float indoors;
    private Quaternion Orbit => Quaternion.Euler(Mathf.Clamp(gaze + FirstPerson.LookFromBehind + indoors * 0.4f, Mathf.Max(minimumPitch, indoors), indoors > 0f ? HighestIndoors : maximumPitch), yaw, 0f);
    private Vector3 Focus => target.position + Vector3.up * focusHeight;

    private Vector3 PlaceBehind()
    {
        Vector3 focus = Focus, direction = Orbit * Vector3.back;
        return focus + direction * FindClearDistance(focus, direction);
    }

    private void StandBehind()
    {
        behind = PlaceBehind();
        followVelocity = Vector3.zero;
    }

    private void Follow()
    {
        indoors = Mathf.MoveTowards(indoors, ForestRooms.Inside != null ? PitchIndoors : 0f, RisePerSecond * Time.deltaTime);
        behind = Vector3.SmoothDamp(behind, PlaceBehind(), ref followVelocity, 1f / Mathf.Max(0.1f, followSmooth));
    }

    // ---- From inside ----------------------------------------------------------------------------

    private void CountSteps()
    {
        float speed = movement != null && movement.enabled && !movement.IsBusy && !movement.IsCharging && !movement.IsAirborne ? movement.Speed : 0f;
        Strides += speed * Time.deltaTime / FirstPerson.Stride;
        if (Strides > 1000f) Strides -= 1000f;
        stepsShare = Mathf.MoveTowards(stepsShare, BerneoxPreferences.ReducedMotion ? 0f : Mathf.Clamp01(speed / 6.5f), Time.deltaTime * 5f);
        bool wide = movement != null && movement.IsSprinting && !BerneoxPreferences.ReducedMotion;
        runField = Mathf.MoveTowards(runField, wide ? FirstPerson.RunField : 0f, Time.deltaTime * 22f);
    }

    /// <summary>Puts the camera where it goes between both views, and leaves on the screen the body or the hands.</summary>
    private void Show()
    {
        float eased = FirstPerson.Ease(share);
        Vector3 aim = Focus - behind;
        Vector3 place = behind;
        Quaternion turn = aim.sqrMagnitude > 0.001f ? Quaternion.LookRotation(aim, Vector3.up) : Orbit;
        if (share > 0f)
        {
            bool calm = BerneoxPreferences.ReducedMotion;
            float dip = calm || movement == null ? 0f : FirstPerson.Dip(movement.RollShare);
            float landing = calm || movement == null ? 0f : movement.LandDip;
            Quaternion ahead = Quaternion.Euler(0f, yaw, 0f);
            Vector3 way = movement != null ? Quaternion.Inverse(ahead) * movement.RollWay : Vector3.zero;
            crowd = Mathf.MoveTowards(crowd, Crowd(), Time.deltaTime * 4f);
            Vector3 eyes = target.position + Vector3.up * (FirstPerson.EyeHeight - dip * FirstPerson.RollDepth - landing * Leaps.LandDip + FirstPerson.StepUp(Strides) * FirstPerson.StepHeight * stepsShare)
                + ahead * new Vector3(FirstPerson.StepAside(Strides) * FirstPerson.StepSide * stepsShare, 0f, FirstPerson.EyeAhead - crowd * CrowdStep);
            Quaternion look = Quaternion.Euler(gaze + way.z * dip * DodgePitch * (movement != null && movement.IsSliding ? -0.4f : 1f) + landing * LandPitch, yaw, -way.x * dip * FirstPerson.RollLean);
            place = Vector3.Lerp(behind, eyes, eased);
            turn = Quaternion.Slerp(turn, look, eased);
        }
        transform.SetPositionAndRotation(place, turn);
        lens.fieldOfView = Mathf.Lerp(farField, FirstPerson.Field + runField, eased);
        lens.nearClipPlane = Mathf.Lerp(farNear, FirstPerson.NearPlane, eased);
        if (body != null) body.SetSeen(share < FirstPerson.HandsFrom);
    }

    /// <summary>How close somebody is to the face, from 0 to 1.</summary>
    private float Crowd()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null) return 0f;
        float nearest = CrowdGap;
        Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        for (int i = 0; i < session.Horde.ActiveZombies.Count; i++)
        {
            PrototypeZombieEnemy zombie = session.Horde.ActiveZombies[i];
            Vector3 offset = zombie.transform.position - target.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > 9f || zombie.IsHidden || Vector3.Dot(offset, ahead) < 0f) continue;
            nearest = Mathf.Min(nearest, offset.magnitude - zombie.BodyRadius - 0.38f);
        }
        return 1f - Mathf.Clamp01(nearest / CrowdGap);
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
        targetGaze = FirstPerson.ClampLook(targetGaze - delta.y * sensitivity, IsInside, minimumPitch, maximumPitch);
    }
}
