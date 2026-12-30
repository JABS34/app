using System.Collections.Generic;
using Berneox.Survival;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interface of a run. It owns which screen is on top; every part of the screen lives in
/// its own class and only reads the session.
/// </summary>
public sealed class PrototypeCombatHud : MonoBehaviour
{
    public const string HubScene = "BERNEOXHub";
    /// <summary>With less than this it is quicker to start again than to decide anything.</summary>
    private const float WorthGoingOnSeconds = 45f;
    // The fall is seen before anything is asked.
    private const float OfferDelay = 1.6f;
    // The panel is drawn for the 1080 units of an upright page.
    private const float OfferScale = 0.66f;
    // The forest is seen first, and the last blow is enjoyed before anything covers it.
    private const float FirstChoiceDelay = 1.1f, ChoiceDelay = 0.35f;
    /// <summary>Nobody is hurt just after choosing, before the eyes are back in the forest.</summary>
    private const float ProtectionAfterChoice = 1f;

    private SurvivalSession session;
    private HudStatus status;
    private HudWorld world;
    private HudControls controls;
    private HudBuildBar buildBar;
    private HudBackpack backpack;
    private HudMenus menus;
    private HudBoons boons;
    private HudSight sight;
    private HudDuel duel;
    private HudStory story;
    private HudMap map;
    private RectTransform pauseRect;
    private bool announced;
    private UiSparks sparks;
    private BoonPanel choosing;
    private float chooseAt;
    private RectTransform safe;
    private readonly SecondChance chance = new SecondChance();
    private GoOnPanel offered;
    private float offerAt = -1f;

    private void Start()
    {
        session = SurvivalSession.Current;
        if (session == null || !session.enabled)
        {
            Debug.LogError("La interfaz de Zombie Survival necesita una sesión activa en la escena.");
            enabled = false;
            return;
        }

        RectTransform canvas = BerneoxUi.CreateCanvas("Zombie Survival HUD", new Vector2(1280f, 720f), 10);
        Image vignette = BerneoxUi.CreateImage(canvas, "Damage Vignette", BerneoxUi.Vignette, BerneoxPalette.Ember.WithAlpha(0f));
        vignette.rectTransform.Fill();
        safe = BerneoxUi.CreateSafeArea(canvas);

        world = new HudWorld(safe, session, OpenMap);
        status = new HudStatus(safe, session, vignette);
        controls = new HudControls(safe, session, OpenBackpack, ToggleBuilding);
        boons = new HudBoons(safe, controls.Actions, session, world);
        sight = new HudSight(safe, session);
        buildBar = new HudBuildBar(safe, session, () => session.Shelter.End());
        backpack = new HudBackpack(safe, session, CloseOverlay);
        duel = new HudDuel(safe, session, ReturnToHub);
        story = new HudStory(safe, session, world, NextChapter, ReturnToHub);
        map = new HudMap(safe, session, world, CloseOverlay);
        menus = new HudMenus(safe, session, duel, CloseOverlay, Restart, ReturnToHub);
        Image pauseDisc = BerneoxUi.CreateDisc(safe, "Pause", "pause", BerneoxPalette.Hex(0x54412F).WithAlpha(0.94f), BerneoxPalette.Mist, 0.42f);
        HudArt.Dress(pauseDisc);
        Button pause = BerneoxUi.MakeButton(pauseDisc, OpenPause);
        pauseRect = ((RectTransform)pause.transform).Place(1f, 1f, -24f, -20f, 76f, 76f);
        pause.transform.SetSiblingIndex(0);

        session.Shelter.ModeChanged += RefreshMode;
        session.Player.Defeated += OnDefeated;
        PrototypeCraftingStation.Opened += OnWorkbenchOpened;
        RefreshMode();
        sparks = UiSparks.Create("Boon Sparks", new Vector2(1280f, 720f), 12);
        chooseAt = Time.time + FirstChoiceDelay;
        RewardedAds.Prepare();
    }

    private void OnDestroy()
    {
        PrototypeCraftingStation.Opened -= OnWorkbenchOpened;
        if (session != null && session.Shelter != null) session.Shelter.ModeChanged -= RefreshMode;
        if (session != null && session.Player != null) session.Player.Defeated -= OnDefeated;
        controls?.Dispose();
        boons?.Dispose();
        sight?.Dispose();
        status?.Dispose();
        world?.Dispose();
        backpack?.Dispose();
        buildBar?.Dispose();
        story?.Dispose();
        DuelLink.Leave();
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (SceneCurtain.IsBusy) return;
        status.Tick();
        world.Tick();
        boons.Tick();
        story.Tick();
        sight.Tick();
        menus.Tick();
        duel.Tick(menus.HasResults);
        if (offerAt >= 0f && Time.unscaledTime >= offerAt) Offer();
        if (!announced)
        {
            announced = true;
            // Nothing that does not belong here is seen, not even if somebody speaks in the very first moment.
            controls.Tick();
            story.Announce();
        }
        if (!IsPaused && story.IsDue && session.Player.IsAlive && !SlowMotion.IsOn) story.OpenNext();
        if (!IsPaused)
        {
            ConsiderBoons();
            controls.Tick();
            buildBar.Tick();
        }
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        // Android sends its back gesture as Escape.
        if (keyboard.escapeKey.wasPressedThisFrame) GoBack();
        if (keyboard.iKey.wasPressedThisFrame && !IsPaused) OpenBackpack();
        if (keyboard.bKey.wasPressedThisFrame && !IsPaused) ToggleBuilding();
        if (keyboard.mKey.wasPressedThisFrame) { if (map.IsOpen) CloseOverlay(); else OpenMap(); }
        if (keyboard.vKey.wasPressedThisFrame && !IsPaused) PrototypeFollowCamera.Swap();
    }

    private void OnApplicationPause(bool paused)
    {
        // While the forest is still being raised the time is stopped already.
        if (paused && session != null && !SceneCurtain.IsBusy && !IsPaused && session.Player.IsAlive) OpenPause();
    }

    private bool IsPaused => backpack.IsOpen || menus.IsOpen || offered != null || choosing != null || duel.IsWaiting || story.IsOpen || map.IsOpen;

    private void GoBack()
    {
        if (SceneCurtain.IsBusy || DuelCard.Close()) return;
        if (duel.IsWaiting) ReturnToHub();
        else if (offered != null) offered.GiveUp();
        else if (choosing != null) choosing.Pass();
        else if (menus.IsOpen) menus.GoBack();
        else if (story.IsOpen) story.GoBack();
        else if (map.IsOpen) CloseOverlay();
        else if (backpack.IsOpen) CloseOverlay();
        else if (session.Shelter.IsBuilding) session.Shelter.End();
        else OpenPause();
    }

    private void OpenBackpack()
    {
        if (!session.Player.IsAlive || choosing != null || story.IsOpen || map.IsOpen) return;
        session.Shelter.End();
        backpack.Open();
        Time.timeScale = 0f;
    }

    /// <summary>With enough experience, everything stops for a choice.</summary>
    private void ConsiderBoons()
    {
        if (session.Boons.Owed == 0)
        {
            if (Time.time > chooseAt) chooseAt = Time.time + ChoiceDelay;
            return;
        }
        if (Time.time < chooseAt || !session.Player.IsAlive || SlowMotion.IsOn || session.Shelter.IsBuilding) return;
        if (session.Boons.TryHealInstead())
        {
            session.Player.Heal(BoonSet.HealingWithoutBoons);
            session.ShowMessage("Descansas un momento", ItemId.Food);
            return;
        }
        Time.timeScale = 0f;
        choosing = BoonPanel.Open(safe, session, sparks, pauseRect, () =>
        {
            choosing = null;
            chooseAt = Time.time + ChoiceDelay;
            session.Player.Protect(ProtectionAfterChoice);
            Time.timeScale = 1f;
        });
    }

    private void OnWorkbenchOpened() => OpenBackpack();

    private void OpenMap()
    {
        if (IsPaused || !session.Player.IsAlive || session.Shelter.IsBuilding) return;
        map.Open();
        Time.timeScale = 0f;
    }

    /// <summary>After the last chapter comes the run without an end.</summary>
    private void NextChapter()
    {
        if (SceneCurtain.IsBusy) return;
        BerneoxStory.GoToNext();
        SceneCurtain.Go(SceneManager.GetActiveScene().name, BerneoxPalette.Night, SceneCurtain.Opening.Eyes);
    }

    private void OpenPause()
    {
        // The forest is already stopped while choosing, and choosing would set it going behind the menu.
        if (!session.Player.IsAlive || choosing != null || story.IsOpen || map.IsOpen) return;
        menus.OpenPause();
        Time.timeScale = 0f;
    }

    private void CloseOverlay()
    {
        backpack.Close();
        menus.Close();
        map.Close();
        Time.timeScale = 1f;
    }

    private void ToggleBuilding()
    {
        if (session.Shelter.IsBuilding) session.Shelter.End();
        else if (session.Player.IsAlive) session.Shelter.Begin();
    }

    private void RefreshMode()
    {
        controls.SetBuilding(session.Shelter.IsBuilding);
        status.SetBuilding(session.Shelter.IsBuilding);
        buildBar.SetVisible(session.Shelter.IsBuilding);
    }

    private void OnDefeated()
    {
        session.Shelter.End();
        controls.SetEnabled(false);
        duel.Finish();
        if (session.ElapsedSeconds < WorthGoingOnSeconds || !HasOffer)
        {
            ShowResults();
            return;
        }
        session.KeepUnfinished();
        offerAt = Time.unscaledTime + OfferDelay;
    }

    /// <summary>Nobody pays to win against somebody else.</summary>
    private bool HasOffer => !duel.IsDuel && chance.HasOffer(RewardedAds.IsReady, BerneoxWallet.Current.Balance);

    private void Offer()
    {
        offerAt = -1f;
        if (!HasOffer)
        {
            ShowResults();
            return;
        }
        Time.timeScale = 0f;
        HordeCycle cycle = session.Horde.Cycle;
        bool fighting = cycle.Phase == HordePhase.Horde;
        string detail = cycle.IsHeld && !fighting ? session.Story.Run.Title + "." : !fighting ? "La horda " + (cycle.Round + 1) + " llega en " + HudFormat.Clock(cycle.TimeToNextHorde) + "."
            : (cycle.Remaining == 1 ? "Queda 1 zombi" : "Quedan " + cycle.Remaining + " zombis") + " de la horda " + cycle.Round + ".";
        float share = cycle.IsHeld && !fighting ? (float)session.Story.Run.GoalIndex / session.Story.Chapter.Goals.Length : fighting ? 1f - (float)cycle.Remaining / Mathf.Max(1, cycle.Plan.Total) : 1f - cycle.TimeToNextHorde / Mathf.Max(1f, cycle.PhaseDuration);
        offered = GoOnPanel.Open(safe, new GoOnOffer
        {
            Title = "¿Te levantas?", Detail = detail + (session.Story != null ? " Sigues en el mismo lugar." : " Conservas la mochila y el refugio."), Picture = "heart", Share = Mathf.Clamp01(share),
            GoOn = () =>
            {
                Time.timeScale = 1f;
                controls.SetEnabled(true);
                session.GetUp();
            },
            GiveUp = () =>
            {
                Time.timeScale = 1f;
                ShowResults();
            }
        }, chance, BerneoxTheme.Dark, null, OfferScale, false);
    }

    private void ShowResults() => menus.ShowResults(session.CurrentResult(), session.FinishRun(), GoOnPanel.Told(chance), PlayerProgress.PrizeNote(out _));

    private void Restart()
    {
        // The game stays stopped under the curtain: nobody is attacked while leaving.
        if (SceneCurtain.IsBusy) return;
        session.FinishRun();
        if (duel.Repeats) duel.Repeat();
        SceneCurtain.Go(SceneManager.GetActiveScene().name, BerneoxPalette.Night, SceneCurtain.Opening.Eyes);
    }

    private void ReturnToHub()
    {
        // The game stays stopped under the curtain: nobody is attacked while leaving.
        if (SceneCurtain.IsBusy) return;
        session.FinishRun();
        SceneCurtain.Go(HubScene, BerneoxPalette.Night);
    }
}

/// <summary>Icons and wording shared by the panels of the run.</summary>
public static class HudFormat
{
    public static string Icon(ItemId item) => "Item_" + item;
    public static string Icon(ShelterPieceType piece) => "Shelter_" + piece;

    public static string Clock(float seconds)
    {
        int whole = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return whole / 60 + ":" + (whole % 60).ToString("00");
    }

    /// <summary>Icon plus "have / need" for each material.</summary>
    public static void Costs(RectTransform row, IReadOnlyList<ItemCost> costs, List<CostLabel> labels)
    {
        float x = 0f;
        foreach (ItemCost cost in costs)
        {
            BerneoxUi.CreateIcon(row, Icon(cost.Item), Color.white).rectTransform.Place(0f, 0.5f, x, 0f, 32f, 32f);
            Text amount = BerneoxUi.CreateText(row, "Cost", string.Empty, 21, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
            amount.rectTransform.Place(0f, 0.5f, x + 35f, 0f, 62f, 30f);
            labels.Add(new CostLabel(cost, amount, true));
            x += 98f;
        }
    }

    public readonly struct CostLabel
    {
        private readonly ItemCost cost;
        private readonly Text label;
        private readonly bool showOwned;

        public CostLabel(ItemCost cost, Text label, bool showOwned)
        {
            this.cost = cost;
            this.label = label;
            this.showOwned = showOwned;
        }

        public void Refresh(SurvivalInventory backpack)
        {
            int owned = backpack.GetAmount(cost.Item);
            label.text = showOwned ? Mathf.Min(owned, 99) + "/" + cost.Amount : cost.Amount.ToString();
            label.color = owned >= cost.Amount ? BerneoxPalette.Mist : BerneoxPalette.EmberInk;
        }
    }
}
