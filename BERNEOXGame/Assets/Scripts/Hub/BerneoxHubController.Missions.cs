using System.Collections;
using Berneox.Pass;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Today's missions on the start screen, the light that they send to the pass, and the look that is being tried.</summary>
public sealed partial class BerneoxHubController
{
    private const float NoteTop = DailyTop + DailyHeight + 18f, NoteHeight = 116f, NoteSeconds = 6f;

    /// <summary>The game that the player has gone into, until the start screen appears again.</summary>
    private static string visited;

    private MissionRow missions;
    /// <summary>The start screen has just appeared: what has changed since the last time is seen changing.</summary>
    private bool news;
    /// <summary>Lights that are on their way to the pass.</summary>
    private int lights;
    private RectTransform note;
    /// <summary>The look that has just been given back.</summary>
    private Look returned;

    private bool IsCelebrating => lights > 0 || missions != null && missions.IsBusy;

    private void BuildMissions(RectTransform parent)
    {
        if (daily.marks.Count == 0) return;
        missions = MissionRow.Create(parent, daily, records, theme, sparks, news, SendLight, () =>
        {
            if (!leaving && gift == null) MissionPage.Open(theme, sparks, daily, records, PlayNow);
        });
        ((RectTransform)missions.transform).Row(DailyTop, DailyHeight, Margin, Margin);
        news = false;
    }

    private void RefreshMissions()
    {
        if (missions == null) return;
        int place = missions.transform.GetSiblingIndex();
        Destroy(missions.gameObject);
        missions = null;
        BuildMissions(games);
        if (missions != null) missions.transform.SetSiblingIndex(place);
    }

    private void SendLight(RectTransform token, bool last)
    {
        lights++;
        MissionLight.Go(canvas, sparks.PlaceOf(token), passPicture == null ? Vector2.zero : sparks.PlaceOf(passPicture), BerneoxPreferences.DarkTheme ? BerneoxPalette.Lantern : BerneoxPalette.Flame, () =>
        {
            lights--;
            BerneoxSound.Play(Sfx.Ember, 0.55f, 0.05f);
            if (passPicture == null) return;
            UiMotion.Beat(passPicture, 0.3f, 0.3f);
            sparks.BurstOver(passPicture, theme.Gold, 12, 460f);
        });
        // With the last one, the whole row answers.
        if (!last || !daily.IsDone) return;
        sparks.BurstOver((RectTransform)missions.transform, theme.Gold, 36, 1000f);
        BerneoxSound.Play(Sfx.LevelWon, 0.5f, 0f);
    }

    /// <summary>Straight into a game from another page. The camera is already in its corner when that page closes.</summary>
    private void PlayNow(string game)
    {
        BerneoxGame next = BerneoxCatalog.Find(game);
        if (leaving || gift != null || next == null || !next.IsPlayable) return;
        Select(next);
        stage.Show(next.Id, true);
        // A mission, the pass or a duel ask for a run without an end, whatever was played before.
        BerneoxStory.PlayEndless();
        Depart();
    }

    /// <summary>The phone was left on this screen and is picked up on another day.</summary>
    private void OnApplicationPause(bool paused)
    {
        if (paused || leaving || content == null || daily.day == PlayerProgress.Today) return;
        daily = PlayerProgress.RefreshDaily(records, out _);
        BerneoxPass.Refresh(records, daily);
        RefreshMissions();
        MissionPage.Renew(daily);
    }

    // ---- A look that is tried ------------------------------------------------------------

    /// <summary>What is being tried, which can be taken off here, or what has just been given back.</summary>
    private void BuildNote(RectTransform parent)
    {
        Look tried = BerneoxPass.Trial;
        // Won or put on since then: there is nothing to say goodbye to.
        if (returned != null && BerneoxPass.Wardrobe.Worn(returned.Kind) == returned) returned = null;
        Look look = tried ?? returned;
        if (look == null) return;
        Image panel = BerneoxUi.CreatePanel(parent, tried != null ? "Quitar prueba" : "Prueba terminada", theme.Raised.WithAlpha(0.92f), 32f);
        note = panel.rectTransform.Row(NoteTop, NoteHeight, Margin, Margin);
        Image picture = BerneoxUi.CreatePicture(panel.transform, BerneoxPass.PictureOf(look.Kind), tried != null);
        picture.color = BerneoxPass.Sample(look);
        picture.rectTransform.Place(0f, 0.5f, 24f, 0f, 84f, 84f);
        BerneoxUi.CreateText(panel.transform, "Name", tried != null ? "Estás probando" : "Fin de la prueba: " + look.Name, 36, theme.Dim).rectTransform.Row(12f, 44f, 126f, tried != null ? 250f : 62f);
        BerneoxUi.CreateText(panel.transform, "Text", tried != null ? look.Name : "Vuelves a llevar " + BerneoxPass.Wardrobe.Worn(look.Kind).Name, 40, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(54f, 50f, 126f, tried != null ? 250f : 62f);
        if (tried == null)
        {
            BerneoxUi.CreateIcon(panel.transform, "next", theme.Dim).rectTransform.Place(1f, 0.5f, -16f, 0f, 38f, 38f);
            BerneoxUi.MakeButton(panel, () =>
            {
                if (!leaving && gift == null) PassPage.Open(theme, sparks, PlayNow, true);
            }).Reaching(8f);
            StartCoroutine(Forget(note));
            return;
        }
        Image off = BerneoxUi.CreatePanel(panel.transform, "Off", theme.Selected, 30f);
        off.raycastTarget = false;
        off.rectTransform.Place(1f, 0.5f, -16f, 0f, 210f, 84f);
        BerneoxUi.CreateText(off.transform, "Label", "Quitar", 40, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        BerneoxUi.MakeButton(panel, () =>
        {
            returned = BerneoxPass.EndTrial();
            RefreshNote();
        }).Reaching(8f);
    }

    private void RefreshNote()
    {
        if (games == null) return;
        if (note != null) Destroy(note.gameObject);
        note = null;
        BuildNote(games);
        if (note != null) UiMotion.Arrive(note, 0f, 60f);
    }

    /// <summary>It says that the look has gone back, and leaves.</summary>
    private IEnumerator Forget(RectTransform told)
    {
        // Neither the curtain nor what is over it leave time to read.
        for (float read = 0f; read < NoteSeconds; read += Time.unscaledDeltaTime)
        {
            while (SceneCurtain.IsBusy || IsCovered || gift != null) yield return null;
            yield return null;
        }
        // The page may have been drawn again meanwhile, with another note.
        if (told == null) yield break;
        returned = null;
        Destroy(told.gameObject);
    }
}
