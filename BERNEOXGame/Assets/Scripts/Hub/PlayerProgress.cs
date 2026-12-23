using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Pass;
using Berneox.Progress;
using Berneox.Wallet;
using UnityEngine;

/// <summary>What this device knows about its player: the records of every game and today's challenge.</summary>
public static class PlayerProgress
{
    private const string DailyKey = "berneox.daily";

    /// <summary>Billetes that wait on the start screen and that the player already knows of.</summary>
    private static int announced;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAnnounced() => announced = 0;

    public static PlayerRecords Load() => new PlayerRecords
    {
        Survival = SurvivalSession.LoadRecords(),
        Piano = PianoScreen.LoadRecords(),
        Memory = MemoryScreen.LoadRecords(),
        Trivia = TriviaScreen.LoadRecords(),
        Choices = ChoicesScreen.LoadRecords()
    };

    /// <summary>The challenges as they were the last time that the start screen looked at them.</summary>
    public static DailyState LoadDaily() => BerneoxStorage.Load<DailyState>(DailyKey);

    /// <summary>Today's challenge, brought up to date and saved.</summary>
    /// <param name="justDone">It has been completed since the last time.</param>
    public static DailyState RefreshDaily(PlayerRecords records, out bool justDone)
    {
        DailyState daily = LoadDaily();
        justDone = daily.Refresh(DailyChallenges.DayNumber(DateTime.Now), records, BerneoxCatalog.IsPlayable);
        BerneoxStorage.Save(DailyKey, daily);
        return daily;
    }

    /// <summary>What has been won and waits to be collected. Whoever asks for it is about to show it.</summary>
    public static List<TicketGift> PendingGifts(PlayerRecords records, DailyState daily)
    {
        List<TicketGift> gifts = TicketGifts.Pending(BerneoxWallet.Current, records, daily);
        announced = gifts.Sum(g => g.Tickets);
        return gifts;
    }

    /// <summary>Gives these gifts, all at once.</summary>
    /// <returns>How many billetes there were in them.</returns>
    public static int Collect(List<TicketGift> gifts)
    {
        TicketWallet wallet = BerneoxWallet.Current;
        int before = wallet.Balance;
        foreach (TicketGift each in gifts) wallet.TryCollect(each);
        announced = 0;
        BerneoxWallet.Save();
        return wallet.Balance - before;
    }

    /// <summary>
    /// What a game that has just ended has given, in words. The points of the pass are added here; the billetes
    /// are only counted, because they are collected on the start screen.
    /// </summary>
    /// <param name="picture">What to draw beside it.</param>
    /// <returns>Empty when there is nothing.</returns>
    public static string PrizeNote(out string picture)
    {
        PlayerRecords records = Load();
        DailyState daily = LoadDaily();
        daily.Refresh(DailyChallenges.DayNumber(DateTime.Now), records, BerneoxCatalog.IsPlayable);
        // Those of the games before this one were already announced, and they may still wait to be collected.
        int known = announced, tickets = Math.Max(0, PendingGifts(records, daily).Sum(g => g.Tickets) - known);
        PassState pass = BerneoxPass.Current;
        int before = pass.Level, points = BerneoxPass.Refresh(records, daily), level = pass.Level;
        picture = tickets > 0 ? "ticket" : "pass";
        string many = BerneoxWallet.Count(tickets), more = points == 1 ? "1 punto" : points + " puntos";
        if (level > before) return tickets > 0 ? "¡Nivel " + level + " del pase y " + many + "! Te esperan en el inicio." : "¡Nivel " + level + " del pase! Tu premio te espera en el inicio.";
        if (tickets > 0) return "Has ganado " + many + (points > 0 ? " y " + more + " del pase. Te esperan en el inicio." : tickets == 1 ? ". Te espera en el inicio." : ". Te esperan en el inicio.");
        if (points == 0) return string.Empty;
        return "+" + more + " del pase" + (level == SeasonPass.Levels ? "." : ". Te faltan " + (SeasonPass.PointsFor(level + 1) - pass.points) + " para el nivel " + (level + 1) + ".");
    }

    /// <summary>
    /// The records of every game. The challenge of today and those already completed stay: they say what has been
    /// paid, and deleting them would pay the same day again.
    /// </summary>
    public static void Delete()
    {
        SurvivalSession.DeleteRecords();
        PianoScreen.DeleteRecords();
        MemoryScreen.DeleteRecords();
        TriviaScreen.DeleteRecords();
        ChoicesScreen.DeleteRecords();
        PlayerPrefs.Save();
    }
}
