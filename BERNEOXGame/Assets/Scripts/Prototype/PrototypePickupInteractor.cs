using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Finds what the player can act on and runs the contextual button, which is separate from attacking.</summary>
public sealed class PrototypePickupInteractor : MonoBehaviour
{
    private const float SearchInterval = 0.1f;
    // Cosine of the widest angle at which something is still on the screen.
    private const float LooksAt = 0.5f;
    // As if it were that much nearer.
    private const float WantedLead = 3f;

    private float nextSearch;
    private float nextAction;
    private bool buttonHeld;
    private bool pressPending;
    // The stroke that is on its way to the target.
    private SurvivalInteractable worked;
    private float landsAt;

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
        if (session.Movement.IsRiding)
        {
            Target = worked = null;
            pressPending = false;
            return;
        }
        if (worked != null && Time.time >= landsAt) Land(session);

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
        if (!PrototypeFollowCamera.IsFirstPerson) FaceTowards(target.InteractionPoint);
        Interacted?.Invoke(target);
        worked = target;
        landsAt = Time.time + target.ContactSeconds;
        if (target.ContactSeconds <= 0f) Land(session);
    }

    private void Land(SurvivalSession session)
    {
        SurvivalInteractable target = worked;
        worked = null;
        nextSearch = 0f;
        if (target.isActiveAndEnabled) target.Interact(session);
    }

    private void OnDisable()
    {
        buttonHeld = false;
        pressPending = false;
        worked = null;
        Target = null;
    }

    private SurvivalInteractable FindTarget(SurvivalSession session)
    {
        SurvivalInteractable best = null;
        float bestScore = float.MaxValue;
        Vector3 origin = transform.position;
        Vector3 forward = transform.forward;
        bool looks = PrototypeFollowCamera.IsFirstPerson;
        for (int i = 0; i < SurvivalInteractable.All.Count; i++)
        {
            SurvivalInteractable candidate = SurvivalInteractable.All[i];
            Vector3 offset = candidate.InteractionPoint - origin;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance > candidate.InteractionRange) continue;
            // Prefer what the character is looking at when two options are about as close.
            float facing = distance > 0.01f ? Vector3.Dot(forward, offset / distance) : 1f;
            float score = looks ? FirstPerson.TakeScore(facing, distance) : distance - facing * 0.6f;
            if (candidate.IsWanted) score -= WantedLead;
            // Through its eyes, nobody takes what is behind their back, unless they are standing on it.
            if (looks && facing < LooksAt && distance > FirstPerson.AtTheFeet) continue;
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
