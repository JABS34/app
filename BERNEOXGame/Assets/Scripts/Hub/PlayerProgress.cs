using System;
using System.Linq;
using Berneox.Pass;
using Berneox.Progress;
using Berneox.Wallet;
using UnityEngine;

/// <summary>What this device knows about its player: the records of every game and today's challenge.</summary>
public static class PlayerProgress
{
    private const string DailyKey = "berneox.daily";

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
        int tickets = TicketGifts.Pending(BerneoxWallet.Current, records, daily).Sum(g => g.Tickets);
        PassState pass = BerneoxPass.Current;
        int before = pass.Level, points = BerneoxPass.Refresh(records, daily), level = pass.Level;
        picture = tickets > 0 ? "ticket" : "pass";
        string many = BerneoxWallet.Count(tickets), more = points == 1 ? "1 punto" : points + " puntos";
        if (level > before) return tickets > 0 ? "¡Nivel " + level + " del pase y " + many + "! Te esperan en el inicio." : "¡Nivel " + level + " del pase! Tu premio te espera en el inicio.";
        if (tickets > 0) return "Has ganado " + many + (points > 0 ? " y " + more + " del pase. Te esperan en el inicio." : tickets == 1 ? ". Te espera en el inicio." : ". Te esperan en el inicio.");
        if (points == 0) return string.Empty;
        return "+" + more + " del pase" + (level == SeasonPass.Levels ? "." : ". Te faltan " + (SeasonPass.PointsFor(level + 1) - pass.points) + " para el nivel " + (level + 1) + ".");
    }

    public static void Delete()
    {
        SurvivalSession.DeleteRecords();
        PianoScreen.DeleteRecords();
        MemoryScreen.DeleteRecords();
        TriviaScreen.DeleteRecords();
        ChoicesScreen.DeleteRecords();
        PlayerPrefs.DeleteKey(DailyKey);
        PlayerPrefs.Save();
    }
}
