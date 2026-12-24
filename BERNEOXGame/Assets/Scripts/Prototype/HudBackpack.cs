using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Backpack and crafting on one screen, so materials and recipes are seen together.</summary>
public sealed class HudBackpack : IDisposable
{
    private const int Columns = 4;
    private const float SlotSize = 98f;
    private const float SlotGap = 9f;

    private readonly SurvivalSession session;
    private readonly GameObject root;
    private readonly SlotView[] slots = new SlotView[SurvivalInventory.SlotCount];
    private readonly List<RecipeRow> recipes = new List<RecipeRow>();
    private readonly Text selectionName;
    private readonly Text selectionDetail;
    private readonly Button useButton;
    private readonly Text useLabel;
    private readonly Button repairButton;
    private readonly Button dropButton;
    private readonly Text feedback;
    private readonly Text benchNote;
    private int selected;
    private bool nearBench;

    public bool IsOpen => root.activeSelf;

    public HudBackpack(RectTransform parent, SurvivalSession session, Action close)
    {
        this.session = session;
        RectTransform card = BerneoxUi.CreateDialog(parent, "Backpack Screen", 1130f, 668f, out root);
        BerneoxUi.CreateText(card, "Title", "Mochila", 34, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Place(0f, 1f, 30f, -16f, 300f, 52f);
        BerneoxUi.CreateText(card, "Craft Title", "Fabricar", 34, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Place(0f, 1f, 492f, -16f, 200f, 52f);
        benchNote = BerneoxUi.CreateText(card, "Bench", string.Empty, 21, BerneoxPalette.Dim, TextAnchor.MiddleLeft);
        benchNote.rectTransform.Place(0f, 1f, 634f, -18f, 400f, 52f);
        Image closeSurface = BerneoxUi.CreateDisc(card, "Close", "close", BerneoxPalette.Raised, BerneoxPalette.Mist, 0.4f);
        closeSurface.rectTransform.Place(1f, 1f, -10f, -4f, 72f, 72f);
        BerneoxUi.MakeButton(closeSurface, close);

        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            float x = 30f + i % Columns * (SlotSize + SlotGap);
            float y = -80f - i / Columns * (SlotSize + SlotGap);
            slots[i] = new SlotView(card, x, y, SlotSize, () => Select(index));
        }

        const float left = 30f;
        const float width = Columns * (SlotSize + SlotGap) - SlotGap;
        RectTransform details = BerneoxUi.CreateRect(card, "Selection").Place(0f, 0f, left, 22f, width, 226f);
        selectionName = BerneoxUi.CreateText(details, "Name", string.Empty, 27, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        selectionName.rectTransform.Row(0f, 36f);
        selectionDetail = BerneoxUi.CreateText(details, "Detail", string.Empty, 21, BerneoxPalette.Dim, TextAnchor.UpperLeft);
        selectionDetail.rectTransform.Row(38f, 54f);
        useButton = BerneoxUi.CreateButton(details, "Usar", BerneoxPalette.Flame, BerneoxPalette.Night, UseSelected, 22);
        ((RectTransform)useButton.transform).Place(0f, 0f, 0f, 50f, (width - 16f) / 3f, 78f);
        useLabel = useButton.GetComponentInChildren<Text>();
        repairButton = BerneoxUi.CreateButton(details, "Reparar", BerneoxPalette.Raised, BerneoxPalette.Mist, RepairSelected, 22);
        ((RectTransform)repairButton.transform).Place(0.5f, 0f, 0f, 50f, (width - 16f) / 3f, 78f);
        dropButton = BerneoxUi.CreateButton(details, "Soltar", BerneoxPalette.Raised, BerneoxPalette.Mist, DropSelected, 22);
        ((RectTransform)dropButton.transform).Place(1f, 0f, 0f, 50f, (width - 16f) / 3f, 78f);
        feedback = BerneoxUi.CreateText(details, "Feedback", string.Empty, 21, BerneoxPalette.Lantern, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        feedback.rectTransform.Place(0f, 0f, 0f, 0f, width, 40f);

        float top = 80f;
        foreach (Recipe recipe in RecipeBook.All)
        {
            recipes.Add(new RecipeRow(card, 492f, top, 608f, 86f, recipe, Craft));
            top += 94f;
        }

        session.Backpack.Changed += OnBackpackChanged;
        root.SetActive(false);
    }

    public void Dispose()
    {
        if (session.Inventory != null) session.Backpack.Changed -= OnBackpackChanged;
    }

    public void Open()
    {
        nearBench = PrototypeCraftingStation.IsNear(session.Player.transform.position);
        benchNote.text = nearBench ? "Estás junto al banco de trabajo" : "Acércate al banco para las recetas avanzadas";
        benchNote.color = nearBench ? BerneoxPalette.Moss : BerneoxPalette.Dim;
        feedback.text = string.Empty;
        root.SetActive(true);
        if (session.Backpack.GetSlot(selected).IsEmpty) selected = 0;
        // A broken weapon is the most likely reason to be here: its repair is one touch away.
        for (int i = 0; i < slots.Length; i++)
        {
            ItemStack stack = session.Backpack.GetSlot(i);
            if (stack.IsEmpty || !ItemCatalog.IsWeapon(stack.Item) || stack.Durability > 0) continue;
            selected = i;
            break;
        }
        Refresh();
    }

    public void Close() => root.SetActive(false);

    private void OnBackpackChanged()
    {
        if (IsOpen) Refresh();
    }

    private void Select(int index)
    {
        selected = index;
        feedback.text = string.Empty;
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < slots.Length; i++) slots[i].Show(session.Backpack.GetSlot(i), i == selected);
        foreach (RecipeRow row in recipes) row.Refresh(session.Backpack, nearBench);

        ItemStack stack = session.Backpack.GetSlot(selected);
        ItemDefinition item = stack.IsEmpty ? null : ItemCatalog.Get(stack.Item);
        selectionName.text = item == null ? "Espacio vacío" : item.Name;
        selectionDetail.text = item == null ? "Lo que recojas aparecerá aquí." : Describe(stack, item);
        bool usable = item != null && (item.IsWeapon || item.Id == ItemId.Food);
        useButton.gameObject.SetActive(usable);
        if (usable) useLabel.text = item.Id == ItemId.Food ? "Comer" : session.Combat.Equipped == item.Id ? "En la mano" : "Equipar";
        dropButton.gameObject.SetActive(item != null);
        repairButton.gameObject.SetActive(item != null && item.IsWeapon && stack.Durability < item.Weapon.Durability);
    }

    private static string Describe(ItemStack stack, ItemDefinition item)
    {
        if (item.IsWeapon)
            return "Daño " + item.Weapon.Damage.ToString("0") + ", estado " + Mathf.CeilToInt(100f * stack.Durability / item.Weapon.Durability)
                + " %\n" + (item.Weapon.IsRanged ? "Dispara a distancia y gasta flechas." : "Reparar cuesta la mitad de sus materiales.");
        switch (item.Id)
        {
            case ItemId.Food: return "Recupera " + SurvivorVitals.FoodHealing.ToString("0") + " de vida.";
            case ItemId.Arrow: return "Munición del arco.";
            case ItemId.Wood: return "De los árboles. Sirve para casi todo.";
            case ItemId.Stone: return "De las rocas del bosque.";
            case ItemId.Fiber: return "De los arbustos secos.";
            default: return "Del coche quemado y de algunos zombis.";
        }
    }

    private void UseSelected()
    {
        ItemStack stack = session.Backpack.GetSlot(selected);
        if (stack.IsEmpty) return;
        if (stack.Item == ItemId.Food)
        {
            Say(session.TryEat() ? "Recuperaste vida" : "Ya tienes la vida completa");
            return;
        }
        Say(session.Combat.Equip(stack.Item) ? ItemCatalog.Get(stack.Item).Name + " en la mano" : "Está rota. Repárala primero.");
        Refresh();
    }

    private void RepairSelected()
    {
        ItemStack stack = session.Backpack.GetSlot(selected);
        if (!stack.IsEmpty) Report(session.Backpack.TryRepairWeapon(stack.Item, nearBench), "Reparación lista");
    }

    private void DropSelected()
    {
        ItemStack stack = session.Backpack.GetSlot(selected);
        if (session.TryDrop(selected)) Say(ItemCatalog.Get(stack.Item).Name + " en el suelo, delante de ti");
        Refresh();
    }

    private void Craft(Recipe recipe)
    {
        CraftResult result = session.Backpack.TryCraft(recipe, nearBench);
        string name = ItemCatalog.Get(recipe.Product).Name;
        if (result == CraftResult.Crafted && ItemCatalog.IsWeapon(recipe.Product)) session.Combat.Equip(recipe.Product);
        Report(result, recipe.Amount > 1 ? "+" + recipe.Amount + " flechas" : name + " en la mano");
    }

    private void Report(CraftResult result, string success)
    {
        BerneoxSound.Play(result == CraftResult.Crafted ? Sfx.Craft : Sfx.Denied, 0.7f);
        switch (result)
        {
            case CraftResult.Crafted: Say(success); break;
            case CraftResult.MissingMaterials: Say("Te faltan materiales"); break;
            case CraftResult.NeedsWorkbench: Say("Hazlo junto al banco de trabajo"); break;
            case CraftResult.BackpackFull: Say("Mochila llena. Libera un espacio."); break;
            default: Say("No necesita reparación"); break;
        }
        Refresh();
    }

    private void Say(string text) => feedback.text = text;

    private sealed class SlotView
    {
        private readonly Image frame;
        private readonly Image picture;
        private readonly Text amount;
        private readonly RectTransform condition;
        private readonly Image conditionColor;
        private readonly GameObject conditionBack;

        public SlotView(Transform parent, float x, float y, float size, Action select)
        {
            frame = BerneoxUi.CreatePanel(parent, "Slot", BerneoxPalette.Raised, 14f);
            frame.rectTransform.Place(0f, 1f, x, y, size, size);
            picture = BerneoxUi.CreateImage(frame.transform, "Picture", null, Color.white);
            picture.preserveAspect = true;
            picture.rectTransform.Fill(12f, 8f, 12f, 16f);
            amount = BerneoxUi.CreateText(frame.transform, "Amount", string.Empty, 23, BerneoxPalette.Mist, TextAnchor.LowerRight, UiWeight.SemiBold);
            amount.rectTransform.Fill(0f, 0f, 10f, 5f);
            Image back = BerneoxUi.CreateImage(frame.transform, "Condition", null, BerneoxPalette.Outline);
            back.rectTransform.Place(0.5f, 0f, 0f, 9f, size - 28f, 5f);
            conditionBack = back.gameObject;
            conditionColor = BerneoxUi.CreateImage(back.transform, "Left", null, BerneoxPalette.Moss);
            condition = conditionColor.rectTransform.Fill();
            BerneoxUi.MakeButton(frame, select);
        }

        public void Show(ItemStack stack, bool isSelected)
        {
            frame.color = isSelected ? BerneoxPalette.Outline : BerneoxPalette.Raised;
            if (stack.IsEmpty)
            {
                picture.enabled = false;
                amount.text = string.Empty;
                conditionBack.SetActive(false);
                return;
            }
            ItemDefinition item = ItemCatalog.Get(stack.Item);
            picture.SetIcon(HudFormat.Icon(stack.Item));
            amount.text = item.IsWeapon ? string.Empty : stack.Amount.ToString();
            conditionBack.SetActive(item.IsWeapon);
            if (!item.IsWeapon) return;
            float quality = (float)stack.Durability / item.Weapon.Durability;
            condition.anchorMax = new Vector2(quality, 1f);
            conditionColor.color = quality > 0.3f ? BerneoxPalette.Moss : BerneoxPalette.Ember;
        }
    }

    private sealed class RecipeRow
    {
        private readonly Recipe recipe;
        private readonly List<HudFormat.CostLabel> costs = new List<HudFormat.CostLabel>();
        private readonly Button button;
        private readonly Image surface;
        private readonly Text label;

        public RecipeRow(Transform parent, float x, float top, float width, float height, Recipe recipe, Action<Recipe> craft)
        {
            this.recipe = recipe;
            Image row = BerneoxUi.CreatePanel(parent, "Recipe " + recipe.Product, BerneoxPalette.Raised, 16f);
            row.raycastTarget = false;
            row.rectTransform.Place(0f, 1f, x, -top, width, height);
            BerneoxUi.CreateIcon(row.transform, HudFormat.Icon(recipe.Product), Color.white).rectTransform.Place(0f, 0.5f, 12f, 0f, 66f, 66f);
            string name = ItemCatalog.Get(recipe.Product).Name + (recipe.Amount > 1 ? " x" + recipe.Amount : string.Empty);
            BerneoxUi.CreateText(row.transform, "Name", name, 25, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold)
                .rectTransform.Place(0f, 1f, 90f, -9f, 260f, 32f);
            RectTransform needed = BerneoxUi.CreateRect(row.transform, "Costs").Place(0f, 0f, 90f, 8f, 320f, 36f);
            HudFormat.Costs(needed, recipe.Costs, costs);
            button = BerneoxUi.CreateButton(row.transform, "Fabricar", BerneoxPalette.Lantern, BerneoxPalette.Night, () => craft(recipe), 24);
            ((RectTransform)button.transform).Place(1f, 0.5f, -10f, 0f, 176f, 74f);
            surface = button.GetComponent<Image>();
            label = button.GetComponentInChildren<Text>();
        }

        public void Refresh(SurvivalInventory backpack, bool nearBench)
        {
            foreach (HudFormat.CostLabel cost in costs) cost.Refresh(backpack);
            CraftResult state = backpack.CanCraft(recipe, nearBench);
            bool ready = state == CraftResult.Crafted;
            button.interactable = ready;
            surface.color = ready ? BerneoxPalette.Lantern : BerneoxPalette.Outline;
            label.color = ready ? BerneoxPalette.Night : BerneoxPalette.Mist;
            label.text = ready ? "Fabricar" : state == CraftResult.NeedsWorkbench ? "En el banco" : "Falta material";
        }
    }
}
