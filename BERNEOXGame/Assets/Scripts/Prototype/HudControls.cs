using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Everything the thumbs reach: movement, attack, interact, sprint, dodge, jump and the quickbar.</summary>
public sealed class HudControls : IDisposable
{
    private const int QuickSlots = 6;
    private const float SkipThreshold = 8f;
    private static readonly ItemId[] QuickItems = { ItemId.Knife, ItemId.Bat, ItemId.Axe, ItemId.Pickaxe, ItemId.Hammer, ItemId.Bow, ItemId.Food };

    // The domes darken towards their base, so their colour begins a little lighter than on a flat surface.
    private static readonly Color Dark = BerneoxPalette.Hex(0x54412F).WithAlpha(0.94f), BagTone = BerneoxPalette.Hex(0x8A6A48);
    private static readonly Color AttackTone = Color.Lerp(BerneoxPalette.Flame, BerneoxPalette.Lantern, 0.22f);

    private readonly SurvivalSession session;
    private readonly GameObject root;
    private readonly GameObject actions;
    /// <summary>Around the right thumb.</summary>
    public RectTransform Actions { get; }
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
    private readonly Image jumpIcon;
    private readonly Image sprintLight;
    private readonly QuickSlot[] slots = new QuickSlot[QuickSlots];
    private SurvivalInteractable shownTarget;
    private string shownVerb;
    private bool building;

    public HudControls(RectTransform parent, SurvivalSession session, Action openBackpack, Action toggleBuilding)
    {
        this.session = session;
        RectTransform area = BerneoxUi.CreateRect(parent, "Controls").Fill().Apart(true);
        root = area.gameObject;

        Image pad = HudArt.Layer(area, "hud_pad", "Joystick");
        pad.raycastTarget = true;
        pad.rectTransform.Place(0f, 0f, 28f, 24f, 228f, 228f).Apart(true);
        // A light on the frame says where the survivor is sent, also under the thumb.
        Image heading = HudArt.Layer(pad.transform, "hud_heading", "Heading");
        heading.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        Image glow = BerneoxUi.CreateImage(pad.transform, "Glow", BerneoxUi.Soft, BerneoxPalette.Lantern);
        glow.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 176f, 176f);
        Image knob = HudArt.Layer(pad.transform, "hud_knob", "Knob");
        knob.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 116f, 116f);
        pad.gameObject.AddComponent<PrototypeJoystick>().Configure(knob.rectTransform, 72f, heading, glow);

        RectTransform cluster = BerneoxUi.CreateRect(area, "Actions").Place(1f, 0f, -24f, 24f, 330f, 350f);
        actions = cluster.gameObject;
        Actions = cluster;
        Image attack = CreateAction(cluster, "Attack", "attack", AttackTone, BerneoxPalette.Mist, 0f, 0f, 144f, session.Combat.SetHeld);
        attackIcon = Picture(attack);
        cooldown = HudArt.CreateGauge(attack.transform, "Cooldown", BerneoxPalette.Mist);
        Image sprint = CreateAction(cluster, "Sprint", "run", Dark, BerneoxPalette.Mist, -160f, 2f, 98f, session.Movement.SetSprintHeld);
        sprintLight = HudArt.CreateGauge(sprint.transform, "Running", BerneoxPalette.Lantern);
        sprintLight.enabled = false;

        Image dodge = CreateAction(cluster, "Dodge", "dodge", Dark, BerneoxPalette.Mist, -2f, 154f, 98f, OnDodge);
        dodgeIcon = Picture(dodge);
        dodgeWait = HudArt.CreateGauge(dodge.transform, "Stamina", BerneoxPalette.Breath);

        Image jump = CreateAction(cluster, "Jump", "jump", Dark, BerneoxPalette.Mist, -1f, 262f, 86f, OnJump);
        jumpIcon = Picture(jump);

        Image interact = CreateAction(cluster, "Interact", "hand", BerneoxPalette.Lantern, BerneoxPalette.Night, -122f, 114f, 116f, session.Interactor.SetHeld);
        interactButton = interact.gameObject;
        interactIcon = Picture(interact);
        RectTransform picture = interactIcon.rectTransform;
        picture.anchorMin = new Vector2(0.26f, 0.38f);
        picture.anchorMax = new Vector2(0.74f, 0.86f);
        interactIcon.preserveAspect = true;
        interactLabel = BerneoxUi.CreateText(interact.transform, "Verb", string.Empty, 20, BerneoxPalette.Night, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        interactLabel.rectTransform.Place(0.5f, 0f, 0f, 20f, 112f, 26f);
        interactButton.SetActive(false);

        const float size = 78f;
        const float step = size + 8f;
        RectTransform bar = BerneoxUi.CreateRect(area, "Quickbar").Place(0.5f, 0f, -8f, 22f, step * (QuickSlots + 1), size);
        quickbar = bar.gameObject;
        for (int i = 0; i < QuickSlots; i++) slots[i] = new QuickSlot(bar, i * step, size, Use);
        Image bag = HudArt.CreatePlate(bar, "Backpack", BagTone);
        bag.rectTransform.Place(0f, 0f, QuickSlots * step, 0f, size, size);
        BerneoxUi.CreateIcon(bag.transform, "backpack", BerneoxPalette.Mist).rectTransform.Fill(16f, 15f, 16f, 17f);
        BerneoxUi.MakeButton(bag, openBackpack);

        Image build = HudArt.CreatePlate(area, "Build", Dark);
        buildButton = build.gameObject;
        buildButton.SetActive(Zone.Current.HasCamp);
        build.rectTransform.Place(1f, 1f, -112f, -20f, 172f, 76f);
        BerneoxUi.CreateIcon(build.transform, "build", BerneoxPalette.Lantern).rectTransform.Place(0f, 0.5f, 16f, 0f, 40f, 40f);
        BerneoxUi.CreateText(build.transform, "Label", "Construir", 24, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Fill(64f, 0f, 8f, 0f);
        BerneoxUi.MakeButton(build, toggleBuilding);

        Image horde = HudArt.CreatePlate(area, "Start Horde", Dark);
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
        buildButton.SetActive(!building && Zone.Current.HasCamp);
    }

    public void SetEnabled(bool value) => root.SetActive(value);

    public void Tick()
    {
        float readiness = session.Combat.Readiness;
        cooldown.fillAmount = readiness;
        cooldown.enabled = readiness < 1f;
        if (sprintLight.enabled != session.Movement.IsSprinting) sprintLight.enabled = session.Movement.IsSprinting;
        // The ring fills with the strength that a roll needs.
        float strength = Mathf.Clamp01(session.Movement.CurrentStamina / session.Movement.DodgeStamina);
        dodgeWait.fillAmount = strength;
        dodgeIcon.color = BerneoxPalette.Mist.WithAlpha(strength < 1f ? 0.4f : 1f);
        jumpIcon.color = BerneoxPalette.Mist.WithAlpha(session.Movement.CurrentStamina < session.Movement.JumpStamina ? 0.4f : 1f);
        // Offered only while there is a wait worth skipping.
        bool canSkip = !building && !session.Horde.HordeActive && !session.Horde.Cycle.IsHeld && session.Words.Count == 0 && session.Horde.Cycle.TimeToNextHorde > SkipThreshold;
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

    private void OnJump(bool pressed)
    {
        if (pressed) session.Movement.TryJump();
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
        Image disc = BerneoxUi.CreateDisc(parent, name, icon, fill, tint, name == "Attack" ? 0.6f : 0.46f);
        disc.rectTransform.Place(1f, 0f, x, y, size, size);
        // Scaling from the centre keeps the pressed control under the finger.
        disc.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        disc.rectTransform.anchoredPosition = new Vector2(x - size * 0.5f, y + size * 0.5f);
        HudArt.Dress(disc);
        disc.gameObject.AddComponent<HoldButton>().Changed += held;
        disc.gameObject.AddComponent<HudRipple>().Configure(BerneoxPalette.Lantern);
        return disc;
    }

    /// <summary>The drawing in the middle of a round control, over its frame.</summary>
    private static Image Picture(Image disc) => disc.transform.GetChild(1).GetComponent<Image>();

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
            frame = HudArt.CreatePlate(parent, "Slot", Dark);
            frame.rectTransform.Place(0f, 0f, x, 0f, size, size);
            picture = BerneoxUi.CreateImage(frame.transform, "Picture", null, Color.white);
            picture.preserveAspect = true;
            picture.rectTransform.Fill(12f, 9f, 12f, 16f);
            badge = BerneoxUi.CreateText(frame.transform, "Amount", string.Empty, 21, BerneoxPalette.Mist, TextAnchor.LowerRight, UiWeight.SemiBold);
            badge.rectTransform.Fill(0f, 0f, 11f, 8f);
            Image back = BerneoxUi.CreateImage(frame.transform, "Condition", null, BerneoxPalette.Outline);
            back.rectTransform.Place(0.5f, 0f, 0f, 10f, size - 34f, 5f);
            conditionBack = back.gameObject;
            conditionColor = BerneoxUi.CreateImage(back.transform, "Left", null, BerneoxPalette.Moss);
            condition = conditionColor.rectTransform.Fill();
            mark = HudArt.CreateEdge(frame.transform, "In Hand").gameObject;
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
            frame.color = inHand ? BagTone : Dark;
        }

        public void Clear()
        {
            button.interactable = false;
            picture.enabled = false;
            badge.text = string.Empty;
            conditionBack.SetActive(false);
            mark.SetActive(false);
            frame.color = Dark.WithAlpha(0.5f);
        }
    }
}
