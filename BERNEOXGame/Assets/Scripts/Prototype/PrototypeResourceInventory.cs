using Berneox.Survival;
using UnityEngine;

/// <summary>Gives the player a backpack and the provisional starting equipment.</summary>
public sealed class PrototypeResourceInventory : MonoBehaviour
{
    public SurvivalInventory Backpack { get; } = new SurvivalInventory();

    private void Awake()
    {
        // In the story it is filled with what the chapter says.
        if (SurvivalSession.Current != null && SurvivalSession.Current.Story != null) return;
        Backpack.TryAdd(ItemId.Knife, 1);
        Backpack.TryAdd(ItemId.Wood, 3);
        Backpack.TryAdd(ItemId.Fiber, 2);
        Backpack.TryAdd(ItemId.Food, 1);
    }
}
