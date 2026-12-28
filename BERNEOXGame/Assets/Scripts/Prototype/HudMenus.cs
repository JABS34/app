using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pause, confirmation and the summary at the end of a run.</summary>
public sealed class HudMenus
{
    private const float ResultsDelay = 1.6f;
    private static readonly float[] CameraSpeeds = { 0.6f, 1f, 1.5f };
    private static readonly string[] CameraNames = { "lenta", "normal", "rápida" };

    private readonly RectTransform parent;
    private readonly SurvivalSession session;
    private readonly Action restart;
    private readonly Action leave;
    private readonly GameObject pause;
    private readonly Text viewLabel;
    private readonly Text cameraLabel;
    private readonly Text motionLabel;
    private readonly Text soundLabel;
    private readonly GameObject confirm;
    private readonly Text confirmTitle;
    private readonly Text confirmAction;
    private readonly Action resume;
    private Action pending;
    private GameObject results;
    private CanvasGroup resultsGroup;
    private float resultsAt = float.MaxValue;

    public bool IsOpen => pause.activeSelf || confirm.activeSelf || results != null;

    public HudMenus(RectTransform parent, SurvivalSession session, Action resume, Action restart, Action leave)
    {
        this.parent = parent;
        this.session = session;
        this.resume = resume;
        this.restart = restart;
        this.leave = leave;

        // Two columns, because a phone lying down has no height for them all: what to do and how to play.
        RectTransform card = BerneoxUi.CreateDialog(parent, "Pause", 860f, 500f, out pause);
        BerneoxUi.CreateText(card, "Title", "Partida en pausa", 46, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(19f, 58f, 34f, 440f);
        AddButton(card, 0, 130f, "Continuar", BerneoxPalette.Flame, resume);
        AddButton(card, 0, 214f, "Empezar de nuevo", BerneoxPalette.Raised, () => Ask("¿Empezar de nuevo?", "Empezar de nuevo", restart));
        AddButton(card, 0, 298f, "Salir al inicio", BerneoxPalette.Raised, () => Ask("¿Salir de la partida?", "Salir al inicio", leave));
        BerneoxUi.CreateText(card, "Options", "Ajustes", 24, BerneoxPalette.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(90f, 34f, 442f, 34f);
        viewLabel = AddButton(card, 1, 130f, string.Empty, BerneoxPalette.Raised, ToggleView).GetComponentInChildren<Text>();
        cameraLabel = AddButton(card, 1, 214f, string.Empty, BerneoxPalette.Raised, CycleCamera).GetComponentInChildren<Text>();
        motionLabel = AddButton(card, 1, 298f, string.Empty, BerneoxPalette.Raised, ToggleMotion).GetComponentInChildren<Text>();
        soundLabel = AddButton(card, 1, 382f, string.Empty, BerneoxPalette.Raised, CycleSound).GetComponentInChildren<Text>();

        RectTransform question = BerneoxUi.CreateDialog(parent, "Confirm", 560f, 300f, out confirm);
        confirmTitle = BerneoxUi.CreateText(question, "Title", string.Empty, 34, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        confirmTitle.rectTransform.Row(26f, 48f, 34f, 34f);
        BerneoxUi.CreateText(question, "Detail", "Perderás la mochila y el refugio. Tus récords se guardan en este dispositivo.", 24, BerneoxPalette.Dim, TextAnchor.UpperLeft)
            .rectTransform.Row(84f, 80f, 34f, 34f);
        Button accept = BerneoxUi.CreateButton(question, "Aceptar", BerneoxPalette.Ember, BerneoxPalette.Night, () => pending?.Invoke());
        ((RectTransform)accept.transform).Place(0f, 0f, 34f, 30f, 270f, 78f);
        confirmAction = accept.GetComponentInChildren<Text>();
        Button cancel = BerneoxUi.CreateButton(question, "Cancelar", BerneoxPalette.Raised, BerneoxPalette.Mist, () => confirm.SetActive(false));
        ((RectTransform)cancel.transform).Place(1f, 0f, -34f, 30f, 206f, 78f);

        pause.SetActive(false);
        confirm.SetActive(false);
        RefreshOptions();
    }

    public void OpenPause()
    {
        // The button of the run and the V key change it too.
        RefreshOptions();
        pause.SetActive(true);
        UiMotion.Pop((RectTransform)pause.transform.GetChild(0), 0f, 0.24f);
    }

    public void Close()
    {
        pause.SetActive(false);
        confirm.SetActive(false);
    }

    public void GoBack()
    {
        if (confirm.activeSelf) confirm.SetActive(false);
        else if (pause.activeSelf) resume();
        else if (results != null && resultsGroup.interactable) leave();
    }

    /// <param name="goneOn">What there is to say about having gone on, or nothing.</param>
    /// <param name="prize">What has been won, or nothing.</param>
    public void ShowResults(RunResult run, RecordKind beaten, string goneOn, string prize)
    {
        RectTransform card = BerneoxUi.CreateDialog(parent, "Results", 820f, 624f, out results);
        resultsGroup = results.AddComponent<CanvasGroup>();
        resultsGroup.alpha = 0f;
        resultsGroup.interactable = false;
        // The fall is shown first; the summary comes in afterwards.
        resultsAt = Time.unscaledTime + ResultsDelay;

        int survived = run.hordesCleared;
        int left = ForestDay.LeftForDawn(session.Horde.Cycle);
        string title = left > 0 ? "¡A " + left + (left == 1 ? " zombi" : " zombis") + " del amanecer!" : survived == 0 ? "La primera horda pudo contigo" : survived == 1 ? "Superaste 1 horda" : "Superaste " + survived + " hordas";
        BerneoxUi.CreateText(card, "Title", title, 50, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 60f, 40f, 170f);
        BerneoxUi.CreateText(card, "Score", run.Score + (run.bestStreak >= KillStreak.First ? " puntos, con una racha de " + run.bestStreak : " puntos"), 30, BerneoxPalette.Lantern, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(84f, 40f, 40f, 40f);

        AddFigure(card, 0, "clock", HudFormat.Clock(run.secondsSurvived), "Tiempo", beaten.HasFlag(RecordKind.Time));
        AddFigure(card, 1, "moon", run.round.ToString(), "Última horda", beaten.HasFlag(RecordKind.Round));
        AddFigure(card, 2, "attack", run.zombiesDefeated.ToString(), "Zombis", beaten.HasFlag(RecordKind.Zombies));
        AddFigure(card, 3, "backpack", run.resourcesGathered.ToString(), "Recursos", false);

        string note = beaten.HasFlag(RecordKind.Score) ? "¡Nueva mejor puntuación en este dispositivo! " : string.Empty;
        BerneoxUi.CreateText(card, "Note", note + goneOn + prize.Replace('\n', ' '), 22, BerneoxPalette.Lantern, TextAnchor.UpperLeft)
            .rectTransform.Row(408f, 64f, 40f, 40f);
        ShowBoons(card);
        Button again = BerneoxUi.CreateButton(card, "Jugar otra vez", BerneoxPalette.Flame, BerneoxPalette.Night, restart, 34);
        ((RectTransform)again.transform).Place(0f, 0f, 40f, 36f, 360f, 88f);
        ButtonShine.Add(again);
        BerneoxUi.CreatePicture(card, beaten == RecordKind.None ? "zombie" : "crown", true).rectTransform.Place(1f, 1f, -30f, -6f, 132f, 132f);
        Button exit = BerneoxUi.CreateButton(card, "Volver al inicio", BerneoxPalette.Raised, BerneoxPalette.Mist, leave, 28);
        ((RectTransform)exit.transform).Place(1f, 0f, -40f, 36f, 360f, 88f);
    }

    public void Tick()
    {
        if (results == null || resultsGroup.interactable || Time.unscaledTime < resultsAt) return;
        resultsGroup.alpha = BerneoxPreferences.ReducedMotion ? 1f : Mathf.MoveTowards(resultsGroup.alpha, 1f, Time.unscaledDeltaTime * 3f);
        if (resultsGroup.alpha < 1f) return;
        resultsGroup.interactable = true;
        Time.timeScale = 0f;
    }

    /// <summary>What was learned in this run: next time it can be something else.</summary>
    private void ShowBoons(RectTransform card)
    {
        IReadOnlyList<BoonId> carried = session.Boons.Carried;
        BerneoxUi.CreateText(card, "Boons", carried.Count == 0 ? "Llena la linterna de brasas para aprender dones." : "Tus dones", 23, BerneoxPalette.Dim, TextAnchor.MiddleLeft).rectTransform.Row(342f, 52f, 40f, 40f);
        for (int i = 0; i < carried.Count; i++)
        {
            RectTransform icon = BerneoxUi.CreatePicture(card, BoonPanel.PictureOf(carried[i])).rectTransform.Place(0f, 1f, 168f + i * 58f, -342f, 52f, 52f);
            UiMotion.Pop(icon, ResultsDelay + 0.5f + 0.06f * i);
        }
    }

    private static void AddFigure(RectTransform card, int column, string icon, string value, string label, bool isRecord)
    {
        Image tile = BerneoxUi.CreatePanel(card, label, BerneoxPalette.Raised, 18f);
        tile.raycastTarget = false;
        tile.rectTransform.Place(0f, 1f, 40f + column * 188f, -142f, 176f, 184f);
        UiMotion.Arrive(tile.rectTransform, 0f, -120f, ResultsDelay + 0.1f + 0.08f * column);
        BerneoxUi.CreateIcon(tile.transform, icon, isRecord ? BerneoxPalette.Lantern : BerneoxPalette.Dim, isRecord).rectTransform.Place(0f, 1f, 16f, -16f, 38f, 38f);
        if (isRecord)
            BerneoxUi.CreateText(tile.transform, "Record", "Récord", 22, BerneoxPalette.Lantern, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Row(18f, 34f, 60f, 16f);
        Text figure = BerneoxUi.CreateText(tile.transform, "Value", value, 46, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        figure.rectTransform.Row(76f, 56f, 16f, 8f);
        if (int.TryParse(value, out int amount)) UiMotion.Count(figure, amount, "", ResultsDelay + 0.2f + 0.08f * column);
        BerneoxUi.CreateText(tile.transform, "Label", label, 23, BerneoxPalette.Dim).rectTransform.Row(134f, 32f, 16f, 8f);
    }

    private static Button AddButton(RectTransform card, int column, float top, string label, Color color, Action action)
    {
        Button button = BerneoxUi.CreateButton(card, label, color, color == BerneoxPalette.Flame ? BerneoxPalette.Night : BerneoxPalette.Mist, action, color == BerneoxPalette.Flame ? 34 : 26);
        ((RectTransform)button.transform).Row(top, 76f, column == 0 ? 34f : 442f, column == 0 ? 442f : 34f);
        return button;
    }

    private void Ask(string title, string action, Action onAccept)
    {
        confirmTitle.text = title;
        confirmAction.text = action;
        pending = onAccept;
        confirm.SetActive(true);
    }

    private void CycleCamera()
    {
        int next = (CurrentCamera() + 1) % CameraSpeeds.Length;
        BerneoxPreferences.CameraSensitivity = CameraSpeeds[next];
        RefreshOptions();
    }

    private void ToggleView()
    {
        PrototypeFollowCamera.Swap();
        RefreshOptions();
    }

    private void ToggleMotion()
    {
        BerneoxPreferences.ReducedMotion = !BerneoxPreferences.ReducedMotion;
        RefreshOptions();
    }

    /// <summary>Everything, then only effects, then nothing.</summary>
    private void CycleSound()
    {
        bool effects = BerneoxPreferences.Effects, music = BerneoxPreferences.Music;
        BerneoxPreferences.Effects = !effects || music;
        BerneoxPreferences.Music = !effects;
        RefreshOptions();
    }

    private static int CurrentCamera()
    {
        int nearest = 1;
        for (int i = 0; i < CameraSpeeds.Length; i++)
            if (Mathf.Abs(CameraSpeeds[i] - BerneoxPreferences.CameraSensitivity) < Mathf.Abs(CameraSpeeds[nearest] - BerneoxPreferences.CameraSensitivity)) nearest = i;
        return nearest;
    }

    private void RefreshOptions()
    {
        viewLabel.text = BerneoxPreferences.FirstPerson ? "Vista: primera persona" : "Vista: desde atrás";
        cameraLabel.text = "Cámara " + CameraNames[CurrentCamera()];
        motionLabel.text = BerneoxPreferences.ReducedMotion ? "Movimiento reducido: sí" : "Movimiento reducido: no";
        soundLabel.text = BerneoxPreferences.Effects
            ? BerneoxPreferences.Music ? "Sonido: todo" : "Sonido: solo efectos"
            : BerneoxPreferences.Music ? "Sonido: solo música" : "Sonido: no";
    }
}
