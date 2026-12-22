using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Responsive camera-relative movement and stamina for the mobile survival prototype.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed class PrototypePlayerController : MonoBehaviour
{
    [SerializeField, Min(0.5f)] private float moveSpeed = 4.5f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.55f;
    [SerializeField, Min(1f)] private float turnSpeed = 14f;
    [SerializeField, Min(1f)] private float acceleration = 18f;
    [SerializeField, Min(1f)] private float braking = 24f;
    [SerializeField, Min(10f)] private float maximumStamina = 100f;
    [SerializeField, Min(0f)] private float sprintDrainPerSecond = 24f;
    [SerializeField, Min(0f)] private float staminaRecoveryPerSecond = 18f;
    [SerializeField, Min(0f)] private float staminaRecoveryDelay = 0.75f;

    public const float DodgeCost = 25f;
    public const float DodgeCooldown = 0.75f;
    private const float DodgeSeconds = 0.55f;
    private const float DodgeSpeed = 8.6f;
    // The roll protects while the body is low, not while it stands up again.
    private const float DodgeProtection = 0.4f;
    /// <summary>Share of the speed kept during a blow.</summary>
    private const float StrikingPace = 0.35f;

    private CharacterController controller;
    private PrototypeMeleeAttack combat;
    private PrototypePlayerHealth health;
    private float dodgeStarted = -100f;
    private float grabbedUntil;
    private Vector3 dodgeWay;
    private float verticalSpeed;
    private float currentPlanarSpeed;
    private float stamina;
    private float lastSprintTime = -100f;
    private bool sprintHeld;
    private float lastReportedStamina = -1f;
    private Transform view;

    public event Action<float, float> StaminaChanged;
    public float CurrentStamina => stamina;
    public float MaximumStamina => maximumStamina;
    public float MovementBlend { get; private set; }
    public float SprintBlend { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsDodging => Time.time - dodgeStarted < DodgeSeconds;
    public bool CanDodge => stamina >= DodgeCost && Time.time - dodgeStarted >= DodgeCooldown && controller.enabled && !combat.IsStriking;

    /// <summary>True while somebody on the ground holds an ankle.</summary>
    public bool IsGrabbed => Time.time < grabbedUntil;

    public event Action Dodged;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        combat = GetComponent<PrototypeMeleeAttack>();
        health = GetComponent<PrototypePlayerHealth>();
        stamina = maximumStamina;
    }

    public void SetSprintHeld(bool held) => sprintHeld = held;

    /// <summary>Hands around an ankle. False while a roll keeps the feet away from them.</summary>
    public bool TryGrab(float seconds)
    {
        if (IsDodging) return false;
        grabbedUntil = Time.time + seconds;
        return true;
    }

    /// <summary>Rolls where the joystick points, or straight ahead when it is at rest.</summary>
    public bool TryDodge()
    {
        if (Time.timeScale <= 0f || !enabled || !CanDodge) return false;
        Vector3 way = CameraRelativeMove(ReadMovementInput());
        dodgeWay = way.sqrMagnitude > 0.04f ? way.normalized : transform.forward;
        dodgeStarted = Time.time;
        grabbedUntil = 0f;
        lastSprintTime = Time.time;
        stamina -= DodgeCost;
        transform.rotation = Quaternion.LookRotation(dodgeWay, Vector3.up);
        health.Protect(DodgeProtection);
        Dodged?.Invoke();
        return true;
    }

    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        verticalSpeed = 0f;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !controller.enabled) return;
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) TryDodge();
        Vector2 input = ReadMovementInput();
        Vector3 move = CameraRelativeMove(input);
        if (IsDodging)
        {
            Roll();
            return;
        }
        bool hasMoveInput = move.sqrMagnitude > 0.001f;
        bool keyboardSprint = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        IsSprinting = (sprintHeld || keyboardSprint) && hasMoveInput && stamina > 0.1f && controller.isGrounded && !IsGrabbed;

        if (IsSprinting)
        {
            stamina = Mathf.Max(0f, stamina - sprintDrainPerSecond * Time.deltaTime);
            lastSprintTime = Time.time;
        }
        else if (Time.time - lastSprintTime >= staminaRecoveryDelay)
            stamina = Mathf.Min(maximumStamina, stamina + staminaRecoveryPerSecond * Time.deltaTime);

        bool striking = combat != null && combat.IsStriking;
        float targetSpeed = hasMoveInput ? moveSpeed * (IsSprinting ? sprintMultiplier : 1f) * input.magnitude : 0f;
        currentPlanarSpeed = Mathf.MoveTowards(currentPlanarSpeed, targetSpeed,
            (hasMoveInput ? acceleration : braking) * Time.deltaTime);
        if (hasMoveInput && !striking)
        {
            Quaternion facing = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        else verticalSpeed += Physics.gravity.y * Time.deltaTime;
        float stride = currentPlanarSpeed * (striking ? StrikingPace : 1f) * (IsGrabbed ? Grab.Pace : 1f);
        Vector3 velocity = (hasMoveInput ? move * stride : Vector3.zero) + Vector3.up * verticalSpeed;
        controller.Move(velocity * Time.deltaTime);

        MovementBlend = Mathf.Clamp01(currentPlanarSpeed / (moveSpeed * sprintMultiplier));
        SprintBlend = IsSprinting ? 1f : Mathf.MoveTowards(SprintBlend, 0f, Time.deltaTime * 3f);
        ReportStamina();
    }

    private void Roll()
    {
        IsSprinting = false;
        float passed = (Time.time - dodgeStarted) / DodgeSeconds;
        verticalSpeed = controller.isGrounded ? -2f : verticalSpeed + Physics.gravity.y * Time.deltaTime;
        controller.Move((dodgeWay * DodgeSpeed * (1f - passed * passed * passed) + Vector3.up * verticalSpeed) * Time.deltaTime);
        currentPlanarSpeed = moveSpeed;
        ReportStamina();
    }

    private void ReportStamina()
    {
        if (Mathf.Abs(stamina - lastReportedStamina) < 0.5f) return;
        lastReportedStamina = stamina;
        StaminaChanged?.Invoke(stamina, maximumStamina);
    }

    private static Vector2 ReadMovementInput()
    {
        Vector2 input = PrototypeJoystick.Value;
        if (input.sqrMagnitude < 0.01f && Keyboard.current != null)
        {
            input.x = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
            input.y = (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed ? 1f : 0f);
        }
        return Vector2.ClampMagnitude(input, 1f);
    }

    private Vector3 CameraRelativeMove(Vector2 input)
    {
        if (view == null && Camera.main != null) view = Camera.main.transform;
        Vector3 forward = view != null ? view.forward : Vector3.forward;
        Vector3 right = view != null ? view.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        return Vector3.ClampMagnitude(right * input.x + forward * input.y, 1f);
    }

    private void OnDisable()
    {
        sprintHeld = false;
        IsSprinting = false;
    }
}
