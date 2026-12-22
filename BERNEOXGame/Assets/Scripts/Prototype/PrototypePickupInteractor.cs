using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Finds what the player can act on and runs the contextual button, which is separate from attacking.</summary>
public sealed class PrototypePickupInteractor : MonoBehaviour
{
    private const float SearchInterval = 0.1f;

    private float nextSearch;
    private float nextAction;
    private bool buttonHeld;
    private bool pressPending;

    public SurvivalInteractable Target { get; private set; }

    /// <summary>Raised on every action so the character can play its gesture.</summary>
    public event Action<SurvivalInteractable> Interacted;

    /// <summary>Called by the HUD button. Holding it repeats chopping, mining and similar work.</summary>
    public void SetHeld(bool held)
    {
        if (held && !buttonHeld) pressPending = true;
        buttonHeld = held;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        SurvivalSession session = SurvivalSession.Current;
        if (session == null) return;

        if (Time.time >= nextSearch || Target == null || !Target.isActiveAndEnabled)
        {
            nextSearch = Time.time + SearchInterval;
            Target = FindTarget(session);
        }

        Keyboard keyboard = Keyboard.current;
        bool keyPressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
        bool keyHeld = keyboard != null && keyboard.eKey.isPressed;
        bool pressed = pressPending || keyPressed;
        pressPending = false;
        if (Target == null || Time.time < nextAction) return;
        if (!pressed && !((buttonHeld || keyHeld) && Target.RepeatSeconds > 0f)) return;

        SurvivalInteractable target = Target;
        nextAction = Time.time + Mathf.Max(0.25f, target.RepeatSeconds);
        FaceTowards(target.InteractionPoint);
        Interacted?.Invoke(target);
        target.Interact(session);
        nextSearch = 0f;
    }

    private void OnDisable()
    {
        buttonHeld = false;
        pressPending = false;
        Target = null;
    }

    private SurvivalInteractable FindTarget(SurvivalSession session)
    {
        SurvivalInteractable best = null;
        float bestScore = float.MaxValue;
        Vector3 origin = transform.position;
        Vector3 forward = transform.forward;
        for (int i = 0; i < SurvivalInteractable.All.Count; i++)
        {
            SurvivalInteractable candidate = SurvivalInteractable.All[i];
            Vector3 offset = candidate.InteractionPoint - origin;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance > candidate.InteractionRange) continue;
            // Prefer what the character is looking at when two options are about as close.
            float facing = distance > 0.01f ? Vector3.Dot(forward, offset / distance) : 1f;
            float score = distance - facing * 0.6f;
            if (score >= bestScore || !candidate.IsAvailable(session)) continue;
            bestScore = score;
            best = candidate;
        }
        return best;
    }

    private void FaceTowards(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.04f) transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
