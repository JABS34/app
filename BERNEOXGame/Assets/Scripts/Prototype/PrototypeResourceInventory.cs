using Berneox.Survival;
using UnityEngine;

/// <summary>Gives the player a backpack and the provisional starting equipment.</summary>
public sealed class PrototypeResourceInventory : MonoBehaviour
{
    public SurvivalInventory Backpack { get; } = new SurvivalInventory();

    private void Awake()
    {
        Backpack.TryAdd(ItemId.Knife, 1);
        Backpack.TryAdd(ItemId.Wood, 3);
        Backpack.TryAdd(ItemId.Fiber, 2);
        Backpack.TryAdd(ItemId.Food, 1);
    }
}
