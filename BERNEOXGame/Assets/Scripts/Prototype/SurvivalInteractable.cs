using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Anything the contextual button can act on. Instances register themselves so nearby
/// lookups never have to search the whole scene.
/// </summary>
public abstract class SurvivalInteractable : MonoBehaviour
{
    private static readonly List<SurvivalInteractable> Registered = new List<SurvivalInteractable>(), Shining = new List<SurvivalInteractable>();

    public static IReadOnlyList<SurvivalInteractable> All => Registered;
    /// <summary>The few that show where they are with a glow on the ground.</summary>
    public static IReadOnlyList<SurvivalInteractable> Glowing => Shining;

    /// <summary>Colour of its glow on the ground, for those that have one.</summary>
    public virtual Color? Glow => null;
    protected virtual bool CanGlow => false;
    /// <summary>From the thing down to its glow.</summary>
    public virtual float LiftOfGlow => -0.05f;

    public virtual Vector3 InteractionPoint => transform.position;
    public virtual float InteractionRange => 2.5f;

    /// <summary>Word on the contextual button, e.g. "Talar".</summary>
    public abstract string Verb { get; }

    /// <summary>Picture on the contextual button: what is obtained, or a hand.</summary>
    public virtual string Icon => "hand";

    /// <summary>Name shown over it while it is within reach. Null for what needs no name.</summary>
    public virtual string Label => null;
    public virtual float LabelHeight => 1.1f;

    /// <summary>Seconds between actions while the button stays pressed. Zero acts once per press.</summary>
    public virtual float RepeatSeconds => 0f;

    /// <summary>Movement of the survivor while acting on it, as a clip name.</summary>
    /// <param name="tool">What is in the hand, or null with bare hands.</param>
    public virtual string GestureWith(ItemId? tool) => "Push";

    /// <summary>What the survivor takes out for it, or null when it is done with whatever is in the hand.</summary>
    public virtual ItemId? Tool => null;

    /// <summary>Seconds from the start of that movement until it has an effect.</summary>
    public virtual float ContactSeconds => 0f;

    /// <summary>What the story is waiting for goes before anything else within reach.</summary>
    public virtual bool IsWanted => false;

    public virtual bool IsAvailable(SurvivalSession session) => true;
    public abstract void Interact(SurvivalSession session);

    protected virtual void OnEnable()
    {
        Registered.Add(this);
        if (CanGlow) Shining.Add(this);
    }

    protected virtual void OnDisable()
    {
        Registered.Remove(this);
        if (CanGlow) Shining.Remove(this);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        Registered.Clear();
        Shining.Clear();
    }
}
