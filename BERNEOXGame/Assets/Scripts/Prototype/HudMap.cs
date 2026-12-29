using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The whole land on the screen, with the places that have been found, the goal and whoever is on it. The time waits.</summary>
public sealed class HudMap
{
    private const float Sheet = 640f, Margin = 5f;

    private readonly RectTransform parent;
    private readonly SurvivalSession session;
    private readonly HudWorld world;
    private readonly Action close;
    private GameObject root;

    public bool IsOpen => root != null;

    public HudMap(RectTransform parent, SurvivalSession session, HudWorld world, Action close)
    {
        this.parent = parent;
        this.session = session;
        this.world = world;
        this.close = close;
    }

    public void Close()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        root = null;
    }

    public void Open()
    {
        if (IsOpen) return;
        Zone land = Zone.Current;
        RectTransform card = BerneoxUi.CreateDialog(parent, "Map Page", 1130f, 690f, out root);
        float scale = Sheet / ((land.Border + Margin) * 2f);
        Image window = BerneoxUi.CreatePanel(card, "Window", BerneoxPalette.Raised, 22f);
        window.raycastTarget = false;
        window.rectTransform.Place(0f, 0.5f, 25f, 0f, Sheet, Sheet);
        window.gameObject.AddComponent<Mask>();
        if (world.Picture != null)
        {
            RawImage ground = BerneoxUi.CreateRect(window.transform, "Ground").Place(0.5f, 0.5f, 0f, 0f, ForestChart.Size * scale, ForestChart.Size * scale).gameObject.AddComponent<RawImage>();
            ground.texture = world.Picture;
            ground.raycastTarget = false;
        }
        RectTransform signs = BerneoxUi.CreateRect(window.transform, "Signs").Place(0.5f, 0.5f, 0f, 0f, 2f, 2f);
        ForestPlaces places = SurvivalWorld.Current.Places;
        foreach (Landmark place in land.Landmarks)
        {
            bool found = places.IsFound(place);
            Vector2 at = new Vector2(place.Spot.X, place.Spot.Z) * scale;
            Image icon = found ? BerneoxUi.CreateIcon(signs, "place", BerneoxPalette.Mist) : BerneoxUi.CreateImage(signs, "Unknown", BerneoxUi.Circle, BerneoxPalette.Mist.WithAlpha(0.55f));
            icon.rectTransform.Place(0.5f, 0.5f, at.x, at.y, found ? 28f : 11f, found ? 28f : 11f);
            if (!found) continue;
            Text name = AddWord(signs, place.Name, 19, BerneoxPalette.Mist);
            name.rectTransform.Place(0.5f, 0.5f, Mathf.Clamp(at.x, -Sheet * 0.5f + 76f, Sheet * 0.5f - 76f), at.y - 24f, 220f, 26f);
        }
        if (land.HasCamp)
            BerneoxUi.CreateIcon(signs, "fire", BerneoxPalette.Lantern).rectTransform.Place(0.5f, 0.5f, land.FireX * scale, land.FireZ * scale, 34f, 34f);
        IReadOnlyList<Vector3> pins = session.Story != null ? session.Story.Pins : Array.Empty<Vector3>();
        foreach (Vector3 pin in pins)
        {
            RectTransform goal = BerneoxUi.CreateIcon(signs, "goal", BerneoxPalette.Flame).rectTransform.Place(0.5f, 0.5f, pin.x * scale, pin.z * scale + 18f, 46f, 46f);
            UiMotion.Beat(goal, 0.4f, 0.6f);
        }
        Transform survivor = session.Player.transform;
        RectTransform me = HudArt.Layer(signs, "hud_me", "Survivor").rectTransform.Place(0.5f, 0.5f, survivor.position.x * scale, survivor.position.z * scale, 34f, 34f);
        me.localRotation = Quaternion.Euler(0f, 0f, -survivor.eulerAngles.y);

        // What there is to do, beside it.
        const float left = Sheet + 55f;
        StoryDirector story = session.Story;
        BerneoxUi.CreateText(card, "Land", land.Name, 48, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 60f, left, 100f);
        BerneoxUi.CreateText(card, "Found", "Lugares encontrados: " + places.FoundCount + " de " + land.Landmarks.Length, 24, BerneoxPalette.Dim, TextAnchor.MiddleLeft).rectTransform.Row(86f, 34f, left, 30f);
        if (story != null)
        {
            BerneoxUi.CreateText(card, "Chapter", "Capítulo " + story.Chapter.Number + ": " + story.Chapter.Title, 25, BerneoxPalette.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(156f, 36f, left, 30f);
            BerneoxUi.CreateText(card, "Goal", story.Run.Title, 33, BerneoxPalette.Lantern, TextAnchor.UpperLeft, UiWeight.SemiBold).rectTransform.Row(198f, 84f, left, 30f);
            BerneoxUi.CreateText(card, "Goal Detail", story.Run.IsFinished ? string.Empty : story.Run.Goal.Detail, 26, BerneoxPalette.Mist, TextAnchor.UpperLeft).rectTransform.Row(284f, 100f, left, 30f);
        }
        AddKey(card, left, 410f, "hud_me", "Tú", Color.white);
        if (pins.Count > 0) AddKey(card, left, 456f, "goal", "Tu objetivo", BerneoxPalette.Flame);
        if (land.HasCamp) AddKey(card, left, 502f, "fire", "Hoguera", BerneoxPalette.Lantern);
        Button back = BerneoxUi.CreateButton(card, "Seguir jugando", BerneoxPalette.Flame, BerneoxPalette.Night, close, 30);
        ((RectTransform)back.transform).Place(1f, 0f, -30f, 30f, 390f, 84f);
        UiMotion.Pop(card, 0f, 0.24f);
    }

    private static void AddKey(RectTransform card, float left, float top, string icon, string label, Color tint)
    {
        BerneoxUi.CreateIcon(card, icon, tint).rectTransform.Place(0f, 1f, left, -top, 32f, 32f);
        BerneoxUi.CreateText(card, "Key", label, 25, BerneoxPalette.Mist, TextAnchor.MiddleLeft).rectTransform.Row(top - 1f, 34f, left + 46f, 30f);
    }

    private static Text AddWord(Transform signs, string value, int size, Color color)
    {
        Text text = BerneoxUi.CreateText(signs, "Name", value, size, color, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = BerneoxPalette.Night.WithAlpha(0.92f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        return text;
    }
}
