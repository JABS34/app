using Berneox.Survival;
using UnityEngine;

/// <summary>What the start screen and Zombie Survival share about the story: how far it has gone and what is played next.</summary>
public static class BerneoxStory
{
    private const string Key = "berneox.zombie.story";
    private const int Endless = -1;

    private static int chosen = Endless;
    private static bool fromStart;
    /// <summary>A chapter that was already finished has a progress of its own, so that going back takes nothing away.</summary>
    private static StoryRecords replay;
    private static StoryFalls falls = new StoryFalls();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        chosen = Endless;
        fromStart = false;
        replay = null;
        falls = new StoryFalls();
    }

    /// <summary>The survivor has fallen in that chapter: the next try from the same point is a little kinder.</summary>
    public static void Fell(int chapter) => falls.Fell(chapter);
    public static bool HasFallen(int chapter) => falls.HasFallen(chapter);
    /// <summary>Part of each blow that hurts in that chapter.</summary>
    public static float DamageTaken(int chapter) => falls.DamageTaken(chapter);

    public static StoryRecords Load() => BerneoxStorage.Load<StoryRecords>(Key);

    /// <summary>The next run has no chapters and no end.</summary>
    public static void PlayEndless() => chosen = Endless;

    /// <summary>The next run goes on from the last point that was kept.</summary>
    public static void GoOn()
    {
        StoryRecords records = Load();
        chosen = records.Next;
        fromStart = false;
        replay = null;
        if (records.IsOver) PlayAgain(chosen);
    }

    /// <summary>The next run is that chapter from its beginning.</summary>
    public static void PlayAgain(int chapter)
    {
        StoryRecords records = Load();
        chosen = chapter;
        fromStart = true;
        falls.Forget();
        replay = chapter < records.done ? new StoryRecords { done = records.done, chapter = chapter } : null;
    }

    /// <summary>The chapter that has been chosen, where it was left, or null for a run without an end.</summary>
    /// <param name="kept">There is a backpack to go on with.</param>
    public static StoryRun Take(out StoryRecords records, out bool kept)
    {
        records = null;
        kept = false;
        if (chosen == Endless) return null;
        records = replay ?? Load();
        int goal = !fromStart && records.chapter == chosen ? records.goal : 0;
        kept = records.chapter == chosen && records.pack.Count > 0 && (!fromStart || replay == null);
        // From now on, whoever falls comes back to the last point that this run has kept.
        fromStart = false;
        return new StoryRun(StoryBook.Chapters[chosen], goal);
    }

    /// <summary>Keeps the point where the run is.</summary>
    public static void Keep(StoryRecords records)
    {
        falls.Forget();
        if (records != replay) BerneoxStorage.Save(Key, records);
    }

    /// <summary>After a chapter comes the next one, with what is in the backpack when it had not been played yet.</summary>
    public static void GoToNext()
    {
        int next = chosen + 1;
        if (next >= StoryBook.Count) PlayEndless();
        else if (replay != null && next < replay.done) PlayAgain(next);
        else GoOn();
    }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey(Key);
        replay = null;
        chosen = Endless;
    }
}
