using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Palette of shelter pieces with their cost, plus rotate, place and leave.</summary>
public sealed class HudBuildBar : IDisposable
{
    private const float DismantleDelay = 0.8f;

    private readonly SurvivalSession session;
    private readonly GameObject root;
    private readonly List<HudFormat.CostLabel> costs = new List<HudFormat.CostLabel>();
    private readonly Dictionary<ShelterPieceType, Image> tiles = new Dictionary<ShelterPieceType, Image>();
    private readonly Image statusIcon;
    private readonly Text statusText;
    private readonly Image placeSurface;
    private readonly Text placeLabel;
    private readonly Image placeIcon;
    private BuildState? shownState;
    private bool shownDismantle;
    private float dismantleFrom;

    // Right after placing, the piece fills the slot: a double tap must not take it down again.
    private bool CanDismantle => session.Shelter.PieceInSlot != null && Time.unscaledTime >= dismantleFrom;

    public HudBuildBar(RectTransform parent, SurvivalSession session, Action close)
    {
        this.session = session;
        RectTransform area = BerneoxUi.CreateRect(parent, "Build Bar").Fill();
        root = area.gameObject;

        const float width = 132f;
        const float step = width + 8f;
        RectTransform row = BerneoxUi.CreateRect(area, "Pieces").Place(0.5f, 0f, -14f, 22f, step * ShelterCatalog.All.Count - 8f, 138f);
        for (int i = 0; i < ShelterCatalog.All.Count; i++)
        {
            ShelterPieceDefinition piece = ShelterCatalog.All[i];
            Image tile = HudArt.CreatePlate(row, piece.Name, BerneoxPalette.Night, 24f);
            tile.rectTransform.Place(0f, 0f, i * step, 0f, width, 138f);
            BerneoxUi.CreateIcon(tile.transform, HudFormat.Icon(piece.Type), Color.white).rectTransform.Place(0.5f, 1f, 0f, -6f, 66f, 58f);
            BerneoxUi.CreateText(tile.transform, "Name", piece.Name, 18, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold)
                .rectTransform.Row(65f, 26f, 2f, 2f);
            CreateCosts(tile.transform, piece.Costs);
            ShelterPieceType type = piece.Type;
            BerneoxUi.MakeButton(tile, () => session.Shelter.Select(type));
            tiles[type] = tile;
        }

        Image status = BerneoxUi.CreatePanel(area, "Status", BerneoxPalette.Night.WithAlpha(0.86f), 20f);
        status.raycastTarget = false;
        status.rectTransform.Place(0.5f, 0f, -14f, 172f, 430f, 46f);
        statusIcon = BerneoxUi.CreateIcon(status.transform, "check", BerneoxPalette.Moss);
        statusIcon.rectTransform.Place(0f, 0.5f, 14f, 0f, 28f, 28f);
        statusText = BerneoxUi.CreateText(status.transform, "Text", string.Empty, 23, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        statusText.rectTransform.Fill(46f, 0f, 16f, 0f);

        placeSurface = BerneoxUi.CreateDisc(area, "Place", "check", BerneoxPalette.Moss, BerneoxPalette.Night, 0.44f);
        placeSurface.rectTransform.Place(1f, 0f, -24f, 24f, 144f, 144f);
        placeIcon = placeSurface.transform.GetChild(0).GetComponent<Image>();
        HudArt.Dress(placeSurface);
        placeIcon.rectTransform.anchorMin = new Vector2(0.3f, 0.42f);
        placeIcon.rectTransform.anchorMax = new Vector2(0.7f, 0.82f);
        placeLabel = BerneoxUi.CreateText(placeSurface.transform, "Label", "Colocar", 23, BerneoxPalette.Night, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        placeLabel.rectTransform.Place(0.5f, 0f, 0f, 28f, 130f, 30f);
        BerneoxUi.MakeButton(placeSurface, PlaceOrDismantle);

        Image rotate = BerneoxUi.CreateDisc(area, "Rotate", "rotate", BerneoxPalette.Hex(0x54412F).WithAlpha(0.94f), BerneoxPalette.Mist, 0.46f);
        HudArt.Dress(rotate);
        rotate.rectTransform.Place(1f, 0f, -58f, 184f, 92f, 92f);
        BerneoxUi.MakeButton(rotate, session.Shelter.Rotate);

        Image leave = HudArt.CreatePlate(area, "Leave", BerneoxPalette.Hex(0x8A6A48));
        leave.rectTransform.Place(1f, 1f, -112f, -20f, 172f, 76f);
        BerneoxUi.CreateText(leave.transform, "Label", "Terminar", 24, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        BerneoxUi.MakeButton(leave, close);

        session.Backpack.Changed += RefreshCosts;
        session.Shelter.ModeChanged += RefreshSelection;
        RefreshCosts();
        RefreshSelection();
    }

    public void Dispose()
    {
        if (session.Inventory != null) session.Backpack.Changed -= RefreshCosts;
        if (session.Shelter != null) session.Shelter.ModeChanged -= RefreshSelection;
    }

    public void SetVisible(bool value) => root.SetActive(value);

    public void Tick()
    {
        if (!root.activeSelf) return;
        BuildState state = session.Shelter.State;
        bool dismantle = CanDismantle;
        if (shownState == state && shownDismantle == dismantle) return;
        shownState = state;
        shownDismantle = dismantle;

        bool ready = state == BuildState.Ready;
        statusText.text = Describe(state);
        statusIcon.SetIcon(ready ? "check" : "blocked");
        statusIcon.color = ready ? BerneoxPalette.Moss : BerneoxPalette.Ember;
        placeLabel.text = dismantle ? "Quitar" : "Colocar";
        placeIcon.SetIcon(dismantle ? "close" : ready ? "check" : "blocked");
        placeSurface.color = dismantle ? BerneoxPalette.Lantern : ready ? BerneoxPalette.Moss : BerneoxPalette.Dim;
    }

    private void PlaceOrDismantle()
    {
        if (CanDismantle) session.Shelter.TryDismantle();
        else if (session.Shelter.TryPlace()) dismantleFrom = Time.unscaledTime + DismantleDelay;
        else if (session.Shelter.PieceInSlot == null)
        {
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            session.ShowMessage(Describe(session.Shelter.State));
        }
    }

    private static string Describe(BuildState state)
    {
        switch (state)
        {
            case BuildState.Ready: return "Listo para colocar";
            case BuildState.OutsideZone: return "Fuera del claro marcado";
            case BuildState.Occupied: return "Ya hay una pieza aquí";
            case BuildState.NeedsDoorway: return "Necesita una pared con hueco libre";
            case BuildState.NeedsWalls: return "El techo necesita dos paredes";
            case BuildState.SomethingInTheWay: return "Hay algo en medio";
            default: return "Faltan materiales";
        }
    }

    private void CreateCosts(Transform tile, IReadOnlyList<ItemCost> needed)
    {
        const float each = 62f;
        float x = -each * needed.Count * 0.5f;
        foreach (ItemCost cost in needed)
        {
            BerneoxUi.CreateIcon(tile, HudFormat.Icon(cost.Item), Color.white).rectTransform.Place(0.5f, 0f, x + 14f, 13f, 28f, 28f);
            Text amount = BerneoxUi.CreateText(tile, "Cost", string.Empty, 20, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
            amount.rectTransform.Place(0.5f, 0f, x + 48f, 13f, 36f, 28f);
            costs.Add(new HudFormat.CostLabel(cost, amount, false));
            x += each;
        }
    }

    private void RefreshCosts()
    {
        foreach (HudFormat.CostLabel label in costs) label.Refresh(session.Backpack);
    }

    private void RefreshSelection()
    {
        foreach (KeyValuePair<ShelterPieceType, Image> tile in tiles)
            tile.Value.color = tile.Key == session.Shelter.Selected ? BerneoxPalette.Outline : BerneoxPalette.Night.WithAlpha(0.9f);
        shownState = null;
    }
}
