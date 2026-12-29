using System;
using Berneox.Survival;
using UnityEngine;

/// <summary>Workbench that unlocks the advanced recipes while the player stands next to it.</summary>
public sealed class PrototypeCraftingStation : SurvivalInteractable
{
    private const float WorkRange = 3.2f;

    /// <summary>Somebody stands at a workbench, this one or that of a house, and wants to make something.</summary>
    public static event Action Opened;

    public static void Open() => Opened?.Invoke();

    public override string Verb => "Fabricar";
    public override float InteractionRange => WorkRange;
    public override string GestureWith(ItemId? tool) => "Search";

    private void Awake()
    {
        if (!BerneoxModels.Has("Workbench")) return;
        foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        BerneoxModels.TrySpawn("Workbench", transform, out _);
    }

    public override bool IsAvailable(SurvivalSession session) => !session.Horde.HordeActive;
    public override void Interact(SurvivalSession session) => Open();

    public static bool IsNear(Vector3 position)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (!(All[i] is PrototypeCraftingStation) && !(All[i] is UsableThing thing && thing.IsBench)) continue;
            Vector3 offset = All[i].transform.position - position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= WorkRange * WorkRange) return true;
        }
        return false;
    }
}
