using Berneox.Survival;
using UnityEngine;

/// <summary>A corner of a structure that hides something. It can be searched once per round.</summary>
public sealed class SearchSpot : SurvivalInteractable
{
    private const float Reach = 2.7f;
    private const int ArrowsWithBow = 8;

    private Landmark place;
    private bool firstVisit = true;
    private ItemCost pending;

    public override string Verb => "Registrar";
    public override float InteractionRange => Reach;
    public override string Icon => "search";
    public override string Label => place.Name;
    public override float LabelHeight => 1.7f;
    public override Color? Glow => IsFull ? BerneoxPalette.Lantern : (Color?)null;
    protected override bool CanGlow => true;
    public override string GestureWith(ItemId? tool) => "Search";
    /// <summary>True while there is something left to find.</summary>
    public bool IsFull { get; private set; } = true;

    public void Configure(Landmark landmark) => place = landmark;

    public Landmark Place => place;
    public override bool IsWanted => SurvivalSession.Current.Story != null && SurvivalSession.Current.Story.WantsSearch(place);

    public void Refill() => IsFull = true;

    public override bool IsAvailable(SurvivalSession session) => IsFull;

    public override void Interact(SurvivalSession session)
    {
        // What was found stays the same if the backpack was full and the survivor comes back.
        if (pending.Amount == 0) pending = Choose(session);
        BerneoxSound.Play(Sfx.Rustle, 0.8f);
        if (!session.TryCollect(pending.Item, pending.Amount)) return;
        if (pending.Item == ItemId.Bow) session.Backpack.TryAdd(ItemId.Arrow, ArrowsWithBow);
        pending = default;
        IsFull = false;
        firstVisit = false;
        if (session.Story != null) session.Story.Search(place);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Sparkle(transform.position + Vector3.up * 0.6f, BerneoxPalette.Lantern);
    }

    private ItemCost Choose(SurvivalSession session)
    {
        ItemId? weapon = firstVisit ? ForestLoot.FirstFind(place.Loot) : null;
        return weapon.HasValue ? new ItemCost(weapon.Value, 1) : ForestLoot.Find(place.Loot, Random.value, session.Horde.Round);
    }
}
