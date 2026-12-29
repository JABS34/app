using System.Collections;
using System.Linq;
using Berneox.Duels;
using Berneox.Piano;
using Berneox.Progress;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Piano: the keys come down with the music and each one is touched when it gets to the line.</summary>
public sealed class PianoScreen : CasualGameScreen
{
    private const string RecordsKey = "berneox.piano.records";
    private const string ModeKey = "berneox.piano.mode";
    private const string SongKey = "berneox.piano.song";
    private const float Shade = 250f;
    private const float SongHeight = 148f;
    private const float SongGap = 16f;
    private const float AlbumHeight = 112f, AlbumGap = 14f, AlbumReach = 12f;
    /// <summary>How much of a song is heard when it is chosen, in keys.</summary>
    private const double PreviewKeys = 25;
    private const float EndingSeconds = 1.5f;
    /// <summary>With fewer keys it is quicker to start again than to decide anything.</summary>
    private const int WorthGoingOn = 12;
    /// <summary>A best mark nearer than this, in metres, is not worth pennants.</summary>
    private const int LeastMark = 120;
    /// <summary>Flames that fit beside their number in the results.</summary>
    private const int MostFlames = 4;
    // The melody stands out over the left hand.
    private const float OwnVolume = 0.95f, LeftVolume = 0.4f;
    /// <summary>The octaves that shine over a key: on every one during a fever, and higher over the golden ones.</summary>
    private const float ShineVolume = 0.26f, GoldVolume = 0.34f;

    private readonly Image[] stars = new Image[PianoGame.StarRounds];
    private readonly int[] chord = new int[MostFlames];
    private readonly Image[] hearts = new Image[PianoGame.CalmLives];
    private PianoGame game;
    private PianoMode mode;
    private PianoSong song;
    private PianoRecordKind beaten;
    /// <summary>Songs that the last game has opened.</summary>
    private PianoSong[] opened = new PianoSong[0];
    private PianoAlbum album;
    private PianoVoices voices;
    private PianoBoard board;
    private PianoWorld world;
    private PianoSign sign;
    /// <summary>Landscapes seen in the games before this one.</summary>
    private int known;
    private Coroutine preview;
    private PianoSong heard;
    private RectTransform bar;
    private Text score;
    private Text streak;
    private Text pace;
    /// <summary>How far the road has gone, and the best mark of the song.</summary>
    private Text way, mark;
    private RectTransform bolt;
    private StreakCheer cheer;
    private PianoFeverShow fever;
    private GameObject hint;
    private Text hintText;
    private string ending;
    /// <summary>The records before this game, from when it is first written down.</summary>
    private string before;
    private float scrolled, albumsScrolled = float.NaN;
    private int shownScore = -1, shownStreak = -1, shownPace = -1, shownWay = -1, cheered = -1;
    /// <summary>Metres of the best mark when the game began, or 0 when there is nothing to beat.</summary>
    private int farthest;

    protected override string Title => "Piano";
    protected override string Picture => "piano";
    protected override Color UpperLight => BerneoxPalette.Lantern;
    protected override Color LowerLight => BerneoxPalette.Flame;
    protected override string[] Floating => new[] { "piano_note", "moon", "memory_star", "fire" };
    // What comes down must be seen at once and without jumps.
    protected override bool Rests => false;
    protected override bool HasScenery => true;

    public static PianoRecords LoadRecords() => BerneoxStorage.Load<PianoRecords>(RecordsKey);

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.DeleteKey(SongKey);
        PlayerPrefs.Save();
    }

    public static string Name(PianoMode mode) => mode == PianoMode.Calm ? "Tranquilo" : "Normal";

    // ---- Against a friend ------------------------------------------------------------------

    protected override DuelGame Kind => DuelGame.Piano;
    public static int Edition => Challenge.EditionOf(PianoSongs.All.Select(s => s.Id));
    public static Challenge NextDuel(int seed) => Challenge.OfPiano(ChosenSong(), ChosenMode, seed, Edition);
    private static PianoMode ChosenMode => PlayerPrefs.GetInt(ModeKey, 0) == 1 ? PianoMode.Calm : PianoMode.Normal;

    private static PianoSong ChosenSong()
    {
        PianoSong chosen = PianoSongs.Find(PlayerPrefs.GetString(SongKey, string.Empty));
        return chosen == null || !LoadRecords().IsOpen(chosen) ? PianoSongs.All[0] : chosen;
    }

    protected override void Recall()
    {
        mode = ChosenMode;
        song = ChosenSong();
        album = song.Album;
        albumsScrolled = float.NaN;
    }

    /// <summary>The song of a duel is lent for it, even if this player has not opened it yet.</summary>
    protected override void Adopt(Challenge duel)
    {
        mode = duel.Mode;
        song = duel.Song;
        StopPreview();
        heard = null;
        world.Hide();
        ShowBackdrop(true);
    }

    protected override int Steps => 0;
    protected override Challenge? Played => game.Score == 0 ? (Challenge?)null : Challenge.OfPiano(song, mode, Seed, Edition, game.Score);

    protected override void HowFar(out int step, out int mark)
    {
        step = game.Keys;
        mark = Mathf.Min(Challenge.MostMark, game.Score);
    }

    protected override void Awake()
    {
        voices = PianoVoices.Create();
        base.Awake();
        world = PianoWorld.Create(View, Theme);
        // Here the only music is the one of the piano.
        BerneoxSound.SetLoops(null, 0f);
    }

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform page)
    {
        if (world != null) world.Hide();
        ShowBackdrop(true);
        PianoRecords records = LoadRecords();
        Text won = BerneoxUi.CreateText(page, "Stars", records.Stars.ToString(), 54, Theme.Highlight, TextAnchor.MiddleRight, UiWeight.SemiBold);
        won.rectTransform.Row(38f, 96f, 700f, Margin + 76f);
        BerneoxUi.CreateIcon(page, "memory_star", Theme.Gold).rectTransform.Place(1f, 1f, -Margin, -54f, 62f, 62f);
        AddParagraph(page, 178f, 144f, "Toca cada tecla cuando su marca llegue a la línea, y nunca donde no hay ninguna. Las doradas, justo a tiempo, acercan la fiebre: puntos dobles y un fallo perdonado.");

        RectTransform modes = BerneoxUi.CreateRect(page, "Modes").Row(338f, 178f, Margin, Margin);
        AddChoice(modes, 0, Name(PianoMode.Normal), "Un fallo y se acaba", mode == PianoMode.Normal, () => Choose(PianoMode.Normal));
        AddChoice(modes, 1, Name(PianoMode.Calm), "Más lento, con 3 vidas", mode == PianoMode.Calm, () => Choose(PianoMode.Calm));

        Image area = BerneoxUi.CreateImage(page, "Songs", null, Color.clear);
        area.raycastTarget = true;
        area.rectTransform.Fill(0f, 674f, 0f, 234f);
        area.gameObject.AddComponent<RectMask2D>();
        PianoSong[] songs = PianoSongs.Of(album).ToArray();
        RectTransform list = BerneoxUi.CreateRect(area.transform, "Page").Row(0f, songs.Length * (SongHeight + SongGap));
        ScrollRect scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.content = list;
        scroll.viewport = area.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        list.anchoredPosition = new Vector2(0f, scrolled);
        scroll.onValueChanged.AddListener(_ => scrolled = list.anchoredPosition.y);
        for (int i = 0; i < songs.Length; i++) AddSong(list, songs[i], i, records);
        BuildAlbums(page);

        AddActions(page, song.Album == album ? "Empezar" : "Tocar " + song.Title, Begin);
        if (heard != song) Preview();
    }

    /// <summary>The albums, in a row that slides sideways.</summary>
    private void BuildAlbums(RectTransform page)
    {
        Image area = BerneoxUi.CreateImage(page, "Albums", null, Color.clear);
        area.raycastTarget = true;
        area.rectTransform.Row(538f - AlbumReach, AlbumHeight + AlbumReach * 2f);
        area.gameObject.AddComponent<RectMask2D>();
        RectTransform row = BerneoxUi.CreateRect(area.transform, "Row");
        float x = Margin, seen = 0f;
        foreach (PianoAlbum each in PianoSongs.Albums)
        {
            string name = PianoSongs.Name(each);
            bool active = each == album;
            float width = name.Length * 19f + 68f;
            if (active) seen = x + width * 0.5f;
            Image chip = BerneoxUi.CreatePanel(row, name, active ? Theme.Selected : Theme.Raised.WithAlpha(Glass), AlbumHeight * 0.5f);
            chip.rectTransform.Place(0f, 0.5f, x, 0f, width, AlbumHeight);
            BerneoxUi.CreateText(chip.transform, "Name", name, 40, active ? Theme.Text : Theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
            if (active) BerneoxUi.CreatePanel(chip.transform, "Here", Theme.Gold, 4f).rectTransform.Place(0.5f, 0f, 0f, 10f, 56f, 8f);
            BerneoxUi.MakeButton(chip, () =>
            {
                if (each == album) return;
                album = each;
                scrolled = 0f;
                Refresh();
            }).Reaching(AlbumReach);
            x += width + AlbumGap;
        }
        x += Margin - AlbumGap;
        row.anchorMin = Vector2.zero;
        row.anchorMax = new Vector2(0f, 1f);
        row.pivot = new Vector2(0f, 0.5f);
        row.sizeDelta = new Vector2(x, 0f);
        const float shown = 1080f;
        // The album of the chosen song is in sight when the page opens.
        if (float.IsNaN(albumsScrolled)) albumsScrolled = -Mathf.Clamp(seen - shown * 0.5f, 0f, Mathf.Max(0f, x - shown));
        row.anchoredPosition = new Vector2(albumsScrolled, 0f);
        ScrollRect scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.content = row;
        scroll.viewport = area.rectTransform;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.onValueChanged.AddListener(_ => albumsScrolled = row.anchoredPosition.x);
    }

    private void AddSong(RectTransform list, PianoSong each, int index, PianoRecords records)
    {
        PianoSongRecord best = records.Of(each.Id);
        bool open = records.IsOpen(each), chosen = each == song;
        Image row = BerneoxUi.CreatePanel(list, each.Title, chosen ? Theme.Selected : Theme.Raised.WithAlpha(open ? Glass : 0.42f), 36f);
        row.rectTransform.Row(index * (SongHeight + SongGap), SongHeight, Margin, Margin);
        BerneoxUi.CreateIcon(row.transform, !open ? "lock" : chosen ? "check" : "piano_note", chosen ? Theme.Highlight : Theme.Dim).rectTransform.Place(0f, 0.5f, 34f, 0f, 58f, 58f);
        BerneoxUi.CreateText(row.transform, "Title", each.Title, each.Title.Length > 22 ? 38 : 44, open ? Theme.Text : Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(20f, 58f, 122f, 214f);
        int missing = each.StarsToOpen - records.Stars, record = best.BestScore(mode);
        string detail = open ? each.Author + (record > 0 ? ". Récord: " + record : string.Empty) : missing == 1 ? "Se abre con 1 estrella más" : "Se abre con " + missing + " estrellas más";
        BerneoxUi.CreateText(row.transform, "Detail", detail, 34, Theme.Dim).rectTransform.Row(80f, 48f, 122f, 214f);
        if (open)
            for (int i = 0; i < PianoGame.StarRounds; i++)
            {
                // A crown takes the place of its star.
                bool crown = i < best.Crowns;
                BerneoxUi.CreateIcon(row.transform, crown ? "memory_crown" : "memory_star", i < best.PlainStars ? Theme.Gold : Theme.Dim.WithAlpha(0.28f))
                    .rectTransform.Place(1f, 0.5f, -30f - (PianoGame.StarRounds - 1 - i) * 56f, 0f, 48f, 48f);
            }
        BerneoxUi.MakeButton(row, () =>
        {
            if (!open)
            {
                BerneoxSound.Play(Sfx.Denied, 0.6f);
                UiMotion.Shake(row.rectTransform, 12f);
                return;
            }
            if (each == song) Preview();
            else Choose(each);
        });
    }

    private void Choose(PianoMode option)
    {
        mode = option;
        PlayerPrefs.SetInt(ModeKey, option == PianoMode.Calm ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void Choose(PianoSong option)
    {
        song = option;
        PlayerPrefs.SetString(SongKey, option.Id);
        PlayerPrefs.Save();
        Refresh();
    }

    /// <summary>The first bars of the chosen song, played by themselves.</summary>
    private void Preview()
    {
        StopPreview();
        heard = song;
        preview = StartCoroutine(PlayAlone(song));
    }

    private void StopPreview()
    {
        if (preview == null) return;
        StopCoroutine(preview);
        preview = null;
        voices.Silence();
    }

    private IEnumerator PlayAlone(PianoSong piece)
    {
        PianoGame alone = new PianoGame(piece, PianoMode.Normal, 1);
        alone.Played += (pitch, own) => voices.Play(pitch, own ? OwnVolume * 0.6f : LeftVolume * 0.6f, own);
        yield return new WaitForSecondsRealtime(0.35f);
        while (alone.Place < PreviewKeys)
        {
            for (FallingKey next = alone.Next(); alone.Phase == PianoPhase.Waiting || alone.Place >= next.Start; next = alone.Next()) alone.Touch(next.Lane, 0);
            // A song is shown at its own tempo, without the slow start of a game.
            alone.Tick(Mathf.Min(0.1f, Time.unscaledDeltaTime) * piece.Tempo / alone.Speed);
            yield return null;
        }
        preview = null;
    }

    // ---- Game ----------------------------------------------------------------------------

    protected override void BuildGame(RectTransform page)
    {
        StopPreview();
        BerneoxSound.SetLoops(null, 0f);
        game = new PianoGame(song, mode, Seed);
        before = null;
        game.Played += (pitch, own) => voices.Play(pitch, own ? OwnVolume : LeftVolume, own);
        game.Touched += OnTouched;
        game.Held += OnHeld;
        game.Slipped += OnSlipped;
        game.RoundEnded += OnRoundEnded;
        game.FeverStarted += OnFeverStarted;
        game.FeverEnded += OnFeverEnded;
        game.Arrived += OnArrived;
        PianoRecords records = LoadRecords();
        known = records.landscapes;
        farthest = records.Of(song.Id).Farthest(mode);
        if (farthest < LeastMark) farthest = 0;
        shownScore = shownStreak = shownPace = shownWay = cheered = -1;

        board = PianoBoard.Create(page, game, Theme, Shade);
        board.rectTransform.SetAsFirstSibling();
        board.Pressed += Press;
        board.Lifted += game.Lift;
        ShowBackdrop(false);
        world.Begin(game, board, farthest);

        for (int i = 0; i < hearts.Length; i++)
        {
            if (mode != PianoMode.Calm) continue;
            hearts[i] = BerneoxUi.CreateIcon(page, "heart", BerneoxPalette.Ember);
            hearts[i].rectTransform.Place(0f, 1f, Margin + i * 74f, -56f, 60f, 60f);
        }
        // How fast it goes now, compared with the song. It is the difficulty, and it is seen going up.
        RectTransform speed = BerneoxUi.CreateRect(page, "Speed").Place(0f, 1f, Margin, mode == PianoMode.Calm ? -124f : -62f, 220f, 52f);
        bolt = BerneoxUi.CreateIcon(speed, "memory_bolt", Theme.Highlight).rectTransform.Place(0f, 0.5f, 0f, 0f, 46f, 46f);
        pace = BerneoxUi.CreateText(speed, "Pace", string.Empty, 44, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        pace.rectTransform.Fill(54f, 0f, 0f, 0f);
        score = BerneoxUi.CreateText(page, "Score", "0", 104, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        score.rectTransform.Row(24f, 124f, 280f, 280f);

        Image track = BerneoxUi.CreatePanel(page, "Track", Theme.Raised, 8f);
        track.raycastTarget = false;
        track.rectTransform.Row(188f, 16f, Margin, Margin);
        Image fill = BerneoxUi.CreatePanel(track.transform, "Fill", Theme.Gold, 8f);
        fill.raycastTarget = false;
        bar = fill.rectTransform.Fill();
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = BerneoxUi.CreateIcon(track.transform, "memory_star", Theme.Selected);
            stars[i].rectTransform.Place((i + 1f) / stars.Length, 0.5f, i == stars.Length - 1 ? 8f : 29f, 0f, 58f, 58f);
        }
        streak = BerneoxUi.CreateText(page, "Streak", string.Empty, 42, Theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        streak.rectTransform.Row(226f, 60f, Margin, Margin);
        way = BerneoxUi.CreateText(page, "Distance", string.Empty, 38, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        way.rectTransform.Row(226f, 60f, Margin, Margin);
        mark = BerneoxUi.CreateText(page, "Mark", farthest > 0 ? "Récord " + farthest + " m" : string.Empty, 34, Theme.Dim, TextAnchor.MiddleRight, UiWeight.SemiBold);
        mark.rectTransform.Row(226f, 60f, Margin, Margin);

        Image pill = BerneoxUi.CreatePanel(page, "Hint", Theme.Raised, 40f);
        pill.raycastTarget = false;
        pill.rectTransform.Place(0.5f, 0.5f, 0f, 120f, 760f, 112f);
        hintText = BerneoxUi.CreateText(pill.transform, "Text", string.Empty, 44, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        hintText.rectTransform.Fill(20f, 0f, 20f, 0f);
        hint = pill.gameObject;
        cheer = StreakCheer.Create(page, Sparks, 330f);
        cheer.Strength = 0.45f;
        fever = PianoFeverShow.Create(page, voices, Sparks, 330f);
        sign = PianoSign.Create(page, Theme, 312f);
        sign.Tell(0, false);
        Ask("Toca la tecla para empezar");
        RefreshFigures();
    }

    private void Ask(string text)
    {
        hintText.text = text;
        hint.SetActive(true);
        UiMotion.Pop((RectTransform)hint.transform, 0.1f, 0.3f);
    }

    protected override void Advance()
    {
        double place = game.Place;
        // A frame that takes too long must not cost a key.
        game.Tick(Mathf.Min(0.1f, Time.unscaledDeltaTime));
        // The key that got away comes back to the line in sight of everybody.
        if (game.Phase == PianoPhase.Waiting) board.Jump(place - game.Place);
        RefreshFigures();
    }

    private void Press(int lane, float height)
    {
        if (game.Phase == PianoPhase.Finished) return;
        double before = game.Place;
        PianoTouch touch = game.Touch(lane, height);
        if (touch == PianoTouch.Wrong) board.Wrong(lane, height);
        if (game.Phase == PianoPhase.Waiting) board.Jump(before - game.Place);
        else if (touch == PianoTouch.Good || touch == PianoTouch.Perfect) hint.SetActive(false);
    }

    private void OnTouched(FallingKey key)
    {
        bool perfect = key.Touch == PianoTouch.Perfect;
        board.Strike(key, perfect);
        world.Pulse(perfect ? 1f : 0.5f);
        int pitch = key.Notes[0].Pitch;
        if (key.IsCaught)
        {
            board.Shine(key.Lane);
            voices.Play(pitch + 12, GoldVolume, true);
            voices.Play(pitch + 24, GoldVolume * 0.6f, true);
            Sparks.Burst(board.Target(key.Lane), BerneoxPalette.Lantern, 20, 640f);
        }
        if (key.IsHot)
        {
            board.Rise(key.Lane, perfect ? 7 : 4);
            if (!key.IsCaught) voices.Play(pitch + 12, ShineVolume, true);
            if (perfect) Sparks.Burst(board.Target(key.Lane), BerneoxPalette.Lantern, 7, 520f);
            return;
        }
        if (perfect) Sparks.Burst(board.Target(key.Lane), Theme.Gold, game.Streak >= 10 ? 12 : 7, 420f);
    }

    /// <summary>The road is already more in the next landscape than in the one before.</summary>
    private void OnArrived(int number)
    {
        world.Arrive(number);
        sign.Tell(number, number >= known);
        BerneoxSound.Play(Sfx.PianoStar, 0.3f, 0f);
    }

    private void OnHeld(FallingKey key) => Sparks.Burst(board.Target(key.Lane), BerneoxPalette.Flame, 14, 560f);

    private void OnFeverStarted(FallingKey key)
    {
        board.Ignite(key.Lane);
        fever.Begin(song, key.Start);
        Sparks.Burst(board.Target(key.Lane), BerneoxPalette.Lantern, 34, 1200f);
        UiMotion.Beat(score.rectTransform, 0.22f, 0.4f);
    }

    /// <param name="whole">False when a slip has put it out, and the piece goes on thanks to it.</param>
    private void OnFeverEnded(bool whole)
    {
        board.Cool(whole);
        fever.End(song, game.Place, whole);
        if (whole) return;
        BerneoxSound.Play(Sfx.PianoWrong, 0.45f, 0f);
        if (!BerneoxPreferences.ReducedMotion) UiMotion.Shake(board.rectTransform, 12f);
        Ask("La fiebre te ha salvado: toca y sigue");
    }

    private void OnRoundEnded(int round)
    {
        BerneoxSound.Play(Sfx.PianoStar, 0.55f, 0f);
        // After the third star the marks turn into crowns, and after them only the speed is left.
        int turn = (round - 1) % PianoGame.StarRounds;
        if (round <= game.Result.Stars)
        {
            stars[turn].color = Theme.Gold;
            UiMotion.Beat(stars[turn].rectTransform, 0.9f, 0.5f);
            Sparks.BurstOver(stars[turn].rectTransform, Theme.Gold, 26, 700f);
        }
        if (round == PianoGame.StarRounds && mode == PianoMode.Normal)
            foreach (Image star in stars)
            {
                star.SetIcon("memory_crown");
                star.color = Theme.Selected;
            }
    }

    private void OnSlipped(FallingKey key, int lane)
    {
        BerneoxSound.Play(Sfx.PianoWrong, 0.7f, 0f);
        ending = key == null ? "Tocaste donde no había tecla." : "Se te escapó una tecla.";
        if (!BerneoxPreferences.ReducedMotion) UiMotion.Shake(board.rectTransform, 18f);
        if (game.Phase != PianoPhase.Finished)
        {
            UiMotion.Beat(hearts[game.Lives].rectTransform, 0.6f, 0.4f);
            hearts[game.Lives].color = Theme.Raised;
            Ask("Toca la tecla para seguir");
            return;
        }
        if (mode == PianoMode.Calm) hearts[0].color = Theme.Raised;
        // It is written down at once, so that nothing is lost if the phone closes the game while it asks.
        Register();
        BerneoxSound.Play(Sfx.PianoEnd, 0.5f, 0f);
        if (game.Keys < WorthGoingOn) Finish(EndingSeconds);
        else Lose("¿Sigues?", WhatIsLeft(game.Result, false) + ".", (float)game.Progress, GoOn, EndingSeconds);
    }

    /// <summary>The song waits at the key where it stopped, and this game has not ended yet.</summary>
    private void GoOn()
    {
        opened = new PianoSong[0];
        double place = game.Place;
        game.GoOn();
        board.Jump(place - game.Place);
        if (mode == PianoMode.Calm)
            foreach (Image heart in hearts)
            {
                heart.color = BerneoxPalette.Ember;
                UiMotion.Pop(heart.rectTransform, 0.1f);
            }
        Ask("Toca la tecla para seguir");
    }

    protected override void Suspend()
    {
        double before = game.Place;
        game.Suspend();
        board.Jump(before - game.Place);
    }

    protected override void Resumed()
    {
        if (game.Phase == PianoPhase.Waiting) Ask(game.Keys == 0 ? "Toca la tecla para empezar" : "Toca la tecla para seguir");
    }

    protected override void Abandon()
    {
        if (game.Keys > 0) Register();
    }

    private void RefreshFigures()
    {
        if (game.Score != shownScore)
        {
            shownScore = game.Score;
            score.text = shownScore.ToString();
            int most = mode == PianoMode.Calm ? PianoGame.StarRounds : PianoGame.MaximumStars;
            float done = game.Rounds >= most ? 1f : (game.Rounds % PianoGame.StarRounds + (float)game.Progress) / PianoGame.StarRounds;
            bar.anchorMax = new Vector2(Mathf.Max(0.016f, done), 1f);
        }
        int tenths = (int)System.Math.Round(game.Speed / song.Tempo * 10);
        if (tenths != shownPace)
        {
            if (shownPace >= 0) UiMotion.Beat(bolt, 0.4f, 0.4f);
            shownPace = tenths;
            pace.text = "×" + tenths / 10 + "," + tenths % 10;
        }
        int metres = game.Metres;
        // In tens: a figure that never stops cannot be read.
        if (metres / 10 != shownWay)
        {
            shownWay = metres / 10;
            way.text = shownWay * 10 + " m";
            board.Rush = Mathf.InverseLerp(1f, 3f, (float)(game.Speed / song.Tempo));
        }
        if (farthest > 0 && metres > farthest)
        {
            // The road goes under the pennants of the best mark, and from there on nobody has been.
            farthest = 0;
            mark.text = "¡Récord!";
            mark.color = Theme.Highlight;
            sign.Tell("Récord de distancia", "Nunca llegaste tan lejos");
            BerneoxSound.Play(Sfx.PianoStar, 0.45f, 0f);
            Sparks.BurstOver(mark.rectTransform, Theme.Gold, 18, 500f);
        }
        // One word at a time: while the fever has its own, that of the streak is left for the next mark.
        if (game.Streak != cheered && !fever.IsTalking)
        {
            cheered = game.Streak;
            cheer.Follow(cheered, Streaks.Piano);
        }
        sign.Follow(!fever.IsTalking && !cheer.IsTalking);
        if (game.Streak == shownStreak) return;
        shownStreak = game.Streak;
        streak.text = shownStreak >= 5 ? shownStreak + " perfectas seguidas" : string.Empty;
    }

    /// <summary>
    /// A game that goes on counts once: its last writing takes the place of the one before. Until then that one
    /// stays on the disk, in case the phone closes the game meanwhile.
    /// </summary>
    private void Register()
    {
        beaten = PianoRecordKind.None;
        if (!Counts) return;
        if (before == null) before = PlayerPrefs.GetString(RecordsKey, string.Empty);
        else PlayerPrefs.SetString(RecordsKey, before);
        PianoRecords records = LoadRecords();
        PianoSong[] closed = PianoSongs.All.Where(s => !records.IsOpen(s)).ToArray();
        beaten = records.Register(game.Result);
        opened = closed.Where(records.IsOpen).OrderBy(s => s.Album == song.Album ? 0 : 1).ToArray();
        BerneoxStorage.Save(RecordsKey, records);
    }

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform page)
    {
        PianoResult result = game.Result;
        // The landscape where the song stopped stays behind the results, far enough to read them.
        BerneoxUi.CreateImage(page, "Veil", null, Theme.Background.WithAlpha(0.86f)).rectTransform.Fill(-400f, -400f, -400f, -400f);
        BerneoxUi.CreateText(page, "Title", result.score + (result.score == 1 ? " punto" : " puntos"), 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(84f, 124f, Margin, Margin);
        string reached = song.Title + (game.Landscape < PianoRoute.Places ? ", hasta " + PianoRoute.InPhrase(PianoRoute.PlaceOf(game.Landscape)) : ", vuelta " + (game.Landscape / PianoRoute.Places + 1) + " al mapa");
        BerneoxUi.CreateText(page, "Song", reached, reached.Length > 38 ? 34 : 42, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(204f, 64f, Margin, Margin);
        BerneoxUi.CreateText(page, "Ending", GoneOn + (beaten.HasFlag(PianoRecordKind.Score) ? "Es tu mejor puntuación con esta canción." : ending), 38, Theme.Text).rectTransform.Row(272f, 56f, Margin, Margin);

        RectTransform row = BerneoxUi.CreateRect(page, "Won").Row(338f, 206f, Margin, Margin);
        int crowns = Mathf.Max(0, result.Stars - PianoGame.StarRounds);
        for (int i = 0; i < PianoGame.StarRounds; i++)
        {
            bool won = i < result.Stars;
            Image star = i < crowns ? BerneoxUi.CreatePicture(row, "crown", true) : BerneoxUi.CreateIcon(row, "memory_star", won ? Theme.Gold : Theme.Raised);
            star.rectTransform.Place(0.5f, 0.5f, (i - 1) * 250f, i == 1 ? 10f : -6f, i == 1 ? 200f : 168f, i == 1 ? 200f : 168f);
            if (won) UiMotion.Pop(star.rectTransform, 0.35f + 0.22f * i, 0.4f);
        }

        int best = LoadRecords().Of(song.Id).BestScore(mode);
        BerneoxUi.CreateText(page, "Next", WhatIsLeft(result, true) + (opened.Length == 0 ? WhatOfTheRecord(best - result.score) : string.Empty), 40, Theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(552f, 104f, Margin, Margin);
        RectTransform fire = BerneoxUi.CreateRect(page, "Fire").Row(670f, 192f, Margin, Margin);
        RectTransform upper = BerneoxUi.CreateRect(page, "Upper").Row(880f, 192f, Margin, Margin);
        RectTransform lower = BerneoxUi.CreateRect(page, "Lower").Row(1090f, 192f, Margin, Margin);
        Image[] flames = AddFever(fire, result);
        AddFigure(upper, 0, result.metres + " m", "Distancia", beaten.HasFlag(PianoRecordKind.Distance));
        AddFigure(upper, 1, result.Precision + " %", "Justo en la línea", false);
        AddFigure(lower, 0, result.bestStreak.ToString(), "Perfectas seguidas", beaten.HasFlag(PianoRecordKind.Streak));
        AddFigure(lower, 1, best.ToString(), "Récord de la canción", beaten.HasFlag(PianoRecordKind.Score));
        AddPrizeNote(page, 1310f);
        StartCoroutine(Celebrate(row, Mathf.Min(PianoGame.StarRounds, result.Stars), flames));

        PianoSong gift = opened.FirstOrDefault();
        if (IsDuel) AddActions(page, "Elegir canción", Refresh, "Volver al inicio", Leave);
        else if (gift == null) AddActions(page, "Jugar otra vez", Begin, "Elegir canción", Refresh);
        else AddActions(page, "Tocar " + gift.Title, () =>
        {
            Take(gift);
            Begin();
        }, "Jugar otra vez", Begin);
        opened = new PianoSong[0];
    }

    /// <summary>The fevers, each one with its flame, and the gold of the song: how much was taken of what there was.</summary>
    private Image[] AddFever(RectTransform row, PianoResult result)
    {
        bool most = beaten.HasFlag(PianoRecordKind.Fever), richest = beaten.HasFlag(PianoRecordKind.Golden);
        string label = result.fevers == 0 ? result.nearest > 0 ? "Fiebres. La línea, al " + result.nearest + " %" : "Fiebres"
            : (result.fevers == 1 ? "Fiebre" : "Fiebres") + (result.wholeFevers == 0 ? string.Empty : result.wholeFevers == 1 ? ", 1 completa" : ", " + result.wholeFevers + " completas");
        AddFigure(row, 0, result.fevers.ToString(), label, most);
        Transform tile = row.GetChild(0);
        var flames = new Image[Mathf.Min(MostFlames, result.fevers)];
        for (int i = 0; i < flames.Length; i++)
        {
            flames[i] = BerneoxUi.CreatePicture(tile, "flame");
            flames[i].rectTransform.Place(0f, 1f, (result.fevers > 9 ? 124f : 84f) + i * 60f, -32f, 76f, 76f);
        }

        AddFigure(row, 1, result.goldenSeen == 0 ? "0" : result.golden + " de " + result.goldenSeen, "Doradas, justo a tiempo", richest);
        Image key = BerneoxUi.CreatePanel(row.GetChild(1), "Golden Key", PianoBoard.GoldLip, 14f);
        key.raycastTarget = false;
        key.rectTransform.Place(1f, 1f, richest ? -148f : -34f, -28f, 66f, 96f);
        Image face = BerneoxUi.CreatePanel(key.transform, "Face", PianoBoard.GoldFace, 14f);
        face.raycastTarget = false;
        face.rectTransform.Fill(0f, 0f, 0f, 10f);
        BerneoxUi.CreateIcon(face.transform, "memory_star", PianoBoard.GoldMark).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 50f, 50f);
        return flames;
    }

    private void Take(PianoSong gift)
    {
        song = heard = gift;
        album = gift.Album;
        albumsScrolled = float.NaN;
        scrolled = 0f;
        PlayerPrefs.SetString(SongKey, gift.Id);
        PlayerPrefs.Save();
    }

    /// <summary>The other thing that is near: the best score of the song, when this one has not got to it.</summary>
    private static string WhatOfTheRecord(int missing) => missing <= 0 ? string.Empty : missing == 1 ? "\nTe quedaste a 1 punto de tu récord" : "\nTe quedaste a " + missing + " puntos de tu récord";

    /// <summary>What was missing for the next star: the reason to try once more.</summary>
    private string WhatIsLeft(PianoResult result, bool withGifts)
    {
        string way = WhatOfTheRoad(result, withGifts);
        if (way != null) return way;
        if (withGifts && opened.Length == 1) return "Canción nueva: " + opened[0].Title;
        if (withGifts && opened.Length > 1) return opened.Length + " canciones nuevas: " + string.Join(" y ", opened.Take(2).Select(s => s.Title)) + (opened.Length > 2 ? "…" : string.Empty);
        int most = result.mode == PianoMode.Calm ? PianoGame.StarRounds : PianoGame.MaximumStars;
        if (result.rounds >= most) return result.mode == PianoMode.Calm ? "Las tres estrellas. Con el ritmo normal hay coronas." : "Las tres coronas. Ahora, a por tu propio récord.";
        int left = song.Melody.Count - result.keysOfRound;
        string prize = result.rounds >= PianoGame.StarRounds ? new[] { "la primera corona", "la segunda corona", "la tercera corona" }[result.rounds - PianoGame.StarRounds]
            : new[] { "la primera estrella", "la segunda estrella", "la tercera estrella" }[result.rounds];
        return left == 1 ? "Te faltó 1 tecla para " + prize : "Te faltaron " + left + " teclas para " + prize;
    }

    /// <summary>A landscape that nobody has seen yet is nearer than any star, and a better reason to try again.</summary>
    private string WhatOfTheRoad(PianoResult result, bool withGifts)
    {
        if (withGifts && opened.Length > 0 || result.landscapes < LoadRecords().landscapes || result.landscapes >= PianoRoute.Places) return null;
        int left = Mathf.Max(1, game.Route.KeysBefore(result.landscapes) - result.rounds * song.Melody.Count - result.keysOfRound);
        return (left == 1 ? "Te faltó 1 tecla para ver " : "Te faltaron " + left + " teclas para ver ") + PianoRoute.InPhrase(PianoRoute.PlaceOf(result.landscapes));
    }

    private IEnumerator Celebrate(RectTransform row, int won, Image[] flames)
    {
        for (int i = 0; i < won; i++)
        {
            yield return new WaitForSecondsRealtime(i == 0 ? 0.45f : 0.22f);
            if (row == null) yield break;
            BerneoxSound.Play(Sfx.PianoStar, 0.4f, 0.02f);
            Sparks.BurstOver((RectTransform)row.GetChild(i), Theme.Gold, 22, 720f);
        }
        // Then the flames light one after another, each one a step higher in the chord of the song.
        int notes = song.Run(0, chord);
        for (int i = 0; i < flames.Length; i++)
        {
            yield return new WaitForSecondsRealtime(i == 0 ? 0.4f : 0.18f);
            if (flames[i] == null) yield break;
            voices.Play(chord[i % notes], 0.4f, true);
            UiMotion.Beat(flames[i].rectTransform, 0.7f, 0.36f);
            Sparks.BurstOver(flames[i].rectTransform, BerneoxPalette.Lantern, 12, 460f);
        }
    }
}
