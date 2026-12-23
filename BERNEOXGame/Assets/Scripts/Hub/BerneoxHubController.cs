using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Berneox.Account;
using Berneox.Piano;
using Berneox.Progress;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.InputSystem;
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
    /// <summary>Seconds of each frame that building the clearing may take while the logo moves.</summary>
    private const double BuildSlice = 0.007;
    private const int WarmFrames = 3;
    private static readonly System.Func<double> Clock = () => Time.realtimeSinceStartupAsDouble;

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
    /// <summary>The logo, while it covers everything.</summary>
    private LogoIntro intro;
    /// <summary>The scene is being drawn for the first time, under the logo, so that the phone gets it ready.</summary>
    private bool warming;
    /// <summary>What changes on the page of the games when another one is chosen, and how high it sits.</summary>
    private RectTransform games, tokens;
    private float tokensBottom, wordsBottom;
    /// <summary>What moves behind Profile and Settings, and the theme that it was painted with.</summary>
    private LivingBackdrop backdrop;
    private bool backdropDark;
    private UiSparks sparks;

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
        Time.timeScale = 1f;
        SurvivalSession.RecoverUnfinishedRun();
        records = PlayerProgress.Load();
        daily = PlayerProgress.RefreshDaily(records, out dailyJustDone);
        BerneoxPass.Refresh(records, daily);
        profile = selected.IsPlayable ? selected : BerneoxCatalog.Games[0];

        StepQueue work = new StepQueue();
        stage = new GameObject("Hub Stage").AddComponent<HubStage>();
        stage.Build(work);
        FramePace.Begin(true, true);
        canvas = BerneoxUi.CreateCanvas("BERNEOX Hub", new Vector2(1080f, 1920f), 10);
        sparks = UiSparks.Create("Hub Sparks", new Vector2(1080f, 1920f), 20);
        BerneoxWallet.Changed += RefreshChip;
        BerneoxPass.Changed += RefreshPassChip;
        BerneoxPass.Dressed += stage.Dress;
        work.Add(0f, () =>
        {
            Rebuild();
            stage.Show(selected.Id, true);
        });
        if (openingShown)
        {
            work.Run(double.PositiveInfinity, Clock);
            StartCoroutine(OfferGifts(0.5f));
            BerneoxSound.SetLoops(BerneoxSound.HubMusic, 0.4f, BerneoxSound.NightAmbience, 0.35f);
            return;
        }
        openingShown = true;
        StartCoroutine(PlayOpening(work));
    }

    private void OnDestroy()
    {
        BerneoxWallet.Changed -= RefreshChip;
        BerneoxPass.Changed -= RefreshPassChip;
        BerneoxPass.Dressed -= stage.Dress;
    }

    private void Update()
    {
        // Android sends its back gesture as Escape.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) GoBack();
        if (words == null) return;
        MeasureClearing();
        wordsSide = BerneoxPreferences.ReducedMotion ? 0f : Mathf.MoveTowards(wordsSide, 0f, Mathf.Max(0.6f, Mathf.Abs(wordsSide) * 9f) * Time.unscaledDeltaTime);
        words.anchoredPosition = new Vector2(wordsSide * 90f, words.anchoredPosition.y);
        wordsGroup.alpha = 1f - Mathf.Abs(wordsSide);
    }

    /// <summary>
    /// Under a page that covers it all, neither the clearing nor this interface has any work. It goes after the
    /// touches of the frame, so that both are back before the page that has just closed stops being seen.
    /// </summary>
    private void LateUpdate()
    {
        bool covered = TicketShop.IsOpen || PassPage.IsOpen;
        stage.IsHidden = !warming && (intro != null || page != Page.Games || covered);
        if (content == null || content.gameObject.activeSelf != covered) return;
        content.gameObject.SetActive(!covered);
        if (!covered) RefreshPassChip();
    }

    private void GoBack()
    {
        if (TicketShop.Close() || PassPage.Close()) return;
        if (gift != null) gift.Take();
        else if (page != Page.Games) Open(Page.Games);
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
        if (content != null) Destroy(content.gameObject);
        content = BerneoxUi.CreateRect(canvas, "Content").Fill();
        content.SetSiblingIndex(0);
        contentGroup = content.gameObject.AddComponent<CanvasGroup>();
        words = tokens = games = null;
        chip = passChip = null;
        chipLabel = null;

        ShowBackdrop(page != Page.Games);
        if (page == Page.Games)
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

    /// <summary>The scene rests behind the flat pages, and something lighter moves instead.</summary>
    private void ShowBackdrop(bool shown)
    {
        bool dark = BerneoxPreferences.DarkTheme;
        if (shown && (backdrop == null || backdropDark != dark))
        {
            if (backdrop != null) Destroy(backdrop.gameObject);
            float light = dark ? 0.2f : 0.34f;
            backdrop = LivingBackdrop.Create("Hub Backdrop", 5, theme.Background, BerneoxPalette.Hex(0x8D63E6).WithAlpha(light), BerneoxPalette.Flame.WithAlpha(light), theme.Text,
                "trophy", "fire", "moon", "memory_star", "memory_crown");
            backdropDark = dark;
        }
        if (backdrop != null) backdrop.gameObject.SetActive(shown);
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
        accountNote = null;
        scrolled = 0f;
        chosenMedal = null;
        arriving = true;
        Rebuild();
        arriving = false;
        if (page == Page.Games) StartCoroutine(OfferGifts(0.3f));
        if (scrollPage == null || page == Page.Games) return;
        for (int i = 0; i < scrollPage.childCount; i++) UiMotion.Arrive((RectTransform)scrollPage.GetChild(i), 0f, -110f, 0.03f + 0.03f * i);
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
        BerneoxUi.CreateIcon(surface.transform, icon, ink, active).rectTransform.Place(0.5f, 1f, 0f, -20f, 54f, 54f);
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
        BuildChip(parent);
        BuildPassChip(parent);
        BuildDaily(parent);

        games = parent;
        float bottom = NavigationHeight + 40f;
        tokensBottom = bottom;
        bottom += TokenSize + 40f;
        Button action = BerneoxUi.CreateButton(parent, selected.IsPlayable ? "Jugar" : "Todavía no disponible",
            selected.IsPlayable ? theme.Accent : theme.Raised, selected.IsPlayable ? theme.OnAccent : theme.Dim, Play, 58, 40f);
        action.interactable = selected.IsPlayable;
        ButtonShine.Add(action);
        PlaceRow((RectTransform)action.transform, bottom, 156f);
        wordsBottom = bottom + 156f + 34f;
        ShowSelected();
    }

    /// <summary>The words and the tokens of the chosen game. The rest of the page does not depend on it, and stays.</summary>
    private void ShowSelected()
    {
        if (tokens != null) Destroy(tokens.gameObject);
        if (words != null) Destroy(words.gameObject);
        BuildTokens(games, tokensBottom);
        words = BerneoxUi.CreateRect(games, "Words");
        wordsGroup = words.gameObject.AddComponent<CanvasGroup>();
        wordsGroup.blocksRaycasts = false;
        PlaceRow(words, wordsBottom, 300f);
        BerneoxUi.CreateText(words, "Title", selected.Title, 156, theme.Text, TextAnchor.LowerLeft, UiWeight.Display).rectTransform.Row(0f, 190f);
        BerneoxUi.CreateText(words, "Summary", selected.Summary, 44, theme.Text).rectTransform.Row(188f, 58f);
        BerneoxUi.CreateText(words, "Best", selected.IsPlayable ? Hook(selected.Id) : "Sus textos están en revisión", 40, theme.Dim).rectTransform.Row(246f, 54f);
    }

    /// <summary>Five round tokens: every game at one touch, without competing with the main button.</summary>
    private void BuildTokens(RectTransform parent, float bottom)
    {
        RectTransform row = tokens = BerneoxUi.CreateRect(parent, "Tokens");
        PlaceRow(row, bottom, TokenSize);
        int count = BerneoxCatalog.Games.Count;
        for (int i = 0; i < count; i++)
        {
            BerneoxGame game = BerneoxCatalog.Games[i];
            bool active = game == selected;
            RectTransform cell = BerneoxUi.CreateRect(row, "Cell").Column(i, count, 0f);
            Image token = CreateToken(cell, game, active, game.IsPlayable ? 1f : 0.4f);
            // The first and the last one touch the margins that the button and the title share.
            float side = i / (count - 1f);
            token.rectTransform.Place(side, 0.5f, 0f, 0f, TokenSize, TokenSize);
            // The one that has just been chosen jumps into its ring.
            if (active && wordsSide != 0f) UiMotion.Beat(token.rectTransform, 0.2f, 0.34f);
            BerneoxUi.MakeButton(token, () => Select(game)).Reaching(8f);
        }
    }

    /// <summary>A clear disc with the drawing of a game. The chosen one is lit, has a ring and moves by itself.</summary>
    private Image CreateToken(Transform parent, BerneoxGame game, bool active, float alpha)
    {
        Image token = BerneoxUi.CreateImage(parent, game.Title, BerneoxUi.Circle, active ? theme.Selected.WithAlpha(0.94f) : theme.Raised.WithAlpha(0.62f));
        token.raycastTarget = true;
        if (active)
        {
            BerneoxUi.CreateImage(token.transform, "Halo", BerneoxUi.Soft, theme.Highlight.WithAlpha(0.42f)).rectTransform.Fill(-16f, -16f, -16f, -16f);
            BerneoxUi.CreateImage(token.transform, "Rim", BerneoxUi.Ring, theme.Highlight).rectTransform.Fill();
        }
        float inset = active ? 14f : 22f;
        BerneoxUi.CreatePicture(token.transform, game.Picture, active, alpha).rectTransform.Fill(inset, inset, inset, inset);
        return token;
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
        if (daily.done) BerneoxUi.CreateIcon(row.transform, "check", theme.Good).rectTransform.Place(0f, 0.5f, 40f, 0f, 48f, 48f);
        else BerneoxUi.CreatePicture(row.transform, "flame", true).rectTransform.Place(0f, 0.5f, 32f, 0f, 64f, 64f);
        BerneoxUi.CreateText(row.transform, "Name", daily.done ? dailyJustDone ? "¡Reto de hoy cumplido!" : "Reto de hoy cumplido" : "Reto de hoy", 36, theme.Dim)
            .rectTransform.Row(16f, 44f, 132f, 210f);
        BerneoxUi.CreateText(row.transform, "Text", daily.done ? "Mañana habrá otro" : challenge.Text, 42, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold)
            .rectTransform.Row(58f, 52f, 132f, 170f);
        BerneoxUi.CreateText(row.transform, "Count", daily.done ? Counted(daily.completed, "reto", "retos") : progress + " de " + challenge.Target, 38, theme.Dim, TextAnchor.MiddleRight, UiWeight.SemiBold)
            .rectTransform.Row(0f, DailyHeight, 700f, 32f);
        BerneoxUi.MakeButton(row, () => Select(BerneoxCatalog.Find(challenge.Game))).Reaching(10f);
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
            case "piano":
                PianoSong closed = PianoSongs.All.Where(s => !records.Piano.IsOpen(s)).OrderBy(s => s.StarsToOpen).FirstOrDefault();
                if (records.Piano.gamesPlayed == 0) return PianoSongs.All.Count + " canciones en " + PianoSongs.Albums.Count + " álbumes";
                return closed == null ? "Llevas " + Counted(records.Piano.Crowns, "corona", "coronas") + " de " + PianoSongs.All.Count * PianoGame.StarRounds
                    : Counted(closed.StarsToOpen - records.Piano.Stars, "estrella", "estrellas") + " para abrir la próxima canción";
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
        bool same = game.IsPlayable == selected.IsPlayable;
        selected = game;
        // The words answer at once; the camera takes its time.
        wordsSide = way;
        stage.Show(game.Id, false);
        // The main button only changes for a game that cannot be played yet.
        if (same && games != null) ShowSelected();
        else Rebuild();
    }

    private void Play()
    {
        if (leaving || !selected.IsPlayable) return;
        leaving = true;
        StartCoroutine(Leave(selected.Scene));
    }

    /// <summary>Each corner takes the player into its game in its own way, while the game loads behind.</summary>
    private IEnumerator Leave(string scene)
    {
        contentGroup.blocksRaycasts = false;
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, Color.clear);
        cover.rectTransform.Fill();
        cover.raycastTarget = true;
        if (BerneoxPreferences.ReducedMotion)
        {
            SceneCurtain.Go(scene, BerneoxPalette.Night);
            yield break;
        }
        SceneCurtain.Prepare(scene);
        stage.BeginEntry();
        Color color = stage.EntryColor;
        float length = stage.EntrySeconds;
        // A slow frame while the game loads must not skip the way in.
        for (float time = 0f; time < length; time += Mathf.Min(0.04f, Time.unscaledDeltaTime))
        {
            stage.Entry = time / length;
            contentGroup.alpha = 1f - Mathf.Clamp01(time / 0.22f);
            cover.color = color.WithAlpha(stage.EntryCover);
            yield return null;
        }
        cover.color = color;
        SceneCurtain.Go(scene, color, stage.EntryOpening, true);
    }

    // ---- Opening -------------------------------------------------------------------------

    /// <summary>The logo draws itself, asks how to enter, and its bolt lights the campfire.</summary>
    private IEnumerator PlayOpening(StepQueue work)
    {
        intro = LogoIntro.Create();
        stage.FireLevel = 0f;
        // One frame to lay everything out before the first stroke: the logo is the first thing to be seen, whatever is left to build.
        yield return null;
        Coroutine building = StartCoroutine(BuildBehind(work));
        yield return intro.Play();
        yield return building;
        // The first time that something is drawn the phone has to get it ready, and it stops for a moment. The logo is
        // still now and covers everything, so nobody sees it.
        stage.FireLevel = 0.05f;
        warming = true;
        for (int i = 0; i < WarmFrames; i++) yield return null;
        warming = false;
        stage.FireLevel = 0f;
        // Whoever has an account goes in. Everybody else is offered it again, and can go on as a guest.
        if (BerneoxAccount.Current.Kind != AccountKind.Google && (BerneoxAccount.OffersGoogle || !BerneoxAccount.Current.HasEntered)) yield return intro.Ask();
        LogoIntro leavingIntro = intro;
        intro = null;
        BerneoxSound.SetLoops(BerneoxSound.HubMusic, 0.4f, BerneoxSound.NightAmbience, 0.35f);
        contentGroup.blocksRaycasts = true;
        contentGroup.alpha = 1f;
        UiMotion.Arrive(words, 0f, -120f, 0.4f, 0.5f);
        yield return leavingIntro.Leave(level => stage.FireLevel = level, stage.FireOnScreen);
        if (dailyJustDone && content != null) sparks.Burst(new Vector2(0f, canvas.rect.height * 0.5f - DailyTop - DailyHeight * 0.5f), theme.Highlight, 30, 900f);
        yield return OfferGifts(0.5f);
    }

    /// <summary>The clearing and its interface, a few milliseconds of each frame, while the logo draws itself.</summary>
    private IEnumerator BuildBehind(StepQueue work)
    {
        while (work.Left > 0)
        {
            work.Run(BuildSlice, Clock);
            if (content != null)
            {
                contentGroup.alpha = 0f;
                contentGroup.blocksRaycasts = false;
            }
            yield return null;
        }
        // From here on a touch on the logo is enough to play: this is what the app takes to be ready.
        FramePace.TellReady();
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
