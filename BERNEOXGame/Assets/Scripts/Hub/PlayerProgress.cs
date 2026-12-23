using System;
using System.Linq;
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

    /// <summary>Billetes that have been won and wait on the start screen. Nothing is collected nor saved here.</summary>
    private static int TicketsWaiting()
    {
        PlayerRecords records = Load();
        DailyState daily = LoadDaily();
        daily.Refresh(DailyChallenges.DayNumber(DateTime.Now), records, BerneoxCatalog.IsPlayable);
        return TicketGifts.Pending(BerneoxWallet.Current, records, daily).Sum(g => g.Tickets);
    }

    /// <summary>The same in words, for the end of a game. Empty when there is nothing.</summary>
    public static string PrizeNote()
    {
        int tickets = TicketsWaiting();
        return tickets == 0 ? string.Empty : "Has ganado " + BerneoxWallet.Count(tickets) + (tickets == 1 ? ". Te espera en el inicio." : ". Te esperan en el inicio.");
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
