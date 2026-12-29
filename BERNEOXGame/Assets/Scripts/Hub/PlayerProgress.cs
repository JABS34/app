using System;
using System.Collections.Generic;
using System.Linq;
using Berneox.Pass;
using Berneox.Progress;
using Berneox.Wallet;
using UnityEngine;

/// <summary>What this device knows about its player: the records of every game and today's missions.</summary>
public static class PlayerProgress
{
    private const string DailyKey = "berneox.daily";

    /// <summary>Billetes that wait on the start screen and that the player already knows of.</summary>
    private static int announced;
    /// <summary>Missions that the player already knows to be done.</summary>
    private static int told;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAnnounced() => announced = told = 0;

    public static PlayerRecords Load() => new PlayerRecords
    {
        Survival = SurvivalSession.LoadRecords(),
        Piano = PianoScreen.LoadRecords(),
        Memory = MemoryScreen.LoadRecords(),
        Trivia = TriviaScreen.LoadRecords(),
        Choices = ChoicesScreen.LoadRecords()
    };

    /// <summary>The missions as they were the last time that the start screen looked at them.</summary>
    public static DailyState LoadDaily() => BerneoxStorage.Load<DailyState>(DailyKey);

    public static int Today => Missions.DayNumber(DateTime.Now);

    /// <summary>Today's missions, brought up to date and saved.</summary>
    /// <param name="justDone">Those that have been done since the last time, which may be yesterday's.</param>
    public static DailyState RefreshDaily(PlayerRecords records, out List<MissionMark> justDone)
    {
        DailyState daily = LoadDaily();
        justDone = daily.marks.Where(m => !m.done).ToList();
        daily.Refresh(Today, records, BerneoxCatalog.IsPlayable);
        justDone.RemoveAll(m => !m.done);
        told = daily.missions;
        BerneoxStorage.Save(DailyKey, daily);
        return daily;
    }

    /// <summary>Another mission in the place of this one, if there is still a change today.</summary>
    public static bool ChangeMission(DailyState daily, MissionMark mark, PlayerRecords records)
    {
        if (!daily.Change(mark, records, BerneoxCatalog.IsPlayable)) return false;
        BerneoxStorage.Save(DailyKey, daily);
        return true;
    }

    /// <summary>What has been won and waits to be collected. Whoever asks for it is about to show it.</summary>
    public static List<TicketGift> PendingGifts(PlayerRecords records, DailyState daily)
    {
        List<TicketGift> gifts = TicketGifts.Pending(BerneoxWallet.Current, records, daily);
        announced = gifts.Sum(g => g.Tickets);
        return gifts;
    }

    /// <summary>The looks of the way of the days that have been reached.</summary>
    public static List<Look> PendingLooks(DailyState daily) => DayTrail.Pending(daily.completed, BerneoxPass.Wardrobe);

    /// <summary>Gives these gifts, all at once.</summary>
    /// <returns>How many billetes there were in them.</returns>
    public static int Collect(List<TicketGift> gifts, List<Look> looks)
    {
        BerneoxPass.Give(looks);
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
        daily.Refresh(Today, records, BerneoxCatalog.IsPlayable);
        // Nothing of this is saved here: the start screen measures it again, and there it is celebrated.
        bool mission = daily.missions > told;
        told = daily.missions;
        // Those of the games before this one were already announced, and they may still wait to be collected.
        int known = announced, tickets = Math.Max(0, PendingGifts(records, daily).Sum(g => g.Tickets) - known);
        PassState pass = BerneoxPass.Current;
        int before = pass.Level, points = BerneoxPass.Refresh(records, daily), level = pass.Level;
        picture = tickets > 0 ? "ticket" : "pass";
        string many = BerneoxWallet.Count(tickets), more = points == 1 ? "1 punto" : points + " puntos";
        if (level > before) return tickets > 0 ? "¡Nivel " + level + " del pase y " + many + "!\nTe esperan en el inicio." : (mission ? "¡Misión cumplida y nivel " : "¡Nivel ") + level + " del pase!\nTu premio te espera en el inicio.";
        if (tickets > 0) return "Ganas " + many + (points > 0 ? " y " + more + " del pase.\nTe esperan en el inicio." : tickets == 1 ? ".\nTe espera en el inicio." : ".\nTe esperan en el inicio.");
        if (points == 0) return string.Empty;
        return (mission ? "¡Misión cumplida! +" : "+") + more + " del pase" + (level == SeasonPass.Levels ? "." : ".\nTe faltan " + (SeasonPass.PointsFor(level + 1) - pass.points) + " para el nivel " + (level + 1) + ".");
    }

    /// <summary>
    /// The records of every game. The missions of today and the days already completed stay: they say what has been
    /// paid, and deleting them would pay the same day again.
    /// </summary>
    public static void Delete()
    {
        SurvivalSession.DeleteRecords();
        PianoScreen.DeleteRecords();
        MemoryScreen.DeleteRecords();
        TriviaScreen.DeleteRecords();
        ChoicesScreen.DeleteRecords();
        BerneoxDuels.DeleteLog();
        PlayerPrefs.Save();
    }
}
