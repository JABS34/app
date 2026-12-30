using System;
using System.Collections.Generic;
using Berneox.Duels;
using Berneox.Survival;
using UnityEngine;

/// <summary>
/// One run of Zombie Survival. Owns the references the systems share, the run statistics,
/// the respawn queue and the local records. It never touches COINS.
/// </summary>
[DefaultExecutionOrder(-100)]
public sealed class SurvivalSession : MonoBehaviour
{
    private const string RecordsKey = "berneox.zombie.records";
    private const string UnfinishedKey = "berneox.zombie.unfinished";
    private const float RepelRadius = 9f;
    private const float FirstEncounter = 12f;

    private readonly List<KeyValuePair<float, ResourceNode>> respawns = new List<KeyValuePair<float, ResourceNode>>();
    private float nextRespawnCheck;
    private bool isFirstNight;
    private bool registered;

    public static SurvivalSession Current { get; private set; }

    public PrototypePlayerHealth Player { get; private set; }
    public PrototypePlayerController Movement { get; private set; }
    public PrototypeMeleeAttack Combat { get; private set; }
    public PrototypePickupInteractor Interactor { get; private set; }
    public PrototypeResourceInventory Inventory { get; private set; }
    public PrototypeHordeDirector Horde { get; private set; }
    public PrototypeShelterBuilder Shelter { get; private set; }

    /// <summary>What has been learned in this run.</summary>
    public BoonSet Boons { get; private set; }
    /// <summary>Who this night is played against, or null.</summary>
    public Duel Duel { get; private set; }
    /// <summary>With the same one the same choices come up.</summary>
    public int Seed { get; private set; }
    public SurvivorSkills Skills { get; private set; }
    /// <summary>The chapter that is played, or null in a run without an end.</summary>
    public StoryDirector Story { get; private set; }
    /// <summary>Part of each blow that hurts. Less when a point of the story has been too much several times.</summary>
    public float Toughness { get; private set; } = 1f;
    /// <summary>Hours of the day that had already passed when it began.</summary>
    public float HoursAhead { get; private set; }
    public FavourBook FavoursDone { get; private set; }

    /// <summary>What somebody has said and nobody has read yet, with what happens afterwards.</summary>
    public Queue<(IReadOnlyList<StoryLine> Lines, Action After)> Words { get; } = new Queue<(IReadOnlyList<StoryLine> Lines, Action After)>();
    /// <summary>Somebody, or something in a house, offers to do something for the survivor.</summary>
    public event Action<FavourOffer> Asked;

    public float ElapsedSeconds { get; private set; }
    public int ResourcesGathered { get; private set; }
    public SurvivalInventory Backpack => Inventory.Backpack;

    /// <summary>Short feedback for the player, with the item it refers to when there is one.</summary>
    public event Action<string, ItemId?> MessageShown;

    /// <summary>A tree, a rock, a bush or a wreck has given what it had, in that place.</summary>
    public event Action<Vector3> Harvested;

    /// <summary>The survivor ate something.</summary>
    public event Action Ate;

    private void Awake()
    {
        Current = this;
        Duel = BerneoxDuels.Take(DuelGame.Zombie);
        Seed = Duel == null ? BerneoxDuels.NewSeed() : Duel.Game.Seed;
        Boons = new BoonSet(new System.Random(Seed));
        RecoverUnfinishedRun();
        Player = FindAnyObjectByType<PrototypePlayerHealth>();
        Horde = FindAnyObjectByType<PrototypeHordeDirector>();
        StoryRecords records = null;
        bool kept = false;
        StoryRun chapter = Duel == null ? BerneoxStory.Take(out records, out kept) : null;
        Zone.Enter(chapter != null ? chapter.Chapter.Zone : ZoneId.Countryside);
        Shelter = FindAnyObjectByType<PrototypeShelterBuilder>();
        if (Player == null || Horde == null || Shelter == null)
        {
            Debug.LogError("Zombie Survival necesita jugador, director de hordas y constructor de refugio en la escena.");
            enabled = false;
            return;
        }
        Movement = Player.GetComponent<PrototypePlayerController>();
        Combat = Player.GetComponent<PrototypeMeleeAttack>();
        Interactor = Player.GetComponent<PrototypePickupInteractor>();
        Inventory = Player.GetComponent<PrototypeResourceInventory>();
        FavoursDone = new FavourBook(this);
        if (chapter != null)
        {
            HoursAhead = chapter.Chapter.HourAt(chapter.GoalIndex) - ForestDay.FirstHour;
            Story = gameObject.AddComponent<StoryDirector>();
            Story.Begin(this, chapter, records, kept);
            Toughness = BerneoxStory.DamageTaken(chapter.Chapter.Number - 1);
        }
        Player.gameObject.AddComponent<SurvivorEffects>();
        Skills = Player.gameObject.AddComponent<SurvivorSkills>();
        Player.gameObject.AddComponent<SurvivorBoons>();
        Player.gameObject.AddComponent<SurvivorLessons>();
        // Whoever has already played begins with a choice: every run is different from the first second.
        // Whoever has not meets one zombie soon, to learn to fight before three of them come together.
        // Against a friend both begin the same.
        // The story brings its own.
        isFirstNight = LoadRecords().runsPlayed == 0 && Duel == null && Story == null;
        if (!isFirstNight && Story == null) Boons.Grant();
        gameObject.AddComponent<SurvivalSounds>();
        gameObject.AddComponent<MudBalls>();
        FramePace.Begin(false, true);
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    private void Start()
    {
        if (Story == null && Duel == null) Villager.Settle(transform);
    }

    /// <summary>Android may close the app while it is in the background, so the run so far is kept.</summary>
    private void OnApplicationPause(bool paused)
    {
        if (paused && enabled) KeepUnfinished();
    }

    /// <summary>Whatever happens to the app from now on, the run so far is not lost.</summary>
    public void KeepUnfinished()
    {
        if (registered) return;
        PlayerPrefs.SetString(UnfinishedKey, JsonUtility.ToJson(CurrentResult()));
        PlayerPrefs.Save();
    }

    /// <summary>The survivor goes on in the same place, with the same backpack, and with room to breathe.</summary>
    public void GetUp()
    {
        if (registered || !Player.Revive()) return;
        Vector3 place = Player.transform.position;
        Horde.Repel(place, RepelRadius);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Wave(place, RepelRadius, BerneoxPalette.Lantern);
        PrototypeFollowCamera.Shake(0.22f);
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
    }

    private void Update()
    {
        if (Player.IsAlive) ElapsedSeconds += Time.deltaTime;
        if (Time.time < nextRespawnCheck) return;
        nextRespawnCheck = Time.time + 1f;
        if (isFirstNight && ElapsedSeconds >= FirstEncounter)
        {
            isFirstNight = false;
            if (Player.IsAlive && !Horde.HordeActive) Horde.SendOneAhead();
        }
        for (int i = respawns.Count - 1; i >= 0; i--)
        {
            ResourceNode node = respawns[i].Value;
            if (node == null) { respawns.RemoveAt(i); continue; }
            if (Time.time < respawns[i].Key || !node.CanRespawn(Player.transform.position)) continue;
            respawns.RemoveAt(i);
            node.Respawn(this);
        }
    }

    public void ReportHarvest(Vector3 place) => Harvested?.Invoke(place);

    public void ShowMessage(string message, ItemId? item = null)
    {
        saidAt = Time.time;
        MessageShown?.Invoke(message, item);
    }

    public void Say(IReadOnlyList<StoryLine> lines, Action after = null)
    {
        if (lines.Count > 0) Words.Enqueue((lines, after));
        else after?.Invoke();
    }

    public void Ask(FavourOffer offer) => Asked?.Invoke(offer);

    private const float ReadingSeconds = 4f;
    private float saidAt = -ReadingSeconds;
    /// <summary>Nothing has been said for a while. What is told only once waits for it, so that nothing hides it.</summary>
    public bool IsQuiet => Time.time - saidAt >= ReadingSeconds;

    /// <summary>Stores a harvest, or reports a full backpack and leaves everything as it was.</summary>
    public bool TryCollect(ItemId item, int amount)
    {
        if (!Backpack.TryAdd(item, amount))
        {
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            ShowMessage("Mochila llena. Libera un espacio.");
            return false;
        }
        ResourcesGathered += amount;
        BerneoxSound.Play(Sfx.Pickup, 0.6f);
        ShowMessage("+" + amount + " " + ItemCatalog.Get(item).Name.ToLowerInvariant(), item);
        return true;
    }

    /// <summary>Picks up something the player had dropped: it is not a new find and keeps its wear.</summary>
    public bool TryPickBack(ItemStack stack)
    {
        if (!Backpack.TryPutBack(stack))
        {
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            ShowMessage("Mochila llena. Libera un espacio.");
            return false;
        }
        BerneoxSound.Play(Sfx.Pickup, 0.6f);
        ShowMessage("Recuperas: " + ItemCatalog.Get(stack.Item).Name.ToLowerInvariant(), stack.Item);
        return true;
    }

    /// <summary>Leaves the content of a slot on the ground, in front of the player.</summary>
    public bool TryDrop(int slot)
    {
        ItemStack stack = Backpack.TakeSlot(slot);
        if (stack.IsEmpty) return false;
        LeaveOnGround(stack);
        Combat.RefreshEquipped();
        return true;
    }

    public void LeaveOnGround(ItemStack stack) =>
        PrototypeResourcePickup.SpawnDropped(Player.transform.position + Player.transform.forward * 0.9f, stack);

    public void ScheduleRespawn(ResourceNode node, float seconds) =>
        respawns.Add(new KeyValuePair<float, ResourceNode>(Time.time + seconds, node));

    /// <summary>What a ration gives back, with what has been learned about cooking.</summary>
    public float MealHealing => SurvivorVitals.FoodHealing * Boons.FoodShare;

    public bool TryEat()
    {
        if (!Player.IsAlive) return false;
        if (Backpack.GetAmount(ItemId.Food) == 0) { ShowMessage("No tienes comida", ItemId.Food); return false; }
        if (!Player.Heal(MealHealing)) { ShowMessage("Ya tienes la vida completa"); return false; }
        Backpack.TrySpend(ItemId.Food, 1);
        BerneoxSound.Play(Sfx.Eat, 0.8f);
        Ate?.Invoke();
        ShowMessage("+" + MealHealing.ToString("0") + " de vida", ItemId.Food);
        return true;
    }

    public RunResult CurrentResult() => new RunResult
    {
        round = Horde.Round,
        hordesCleared = Horde.Cycle.CompletedRounds,
        zombiesDefeated = Horde.ZombiesDefeated,
        secondsSurvived = Mathf.FloorToInt(ElapsedSeconds),
        resourcesGathered = ResourcesGathered,
        style = Skills.Streak.Style,
        bestStreak = Skills.Streak.Best,
        story = Story != null
    };

    /// <summary>Saves the run once, whether it ended in defeat or was abandoned.</summary>
    public RecordKind FinishRun()
    {
        if (registered) return RecordKind.None;
        registered = true;
        return Store(CurrentResult());
    }

    /// <summary>Adds to the records a run that the system closed before it could finish.</summary>
    public static void RecoverUnfinishedRun()
    {
        string json = PlayerPrefs.GetString(UnfinishedKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            Store(JsonUtility.FromJson<RunResult>(json).Checked());
        }
        catch (ArgumentException)
        {
            PlayerPrefs.DeleteKey(UnfinishedKey);
            Debug.LogWarning("La partida interrumpida no se pudo leer y se descarta.");
        }
    }

    private static RecordKind Store(RunResult run)
    {
        RunRecords records = LoadRecords();
        RecordKind beaten = records.Register(run);
        PlayerPrefs.DeleteKey(UnfinishedKey);
        BerneoxStorage.Save(RecordsKey, records);
        return beaten;
    }

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.DeleteKey(UnfinishedKey);
        PlayerPrefs.Save();
    }

    public static RunRecords LoadRecords() => BerneoxStorage.Load<RunRecords>(RecordsKey);
}
