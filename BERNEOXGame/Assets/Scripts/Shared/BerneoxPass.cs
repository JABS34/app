using System;
using Berneox.Pass;
using Berneox.Progress;
using UnityEngine;

/// <summary>The pass of this device: its points, what has been collected, and the looks that are being worn.</summary>
public static class BerneoxPass
{
    private const string PassKey = "berneox.pass", WardrobeKey = "berneox.wardrobe";
    /// <summary>How the first look of each kind is painted in a small drawing: keys, cards, jacket and fire.</summary>
    private static readonly int[] FirstColors = { 0xF1E2C4, 0x6B52C8, 0x7C53DB, 0xFF9448 };

    private static PassState current;
    private static Wardrobe wardrobe;

    /// <summary>Another look is being worn.</summary>
    public static event Action Dressed;
    /// <summary>There are more points, or something has been collected.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        current = null;
        wardrobe = null;
        Dressed = null;
        Changed = null;
    }

    public static PassState Current => current ?? (current = BerneoxStorage.Load<PassState>(PassKey));
    public static Wardrobe Wardrobe => wardrobe ?? (wardrobe = BerneoxStorage.Load<Wardrobe>(WardrobeKey));

    /// <summary>Whether the golden way is theirs.</summary>
    public static bool OwnsGold => BerneoxWallet.Current.OwnsPass;
    /// <summary>Players only see the golden way when it can be bought, or when they already have it.</summary>
    public static bool ShowsGold => OwnsGold || TicketStore.IsOffered;
    public static int Waiting => Current.Pending(OwnsGold).Count;

    /// <summary>Turns what has been played into points. It can be called as often as wanted.</summary>
    /// <returns>How many more there are.</returns>
    public static int Refresh(PlayerRecords records, DailyState daily)
    {
        int more = Current.Gain(records, daily == null ? 0 : daily.completed);
        if (more > 0) Save();
        return more;
    }

    /// <summary>Points of the same account on another phone.</summary>
    public static void Remember(int points)
    {
        if (points <= Current.points) return;
        Current.Remember(points);
        Save();
    }

    public static bool TryCollect(PassReward reward)
    {
        if (!Current.TryCollect(reward, BerneoxWallet.Current, Wardrobe)) return false;
        // First what says that it was given, so that closing the app in the middle never gives it twice.
        BerneoxStorage.Save(PassKey, Current);
        if (reward.Tickets > 0) BerneoxWallet.Save();
        if (reward.Look != null) SaveWardrobe();
        Changed?.Invoke();
        return true;
    }

    public static bool Wear(Look look)
    {
        if (!Wardrobe.Wear(look)) return false;
        SaveWardrobe();
        return true;
    }

    private static void Save()
    {
        BerneoxStorage.Save(PassKey, Current);
        Changed?.Invoke();
    }

    private static void SaveWardrobe()
    {
        BerneoxStorage.Save(WardrobeKey, Wardrobe);
        Dressed?.Invoke();
    }

    // ---- How they are seen ---------------------------------------------------------------

    /// <summary>The look that is worn, or null for the one of always, which each screen paints in its own way.</summary>
    public static Look Worn(LookKind kind)
    {
        Look look = Wardrobe.Worn(kind);
        return look.IsFirst ? null : look;
    }

    public static Color ColorOf(Look look, int index = 0) => BerneoxPalette.Hex(look.Colors[index]);

    /// <summary>The colour of its small drawing.</summary>
    public static Color Sample(Look look) =>
        look.IsFirst ? BerneoxPalette.Hex(FirstColors[(int)look.Kind]) : ColorOf(look, look.Kind == LookKind.Keys ? 1 : 0);

    public static string PictureOf(LookKind kind) =>
        kind == LookKind.Keys ? "look_keys" : kind == LookKind.Cards ? "look_cards" : kind == LookKind.Jacket ? "look_jacket" : "look_fire";

    /// <summary>Puts on the survivor the jacket that has been chosen.</summary>
    public static void DressSurvivor(Component body)
    {
        Look look = Worn(LookKind.Jacket);
        if (look == null) BerneoxModels.Undye(body, "Survivor");
        else BerneoxModels.Dye(body, ColorOf(look), false);
    }
}
