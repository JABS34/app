using System;
using Berneox.Progress;
using UnityEngine;

/// <summary>What this device knows about its player: the records of every game and today's challenge.</summary>
public static class PlayerProgress
{
    private const string DailyKey = "berneox.daily";

    public static PlayerRecords Load() => new PlayerRecords
    {
        Survival = SurvivalSession.LoadRecords(),
        Reflex = ReflexScreen.LoadRecords(),
        Memory = MemoryScreen.LoadRecords(),
        Trivia = TriviaScreen.LoadRecords(),
        Choices = ChoicesScreen.LoadRecords()
    };

    /// <summary>Today's challenge, brought up to date and saved.</summary>
    /// <param name="justDone">It has been completed since the last time.</param>
    public static DailyState RefreshDaily(PlayerRecords records, out bool justDone)
    {
        DailyState daily = BerneoxStorage.Load<DailyState>(DailyKey);
        justDone = daily.Refresh(DailyChallenges.DayNumber(DateTime.Now), records, BerneoxCatalog.IsPlayable);
        BerneoxStorage.Save(DailyKey, daily);
        return daily;
    }

    public static void Delete()
    {
        SurvivalSession.DeleteRecords();
        ReflexScreen.DeleteRecords();
        MemoryScreen.DeleteRecords();
        TriviaScreen.DeleteRecords();
        ChoicesScreen.DeleteRecords();
        PlayerPrefs.DeleteKey(DailyKey);
        PlayerPrefs.Save();
    }
}
