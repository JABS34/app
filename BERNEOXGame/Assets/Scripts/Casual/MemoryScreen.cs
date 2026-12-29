using Berneox.Duels;
using Berneox.Memory;
using Berneox.Pass;
using Berneox.Progress;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Memory: find the pairs on boards that grow, and from the sixth level against the clock. Pairs in a row win powers,
/// which the player keeps and uses whenever they want.
/// </summary>
public sealed class MemoryScreen : CasualGameScreen
{
    private const string RecordsKey = "berneox.memory.records";
    private const string TimedKey = "berneox.memory.timed";
    private const float CardGap = 20f;
    private const float LargestCard = 290f;
    private const float BoardBottom = MemoryPowerBar.Height + 8f;
    private const int LastSeconds = 10;

    private static readonly string[] Drawings =
    {
        "moon", "star", "fir", "mushroom", "flame", "key", "leaf", "fish", "cabin", "cloud", "umbrella", "bell", "bolt", "crown", "cat", "joker"
    };
    public const string JokerPicture = "pic_joker";
    // Now and then a wave crosses the cards that are still face down.
    private const float WaveEvery = 5f, WaveStep = 0.07f;
    private const float MoveSeconds = 0.7f;
    // The cards come from under the screen, and the eye opens from the middle of the board to its corners.
    private const float DealSeconds = 0.28f, DealSpread = 0.3f, LookSpread = 0.28f;
    // The last pair makes all of them jump before they are collected.
    private const float HopAfter = 0.3f, HopSpread = 0.3f, CollectAfter = 0.95f, CollectSpread = 0.2f, CollectSeconds = 0.3f, FarewellSeconds = 1.5f;
    /// <summary>Half tones that each pair in a row climbs over the first one.</summary>
    private static readonly int[] Climb = { 0, 2, 4, 7, 9, 12, 14 };

    private MemoryGame game;
    private MemoryRecords records;
    private MemoryCardView[] cards;
    private RectTransform board;
    private MemoryPowerBar powers;
    private MemoryEffects effects;
    private bool timed;
    private int level;
    private int shownSecond, shownPairs, shownMistakes;
    private MemoryRecordKind beaten;
    private Text clock;
    private Text pairs;
    private Text mistakes;
    private StreakCheer cheer;
    private float waveStart;
    private int waveAt;
    private bool eyeMoves;
    private float collectAt;
    private int lastSolved, solvedBefore;
    /// <summary>Seconds that have been given and are still flying to the clock.</summary>
    private double onTheirWay;

    protected override string Title => "Memory";
    protected override string Picture => "memory";
    protected override Color UpperLight => BerneoxPalette.Hex(0x8D63E6);
    protected override Color LowerLight => BerneoxPalette.Hex(0x3FA79A);
    protected override string[] Floating => new[] { "memory_moon", "memory_star", "memory_leaf", "memory_crown", "memory_bolt" };

    public static MemoryRecords LoadRecords() => BerneoxStorage.Load<MemoryRecords>(RecordsKey);

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.Save();
    }

    public static string Mistakes(int count) => count == 0 ? "Sin fallos" : count == 1 ? "1 fallo" : count + " fallos";
    public static string Clock(int milliseconds) => HudFormat.Clock(milliseconds / 1000f);

    // ---- Against a friend ------------------------------------------------------------------

    protected override DuelGame Kind => DuelGame.Memory;
    /// <summary>The highest level that fits in a code. From there on the boards no longer change.</summary>
    private const int LastDuelLevel = Challenge.MostVariant / 2;
    private static bool IsTimed => PlayerPrefs.GetInt(TimedKey, 1) == 1;
    public static Challenge NextDuel(int seed) => Challenge.OfMemory(LoadRecords().For(IsTimed).NextLevel, IsTimed, seed, BerneoxDuels.EditionOf(DuelGame.Memory));

    protected override void Recall()
    {
        timed = IsTimed;
        level = LoadRecords().For(timed).NextLevel;
    }

    protected override void Adopt(Challenge duel)
    {
        timed = duel.Timed;
        level = duel.Level;
    }

    protected override int Steps => game.Size.Pairs;
    protected override Challenge? Played => game.Phase != MemoryPhase.Won || game.Level > LastDuelLevel ? (Challenge?)null
        : Challenge.OfMemory(game.Level, game.Timed, Seed, BerneoxDuels.EditionOf(DuelGame.Memory), game.Result.RecordMilliseconds);

    protected override void HowFar(out int step, out int mark)
    {
        step = game.PairsFound;
        mark = game.Phase == MemoryPhase.TimeUp ? Challenge.Unfinished : Mathf.Min(Challenge.MostMark, game.Result.RecordMilliseconds / 100);
    }

    // ---- Start ---------------------------------------------------------------------------

    protected override void BuildStart(RectTransform page)
    {
        MemoryRecords saved = LoadRecords();
        MemoryModeRecords mine = saved.For(timed);
        AddRule(page, 196f, "Encuentra las parejas", "Toca dos cartas iguales.", "moon", "moon");
        AddParagraph(page, 446f, 60f, "Equivocarte solo cuenta si ya habías visto la carta.");

        AddHeading(page, 544f, "Reloj");
        RectTransform modes = BerneoxUi.CreateRect(page, "Modes").Row(626f, 200f, Margin, Margin);
        AddChoice(modes, 0, "Con límite", "Desde el nivel " + MemoryLevels.FirstTimedLevel, timed, () => Choose(true));
        AddChoice(modes, 1, "Sin límite", "A tu ritmo, siempre", !timed, () => Choose(false));

        AddHeading(page, 862f, "Nivel");
        RectTransform row = BerneoxUi.CreatePanel(page, "Level", Theme.Raised, 36f).rectTransform.Row(944f, 180f, Margin, Margin);
        AddStep(row, 0f, "Nivel anterior", "back", -1, level > 1);
        AddStep(row, 1f, "Nivel siguiente", "next", 1, level < mine.NextLevel);
        BerneoxUi.CreateText(row, "Number", "Nivel " + level, 54, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(28f, 66f, 170f, 170f);
        BerneoxUi.CreateText(row, "Board", DescribeLevel(level), 36, Theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(98f, 50f, 170f, 170f);

        AddPouch(page, 1148f, saved.pouch);
        MemorySizeRecord best = mine.sizes[MemoryLevels.SizeIndex(level, timed)];
        AddParagraph(page, 1318f, 60f, best.timesSolved == 0 ? "Aún no has resuelto este tablero."
            : "Tu mejor tiempo: " + Clock(best.bestMilliseconds) + ". Tu mejor partida: " + Mistakes(best.fewestMistakes).ToLowerInvariant() + ".");
        string news = NewsOf(level);
        if (news.Length > 0) AddParagraph(page, 1374f, 60f, news);
        AddHero(page, news.Length > 0 ? 1440f : 1384f, news.Length > 0 ? 196f : 224f, Picture);
        AddActions(page, "Empezar", Begin);
    }

    /// <summary>What a level has besides pairs.</summary>
    private static string NewsOf(int number)
    {
        bool moving = MemoryLevels.MovesEvery(number) > 0;
        if (MemoryLevels.HasJokers(number)) return moving ? "Hay comodines y cartas que cambian de sitio." : "Hay comodines: unen cualquier carta con su pareja.";
        return moving ? "Atención: cada pocos fallos, dos cartas cambian de sitio." : string.Empty;
    }

    /// <summary>The powers in hand, and in few words how they are won or what they cost.</summary>
    private void AddPouch(RectTransform page, float top, MemoryPouch pouch)
    {
        const float size = 104f;
        RectTransform row = BerneoxUi.CreatePanel(page, "Pouch", Theme.Raised.WithAlpha(Glass), 36f).rectTransform.Row(top, 150f, Margin, Margin);
        int shown = 0, held = 0;
        for (int i = MemoryPowers.Count - 1; i >= 0; i--)
        {
            MemoryPower power = (MemoryPower)i;
            if (!MemoryPowers.IsFor(power, timed)) continue;
            bool has = pouch.Has(power);
            if (has) held++;
            BerneoxUi.CreatePicture(row, MemoryPowerBar.PictureOf(power), has, has ? 1f : 0.25f).rectTransform.Place(1f, 0.5f, -28f - shown++ * (size + 8f), 0f, size, size);
        }
        float room = 48f + shown * (size + 8f);
        BerneoxUi.CreateText(row, "Title", "Tus poderes", 46, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(22f, 58f, 34f, room);
        BerneoxUi.CreateText(row, "Detail", held == 0 ? "Se ganan con parejas seguidas" : "Usar uno suma 10 s y 1 fallo al récord", 34, Theme.Dim).rectTransform.Row(82f, 46f, 34f, room);
        row.gameObject.AddComponent<PressMotion>();
    }

    private string DescribeLevel(int number)
    {
        double? limit = MemoryLevels.LimitOf(number, timed);
        return "Tablero de " + MemoryLevels.SizeOf(number, timed) + (limit.HasValue ? ", tienes " + HudFormat.Clock((float)limit.Value) : string.Empty);
    }

    private void AddStep(RectTransform row, float side, string name, string icon, int change, bool available)
    {
        Button step = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(row, name, icon, Theme.Selected, Theme.Text), () =>
        {
            // Two fingers at once are two steps, and the second one may lead nowhere.
            level = Mathf.Clamp(level + change, 1, LoadRecords().For(timed).NextLevel);
            Refresh();
        }).Reaching();
        ((RectTransform)step.transform).Place(side, 0.5f, side > 0f ? -34f : 34f, 0f, 116f, 116f);
        step.interactable = available;
    }

    private void Choose(bool withLimit)
    {
        timed = withLimit;
        PlayerPrefs.SetInt(TimedKey, withLimit ? 1 : 0);
        PlayerPrefs.Save();
        level = LoadRecords().For(timed).NextLevel;
    }

    // ---- Game ----------------------------------------------------------------------------

    protected override void BuildGame(RectTransform page)
    {
        records = LoadRecords();
        // In a duel both begin without powers, and those that are won there stay there.
        game = new MemoryGame(level, timed, Seed, IsDuel ? new MemoryPouch() : records.pouch);
        game.CardChanged += OnCardChanged;
        game.PairTried += OnPairTried;
        game.CardsMoved += OnCardsMoved;
        game.JokerJoined += OnJokerJoined;
        game.Struck += OnStruck;
        game.PowerWon += OnPowerWon;
        game.PowerUsed += OnPowerUsed;
        shownSecond = shownPairs = shownMistakes = -1;
        lastSolved = solvedBefore = 0;
        collectAt = 0f;
        onTheirWay = 0.0;
        eyeMoves = false;
        waveStart = Time.unscaledTime + 2f;
        waveAt = 0;
        if (effects == null) effects = MemoryEffects.Create(Sparks);
        effects.Clear();

        BerneoxUi.CreateText(page, "Level", "Nivel " + level, 60, Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(46f, 80f, Margin, 200f);
        clock = BerneoxUi.CreateText(page, "Clock", string.Empty, 130, Theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        clock.rectTransform.Row(140f, 160f, Margin, 520f);
        pairs = BerneoxUi.CreateText(page, "Pairs", string.Empty, 46, Theme.Text, TextAnchor.MiddleRight, UiWeight.SemiBold);
        pairs.rectTransform.Row(168f, 60f, 520f, Margin);
        mistakes = BerneoxUi.CreateText(page, "Mistakes", string.Empty, 44, Theme.Dim, TextAnchor.MiddleRight);
        mistakes.rectTransform.Row(230f, 58f, 520f, Margin);

        MemorySize size = game.Size;
        const float width = 1080f - Margin * 2f;
        float side = Mathf.Min(LargestCard, (width - CardGap * (size.Columns - 1)) / size.Columns);
        float wide = size.Columns * (side + CardGap) - CardGap, tall = size.Rows * (side + CardGap) - CardGap;
        // On its own: what moves over the table does not draw the page again.
        board = BerneoxUi.CreateRect(page, "Board").Place(0.5f, 0f, 0f, BoardBottom, wide, tall).Apart(true);
        Vector2 deck = new Vector2(wide * 0.5f, -tall - BoardBottom - side);
        cards = new MemoryCardView[size.Cards];
        for (int i = 0; i < cards.Length; i++)
        {
            RectTransform place = BerneoxUi.CreateRect(board, "Place").Place(0f, 1f, i % size.Columns * (side + CardGap), -(i / size.Columns) * (side + CardGap), side, side);
            cards[i] = new MemoryCardView(place, i, side, "pic_" + Drawings[game.DrawingOf(i)], Theme);
            // They are dealt one by one, the farthest row first, so that none flies over another.
            cards[i].Deal(deck, DealSpread * i / cards.Length, DealSeconds);
            int index = i;
            cards[i].Touched += () =>
            {
                if (!game.Touch(index)) return;
                cards[index].Land();
                BerneoxSound.Play(Sfx.CardFlip, 0.6f, 0.08f);
            };
        }
        BerneoxSound.Play(Sfx.Whoosh, 0.35f);
        powers = MemoryPowerBar.Create(page, game, effects, Sparks, Theme);
        cheer = StreakCheer.Create(page, Sparks, 240f);
        if (records.pouch.told[(int)MemoryPower.Eye] == 0) powers.Tell("Encuentra 2 parejas seguidas y gana el Ojo.");
        else if (MemoryLevels.HasJokers(level)) powers.Tell("El comodín une cualquier carta con su pareja.");
        else if (MemoryLevels.MovesEvery(level) > 0) powers.Tell("Cada " + MemoryLevels.MovesEvery(level) + " fallos, dos cartas cambian de sitio.");
        RefreshFigures();
    }

    // ---- What happens on the table ---------------------------------------------------------

    private void OnCardChanged(int index)
    {
        cards[index].Turn(game[index], eyeMoves && game[index] != MemoryCard.Solved ? LookSpread * FromMiddle(index) : 0f);
        if (game[index] != MemoryCard.Solved) return;
        solvedBefore = lastSolved;
        lastSolved = index;
        UiMotion.Beat(cards[index].Place, 0.12f, 0.36f);
        // Each pair in a row burns a little more than the one before.
        int heat = Mathf.Min(game.Streak, Climb.Length);
        Sparks.BurstOver(cards[index].Place, Theme.Gold, 10 + 2 * heat, 480f + 50f * heat);
    }

    /// <summary>From 0 in the middle of the board to 1 in its corners.</summary>
    private float FromMiddle(int card)
    {
        float x = (card % game.Size.Columns + 0.5f) / game.Size.Columns - 0.5f, y = (card / game.Size.Columns + 0.5f) / game.Size.Rows - 0.5f;
        return Mathf.Clamp01(Mathf.Sqrt((x * x + y * y) * 2f));
    }

    private void OnPairTried(bool pair)
    {
        cheer.Follow(game.Streak, Streaks.Memory);
        powers.Follow(game.Streak);
        if (pair)
        {
            // The chain climbs a scale, and a thread joins what is together.
            BerneoxSound.PlayTuned(Sfx.CardPair, 0.7f, Climb[Mathf.Clamp(game.Streak - 1, 0, Climb.Length - 1)]);
            if (game.Streak > 1) effects.Join(cards[solvedBefore].Place, cards[lastSolved].Place, Theme.Gold, 0.08f);
            return;
        }
        BerneoxSound.Play(Sfx.CardMiss, 0.7f);
        for (int i = 0; i < cards.Length; i++)
        {
            if (game[i] != MemoryCard.Up) continue;
            // It is left where the shaking finds it, so one that was touched in the air lands first.
            cards[i].Land();
            UiMotion.Shake(cards[i].Place, 12f);
        }
    }

    /// <summary>The joker calls the partner of the card that it joins.</summary>
    private void OnJokerJoined(int joker, int card, int partner)
    {
        BerneoxSound.Play(Sfx.Perfect, 0.5f, 0f);
        foreach (int each in new[] { joker, card, partner }) cards[each].Mark(BerneoxPalette.Lantern);
        effects.Join(cards[joker].Place, cards[card].Place, BerneoxPalette.Lantern, 0.2f, 0.6f);
        effects.Join(cards[card].Place, cards[partner].Place, BerneoxPalette.Lantern, 0.2f, 0.6f, 0.08f);
    }

    private void OnStruck(int a, int b)
    {
        Color light = MemoryPowerBar.ColorOf(MemoryPower.Bolt);
        BerneoxSound.Play(Sfx.Zap, 0.8f);
        cards[a].Mark(light);
        cards[b].Mark(light);
        effects.Join(powers.PlaceOf(MemoryPower.Bolt), cards[a].Place, light, 1f, 0.5f);
        effects.Join(cards[a].Place, cards[b].Place, light, 1f, 0.55f, 0.06f);
    }

    private void OnPowerWon(MemoryPower power)
    {
        powers.Win(power, cards[lastSolved].Place, records.pouch.TellOf(power));
        Keep();
    }

    private void OnPowerUsed(MemoryPower power)
    {
        powers.Spend(power);
        if (records.pouch.TellOfRecords()) powers.Tell("Cada poder suma 10 s y un fallo a tu récord.");
        Keep();
        if (power == MemoryPower.Eye)
        {
            eyeMoves = true;
            BerneoxSound.Play(Sfx.Discover, 0.6f);
            effects.Look(board, MemoryPowerBar.ColorOf(power));
        }
        else if (power == MemoryPower.Clock)
        {
            BerneoxSound.Play(Sfx.GoOn, 0.6f);
            if (game.Elapsed >= game.Limit.Value) powers.Tell("El Reloj ha saltado justo a tiempo.");
            // The clock shows them when they arrive.
            onTheirWay += MemoryPowers.MoreSeconds;
            effects.Fly(MemoryPowerBar.PictureOf(power), powers.PlaceOf(power), clock.rectTransform, 128f, 150f, () =>
            {
                onTheirWay = 0.0;
                if (clock == null) return;
                UiMotion.Beat(clock.rectTransform, 0.3f, 0.45f);
                Sparks.BurstOver(clock.rectTransform, BerneoxPalette.Lantern, 18, 560f);
            });
        }
    }

    /// <summary>What is in hand is written at once and goes to the disk with the next pause or the end of the level.</summary>
    private void Keep() => BerneoxStorage.Write(RecordsKey, records);

    /// <summary>Two cards change places. They are followed with the eye, and a light stays a moment on both.</summary>
    private void OnCardsMoved(int a, int b)
    {
        BerneoxSound.Play(Sfx.CardFlip, 0.8f, 0.05f);
        foreach (int each in new[] { a, b })
        {
            cards[each].Place.SetAsLastSibling();
            cards[each].Mark(Theme.Gold);
        }
        cards[a].Swap(cards[b], MoveSeconds);
    }

    protected override void Advance()
    {
        game.Tick(Time.unscaledDeltaTime);
        if (game.Phase != MemoryPhase.Peeking) eyeMoves = false;
        RefreshFigures();
        if (!game.IsOver) return;
        beaten = MemoryRecordKind.None;
        bool won = game.Phase == MemoryPhase.Won;
        // A friend can send a level that is still far: solving it does not skip those before.
        if (won && Counts && level <= records.For(timed).NextLevel) beaten = records.Register(game.Result);
        BerneoxStorage.Save(RecordsKey, records);
        BerneoxSound.Play(won ? Sfx.LevelWon : Sfx.TimeUp);
        if (won)
        {
            Farewell();
            return;
        }
        int left = game.Size.Pairs - game.PairsFound;
        if (game.PairsFound == 0) Finish();
        else Lose("Se acabó el tiempo", (left == 1 ? "Falta 1 pareja. " : "Faltan " + left + " parejas. ") + "Sigue con " + game.MoreTime + " segundos más.", (float)game.PairsFound / game.Size.Pairs, () => game.GoOn());
    }

    /// <summary>The last pair is a moment of its own: its joy crosses the board, and then the cards go to the pile.</summary>
    private void Farewell()
    {
        if (BerneoxPreferences.ReducedMotion)
        {
            Finish();
            return;
        }
        Vector2 last = cards[lastSolved].Place.anchoredPosition;
        float far = board.sizeDelta.magnitude;
        for (int i = 0; i < cards.Length; i++) cards[i].Hop(HopAfter + HopSpread * (cards[i].Place.anchoredPosition - last).magnitude / far);
        Sparks.BurstOver(cards[lastSolved].Place, BerneoxPalette.Lantern, 30, 1100f);
        collectAt = Time.unscaledTime + CollectAfter;
        Finish(FarewellSeconds);
    }

    private void Collect()
    {
        collectAt = 0f;
        BerneoxSound.Play(Sfx.Whoosh, 0.45f);
        Vector2 pile = new Vector2(board.sizeDelta.x * 0.5f, -board.sizeDelta.y * 0.5f);
        for (int i = 0; i < cards.Length; i++) cards[i].Collect(pile, i * 47 % 31 - 15f, CollectSpread * i / cards.Length, CollectSeconds);
    }

    protected override void Animate()
    {
        for (int i = 0; i < cards.Length; i++) cards[i].Tick(Time.unscaledDeltaTime);
        if (collectAt > 0f && Time.unscaledTime >= collectAt) Collect();
        while (waveAt < cards.Length && Time.unscaledTime >= waveStart + waveAt * WaveStep) cards[waveAt++].Glint();
        if (waveAt < cards.Length || Time.unscaledTime < waveStart + WaveEvery) return;
        waveStart = Time.unscaledTime;
        waveAt = 0;
    }

    // Without this, a pause would be free time to learn the cards that are up.
    protected override void Suspend()
    {
        board.gameObject.SetActive(false);
        BerneoxStorage.Save(RecordsKey, records);
    }

    protected override void Resumed() => board.gameObject.SetActive(true);
    // A level that was not solved leaves no record, and the powers were already kept with the pause.
    protected override void Abandon() { }

    private void RefreshFigures()
    {
        double seconds = game.Limit.HasValue ? game.Limit.Value - onTheirWay - game.Elapsed : game.Elapsed;
        int second = game.Limit.HasValue ? Mathf.CeilToInt((float)seconds) : Mathf.FloorToInt((float)seconds);
        if (second != shownSecond)
        {
            bool hurry = game.Limit.HasValue && second <= LastSeconds;
            if (hurry && second > 0)
            {
                BerneoxSound.Play(Sfx.Tick, 0.5f, 0f);
                UiMotion.Beat(clock.rectTransform, 0.08f);
            }
            shownSecond = second;
            powers.IsUrgent = hurry;
            clock.text = HudFormat.Clock(Mathf.Max(0, second));
            clock.color = hurry ? Theme.Alert : Theme.Text;
        }
        // Texts only when they change: this goes in every frame.
        if (game.PairsFound != shownPairs) pairs.text = (shownPairs = game.PairsFound) + " de " + game.Size.Pairs + " parejas";
        if (game.Mistakes != shownMistakes) mistakes.text = Mistakes(shownMistakes = game.Mistakes);
    }

    // ---- Results -------------------------------------------------------------------------

    protected override void BuildResults(RectTransform page)
    {
        MemoryResult result = game.Result;
        int left = game.Size.Pairs - game.PairsFound;
        bool near = !result.won && left <= 2;
        BerneoxUi.CreateText(page, "Title", result.won ? "Nivel " + level + " superado" : near ? "¡Casi lo logras!" : "Se acabó el tiempo", 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display)
            .rectTransform.Row(84f, 124f, Margin, Margin);
        string detail = result.won
            ? "Tablero de " + game.Size + (timed ? ", con límite" : ", sin límite")
            : near ? left == 1 ? "Solo te faltó 1 pareja" : "Solo te faltaron 2 parejas"
            : "Encontraste " + game.PairsFound + " de " + game.Size.Pairs + " parejas";
        if (GoneOn.Length > 0) detail = GoneOn + detail;
        BerneoxUi.CreateText(page, "Detail", detail, 48, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(204f, 64f, Margin, Margin);

        RectTransform figures = BerneoxUi.CreateRect(page, "Figures").Row(330f, 230f, Margin, Margin);
        AddFigure(figures, 0, Clock(result.RecordMilliseconds), "Tiempo", beaten.HasFlag(MemoryRecordKind.Time));
        AddFigure(figures, 1, result.RecordMistakes.ToString(), "Fallos", beaten.HasFlag(MemoryRecordKind.Mistakes));
        float top = 584f;
        if (result.powers > 0)
        {
            AddParagraph(page, top, 54f, "Incluye " + result.powers * MemoryPowers.RecordMilliseconds / 1000 + " s y " + Mistakes(result.powers * MemoryPowers.RecordMistakes)
                + (result.powers == 1 ? " por usar 1 poder." : " por usar " + result.powers + " poderes."));
            top += 56f;
        }
        if (IsDuel)
        {
            AddPrizeNote(page, top);
            AddHero(page, top + 130f, 404f, result.won ? Picture : "moon");
            AddActions(page, "Volver a mi nivel", Begin, "Volver al inicio", Leave);
            return;
        }
        if (result.won) level++;
        string news = MemoryLevels.HasJokers(level) ? " Hay comodines." : MemoryLevels.MovesEvery(level) > 0 ? " Hay cartas que se mueven." : string.Empty;
        // With both things to say it takes two lines.
        AddParagraph(page, top, 104f, (result.won ? "Siguiente: " : "Otra vez: ") + LowerFirst(DescribeLevel(level)) + "." + news);
        top += news.Length > 0 && game.Limit.HasValue ? 108f : 66f;
        AddPouch(page, top, records.pouch);
        AddPrizeNote(page, top + 180f);
        AddHero(page, top + 296f, 404f, result.won ? beaten == MemoryRecordKind.None ? Picture : "crown" : "moon");
        AddActions(page, result.won ? "Siguiente nivel" : "Repetir nivel", Begin, "Volver al inicio", Leave);
    }

    private static string LowerFirst(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);
}
