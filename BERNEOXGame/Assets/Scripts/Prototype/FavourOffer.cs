using System.Collections.Generic;
using Berneox.Survival;

/// <summary>What somebody, or something in a house, can do now for the survivor. Nothing happens until it is accepted.</summary>
public sealed class FavourOffer
{
    public readonly string Key, Name, Line;
    /// <summary>Who offers it, or null for a thing.</summary>
    public readonly PersonId? Who;
    public readonly Favour Favour;

    public FavourOffer(string key, string name, PersonId? who, string line, Favour favour)
    {
        Key = key;
        Name = name;
        Who = who;
        Line = line;
        Favour = favour;
    }
}

/// <summary>Which favours have been done already, and the doing of them.</summary>
public sealed class FavourBook
{
    private readonly SurvivalSession session;
    private readonly Dictionary<string, int> done = new Dictionary<string, int>();

    public FavourBook(SurvivalSession owner) => session = owner;

    /// <summary>It changes with each horde, and in the story with each goal.</summary>
    private int Now => session.Horde.Cycle.CompletedRounds * 100 + (session.Story != null ? session.Story.Run.GoalIndex : 0);

    public bool IsReady(FavourOffer offer) => !offer.Favour.OncePerHorde || !done.TryGetValue(offer.Key, out int when) || when != Now;

    /// <summary>Why it cannot be done now, or null when it can.</summary>
    public string Problem(FavourOffer offer)
    {
        Favour favour = offer.Favour;
        if (!IsReady(offer)) return "Ya lo hiciste. Vuelve más tarde.";
        if (!session.Backpack.Has(favour.Costs)) return "Te falta material.";
        if (favour.Heals > 0f && !session.Player.IsHurt) return "No tienes heridas.";
        if (!favour.Repairs) return null;
        if (!session.Combat.Equipped.HasValue) return "No llevas un arma en la mano.";
        return session.Backpack.IsWorn(session.Combat.Equipped.Value) ? null : "Tu arma está como nueva.";
    }

    public bool Accept(FavourOffer offer)
    {
        Favour favour = offer.Favour;
        string problem = Problem(offer);
        if (problem == null)
            foreach (ItemCost gift in favour.Gives)
                if (!session.Backpack.TryAdd(gift.Item, gift.Amount)) problem = "Mochila llena. Libera un espacio.";
        if (problem != null)
        {
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            session.ShowMessage(problem);
            return false;
        }
        session.Backpack.TrySpend(favour.Costs);
        done[offer.Key] = Now;
        if (favour.Repairs) session.Backpack.TryRestore(session.Combat.Equipped.Value);
        if (favour.Heals > 0f) session.Player.Heal(favour.Heals);
        BerneoxSound.Play(favour.Repairs ? Sfx.Repair : favour.Heals > 0f ? Sfx.Eat : Sfx.Pickup, 0.8f);
        if (favour.Gives.Length > 0) session.ShowMessage("+" + favour.Gives[0].Amount + " " + ItemCatalog.Get(favour.Gives[0].Item).Name.ToLowerInvariant(), favour.Gives[0].Item);
        else session.ShowMessage(favour.Repairs ? "Tu arma quedó como nueva" : "Te sientes mejor");
        return true;
    }
}
