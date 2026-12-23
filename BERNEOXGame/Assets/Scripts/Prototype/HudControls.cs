using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Everything the thumbs reach: movement, attack, interact, sprint, dodge and the quickbar.</summary>
public sealed class HudControls : IDisposable
{
    private const int QuickSlots = 6;
    private const float SkipThreshold = 8f;
    private static readonly ItemId[] QuickItems = { ItemId.Knife, ItemId.Bat, ItemId.Axe, ItemId.Hammer, ItemId.Bow, ItemId.Food };

    private readonly SurvivalSession session;
    private readonly GameObject root;
    private readonly GameObject actions;
    private readonly GameObject quickbar;
    private readonly GameObject buildButton;
    private readonly GameObject hordeButton;
    private readonly Image attackIcon;
    private readonly Image cooldown;
    private readonly GameObject interactButton;
    private readonly Text interactLabel;
    private readonly Image interactIcon;
    private readonly Image dodgeIcon;
    private readonly Image dodgeWait;
    private readonly QuickSlot[] slots = new QuickSlot[QuickSlots];
    private SurvivalInteractable shownTarget;
    private string shownVerb;
    private bool building;

    public HudControls(RectTransform parent, SurvivalSession session, Action openBackpack, Action toggleBuilding)
    {
        this.session = session;
        RectTransform area = BerneoxUi.CreateRect(parent, "Controls").Fill();
        root = area.gameObject;

        Image pad = BerneoxUi.CreateImage(area, "Joystick", BerneoxUi.Circle, BerneoxPalette.Night.WithAlpha(0.5f));
        pad.raycastTarget = true;
        pad.rectTransform.Place(0f, 0f, 34f, 30f, 216f, 216f);
        BerneoxUi.CreateImage(pad.transform, "Rim", BerneoxUi.Ring, BerneoxPalette.Mist.WithAlpha(0.4f)).rectTransform.Fill();
        Image knob = BerneoxUi.CreateImage(pad.transform, "Knob", BerneoxUi.Circle, BerneoxPalette.Mist.WithAlpha(0.72f));
        knob.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 88f, 88f);
        pad.gameObject.AddComponent<PrototypeJoystick>().Configure(knob.rectTransform, 74f);

        RectTransform cluster = BerneoxUi.CreateRect(area, "Actions").Place(1f, 0f, -24f, 24f, 330f, 300f);
        actions = cluster.gameObject;
        Image attack = CreateAction(cluster, "Attack", "attack", BerneoxPalette.Flame, BerneoxPalette.Mist, 0f, 0f, 144f, session.Combat.SetHeld);
        attackIcon = attack.transform.GetChild(0).GetComponent<Image>();
        cooldown = BerneoxUi.CreateImage(attack.transform, "Cooldown", BerneoxUi.Ring, BerneoxPalette.Mist);
        cooldown.rectTransform.Fill();
        cooldown.type = Image.Type.Filled;
        cooldown.fillMethod = Image.FillMethod.Radial360;
        cooldown.fillOrigin = (int)Image.Origin360.Top;
        CreateAction(cluster, "Sprint", "run", BerneoxPalette.Night.WithAlpha(0.82f), BerneoxPalette.Mist, -164f, 4f, 92f, session.Movement.SetSprintHeld);

        Image dodge = CreateAction(cluster, "Dodge", "dodge", BerneoxPalette.Night.WithAlpha(0.82f), BerneoxPalette.Mist, -2f, 156f, 92f, OnDodge);
        dodgeIcon = dodge.transform.GetChild(0).GetComponent<Image>();
        dodgeWait = BerneoxUi.CreateImage(dodge.transform, "Stamina", BerneoxUi.Ring, BerneoxPalette.Breath);
        dodgeWait.rectTransform.Fill();
        dodgeWait.type = Image.Type.Filled;
        dodgeWait.fillMethod = Image.FillMethod.Radial360;
        dodgeWait.fillOrigin = (int)Image.Origin360.Top;

        Image interact = CreateAction(cluster, "Interact", "hand", BerneoxPalette.Lantern, BerneoxPalette.Night, -124f, 116f, 112f, session.Interactor.SetHeld);
        interactButton = interact.gameObject;
        RectTransform picture = (RectTransform)interact.transform.GetChild(0);
        picture.anchorMin = new Vector2(0.26f, 0.38f);
        picture.anchorMax = new Vector2(0.74f, 0.86f);
        interactIcon = picture.GetComponent<Image>();
        interactIcon.preserveAspect = true;
        interactLabel = BerneoxUi.CreateText(interact.transform, "Verb", string.Empty, 20, BerneoxPalette.Night, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        interactLabel.rectTransform.Place(0.5f, 0f, 0f, 18f, 112f, 26f);
        interactButton.SetActive(false);

        const float size = 78f;
        const float step = size + 8f;
        RectTransform bar = BerneoxUi.CreateRect(area, "Quickbar").Place(0.5f, 0f, -8f, 22f, step * (QuickSlots + 1), size);
        quickbar = bar.gameObject;
        for (int i = 0; i < QuickSlots; i++) slots[i] = new QuickSlot(bar, i * step, size, Use);
        Image bag = BerneoxUi.CreatePanel(bar, "Backpack", BerneoxPalette.Selected, 16f);
        bag.rectTransform.Place(0f, 0f, QuickSlots * step, 0f, size, size);
        BerneoxUi.CreateIcon(bag.transform, "backpack", BerneoxPalette.Mist).rectTransform.Fill(15f, 15f, 15f, 15f);
        BerneoxUi.MakeButton(bag, openBackpack);

        Image build = BerneoxUi.CreatePanel(area, "Build", BerneoxPalette.Night.WithAlpha(0.82f), 20f);
        buildButton = build.gameObject;
        build.rectTransform.Place(1f, 1f, -112f, -20f, 172f, 76f);
        BerneoxUi.CreateIcon(build.transform, "build", BerneoxPalette.Lantern).rectTransform.Place(0f, 0.5f, 16f, 0f, 40f, 40f);
        BerneoxUi.CreateText(build.transform, "Label", "Construir", 24, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Fill(64f, 0f, 8f, 0f);
        BerneoxUi.MakeButton(build, toggleBuilding);

        Image horde = BerneoxUi.CreatePanel(area, "Start Horde", BerneoxPalette.Night.WithAlpha(0.82f), 20f);
        hordeButton = horde.gameObject;
        horde.rectTransform.Place(1f, 1f, -292f, -20f, 170f, 76f);
        BerneoxUi.CreateIcon(horde.transform, "moon", BerneoxPalette.Ember).rectTransform.Place(0f, 0.5f, 14f, 0f, 32f, 32f);
        BerneoxUi.CreateText(horde.transform, "Label", "Horda ya", 24, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Fill(54f, 0f, 6f, 0f);
        BerneoxUi.MakeButton(horde, () => session.Horde.StartNow());

        session.Backpack.Changed += RefreshQuickbar;
        session.Combat.EquipmentChanged += RefreshQuickbar;
        RefreshQuickbar();
    }

    public void Dispose()
    {
        if (session.Inventory != null) session.Backpack.Changed -= RefreshQuickbar;
        if (session.Combat != null) session.Combat.EquipmentChanged -= RefreshQuickbar;
    }

    public void SetBuilding(bool value)
    {
        building = value;
        actions.SetActive(!building);
        quickbar.SetActive(!building);
        buildButton.SetActive(!building);
    }

    public void SetEnabled(bool value) => root.SetActive(value);

    public void Tick()
    {
        float readiness = session.Combat.Readiness;
        cooldown.fillAmount = readiness;
        cooldown.enabled = readiness < 1f;
        // The ring fills with the strength that a roll needs.
        float strength = Mathf.Clamp01(session.Movement.CurrentStamina / PrototypePlayerController.DodgeCost);
        dodgeWait.fillAmount = strength;
        dodgeIcon.color = BerneoxPalette.Mist.WithAlpha(strength < 1f ? 0.4f : 1f);
        // Offered only while there is a wait worth skipping.
        bool canSkip = !building && !session.Horde.HordeActive && session.Horde.Cycle.TimeToNextHorde > SkipThreshold;
        if (hordeButton.activeSelf != canSkip) hordeButton.SetActive(canSkip);

        SurvivalInteractable target = session.Interactor.Target;
        string verb = target != null ? target.Verb : null;
        if (target == shownTarget && verb == shownVerb) return;
        shownTarget = target;
        shownVerb = verb;
        interactButton.SetActive(target != null);
        if (target == null) return;
        interactLabel.text = verb;
        string icon = target.Icon;
        interactIcon.SetIcon(icon);
        UiMotion.Beat(interactIcon.rectTransform, 0.2f, 0.24f);
        // Drawn things keep their colours; the plain symbols take the colour of the text.
        interactIcon.color = icon.StartsWith("Item_", StringComparison.Ordinal) ? Color.white : BerneoxPalette.Night;
    }

    private void OnDodge(bool pressed)
    {
        if (pressed) session.Movement.TryDodge();
    }

    private void Use(ItemId item)
    {
        if (item == ItemId.Food) session.TryEat();
        else session.Combat.Equip(item);
    }

    private void RefreshQuickbar()
    {
        int used = 0;
        foreach (ItemId item in QuickItems)
        {
            int amount = session.Backpack.GetAmount(item);
            if (amount == 0) continue;
            bool weapon = ItemCatalog.IsWeapon(item);
            int badge = item == ItemId.Food ? amount : item == ItemId.Bow ? session.Backpack.GetAmount(ItemId.Arrow) : -1;
            slots[used++].Show(item, badge, weapon ? session.Backpack.GetWeaponCondition(item) : -1f, session.Combat.Equipped == item);
        }
        for (int i = used; i < QuickSlots; i++) slots[i].Clear();
        attackIcon.SetIcon(session.Combat.Equipped.HasValue ? HudFormat.Icon(session.Combat.Equipped.Value) : "attack");
        attackIcon.color = session.Combat.Equipped.HasValue ? Color.white : BerneoxPalette.Mist;
    }

    private static Image CreateAction(Transform parent, string name, string icon, Color fill, Color tint, float x, float y, float size, Action<bool> held)
    {
        Image disc = BerneoxUi.CreateDisc(parent, name, icon, fill, tint, name == "Attack" ? 0.66f : 0.5f);
        disc.rectTransform.Place(1f, 0f, x, y, size, size);
        // Scaling from the centre keeps the pressed control under the finger.
        disc.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        disc.rectTransform.anchoredPosition = new Vector2(x - size * 0.5f, y + size * 0.5f);
        disc.gameObject.AddComponent<HoldButton>().Changed += held;
        return disc;
    }

    /// <summary>One weapon or the food: icon, amount, condition and whether it is in hand.</summary>
    private sealed class QuickSlot
    {
        private readonly Image frame;
        private readonly Image picture;
        private readonly Text badge;
        private readonly RectTransform condition;
        private readonly Image conditionColor;
        private readonly GameObject conditionBack;
        private readonly GameObject mark;
        private readonly Button button;
        private ItemId item;

        public QuickSlot(Transform parent, float x, float size, Action<ItemId> use)
        {
            frame = BerneoxUi.CreatePanel(parent, "Slot", BerneoxPalette.Night.WithAlpha(0.8f), 16f);
            frame.rectTransform.Place(0f, 0f, x, 0f, size, size);
            picture = BerneoxUi.CreateImage(frame.transform, "Picture", null, Color.white);
            picture.preserveAspect = true;
            picture.rectTransform.Fill(9f, 7f, 9f, 13f);
            badge = BerneoxUi.CreateText(frame.transform, "Amount", string.Empty, 21, BerneoxPalette.Mist, TextAnchor.LowerRight, UiWeight.SemiBold);
            badge.rectTransform.Fill(0f, 0f, 9f, 5f);
            Image back = BerneoxUi.CreateImage(frame.transform, "Condition", null, BerneoxPalette.Outline);
            back.rectTransform.Place(0.5f, 0f, 0f, 7f, size - 26f, 5f);
            conditionBack = back.gameObject;
            conditionColor = BerneoxUi.CreateImage(back.transform, "Left", null, BerneoxPalette.Moss);
            condition = conditionColor.rectTransform.Fill();
            Image dot = BerneoxUi.CreateImage(frame.transform, "In Hand", BerneoxUi.Circle, BerneoxPalette.Lantern);
            dot.rectTransform.Place(1f, 1f, -7f, -7f, 14f, 14f);
            mark = dot.gameObject;
            button = BerneoxUi.MakeButton(frame, () => use(item));
        }

        public void Show(ItemId value, int amount, float quality, bool inHand)
        {
            // What enters the bar, and what is taken in hand, says so.
            if (!button.interactable || item != value || inHand && !mark.activeSelf) UiMotion.Beat(picture.rectTransform, 0.24f, 0.28f);
            item = value;
            button.interactable = true;
            picture.SetIcon(HudFormat.Icon(value));
            badge.text = amount >= 0 ? amount.ToString() : string.Empty;
            conditionBack.SetActive(quality >= 0f && amount < 0);
            condition.anchorMax = new Vector2(Mathf.Clamp01(quality), 1f);
            conditionColor.color = quality > 0.3f ? BerneoxPalette.Moss : BerneoxPalette.Ember;
            mark.SetActive(inHand);
            frame.color = inHand ? BerneoxPalette.Raised : BerneoxPalette.Night.WithAlpha(0.8f);
        }

        public void Clear()
        {
            button.interactable = false;
            picture.enabled = false;
            badge.text = string.Empty;
            conditionBack.SetActive(false);
            mark.SetActive(false);
            frame.color = BerneoxPalette.Night.WithAlpha(0.45f);
        }
    }
}
