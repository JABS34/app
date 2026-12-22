using System.Collections;
using System.Collections.Generic;
using Berneox.Progress;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Start screen of BERNEOX: a clearing at night with a campfire, where each game has its corner.
/// Every page has a single main action; what is seldom needed stays folded until somebody asks for it.
/// It works offline and keeps only preferences and personal records, on this device.
/// </summary>
public sealed partial class BerneoxHubController : MonoBehaviour
{
    private const string Wordmark = "BERNEOX";
    private const float NavigationHeight = 148f;
    private const float Margin = 56f;
    private const float TokenSize = 132f;
    private const float DailyTop = 140f;
    private const float DailyHeight = 124f;
    // Share of the screen that a finger must cross to go to the next game.
    private const float SwipeShare = 0.16f;

    private static bool openingShown;
    /// <summary>Kept between scenes: coming back from a game shows that same game.</summary>
    private static BerneoxGame selected;

    private enum Page { Games, Profile, Settings }

    private BerneoxTheme theme;
    private HubStage stage;
    private RectTransform canvas;
    private RectTransform content;
    private CanvasGroup contentGroup;
    /// <summary>Title and lines of the selected game, which slide in when it changes.</summary>
    private RectTransform words;
    private CanvasGroup wordsGroup;
    private float wordsSide;
    private Page page = Page.Games;
    private PlayerRecords records;
    private DailyState daily;
    private bool dailyJustDone;
    private bool leaving;
    private bool skipOpening;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        openingShown = false;
        selected = BerneoxCatalog.Games[0];
    }

    private void Awake()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        SurvivalSession.RecoverUnfinishedRun();
        records = PlayerProgress.Load();
        daily = PlayerProgress.RefreshDaily(records, out dailyJustDone);
        BerneoxSound.SetLoops(BerneoxSound.HubMusic, 0.4f, BerneoxSound.NightAmbience, 0.35f);
        profile = selected.IsPlayable ? selected : BerneoxCatalog.Games[0];

        stage = new GameObject("Hub Stage").AddComponent<HubStage>();
        stage.Build();
        canvas = BerneoxUi.CreateCanvas("BERNEOX Hub", new Vector2(1080f, 1920f), false, 10);
        Rebuild();
        stage.Show(selected.Id, true);
        if (openingShown) return;
        openingShown = true;
        StartCoroutine(PlayOpening());
    }

    private void Update()
    {
        // Android sends its back gesture as Escape.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && page != Page.Games) Open(Page.Games);
        if (words == null) return;
        MeasureClearing();
        wordsSide = BerneoxPreferences.ReducedMotion ? 0f : Mathf.MoveTowards(wordsSide, 0f, Mathf.Max(0.6f, Mathf.Abs(wordsSide) * 9f) * Time.unscaledDeltaTime);
        words.anchoredPosition = new Vector2(wordsSide * 90f, words.anchoredPosition.y);
        wordsGroup.alpha = 1f - Mathf.Abs(wordsSide);
    }

    /// <summary>The scene fits between today's challenge and the title, on any shape of screen.</summary>
    private void MeasureClearing()
    {
        float tall = canvas.rect.height;
        // The canvas has no size until Unity lays it out for the first time.
        if (tall < 1f || Screen.height < 1) return;
        Rect safe = Screen.safeArea;
        float unit = tall / Screen.height;
        stage.ClearTop = 1f - 2f * ((Screen.height - safe.yMax) * unit + DailyTop + DailyHeight) / tall;
        stage.ClearBottom = 2f * (safe.yMin * unit + words.offsetMax.y - 20f) / tall - 1f;
    }

    // ---- Structure -----------------------------------------------------------------------

    private void Rebuild()
    {
        theme = BerneoxTheme.Current;
        stage.ApplyTheme(BerneoxPreferences.DarkTheme);
        stage.IsHidden = page != Page.Games;
        if (content != null) Destroy(content.gameObject);
        content = BerneoxUi.CreateRect(canvas, "Content").Fill();
        content.SetSiblingIndex(0);
        contentGroup = content.gameObject.AddComponent<CanvasGroup>();
        words = null;

        if (page != Page.Games) BerneoxUi.CreateImage(content, "Ground", null, theme.Background).rectTransform.Fill();
        else
        {
            Shade("Lower Shade", BerneoxUi.FadeUp, 0f, 0.62f, 1f);
            // The middle of the first one is already half open; the words need more under them.
            Shade("Words Shade", BerneoxUi.FadeUp, 0f, 0.44f, 0.9f);
            Shade("Upper Shade", BerneoxUi.FadeUp, 1f, 0.82f, 0.62f);
        }

        RectTransform safe = BerneoxUi.CreateSafeArea(content);
        if (page == Page.Games) BuildGames(safe);
        else if (page == Page.Profile) BuildProfile(safe);
        else BuildSettings(safe);
        BuildNavigation(safe);
    }

    /// <summary>The colour of the page over the scene, solid at one edge and gone at the other.</summary>
    private void Shade(string name, Sprite sprite, float solid, float gone, float alpha)
    {
        Image shade = BerneoxUi.CreateImage(content, name, sprite, theme.Background.WithAlpha(alpha));
        shade.rectTransform.anchorMin = new Vector2(0f, Mathf.Min(solid, gone));
        shade.rectTransform.anchorMax = new Vector2(1f, Mathf.Max(solid, gone));
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        if (solid > gone) shade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
    }

    private void Open(Page next)
    {
        if (leaving) return;
        page = next;
        confirmingReset = showingMore = showingRecords = false;
        scrolled = 0f;
        chosenMedal = null;
        Rebuild();
    }

    /// <summary>Three quiet words. The colour of the main action is not used here.</summary>
    private void BuildNavigation(RectTransform parent)
    {
        RectTransform bar = BerneoxUi.CreateRect(parent, "Navigation");
        PlaceRow(bar, 16f, NavigationHeight);
        AddDestination(bar, 0, "Juegos", "play", Page.Games);
        AddDestination(bar, 1, "Perfil", "trophy", Page.Profile);
        AddDestination(bar, 2, "Ajustes", "gear", Page.Settings);
    }

    private void AddDestination(RectTransform bar, int index, string label, string icon, Page target)
    {
        bool active = page == target;
        Image surface = BerneoxUi.CreatePanel(bar, label, Color.clear, 36f);
        surface.rectTransform.Column(index, 3, 12f);
        Color ink = active ? theme.Text : theme.Dim;
        BerneoxUi.CreateIcon(surface.transform, icon, ink).rectTransform.Place(0.5f, 1f, 0f, -20f, 54f, 54f);
        BerneoxUi.CreateText(surface.transform, "Label", label, 36, ink, TextAnchor.MiddleCenter, active ? UiWeight.SemiBold : UiWeight.Regular).rectTransform.Place(0.5f, 0f, 0f, 18f, 280f, 48f);
        if (active) BerneoxUi.CreatePanel(surface.transform, "Here", theme.Text, 4f).rectTransform.Place(0.5f, 0f, 0f, 6f, 56f, 8f);
        BerneoxUi.MakeButton(surface, () => Open(target));
    }

    // ---- Games ---------------------------------------------------------------------------

    private void BuildGames(RectTransform parent)
    {
        SwipeArea swipe = BerneoxUi.CreateImage(parent, "Clearing", null, Color.clear).gameObject.AddComponent<SwipeArea>();
        ((RectTransform)swipe.transform).Fill();
        swipe.GetComponent<Image>().raycastTarget = true;
        swipe.Dragged += share => stage.Pull = Mathf.Clamp(share * 2f, -1f, 1f);
        swipe.Released += share =>
        {
            stage.Pull = 0f;
            if (Mathf.Abs(share) >= SwipeShare) Step(share < 0f ? 1 : -1);
        };

        BerneoxUi.CreateText(parent, "Wordmark", Wordmark, 76, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(30f, 92f, Margin, 400f);
        BuildDaily(parent);

        float bottom = NavigationHeight + 40f;
        BuildTokens(parent, bottom);
        bottom += TokenSize + 40f;
        Button action = BerneoxUi.CreateButton(parent, selected.IsPlayable ? "Jugar" : "Todavía no disponible",
            selected.IsPlayable ? theme.Accent : theme.Raised, selected.IsPlayable ? theme.OnAccent : theme.Dim, Play, 58, 40f);
        action.interactable = selected.IsPlayable;
        PlaceRow((RectTransform)action.transform, bottom, 156f);
        bottom += 156f + 34f;

        words = BerneoxUi.CreateRect(parent, "Words");
        wordsGroup = words.gameObject.AddComponent<CanvasGroup>();
        wordsGroup.blocksRaycasts = false;
        PlaceRow(words, bottom, 300f);
        BerneoxUi.CreateText(words, "Title", selected.Title, 156, theme.Text, TextAnchor.LowerLeft, UiWeight.Display).rectTransform.Row(0f, 190f);
        BerneoxUi.CreateText(words, "Summary", selected.Summary, 44, theme.Text).rectTransform.Row(188f, 58f);
        BerneoxUi.CreateText(words, "Best", selected.IsPlayable ? Hook(selected.Id) : "Sus textos están en revisión", 40, theme.Dim).rectTransform.Row(246f, 54f);
    }

    /// <summary>Five round tokens: every game at one touch, without competing with the main button.</summary>
    private void BuildTokens(RectTransform parent, float bottom)
    {
        RectTransform row = BerneoxUi.CreateRect(parent, "Tokens");
        PlaceRow(row, bottom, TokenSize);
        int count = BerneoxCatalog.Games.Count;
        for (int i = 0; i < count; i++)
        {
            BerneoxGame game = BerneoxCatalog.Games[i];
            bool active = game == selected;
            RectTransform cell = BerneoxUi.CreateRect(row, "Cell").Column(i, count, 0f);
            Image token = BerneoxUi.CreateDisc(cell, game.Title, game.Icon, active ? theme.Text : theme.Raised.WithAlpha(0.88f),
                active ? theme.Background : game.IsPlayable ? theme.Text : theme.Dim, 0.54f);
            // The first and the last one touch the margins that the button and the title share.
            float side = i / (count - 1f);
            token.rectTransform.Place(side, 0.5f, 0f, 0f, TokenSize, TokenSize);
            BerneoxUi.MakeButton(token, () => Select(game));
        }
    }

    /// <summary>Something to come back for. It leads to its game, and says how it is going.</summary>
    private void BuildDaily(RectTransform parent)
    {
        DailyChallenge challenge = daily.Current;
        if (challenge == null) return;
        Image row = BerneoxUi.CreatePanel(parent, "Reto de hoy", theme.Raised.WithAlpha(0.86f), 32f);
        row.rectTransform.Row(DailyTop, DailyHeight, Margin, Margin);
        int progress = daily.Progress(records);
        Image rim = BerneoxUi.CreateImage(row.transform, "Rim", BerneoxUi.Ring, theme.Selected);
        rim.rectTransform.Place(0f, 0.5f, 18f, 0f, 92f, 92f);
        Image done = BerneoxUi.CreateImage(row.transform, "Done", BerneoxUi.Ring, daily.done ? theme.Good : theme.Highlight);
        done.rectTransform.Place(0f, 0.5f, 18f, 0f, 92f, 92f);
        done.type = Image.Type.Filled;
        done.fillMethod = Image.FillMethod.Radial360;
        done.fillOrigin = (int)Image.Origin360.Top;
        done.fillAmount = (float)progress / challenge.Target;
        BerneoxUi.CreateIcon(row.transform, daily.done ? "check" : "fire", daily.done ? theme.Good : theme.Highlight).rectTransform.Place(0f, 0.5f, 40f, 0f, 48f, 48f);
        BerneoxUi.CreateText(row.transform, "Name", daily.done ? dailyJustDone ? "¡Reto de hoy cumplido!" : "Reto de hoy cumplido" : "Reto de hoy", 36, theme.Dim)
            .rectTransform.Row(16f, 44f, 132f, 210f);
        BerneoxUi.CreateText(row.transform, "Text", daily.done ? "Mañana habrá otro" : challenge.Text, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(58f, 52f, 132f, 170f);
        BerneoxUi.CreateText(row.transform, "Count", daily.done ? Counted(daily.completed, "reto", "retos") : progress + " de " + challenge.Target, 38, theme.Dim, TextAnchor.MiddleRight, UiWeight.SemiBold)
            .rectTransform.Row(0f, DailyHeight, 700f, 32f);
        BerneoxUi.MakeButton(row, () => Select(BerneoxCatalog.Find(challenge.Game)));
    }

    /// <summary>One line with the mark to beat.</summary>
    private string Hook(string game)
    {
        switch (game)
        {
            case "zombie":
                RunRecords best = records.Survival;
                if (best.runsPlayed == 0) return "Tu primera noche te espera";
                return best.bestHordesCleared == 0 ? "Tu récord: " + HudFormat.Clock(best.bestSeconds) + " en pie"
                    : "Tu récord: " + Counted(best.bestHordesCleared, "horda", "hordas") + ". ¿Llegas a la " + (best.bestHordesCleared + 1) + "?";
            case "reflex":
                int score = Mathf.Max(records.ReflexModes[0].bestScore, records.ReflexModes[1].bestScore);
                return score == 0 ? "Aún sin récord que batir" : "Tu récord: " + Counted(score, "punto", "puntos");
            case "memory":
                int level = Mathf.Max(records.Memory.timed.highestLevel, records.Memory.relaxed.highestLevel);
                return level == 0 ? "Empiezas por el nivel 1" : "Nivel " + level + " superado. Te espera el " + (level + 1);
            case "trivia":
                return records.Trivia.bestStreak == 0 ? "Aún sin racha que batir" : "Tu mejor racha: " + Counted(records.Trivia.bestStreak, "acierto", "aciertos");
            default:
                return records.Choices.rounds == 0 ? "Aquí no hay respuestas malas" : "Llevas " + Counted(records.Choices.rounds, "ronda", "rondas");
        }
    }

    private static string Counted(int amount, string one, string many) => amount + " " + (amount == 1 ? one : many);

    private static int IndexOf(BerneoxGame game)
    {
        int index = 0;
        while (BerneoxCatalog.Games[index] != game) index++;
        return index;
    }

    /// <summary>The next game around the fire.</summary>
    private void Step(int way)
    {
        int count = BerneoxCatalog.Games.Count;
        BerneoxSound.Play(Sfx.Tap, 0.35f);
        Select(BerneoxCatalog.Games[(IndexOf(selected) + way + count) % count], way);
    }

    private void Select(BerneoxGame game) => Select(game, IndexOf(game) >= IndexOf(selected) ? 1 : -1);

    private void Select(BerneoxGame game, int way)
    {
        if (leaving || game == selected) return;
        selected = game;
        // The words answer at once; the camera takes its time.
        wordsSide = way;
        stage.Show(game.Id, false);
        Rebuild();
    }

    private void Play()
    {
        if (leaving || !selected.IsPlayable) return;
        leaving = true;
        StartCoroutine(Leave(selected.Scene));
    }

    private IEnumerator Leave(string scene)
    {
        CanvasGroup cover = CreateCover();
        cover.alpha = 0f;
        BerneoxUi.CreateText(cover.transform, "Loading", selected.Id == "zombie" ? "Entrando en el bosque" : selected.Title, 72, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Fill();
        bool still = BerneoxPreferences.ReducedMotion;
        const float length = 0.42f;
        for (float time = 0f; time < length; time += Time.unscaledDeltaTime)
        {
            float t = time / length;
            contentGroup.alpha = 1f - Mathf.Clamp01(t * 2f);
            if (!still) stage.Approach = t * t;
            cover.alpha = Mathf.InverseLerp(0.35f, 1f, t);
            yield return null;
        }
        cover.alpha = 1f;
        yield return null;
        yield return SceneManager.LoadSceneAsync(scene);
    }

    // ---- Opening -------------------------------------------------------------------------

    /// <summary>In the dark, somebody lights the fire, and its light finds the name.</summary>
    private IEnumerator PlayOpening()
    {
        bool still = BerneoxPreferences.ReducedMotion;
        contentGroup.alpha = 0f;
        contentGroup.blocksRaycasts = false;
        Image cover = BerneoxUi.CreateImage(canvas, "Opening", null, BerneoxPalette.Night);
        cover.rectTransform.Fill();
        CanvasGroup group = cover.gameObject.AddComponent<CanvasGroup>();
        Button skip = BerneoxUi.MakeButton(cover, () => skipOpening = true);
        skip.transition = Selectable.Transition.None;
        Text name = BerneoxUi.CreateText(cover.transform, "Name", Wordmark, 230, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.Display);
        name.rectTransform.Place(0.5f, 0.83f, 0f, 0f, 1000f, 270f);
        Text line = BerneoxUi.CreateText(cover.transform, "Line", "Cinco juegos alrededor de una hoguera", 46, BerneoxPalette.Mist, TextAnchor.MiddleCenter);
        line.rectTransform.Place(0.5f, 0.83f, 0f, -196f, 1000f, 60f);
        name.color = line.color = BerneoxPalette.Mist.WithAlpha(0f);
        stage.FireLevel = still ? 1f : 0f;

        float length = still ? 0.9f : 2.5f;
        bool crackled = false;
        for (float time = 0f; time < length && !skipOpening; time += Time.unscaledDeltaTime)
        {
            float t = still ? 1f : Mathf.InverseLerp(0.35f, 1.25f, time);
            if (t > 0f && !crackled)
            {
                crackled = true;
                BerneoxSound.Play(Sfx.Craft, 0.4f);
            }
            // A flare first, and then the fire settles.
            if (!still) stage.FireLevel = Mathf.SmoothStep(0f, 1f, t) + 0.6f * Mathf.Sin(t * Mathf.PI);
            cover.color = BerneoxPalette.Night.WithAlpha(1f - 0.85f * Mathf.SmoothStep(0f, 1f, t));
            float lit = still ? 1f : Mathf.InverseLerp(0.7f, 1.4f, time);
            name.color = Color.Lerp(BerneoxPalette.Flame, BerneoxPalette.Mist, lit).WithAlpha(lit);
            line.color = BerneoxPalette.Mist.WithAlpha(still ? 1f : Mathf.InverseLerp(1.2f, 1.7f, time));
            yield return null;
        }
        stage.FireLevel = 1f;
        // Rebuilt by a touch or not, the page that is on screen now is the one that comes in.
        contentGroup.blocksRaycasts = true;
        const float fade = 0.35f;
        for (float time = 0f; time < fade && !still; time += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - time / fade;
            contentGroup.alpha = time / fade;
            yield return null;
        }
        contentGroup.alpha = 1f;
        Destroy(cover.gameObject);
    }

    private CanvasGroup CreateCover()
    {
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, BerneoxPalette.Night);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        return cover.gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>Full-width row inside the margins, measured up from the bottom edge.</summary>
    private static void PlaceRow(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Margin, bottom);
        rect.offsetMax = new Vector2(-Margin, bottom + height);
    }
}
