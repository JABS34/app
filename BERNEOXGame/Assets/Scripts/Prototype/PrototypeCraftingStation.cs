using System;
using Berneox.Survival;
using UnityEngine;

/// <summary>Workbench that unlocks the advanced recipes while the player stands next to it.</summary>
public sealed class PrototypeCraftingStation : SurvivalInteractable
{
    private const float WorkRange = 3.2f;

    public static event Action<PrototypeCraftingStation> Opened;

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
    public override void Interact(SurvivalSession session) => Opened?.Invoke(this);

    public static bool IsNear(Vector3 position)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (!(All[i] is PrototypeCraftingStation station)) continue;
            Vector3 offset = station.transform.position - position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= WorkRange * WorkRange) return true;
        }
        return false;
    }
}
