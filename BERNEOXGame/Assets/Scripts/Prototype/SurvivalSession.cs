using System;
using System.Collections.Generic;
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

    private readonly List<KeyValuePair<float, ResourceNode>> respawns = new List<KeyValuePair<float, ResourceNode>>();
    private float nextRespawnCheck;
    private bool registered;

    public static SurvivalSession Current { get; private set; }

    public PrototypePlayerHealth Player { get; private set; }
    public PrototypePlayerController Movement { get; private set; }
    public PrototypeMeleeAttack Combat { get; private set; }
    public PrototypePickupInteractor Interactor { get; private set; }
    public PrototypeResourceInventory Inventory { get; private set; }
    public PrototypeHordeDirector Horde { get; private set; }
    public PrototypeShelterBuilder Shelter { get; private set; }

    public float ElapsedSeconds { get; private set; }
    public int ResourcesGathered { get; private set; }
    public SurvivalInventory Backpack => Inventory.Backpack;

    /// <summary>Short feedback for the player, with the item it refers to when there is one.</summary>
    public event Action<string, ItemId?> MessageShown;

    private void Awake()
    {
        Current = this;
        Player = FindAnyObjectByType<PrototypePlayerHealth>();
        Horde = FindAnyObjectByType<PrototypeHordeDirector>();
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
        Player.gameObject.AddComponent<SurvivorEffects>();
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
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
        for (int i = respawns.Count - 1; i >= 0; i--)
        {
            ResourceNode node = respawns[i].Value;
            if (node == null) { respawns.RemoveAt(i); continue; }
            if (Time.time < respawns[i].Key || !node.CanRespawn(Player.transform.position)) continue;
            respawns.RemoveAt(i);
            node.Respawn(this);
        }
    }

    public void ShowMessage(string message, ItemId? item = null) => MessageShown?.Invoke(message, item);

    /// <summary>Stores a harvest, or reports a full backpack and leaves everything as it was.</summary>
    public bool TryCollect(ItemId item, int amount)
    {
        if (!Backpack.TryAdd(item, amount))
        {
            ShowMessage("Mochila llena. Libera un espacio.");
            return false;
        }
        ResourcesGathered += amount;
        ShowMessage("+" + amount + " " + ItemCatalog.Get(item).Name.ToLowerInvariant(), item);
        return true;
    }

    public void ScheduleRespawn(ResourceNode node, float seconds) =>
        respawns.Add(new KeyValuePair<float, ResourceNode>(Time.time + seconds, node));

    public bool TryEat()
    {
        if (!Player.IsAlive) return false;
        if (Backpack.GetAmount(ItemId.Food) == 0) { ShowMessage("No tienes comida", ItemId.Food); return false; }
        if (!Player.Heal(SurvivorVitals.FoodHealing)) { ShowMessage("Ya tienes la vida completa"); return false; }
        Backpack.TrySpend(ItemId.Food, 1);
        ShowMessage("+" + SurvivorVitals.FoodHealing.ToString("0") + " de vida", ItemId.Food);
        return true;
    }

    public RunResult CurrentResult() => new RunResult
    {
        round = Horde.Round,
        zombiesDefeated = Horde.ZombiesDefeated,
        secondsSurvived = Mathf.FloorToInt(ElapsedSeconds),
        resourcesGathered = ResourcesGathered
    };

    /// <summary>Saves the run once, whether it ended in defeat or was abandoned.</summary>
    public RecordKind FinishRun()
    {
        if (registered) return RecordKind.None;
        registered = true;
        RunRecords records = LoadRecords();
        RecordKind beaten = records.Register(CurrentResult());
        PlayerPrefs.SetString(RecordsKey, JsonUtility.ToJson(records));
        PlayerPrefs.Save();
        return beaten;
    }

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.Save();
    }

    public static RunRecords LoadRecords()
    {
        string json = PlayerPrefs.GetString(RecordsKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return new RunRecords();
        try
        {
            return JsonUtility.FromJson<RunRecords>(json) ?? new RunRecords();
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("Los récords guardados no se pudieron leer y se reinician.");
            return new RunRecords();
        }
    }
}
