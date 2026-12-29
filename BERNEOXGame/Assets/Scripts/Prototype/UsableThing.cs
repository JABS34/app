using Berneox.Survival;
using UnityEngine;

/// <summary>Something inside a house that is good for something: a bed, a stove, a workbench, or what the story needs.</summary>
public sealed class UsableThing : SurvivalInteractable
{
    private const float Reach = 2.3f;
    private const string Bench = "use_bench";

    private Landmark place;
    private string mark;
    private Favour favour;

    public bool IsBench => mark == Bench;
    public override bool IsWanted => SurvivalSession.Current.Story != null && SurvivalSession.Current.Story.Wants(place, mark);
    public override string Verb => IsWanted ? SurvivalSession.Current.Story.Run.Goal.Verb : IsBench ? "Fabricar" : favour != null ? favour.Verb : "Usar";
    public override string Icon => IsBench ? "build" : "hand";
    public override string Label => Favours.NameOf(mark);
    public override float LabelHeight => 1.6f;
    public override float InteractionRange => Reach;
    public override Color? Glow => IsWanted ? BerneoxPalette.Lantern : (Color?)null;
    protected override bool CanGlow => true;
    public override string GestureWith(ItemId? tool) => "Search";

    public void Configure(Landmark landmark, string thing)
    {
        place = landmark;
        mark = thing;
        favour = Favours.Of(thing);
    }

    public override bool IsAvailable(SurvivalSession session) => IsWanted || (IsBench || favour != null) && !session.Horde.HordeActive;

    public override void Interact(SurvivalSession session)
    {
        if (IsWanted)
        {
            BerneoxSound.Play(mark == "use_generator" || mark == "use_bus" ? Sfx.Metal : Sfx.Rustle, 0.8f);
            session.Story.Use(place, mark);
        }
        else if (IsBench) PrototypeCraftingStation.Open();
        else session.Ask(new FavourOffer(place.Key + "/" + mark, Label, null, favour.Detail, favour));
    }
}
