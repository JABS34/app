using System.Collections;
using System.Collections.Generic;
using Berneox.Choices;
using Berneox.Memory;
using Berneox.Reflex;
using Berneox.Trivia;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Start screen of BERNEOX: opening, catalog, profile and settings. It works offline and
/// keeps only preferences and personal records, on this device.
/// </summary>
public sealed class BerneoxHubController : MonoBehaviour
{
    private const string Wordmark = "BERNEOX";
    private const float LetterSpacing = 118f;
    private const float NavigationHeight = 168f;
    private const float Margin = 56f;
    private const float StageEdge = 0.4f;

    private static bool openingShown;
    /// <summary>Kept between scenes: coming back from a game shows that same game.</summary>
    private static BerneoxGame selected;

    private enum Page { Games, Profile, Settings }

    private BerneoxTheme theme;
    private HubStage stage;
    private RectTransform canvas;
    private RectTransform content;
    private Page page = Page.Games;
    /// <summary>Game whose records the profile shows.</summary>
    private BerneoxGame profile;
    private bool confirmingReset;
    private bool leaving;
    private bool skipOpening;
    private float tilesOffset;
    private const float TileWidth = 304f;
    private const float TileGap = 20f;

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
        BerneoxSound.SetLoops(BerneoxSound.HubMusic, 0.4f);
        profile = selected.IsPlayable ? selected : BerneoxCatalog.Games[0];
        tilesOffset = OffsetToSee(selected);

        stage = new GameObject("Hub Stage").AddComponent<HubStage>();
        stage.Build();
        stage.Show(selected.Id);
        canvas = BerneoxUi.CreateCanvas("BERNEOX Hub", new Vector2(1080f, 1920f), false, 10);
        Rebuild();
        if (openingShown) return;
        openingShown = true;
        StartCoroutine(PlayOpening());
    }

    private void Update()
    {
        // Android sends its back gesture as Escape.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && page != Page.Games) Open(Page.Games);
    }

    // ---- Structure -----------------------------------------------------------------------

    private void Rebuild()
    {
        theme = BerneoxTheme.Current;
        stage.ApplyTheme(theme.Background, BerneoxPreferences.DarkTheme);
        if (content != null) Destroy(content.gameObject);
        content = BerneoxUi.CreateRect(canvas, "Content").Fill();
        content.SetSiblingIndex(0);

        if (page == Page.Games)
        {
            // Solid under the text, open above it, so the 3D scene shows through the upper part.
            Image lower = BerneoxUi.CreateImage(content, "Lower Ground", null, theme.Background);
            lower.rectTransform.anchorMin = Vector2.zero;
            lower.rectTransform.anchorMax = new Vector2(1f, StageEdge);
            lower.rectTransform.offsetMin = lower.rectTransform.offsetMax = Vector2.zero;
            Image blend = BerneoxUi.CreateImage(content, "Blend", BerneoxUi.FadeUp, theme.Background);
            blend.rectTransform.anchorMin = new Vector2(0f, StageEdge);
            blend.rectTransform.anchorMax = new Vector2(1f, StageEdge);
            blend.rectTransform.pivot = new Vector2(0.5f, 0f);
            blend.rectTransform.sizeDelta = new Vector2(0f, 220f);
            blend.rectTransform.anchoredPosition = Vector2.zero;
        }
        else BerneoxUi.CreateImage(content, "Ground", null, theme.Background).rectTransform.Fill();

        RectTransform safe = BerneoxUi.CreateSafeArea(content);
        BerneoxUi.CreateText(safe, "Wordmark", Wordmark, 58, page == Page.Games ? theme.OnStage : theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(34f, 80f, Margin, Margin);
        if (page == Page.Games) BuildGames(safe);
        else if (page == Page.Profile) BuildProfile(safe);
        else BuildSettings(safe);
        BuildNavigation(safe);
    }

    private void Open(Page next)
    {
        if (leaving) return;
        page = next;
        confirmingReset = false;
        Rebuild();
    }

    private void BuildNavigation(RectTransform parent)
    {
        Image bar = BerneoxUi.CreatePanel(parent, "Navigation", theme.Raised, 44f);
        RectTransform rect = bar.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Margin - 16f, 24f);
        rect.offsetMax = new Vector2(16f - Margin, 24f + NavigationHeight);
        AddDestination(rect, 0, "Juegos", "play", Page.Games);
        AddDestination(rect, 1, "Perfil", "trophy", Page.Profile);
        AddDestination(rect, 2, "Ajustes", "gear", Page.Settings);
    }

    private void AddDestination(RectTransform bar, int index, string label, string icon, Page target)
    {
        bool active = page == target;
        Image surface = BerneoxUi.CreatePanel(bar, label, active ? theme.Accent : theme.Raised, 36f);
        surface.rectTransform.anchorMin = new Vector2(index / 3f, 0f);
        surface.rectTransform.anchorMax = new Vector2((index + 1) / 3f, 1f);
        surface.rectTransform.offsetMin = new Vector2(12f, 12f);
        surface.rectTransform.offsetMax = new Vector2(-12f, -12f);
        Color ink = active ? theme.OnAccent : theme.Dim;
        BerneoxUi.CreateIcon(surface.transform, icon, ink).rectTransform.Place(0.5f, 1f, 0f, -18f, 58f, 58f);
        BerneoxUi.CreateText(surface.transform, "Label", label, 36, ink, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Place(0.5f, 0f, 0f, 12f, 280f, 48f);
        BerneoxUi.MakeButton(surface, () => Open(target));
    }

    // ---- Games ---------------------------------------------------------------------------

    private void BuildGames(RectTransform parent)
    {
        const float tilesBottom = NavigationHeight + 56f;
        const float tileHeight = 260f;
        BuildTiles(parent, tilesBottom, tileHeight);

        float bottom = tilesBottom + tileHeight + 36f;
        Button action = BerneoxUi.CreateButton(parent, selected.IsPlayable ? "Jugar" : "Todavía no se puede jugar",
            selected.IsPlayable ? theme.Accent : theme.Raised, selected.IsPlayable ? theme.OnAccent : theme.Dim, Play, 52, 36f);
        action.interactable = selected.IsPlayable;
        PlaceRow((RectTransform)action.transform, bottom, 148f);
        bottom += 148f + 34f;
        Text detail = BerneoxUi.CreateText(parent, "Detail", selected.Detail, 36, theme.Dim, TextAnchor.LowerLeft);
        PlaceRow(detail.rectTransform, bottom, 56f);
        bottom += 60f;
        Text summary = BerneoxUi.CreateText(parent, "Summary", selected.Summary, 42, theme.Text, TextAnchor.LowerLeft);
        PlaceRow(summary.rectTransform, bottom, 60f);
        bottom += 60f;
        Text title = BerneoxUi.CreateText(parent, "Title", selected.Title, 92, theme.Text, TextAnchor.LowerLeft, UiWeight.SemiBold);
        PlaceRow(title.rectTransform, bottom, 112f);
    }

    /// <summary>How far the list must move for a tile to be whole on the screen.</summary>
    private static float OffsetToSee(BerneoxGame game)
    {
        int index = 0;
        while (BerneoxCatalog.Games[index] != game) index++;
        float end = Margin * 2f + (index + 1) * (TileWidth + TileGap) - TileGap;
        return Mathf.Min(0f, 1080f - end);
    }

    private void BuildTiles(RectTransform parent, float bottom, float height)
    {
        const float width = TileWidth;
        const float gap = TileGap;
        RectTransform viewport = BerneoxUi.CreateRect(parent, "Catalog");
        PlaceRow(viewport, bottom, height);
        viewport.offsetMin = new Vector2(0f, viewport.offsetMin.y);
        viewport.offsetMax = new Vector2(0f, viewport.offsetMax.y);
        viewport.gameObject.AddComponent<RectMask2D>();
        BerneoxUi.CreateImage(viewport, "Touch Area", null, Color.clear).rectTransform.Fill();
        viewport.GetChild(0).GetComponent<Image>().raycastTarget = true;

        float total = Margin * 2f + BerneoxCatalog.Games.Count * (width + gap) - gap;
        RectTransform strip = BerneoxUi.CreateRect(viewport, "Strip").Place(0f, 0.5f, 0f, 0f, total, height);
        for (int i = 0; i < BerneoxCatalog.Games.Count; i++)
        {
            BerneoxGame game = BerneoxCatalog.Games[i];
            bool active = game == selected;
            Image tile = BerneoxUi.CreatePanel(strip, game.Title, active ? theme.Selected : theme.Raised, 36f);
            tile.rectTransform.Place(0f, 0f, Margin + i * (width + gap), 0f, width, height);
            BerneoxUi.CreateIcon(tile.transform, game.Icon, game.IsPlayable || active ? theme.AccentText : theme.Dim).rectTransform.Place(0f, 1f, 26f, -24f, 92f, 92f);
            BerneoxUi.CreateText(tile.transform, "Name", game.Title, 37, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(130f, 52f, 26f, 8f);
            BerneoxUi.CreateText(tile.transform, "State", game.IsPlayable ? "Disponible" : "En planes", 33, game.IsPlayable ? theme.Good : theme.Dim)
                .rectTransform.Row(182f, 48f, 26f, 8f);
            BerneoxUi.MakeButton(tile, () => Select(game));
        }

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = strip;
        scroll.viewport = viewport;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        // Rebuilding must not lose the place the player had scrolled to.
        strip.anchoredPosition = new Vector2(tilesOffset, 0f);
        scroll.onValueChanged.AddListener(_ => tilesOffset = strip.anchoredPosition.x);
    }

    private void Select(BerneoxGame game)
    {
        if (leaving) return;
        selected = game;
        stage.Show(game.Id);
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
        BerneoxUi.CreateText(cover.transform, "Loading", selected.Id == "zombie" ? "Preparando el bosque" : "Preparando " + selected.Title, 46, theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        yield return Fade(cover, 1f, 0.25f);
        yield return SceneManager.LoadSceneAsync(scene);
    }

    // ---- Profile -------------------------------------------------------------------------

    private void BuildProfile(RectTransform parent)
    {
        AddHeading(parent, 150f, "Tu perfil");
        RectTransform tabs = BerneoxUi.CreateRect(parent, "Tabs").Row(262f, 116f, Margin, Margin);
        List<BerneoxGame> playable = new List<BerneoxGame>();
        foreach (BerneoxGame game in BerneoxCatalog.Games) if (game.IsPlayable) playable.Add(game);
        for (int i = 0; i < playable.Count; i++) AddTab(tabs, i, playable.Count, playable[i]);
        float top = profile.Id == "reflex" ? BuildReflexProfile(parent, 414f)
            : profile.Id == "memory" ? BuildMemoryProfile(parent, 414f)
            : profile.Id == "trivia" ? BuildTriviaProfile(parent, 414f)
            : profile.Id == "choices" ? BuildChoicesProfile(parent, 414f)
            : BuildSurvivalProfile(parent, 414f);
        AddSubheading(parent, top, "COINS");
        AddParagraph(parent, top + 64f, 150f, "Aún no se pueden ganar. Serán monedas internas, sin canje por dinero, y llegarán cuando el servidor valide los resultados.");
    }

    private void AddTab(RectTransform tabs, int column, int count, BerneoxGame game)
    {
        bool active = profile == game;
        Button tab = BerneoxUi.CreateButton(tabs, game.ShortTitle, active ? theme.Selected : theme.Raised, active ? theme.Text : theme.Dim, () =>
        {
            profile = game;
            Rebuild();
        }, 38, 32f);
        ((RectTransform)tab.transform).Column(column, count, 20f);
    }

    private float BuildSurvivalProfile(RectTransform parent, float top)
    {
        RunRecords records = SurvivalSession.LoadRecords();
        AddFigures(parent, top, HudFormat.Clock(records.bestSeconds), "Mejor tiempo", records.bestHordesCleared.ToString(), "Hordas superadas",
            records.bestScore.ToString(), "Mejor puntuación");
        top += 244f;
        AddSubheading(parent, top, "Logros");
        top += 70f;
        foreach (LocalAchievement goal in LocalAchievements.All)
        {
            AddAchievement(parent, top, goal, records);
            top += 142f;
        }
        return top + 10f;
    }

    private float BuildReflexProfile(RectTransform parent, float top)
    {
        ReflexRecords records = ReflexScreen.LoadRecords();
        foreach (ReflexMode mode in new[] { ReflexMode.Normal, ReflexMode.Calm })
        {
            ReflexModeRecords best = records.For(mode);
            AddSubheading(parent, top, "Ritmo " + ReflexScreen.Name(mode).ToLowerInvariant());
            AddFigures(parent, top + 80f, best.bestScore.ToString(), "Mejor puntuación", best.bestReactionMs == 0 ? "–" : best.bestReactionMs + " ms", "Reacción media",
                best.bestStreak.ToString(), "Mejor racha");
            string detail = best.gamesPlayed == 0 ? "Aún no has jugado con este ritmo."
                : best.bestAccuracy == 0 ? "La reacción y la precisión cuentan desde 10 aciertos en una partida." : "Mejor precisión: " + best.bestAccuracy + " %.";
            AddParagraph(parent, top + 322f, 60f, detail);
            top += 440f;
        }
        return top;
    }

    private float BuildMemoryProfile(RectTransform parent, float top)
    {
        MemoryRecords records = MemoryScreen.LoadRecords();
        AddFigures(parent, top, records.timed.highestLevel.ToString(), "Nivel más alto con límite", records.relaxed.highestLevel.ToString(), "Nivel más alto sin límite");
        top += 244f;
        AddSubheading(parent, top, "Mejor tiempo y menos fallos");
        top += 76f;
        AddRecordRow(parent, ref top, "Tablero", "Con límite", "Sin límite", theme.Dim);
        for (int i = 0; i < MemoryLevels.Sizes.Length; i++)
            AddRecordRow(parent, ref top, MemoryLevels.Sizes[i].ToString(), Describe(records.timed.sizes[i]), Describe(records.relaxed.sizes[i]), theme.Text);
        return top + 40f;
    }

    private float BuildTriviaProfile(RectTransform parent, float top)
    {
        TriviaRecords records = TriviaScreen.LoadRecords();
        AddFigures(parent, top, records.bestTimedScore.ToString(), "Récord con tiempo", records.bestRelaxedScore.ToString(), "Récord sin tiempo",
            records.bestStreak.ToString(), "Mejor racha");
        top += 244f;
        AddSubheading(parent, top, "Aciertos por tema");
        top += 76f;
        for (int i = 0; i < TriviaCategories.Count; i++)
        {
            int asked = records.asked[i];
            AddRecordRow(parent, ref top, TriviaCategories.Names[i], asked == 0 ? "–" : records.hits[i] + " de " + asked,
                asked == 0 ? string.Empty : Mathf.RoundToInt(records.hits[i] * 100f / asked) + " %", theme.Text);
        }
        return top + 40f;
    }

    private float BuildChoicesProfile(RectTransform parent, float top)
    {
        ChoicesRecords records = ChoicesScreen.LoadRecords();
        int completed = 0;
        foreach (int times in records.completed) completed += times;
        AddFigures(parent, top, records.rounds.ToString(), "Rondas terminadas", completed.ToString(), "Temas completados");
        top += 244f;
        AddSubheading(parent, top, "Decisiones vistas");
        top += 76f;
        for (int i = 0; i < DilemmaCategories.Count; i++)
        {
            int times = records.completed[i];
            AddRecordRow(parent, ref top, DilemmaCategories.Names[i], ChoicesScreen.Progress(records, i),
                times == 0 ? string.Empty : times == 1 ? "1 vez entero" : times + " veces entero", theme.Text);
        }
        AddParagraph(parent, top + 20f, 60f, "Lo que eliges no se guarda.");
        return top + 110f;
    }

    private static string Describe(MemorySizeRecord best) =>
        best.timesSolved == 0 ? "–" : MemoryScreen.Clock(best.bestMilliseconds) + ", " + MemoryScreen.Mistakes(best.fewestMistakes).ToLowerInvariant();

    private void AddRecordRow(RectTransform parent, ref float top, string name, string first, string second, Color ink)
    {
        BerneoxUi.CreateText(parent, "Name", name, 40, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(top, 72f, Margin, 670f);
        BerneoxUi.CreateText(parent, "First", first, 38, ink).rectTransform.Row(top, 72f, 420f, 350f);
        BerneoxUi.CreateText(parent, "Second", second, 38, ink).rectTransform.Row(top, 72f, 740f, 40f);
        top += 72f;
    }

    /// <summary>A row of tiles, given as pairs of value and name.</summary>
    private void AddFigures(RectTransform parent, float top, params string[] pairs)
    {
        RectTransform row = BerneoxUi.CreateRect(parent, "Figures").Row(top, 220f, Margin, Margin);
        for (int i = 0; i < pairs.Length; i += 2)
            BerneoxUi.CreateFigure(row, pairs[i], pairs[i + 1], theme).rectTransform.Column(i / 2, pairs.Length / 2, 20f);
    }

    private void AddAchievement(RectTransform parent, float top, LocalAchievement goal, RunRecords records)
    {
        int progress = goal.Progress(records);
        bool done = progress >= goal.Target;
        RectTransform row = BerneoxUi.CreateRect(parent, goal.Title).Row(top, 130f, Margin, Margin);
        Image badge = BerneoxUi.CreateImage(row, "Badge", BerneoxUi.Circle, done ? theme.Accent : theme.Raised);
        badge.rectTransform.Place(0f, 0.5f, 0f, 0f, 96f, 96f);
        BerneoxUi.CreateIcon(badge.transform, done ? "check" : "trophy", done ? theme.OnAccent : theme.Dim).rectTransform.Fill(24f, 24f, 24f, 24f);
        BerneoxUi.CreateText(row, "Title", goal.Title, 40, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(4f, 50f, 124f, 190f);
        BerneoxUi.CreateText(row, "Detail", goal.Detail, 33, theme.Dim).rectTransform.Row(52f, 44f, 124f, 190f);
        BerneoxUi.CreateText(row, "Count", progress + " de " + goal.Target, 34, done ? theme.Good : theme.Dim, TextAnchor.MiddleRight, UiWeight.SemiBold)
            .rectTransform.Row(4f, 50f, 600f, 0f);
        Image track = BerneoxUi.CreatePanel(row, "Track", theme.Raised, 6f);
        track.raycastTarget = false;
        track.rectTransform.Row(106f, 12f, 124f, 0f);
        if (progress == 0) return;
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", done ? theme.Good : theme.Accent, 6f);
        fill.raycastTarget = false;
        fill.rectTransform.Fill();
        fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.02f, (float)progress / goal.Target), 1f);
    }

    // ---- Settings ------------------------------------------------------------------------

    private void BuildSettings(RectTransform parent)
    {
        AddHeading(parent, 150f, "Ajustes");
        AddParagraph(parent, 246f, 60f, "Se guardan solo en este dispositivo.");
        float top = 326f;
        AddToggle(parent, ref top, "Tema oscuro", "Descansa la vista de noche", BerneoxPreferences.DarkTheme, value => BerneoxPreferences.DarkTheme = value);
        AddToggle(parent, ref top, "Movimiento reducido", "Quita la entrada animada y los balanceos", BerneoxPreferences.ReducedMotion, value => BerneoxPreferences.ReducedMotion = value);
        AddToggle(parent, ref top, "Letra grande", "En Trivia y en ¿Qué prefieres?", BerneoxPreferences.LargeText, value => BerneoxPreferences.LargeText = value);
        AddToggle(parent, ref top, "Efectos de sonido", "Golpes, avisos y botones", BerneoxPreferences.Effects, value => BerneoxPreferences.Effects = value);
        AddToggle(parent, ref top, "Música y ambiente", "También los sonidos del bosque", BerneoxPreferences.Music, value => BerneoxPreferences.Music = value);

        AddSubheading(parent, top + 24f, "Tus datos");
        AddParagraph(parent, top + 94f, 104f, "BERNEOX no pide datos personales. Aquí solo hay récords y preferencias, y puedes borrar los récords cuando quieras.");
        Button reset = BerneoxUi.CreateButton(parent, confirmingReset ? "Toca otra vez para borrarlos" : "Borrar mis récords",
            confirmingReset ? BerneoxPalette.Ember : theme.Raised, confirmingReset ? BerneoxPalette.Night : theme.Text, ResetRecords, 42, 36f);
        ((RectTransform)reset.transform).Row(top + 212f, 130f, Margin, Margin);
        AddParagraph(parent, top + 366f, 60f, "BERNEOX " + Application.version + ", en desarrollo.");
    }

    private void AddToggle(RectTransform parent, ref float top, string title, string detail, bool value, System.Action<bool> change)
    {
        Image row = BerneoxUi.CreatePanel(parent, title, theme.Raised, 36f);
        row.rectTransform.Row(top, 162f, Margin, Margin);
        top += 180f;
        BerneoxUi.CreateText(row.transform, "Title", title, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(24f, 58f, 34f, 220f);
        BerneoxUi.CreateText(row.transform, "Detail", detail, 33, theme.Dim).rectTransform.Row(82f, 50f, 34f, 190f);
        Image track = BerneoxUi.CreatePanel(row.transform, "Switch", value ? theme.Accent : theme.Dim, 38f);
        track.raycastTarget = false;
        track.rectTransform.Place(1f, 0.5f, -34f, 0f, 136f, 76f);
        BerneoxUi.CreateImage(track.transform, "Knob", BerneoxUi.Circle, theme.OnAccent).rectTransform.Place(value ? 1f : 0f, 0.5f, value ? -8f : 8f, 0f, 60f, 60f);
        BerneoxUi.MakeButton(row, () =>
        {
            change(!value);
            Rebuild();
        });
    }

    private void ResetRecords()
    {
        if (confirmingReset)
        {
            SurvivalSession.DeleteRecords();
            ReflexScreen.DeleteRecords();
            MemoryScreen.DeleteRecords();
            TriviaScreen.DeleteRecords();
            ChoicesScreen.DeleteRecords();
        }
        confirmingReset = !confirmingReset;
        Rebuild();
    }

    // ---- Opening -------------------------------------------------------------------------

    private IEnumerator PlayOpening()
    {
        CanvasGroup cover = CreateCover();
        Button skip = BerneoxUi.MakeButton(cover.GetComponent<Image>(), () => skipOpening = true);
        skip.transition = Selectable.Transition.None;
        RectTransform row = BerneoxUi.CreateRect(cover.transform, "Letters").Place(0.5f, 0.55f, 0f, 0f, 900f, 200f);
        var letters = new List<RectTransform>();
        for (int i = 0; i < Wordmark.Length; i++)
        {
            Text letter = BerneoxUi.CreateText(row, "Letter " + Wordmark[i], Wordmark[i].ToString(), 168, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold);
            letters.Add(letter.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 160f, 200f));
        }
        Text line = BerneoxUi.CreateText(cover.transform, "Line", "Un lugar, muchos juegos", 44, BerneoxPalette.Dim, TextAnchor.MiddleCenter);
        line.rectTransform.Place(0.5f, 0.55f, 0f, -140f, 900f, 60f);
        line.color = BerneoxPalette.Dim.WithAlpha(0f);

        const float travel = 0.62f;
        const float stagger = 0.07f;
        bool still = BerneoxPreferences.ReducedMotion;
        float length = still ? 0.7f : travel + stagger * letters.Count + 0.5f;
        for (float time = 0f; time < length && !skipOpening; time += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < letters.Count; i++)
            {
                float target = (i - (letters.Count - 1) * 0.5f) * LetterSpacing;
                // Outer letters start first, so both halves close towards the middle.
                float delay = Mathf.Min(i, letters.Count - 1 - i) * stagger;
                float t = still ? 1f : Mathf.Clamp01((time - delay) / travel);
                float eased = 1f - Mathf.Pow(1f - t, 4f);
                float side = i < letters.Count / 2 ? -1f : i > letters.Count / 2 ? 1f : i % 2 == 0 ? -1f : 1f;
                letters[i].anchoredPosition = new Vector2(Mathf.LerpUnclamped(target + side * 1300f, target, eased), 0f);
            }
            line.color = BerneoxPalette.Dim.WithAlpha(still ? 1f : Mathf.InverseLerp(travel, travel + 0.35f, time));
            yield return null;
        }
        yield return Fade(cover, 0f, still ? 0.01f : 0.4f);
        Destroy(cover.gameObject);
    }

    private CanvasGroup CreateCover()
    {
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, BerneoxPalette.Night);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        return cover.gameObject.AddComponent<CanvasGroup>();
    }

    private static IEnumerator Fade(CanvasGroup group, float target, float seconds)
    {
        float from = group.alpha;
        for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, target, time / seconds);
            yield return null;
        }
        group.alpha = target;
    }

    // ---- Shared pieces -------------------------------------------------------------------

    private void AddHeading(RectTransform parent, float top, string text) =>
        BerneoxUi.CreateText(parent, text, text, 84, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(top, 96f, Margin, Margin);

    private void AddSubheading(RectTransform parent, float top, string text) =>
        BerneoxUi.CreateText(parent, text, text, 48, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(top, 62f, Margin, Margin);

    private void AddParagraph(RectTransform parent, float top, float height, string text) =>
        BerneoxUi.CreateText(parent, "Paragraph", text, 36, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(top, height, Margin, Margin);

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
