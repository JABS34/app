using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Responsive camera-relative movement and stamina for the mobile survival prototype.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed partial class PrototypePlayerController : MonoBehaviour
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
    // A moment after letting the run go it still counts, because one thumb does both things.
    private const float RunMemory = 0.45f;

    private float dodgeStarted = -100f;
    private float chargeStarted = -100f;
    private float chargeSpeed;
    private float lastRun = -100f;
    private bool rollSpent = true;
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
    public bool IsDodging => Time.time - dodgeStarted < RollSeconds;
    private float RollSeconds => sliding ? Leaps.SlideSeconds : DodgeSeconds;
    public bool CanDodge => stamina >= DodgeStamina && Time.time - dodgeStarted >= DodgeCooldown && controller.enabled && !combat.IsStriking && !airborne && !IsBusy;
    /// <summary>Strength that a roll takes now.</summary>
    public float DodgeStamina => DodgeCost * Effort;
    /// <summary>True during the leap of a blow that began running.</summary>
    public bool IsCharging => Time.time - chargeStarted < SpecialBlow.ChargeSeconds;
    /// <summary>There is speed and strength for a leap.</summary>
    public bool CanCharge => Time.time - lastRun < RunMemory && stamina >= SpecialBlow.ChargeCost * Effort && controller.enabled && !IsBusy && !airborne && !IsGrabbed;
    /// <summary>It has just come out of a roll, and has not struck since.</summary>
    public bool HasJustRolled => !rollSpent && !IsDodging && Time.time - dodgeStarted < RollSeconds + SpecialBlow.SpinWindow;

    private static float Effort => SurvivalSession.Current != null ? SurvivalSession.Current.Boons.EffortShare : 1f;
    private static float PaceShare => SurvivalSession.Current == null ? 1f
        : SurvivalSession.Current.Boons.PaceShare * (SurvivalSession.Current.Skills.Fury.IsActive ? FuryMeter.Pace : 1f);

    /// <summary>Metres per second over the ground, as the steps are asked for.</summary>
    public float Speed => currentPlanarSpeed * (combat != null && combat.IsStriking && !airborne ? StrikingPace : 1f) * Freedom;
    /// <summary>How much of a roll has passed, from 0 to 1, and where it goes.</summary>
    public float RollShare => Mathf.Clamp01((Time.time - dodgeStarted) / RollSeconds);
    public Vector3 RollWay => dodgeWay;

    /// <summary>True while somebody on the ground holds an ankle.</summary>
    public bool IsGrabbed => Time.time < grabbedUntil;
    /// <summary>The boots are in something that sticks.</summary>
    public bool IsMired => Time.time < miredUntil;
    private float miredUntil, mirePace = 1f;
    private float Freedom => IsGrabbed ? Grab.Pace : IsMired ? mirePace : 1f;

    /// <param name="pace">Share of the speed that is left.</param>
    public void Mire(float pace, float seconds)
    {
        mirePace = pace;
        miredUntil = Time.time + seconds;
    }


    public event Action Dodged;
    /// <summary>The roll began when a blow was about to land.</summary>
    public event Action PerfectlyDodged;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        combat = GetComponent<PrototypeMeleeAttack>();
        health = GetComponent<PrototypePlayerHealth>();
        stamina = maximumStamina;
    }

    /// <summary>How much of it is heard: running and fighting more than walking, and standing still hardly anything.</summary>
    public float Noise => IsSprinting || airborne || combat != null && combat.IsStriking ? Calm.Loud : currentPlanarSpeed < 0.5f ? Calm.Quiet : 1f;

    public void SetSprintHeld(bool held) => sprintHeld = held;

    /// <summary>Hands around an ankle. False while a roll keeps the feet away from them.</summary>
    public bool TryGrab(float seconds)
    {
        if (IsDodging || IsOverLow) return false;
        grabbedUntil = Time.time + seconds;
        return true;
    }

    /// <summary>Rolls where the joystick points, or straight ahead when it is at rest.</summary>
    public bool TryDodge()
    {
        if (Time.timeScale <= 0f || !enabled || !CanDodge) return false;
        bool perfect = SurvivalSession.Current != null && SurvivalSession.Current.Horde.IsBlowNear(SpecialBlow.PerfectSeconds);
        Vector3 way = CameraRelativeMove(ReadMovementInput());
        dodgeWay = way.sqrMagnitude > 0.04f ? way.normalized : transform.forward;
        // At a run there is no time to roll: the boots go first.
        sliding = !IsGrabbed && Time.time - lastRun < RunMemory;
        tripped.Clear();
        dodgeStarted = Time.time;
        grabbedUntil = 0f;
        lastSprintTime = Time.time;
        rollSpent = false;
        // A perfect one costs nothing: it is the prize for having waited.
        if (!perfect) stamina -= DodgeStamina;
        // Through its eyes the survivor rolls to any side without taking them off what it was looking at.
        if (!PrototypeFollowCamera.IsFirstPerson) transform.rotation = Quaternion.LookRotation(dodgeWay, Vector3.up);
        health.Protect(sliding ? Leaps.SlideProtection : DodgeProtection);
        if (sliding) Slid?.Invoke();
        else Dodged?.Invoke();
        if (perfect) PerfectlyDodged?.Invoke();
        return true;
    }

    /// <summary>The roll has already given its blow.</summary>
    public void SpendRoll() => rollSpent = true;

    /// <summary>Leaps ahead with the weapon in the air.</summary>
    /// <param name="length">Metres until the place of the blow.</param>
    public void Charge(float length)
    {
        chargeStarted = Time.time;
        lastRun = -100f;
        lastSprintTime = Time.time;
        // It begins fast and arrives with half of that, so the whole leap covers those metres.
        chargeSpeed = Mathf.Min(SpecialBlow.ChargeSpeed, length / (SpecialBlow.ChargeSeconds * 0.75f));
        stamina = Mathf.Max(0f, stamina - SpecialBlow.ChargeCost * Effort);
    }

    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        Forget();
        verticalSpeed = 0f;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (route != null)
        {
            Ride();
            return;
        }
        if (vaultStarted >= 0f)
        {
            Vault();
            return;
        }
        if (!controller.enabled) return;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.cKey.wasPressedThisFrame) TryDodge();
            if (Keyboard.current.xKey.wasPressedThisFrame) TryJump();
        }
        // Asked for a moment too soon, it is made as soon as it can be.
        if (Time.time - jumpAskedAt < Leaps.EarlySeconds && Jump() && vaultStarted >= 0f) return;
        Vector2 input = ReadMovementInput();
        Vector3 move = CameraRelativeMove(input);
        if (IsDodging)
        {
            Roll();
            return;
        }
        if (IsCharging)
        {
            Leap();
            return;
        }
        bool hasMoveInput = move.sqrMagnitude > 0.001f;
        bool keyboardSprint = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        IsSprinting = (sprintHeld || keyboardSprint) && hasMoveInput && stamina > 0.1f && !airborne && !IsGrabbed;

        if (IsSprinting)
        {
            stamina = Mathf.Max(0f, stamina - sprintDrainPerSecond * Effort * Time.deltaTime);
            lastSprintTime = lastRun = Time.time;
        }
        else if (!airborne && Time.time - lastSprintTime >= staminaRecoveryDelay)
            stamina = Mathf.Min(maximumStamina, stamina + staminaRecoveryPerSecond * Time.deltaTime);

        bool striking = combat != null && combat.IsStriking && !airborne;
        // Whoever jumped running goes on as fast until the ground.
        bool fast = IsSprinting || airborne && Time.time - lastRun < Leaps.AirSeconds + 0.1f;
        float targetSpeed = hasMoveInput ? moveSpeed * PaceShare * (fast ? sprintMultiplier : 1f) * input.magnitude : 0f;
        currentPlanarSpeed = Mathf.MoveTowards(currentPlanarSpeed, targetSpeed,
            (hasMoveInput ? acceleration : braking) * (airborne ? Leaps.AirControl : 1f) * Time.deltaTime);
        if (airborne)
        {
            if (hasMoveInput) airWay = Vector3.RotateTowards(airWay, move.normalized, 3.2f * Time.deltaTime, 0f);
            Fly();
            return;
        }
        if (hasMoveInput && !striking && !PrototypeFollowCamera.IsFirstPerson)
        {
            Quaternion facing = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = ForestGround.Hold(currentPlanarSpeed);
        else verticalSpeed -= Leaps.Gravity * Time.deltaTime;
        float stride = currentPlanarSpeed * (striking ? StrikingPace : 1f) * Freedom;
        Vector3 velocity = (hasMoveInput ? move * stride : Vector3.zero) + Vector3.up * verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
        FeelGround();
        VaultRunning(move);

        MovementBlend = Mathf.Clamp01(currentPlanarSpeed / (moveSpeed * sprintMultiplier));
        SprintBlend = IsSprinting ? 1f : Mathf.MoveTowards(SprintBlend, 0f, Time.deltaTime * 3f);
        ReportStamina();
    }

    private void Fly()
    {
        verticalSpeed = dropping ? Mathf.MoveTowards(verticalSpeed, -Leaps.DropSpeed, Leaps.DropSpeed * 6f * Time.deltaTime) : verticalSpeed - Leaps.Gravity * Time.deltaTime;
        if (!PrototypeFollowCamera.IsFirstPerson && !combat.IsStriking && airWay.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(airWay, Vector3.up), turnSpeed * 0.5f * Time.deltaTime);
        controller.Move((airWay * currentPlanarSpeed * (dropping ? 0.35f : 1f) + Vector3.up * verticalSpeed) * Time.deltaTime);
        // A head against a branch does not stay stuck to it.
        if (verticalSpeed > 0f && (controller.collisionFlags & CollisionFlags.Above) != 0) verticalSpeed = 0f;
        FeelGround();
        ReportStamina();
    }

    private void Roll()
    {
        IsSprinting = false;
        float passed = (Time.time - dodgeStarted) / RollSeconds;
        verticalSpeed = controller.isGrounded ? ForestGround.Hold(DodgeSpeed) : verticalSpeed - Leaps.Gravity * Time.deltaTime;
        if (sliding) Slide(passed);
        controller.Move((dodgeWay * (sliding ? Leaps.SlideSpeedAt(passed) : DodgeSpeed * (1f - passed * passed * passed)) + Vector3.up * verticalSpeed) * Time.deltaTime);
        currentPlanarSpeed = moveSpeed;
        groundedAt = Time.time;
        ReportStamina();
    }

    private void Leap()
    {
        IsSprinting = false;
        float passed = (Time.time - chargeStarted) / SpecialBlow.ChargeSeconds;
        verticalSpeed = controller.isGrounded ? ForestGround.Hold(DodgeSpeed) : verticalSpeed - Leaps.Gravity * Time.deltaTime;
        groundedAt = Time.time;
        controller.Move((transform.forward * chargeSpeed * (1f - passed * 0.5f) + Vector3.up * verticalSpeed) * Time.deltaTime);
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
        if (controller != null && (route != null || vaultStarted >= 0f))
        {
            Forget();
            airborne = true;
        }
    }
}
