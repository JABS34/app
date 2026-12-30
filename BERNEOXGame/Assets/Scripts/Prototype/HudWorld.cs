using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What the interface says about the forest itself: the small map, the announcements of hordes and
/// places, the health of the guardian, the damage of every blow and the name of what is within reach.
/// </summary>
public sealed class HudWorld : IDisposable
{
    private const float MapSize = 190f;
    // The frame around the window of the map, in the same units.
    private const float MapFrame = 14f;
    private const float PixelsPerMetre = 2f;
    private const int ZombieDots = 25, GoalCount = 4;
    private const int NumberCount = 12;
    private const float NumberSeconds = 0.75f;
    private const float BannerSeconds = 2.9f;
    private const float WarningSeconds = 10f;
    private const float MeetingDistance = 15f, CalmSeen = 34f;

    private readonly SurvivalSession session;
    private readonly SurvivalWorld world;
    private readonly RectTransform area;
    private readonly RectTransform compass;
    private readonly RectTransform ground;
    private readonly RectTransform camp;
    private readonly RectTransform[] goals = new RectTransform[GoalCount];
    private readonly RectTransform survivor;
    private readonly RectTransform north;
    private readonly Landmark[] marks = ForestPlan.Landmarks;
    private readonly RectTransform[] places;
    private readonly Image[] placeIcons;
    private readonly RectTransform[] dots = new RectTransform[ZombieDots];
    private readonly CanvasGroup banner;
    private readonly RectTransform bannerRect;
    private readonly Text bannerTitle;
    private readonly Text bannerDetail;
    private readonly GameObject bossBar;
    private readonly RectTransform bossFill;
    private readonly Number[] numbers = new Number[NumberCount];
    private readonly RectTransform tag;
    private readonly Text tagText;
    private Texture2D picture;

    private float bannerUntil;
    private int nextNumber;
    private float nextMapRefresh;
    private bool warned, wasDark;
    private readonly bool[] met = new bool[ZombieCatalog.Kinds];
    private float shownBoss;
    private Camera view;

    /// <summary>The land seen from above, or null until it is drawn.</summary>
    public Texture Picture => picture;

    public HudWorld(RectTransform parent, SurvivalSession session, Action openMap)
    {
        places = new RectTransform[marks.Length];
        placeIcons = new Image[marks.Length];
        this.session = session;
        world = SurvivalWorld.Current;
        area = BerneoxUi.CreateRect(parent, "World").Fill().Apart();
        area.SetSiblingIndex(0);

        for (int i = 0; i < NumberCount; i++) numbers[i] = new Number(CreateOutlined(area, "Damage", 30, BerneoxPalette.Mist));
        Image back = BerneoxUi.CreatePanel(area, "Name", BerneoxPalette.Night.WithAlpha(0.72f), 14f);
        back.raycastTarget = false;
        tag = back.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 160f, 34f);
        tagText = BerneoxUi.CreateText(tag, "Text", string.Empty, 20, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        tagText.rectTransform.Fill();
        tag.gameObject.SetActive(false);

        // The map turns with the camera, so what is ahead is always up.
        RectTransform map = BerneoxUi.CreateRect(area, "Map").Place(1f, 1f, -24f - MapFrame, -108f - MapFrame, MapSize, MapSize).Apart(true);
        Image window = BerneoxUi.CreatePanel(map, "Window", Color.white, 20f);
        window.rectTransform.Fill();
        BerneoxUi.MakeButton(window, openMap);
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        compass = BerneoxUi.CreateRect(window.transform, "Compass").Place(0.5f, 0.5f, 0f, 0f, 2f, 2f);
        ground = BerneoxUi.CreateRect(compass, "Ground").Place(0.5f, 0.5f, 0f, 0f, ForestChart.Size * PixelsPerMetre, ForestChart.Size * PixelsPerMetre);
        RawImage forest = ground.gameObject.AddComponent<RawImage>();
        forest.raycastTarget = false;
        forest.enabled = false;
        world.DrawChart(drawing =>
        {
            forest.texture = picture = drawing;
            forest.enabled = true;
        });
        for (int i = 0; i < places.Length; i++)
        {
            // They hang from the drawing, so they move with it and not a moment later.
            Spot spot = marks[i].Spot;
            placeIcons[i] = BerneoxUi.CreateImage(ground, "Place", BerneoxUi.Circle, BerneoxPalette.Mist.WithAlpha(0.7f));
            places[i] = placeIcons[i].rectTransform.Place(0.5f, 0.5f, spot.X * PixelsPerMetre, spot.Z * PixelsPerMetre, 8f, 8f);
        }
        // What the camera sees. Ahead is always up, so it never turns.
        Image sight = HudArt.Layer(window.transform, "hud_view", "View");
        sight.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 116f, 116f);
        sight.rectTransform.pivot = new Vector2(0.5f, 20f / 256f);
        sight.color = Color.white.WithAlpha(0.55f);
        RectTransform signs = BerneoxUi.CreateRect(window.transform, "Signs").Place(0.5f, 0.5f, 0f, 0f, 2f, 2f);
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = HudArt.Layer(signs, "hud_foe", "Zombie").rectTransform.Place(0.5f, 0.5f, 0f, 0f, 15f, 15f);
            dots[i].gameObject.SetActive(false);
        }
        camp = BerneoxUi.CreateIcon(signs, "fire", BerneoxPalette.Lantern).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 24f, 24f);
        camp.gameObject.SetActive(Zone.Current.HasCamp);
        for (int i = 0; i < goals.Length; i++)
        {
            goals[i] = BerneoxUi.CreateIcon(signs, "goal", BerneoxPalette.Flame).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 32f, 32f);
            goals[i].gameObject.SetActive(false);
        }
        survivor = HudArt.Layer(map, "hud_me", "Survivor").rectTransform.Place(0.5f, 0.5f, 0f, 0f, 24f, 24f);
        HudArt.Layer(map, "hud_map", "Rim").rectTransform.Fill(-MapFrame, -MapFrame, -MapFrame, -MapFrame);
        north = BerneoxUi.CreateRect(map, "North").Place(0.5f, 0.5f, 0f, 0f, 2f, 2f);
        HudArt.Layer(north, "hud_north", "Needle").rectTransform.Place(0.5f, 0.5f, 0f, 0f, 24f, 24f);

        RectTransform words = BerneoxUi.CreateRect(area, "Banner").Place(0.5f, 1f, 0f, -196f, 760f, 104f);
        bannerRect = words;
        bannerTitle = CreateOutlined(words, "Title", 56, BerneoxPalette.Mist, UiWeight.Display);
        bannerTitle.rectTransform.Row(-4f, 70f);
        bannerDetail = CreateOutlined(words, "Detail", 25, BerneoxPalette.Lantern);
        bannerDetail.rectTransform.Row(64f, 32f);
        banner = words.gameObject.AddComponent<CanvasGroup>();
        banner.alpha = 0f;
        banner.blocksRaycasts = false;

        RectTransform boss = BerneoxUi.CreateRect(area, "Boss").Place(0.5f, 1f, 0f, -156f, 460f, 34f);
        bossBar = boss.gameObject;
        BerneoxUi.CreateIcon(boss, "boss", BerneoxPalette.Ember).rectTransform.Place(0f, 0.5f, 0f, 0f, 34f, 34f);
        Image bar = BerneoxUi.CreatePanel(boss, "Bar", BerneoxPalette.Night.WithAlpha(0.86f), 10f);
        bar.raycastTarget = false;
        bar.rectTransform.Fill(42f, 7f, 0f, 7f);
        Image fill = BerneoxUi.CreatePanel(bar.transform, "Fill", BerneoxPalette.Ember, 8f);
        fill.raycastTarget = false;
        bossFill = fill.rectTransform.Fill(2f, 2f, 2f, 2f);
        bossBar.SetActive(false);

        session.Horde.HordeStarted += OnHordeStarted;
        session.Horde.HordeCleared += OnHordeCleared;
        session.Horde.BossArrived += OnBossArrived;
        session.Horde.ZombieHit += OnZombieHit;
        world.Places.PlaceFound += OnPlaceFound;
    }

    public void Dispose()
    {
        if (session.Horde != null)
        {
            session.Horde.HordeStarted -= OnHordeStarted;
            session.Horde.HordeCleared -= OnHordeCleared;
            session.Horde.BossArrived -= OnBossArrived;
            session.Horde.ZombieHit -= OnZombieHit;
        }
        if (world != null && world.Places != null) world.Places.PlaceFound -= OnPlaceFound;
        if (picture != null) UnityEngine.Object.Destroy(picture);
    }

    public void Tick()
    {
        if (view == null) view = Camera.main;
        if (view == null) return;
        TickBanner();
        TickBoss();
        TickNumbers();
        TickTag();
        float turned = view.transform.eulerAngles.y;
        Quaternion turn = Quaternion.Euler(0f, 0f, turned);
        compass.localRotation = turn;
        // It goes around the frame, always on the side of the north.
        north.anchoredPosition = ToEdge(turn * new Vector3(0f, 1000f, 0f), MapSize * 0.5f + 3f);
        north.localRotation = turn;
        survivor.localRotation = Quaternion.Euler(0f, 0f, turned - session.Player.transform.eulerAngles.y);
        Vector3 center = session.Player.transform.position;
        ground.anchoredPosition = new Vector2(-center.x, -center.z) * PixelsPerMetre;
        RefreshMap(center, turn);
        if (Time.unscaledTime < nextMapRefresh) return;
        nextMapRefresh = Time.unscaledTime + 0.25f;
        RefreshPlaces();
    }

    // ---- Map ------------------------------------------------------------------------------------

    /// <summary>Marks the places that have been found since the last time.</summary>
    private void RefreshPlaces()
    {
        for (int i = 0; i < places.Length; i++)
        {
            if (placeIcons[i].sprite != BerneoxUi.Circle || !world.Places.IsFound(marks[i])) continue;
            placeIcons[i].SetIcon("place");
            placeIcons[i].color = BerneoxPalette.Mist;
            places[i].sizeDelta = new Vector2(22f, 22f);
            UiMotion.Beat(places[i], 0.6f, 0.5f);
        }
    }

    /// <summary>Everything that moves over the map, in every frame, so that nothing trembles while it turns.</summary>
    private void RefreshMap(Vector3 center, Quaternion turn)
    {
        Quaternion upright = Quaternion.Inverse(turn);
        for (int i = 0; i < places.Length; i++) places[i].localRotation = upright;

        // The camp waits at the edge of the map when it is far, so the way back is always known.
        const float edge = MapSize * 0.5f - 13f;
        if (Zone.Current.HasCamp) camp.anchoredPosition = ToEdge(ToMap(ForestPlan.FireX, ForestPlan.FireZ, center, turn), edge);
        IReadOnlyList<Vector3> pins = session.Story != null ? session.Story.Pins : null;
        for (int i = 0; i < goals.Length; i++)
        {
            bool used = pins != null && i < pins.Count;
            if (goals[i].gameObject.activeSelf != used) goals[i].gameObject.SetActive(used);
            if (used) goals[i].anchoredPosition = ToEdge(ToMap(pins[i].x, pins[i].z, center, turn), edge) + Vector2.up * 8f;
        }

        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        int shown = 0;
        for (int i = 0; i < zombies.Count && shown < dots.Length; i++)
        {
            // Whoever plays dead would not fool anybody with a red dot on top, and nobody knows where a shade is.
            if (zombies[i].IsLying || zombies[i].Darkness > 0.5f) continue;
            Vector3 at = zombies[i].transform.position;
            // Those that do not know anything yet are only seen from near.
            if (zombies[i].IsCalm && (at - center).sqrMagnitude > CalmSeen * CalmSeen) continue;
            if ((at - center).sqrMagnitude < MeetingDistance * MeetingDistance) Meet(zombies[i].Kind);
            RectTransform dot = dots[shown++];
            if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
            dot.anchoredPosition = ToEdge(ToMap(at.x, at.z, center, turn), edge + 6f);
            float size = zombies[i].Kind == ZombieKind.Colossus ? 30f : zombies[i].Kind == ZombieKind.Brute ? 21f : 15f;
            if (dot.sizeDelta.x != size) dot.sizeDelta = new Vector2(size, size);
        }
        for (int i = shown; i < dots.Length && dots[i].gameObject.activeSelf; i++) dots[i].gameObject.SetActive(false);
    }

    /// <summary>What is farther than the map shows waits at its edge, on its side.</summary>
    private static Vector2 ToEdge(Vector2 point, float edge)
    {
        float far = Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y));
        return far > edge ? point * (edge / far) : point;
    }

    private static Vector2 ToMap(float x, float z, Vector3 center, Quaternion turn) => turn * new Vector3(x - center.x, z - center.z, 0f) * PixelsPerMetre;

    // ---- Announcements --------------------------------------------------------------------------

    /// <summary>The banner is on the screen, or about to be.</summary>
    public bool IsAnnouncing => banner.alpha > 0f || Time.unscaledTime < bannerUntil;

    public void Announce(string title, string detail, Color color)
    {
        bannerTitle.text = title;
        bannerTitle.color = color;
        bannerDetail.text = detail;
        bannerUntil = Time.unscaledTime + BannerSeconds;
    }

    private void TickBanner()
    {
        banner.alpha = Mathf.MoveTowards(banner.alpha, Time.unscaledTime < bannerUntil ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        float grown = BerneoxPreferences.ReducedMotion ? 1f : 0.86f + 0.14f * banner.alpha;
        bannerRect.localScale = new Vector3(grown, grown, 1f);

        HordeCycle cycle = session.Horde.Cycle;
        bool close = cycle.Phase == HordePhase.Preparation && !cycle.IsHeld && cycle.TimeToNextHorde <= WarningSeconds;
        if (close && !warned)
            Announce(HordePlan.HasBoss(cycle.Round + 1) ? "El guardián despierta" : ForestSky.Night < 0.5f ? "Baja la niebla" : IsCity ? "Las calles callan" : "El bosque calla", "La horda llega en " + Mathf.CeilToInt(cycle.TimeToNextHorde) + " segundos", BerneoxPalette.Lantern);
        warned = close;
        TellHour(cycle);
    }

    private static bool IsCity => Zone.Current.IsPaved;

    /// <summary>The two moments of the day that change the forest. They wait until there is nothing more urgent to say.</summary>
    private void TellHour(HordeCycle cycle)
    {
        float hours = ForestSky.Clock;
        bool dark = ForestDay.IsDark(hours);
        if (dark == wasDark || Time.unscaledTime < bannerUntil || cycle.Phase == HordePhase.Horde || !cycle.IsHeld && cycle.TimeToNextHorde <= WarningSeconds + BannerSeconds) return;
        wasDark = dark;
        if (dark) Announce("Cae la noche", IsCity ? "Algo se mueve detrás de cada ventana" : "El bosque abre los ojos", BerneoxPalette.Lantern);
        else Announce("Amanece", "Empieza el día " + ForestDay.NumberOf(hours), BerneoxPalette.Moss);
    }

    private void OnHordeStarted(int round)
    {
        // Only the news: how many, and who had not come the last time.
        HordePlan plan = session.Horde.Cycle.Plan, before = round > 1 ? HordePlan.ForRound(round - 1) : plan;
        var news = new List<string>();
        for (int kind = 0; kind < ZombieCatalog.Kinds; kind++)
            if (plan.Count((ZombieKind)kind) > 0 && before.Count((ZombieKind)kind) == 0 && kind != (int)ZombieKind.Colossus) news.Add(ZombieCatalog.Name((ZombieKind)kind, 2));
        if (plan.Bosses > 0) news.Add("el Coloso");
        Announce("Horda " + round, plan.Total + " zombis" + (news.Count == 0 ? string.Empty : ", con " + Enumerate(news)), BerneoxPalette.Ember);
    }

    private static string Enumerate(List<string> words)
    {
        if (words.Count == 1) return words[0];
        string last = words[words.Count - 1];
        bool soft = last.StartsWith("i", StringComparison.Ordinal) || last.StartsWith("hi", StringComparison.Ordinal);
        return string.Join(", ", words.GetRange(0, words.Count - 1)) + (soft ? " e " : " y ") + last;
    }

    /// <summary>The first time that one of a kind comes near, how to answer it. One at a time.</summary>
    private void Meet(ZombieKind kind)
    {
        if (met[(int)kind] || Time.unscaledTime < bannerUntil) return;
        met[(int)kind] = true;
        // The Colossus has its own entrance.
        if (kind == ZombieKind.Colossus) return;
        string name = ZombieCatalog.Name(kind);
        Announce(char.ToUpperInvariant(name[0]) + name.Substring(1), ZombieCatalog.Advice(kind), BerneoxPalette.Lantern);
    }

    private void OnHordeCleared(int round) => Announce("Horda superada", session.Story != null ? "Sigue tu objetivo" : "Ya van " + round + ". Prepárate para la siguiente", BerneoxPalette.Moss);
    private void OnBossArrived(PrototypeZombieEnemy boss) => Announce("El Coloso del bosque", "Sal del círculo rojo antes de que golpee", BerneoxPalette.Ember);

    private void OnPlaceFound(Landmark place)
    {
        if (session.Horde.HordeActive) return;
        Announce(place.Name, "Lugar " + world.Places.FoundCount + " de " + marks.Length, BerneoxPalette.Mist);
    }

    private void TickBoss()
    {
        PrototypeZombieEnemy boss = session.Horde.Boss;
        bool standing = boss != null;
        if (bossBar.activeSelf != standing)
        {
            bossBar.SetActive(standing);
            shownBoss = 1f;
        }
        if (!standing) return;
        shownBoss = Mathf.MoveTowards(shownBoss, Mathf.Clamp01(boss.Health / boss.MaximumHealth), Time.unscaledDeltaTime * 1.4f);
        bossFill.anchorMax = new Vector2(Mathf.Lerp(0.05f, 1f, shownBoss), 1f);
        bossFill.offsetMax = new Vector2(-2f, -2f);
    }

    // ---- Over the forest ------------------------------------------------------------------------

    private void OnZombieHit(PrototypeZombieEnemy zombie, float damage, bool heavy)
    {
        Number number = numbers[nextNumber];
        nextNumber = (nextNumber + 1) % NumberCount;
        number.Label.text = Mathf.RoundToInt(damage).ToString();
        number.Label.color = heavy ? BerneoxPalette.Lantern : BerneoxPalette.Mist;
        number.Label.fontSize = heavy ? 42 : 30;
        number.Point = zombie.transform.position + new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), zombie.HeadHeight, 0f);
        number.Born = Time.time;
        number.Label.gameObject.SetActive(true);
    }

    private void TickNumbers()
    {
        foreach (Number number in numbers)
        {
            if (!number.Label.gameObject.activeSelf) continue;
            float t = (Time.time - number.Born) / NumberSeconds;
            if (t >= 1f || !TryPlace(number.Label.rectTransform, number.Point + Vector3.up * (BerneoxPreferences.ReducedMotion ? 0f : t * 0.7f)))
            {
                number.Label.gameObject.SetActive(false);
                continue;
            }
            number.Label.color = number.Label.color.WithAlpha(Mathf.Clamp01((1f - t) * 2.5f));
        }
    }

    private void TickTag()
    {
        SurvivalInteractable target = session.Interactor.Target;
        string label = target != null && !session.Shelter.IsBuilding ? target.Label : null;
        bool shown = !string.IsNullOrEmpty(label) && TryPlace(tag, target.InteractionPoint + Vector3.up * target.LabelHeight);
        if (tag.gameObject.activeSelf != shown) tag.gameObject.SetActive(shown);
        if (!shown || tagText.text == label) return;
        tagText.text = label;
        tag.sizeDelta = new Vector2(Mathf.Clamp(tagText.preferredWidth + 30f, 80f, 420f), 34f);
    }

    /// <summary>Moves something of the interface over a place in the forest. False when it is out of view.</summary>
    private bool TryPlace(RectTransform rect, Vector3 point)
    {
        Vector3 at = view.WorldToViewportPoint(point);
        if (at.z <= 0f || at.x < 0f || at.x > 1f || at.y < 0f || at.y > 1f) return false;
        // The safe area may be smaller than the screen.
        Vector3 screen = new Vector3(at.x * Screen.width, at.y * Screen.height, 0f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out Vector2 local);
        rect.anchoredPosition = local;
        return true;
    }

    private static Text CreateOutlined(Transform parent, string name, int size, Color color, UiWeight weight = UiWeight.SemiBold)
    {
        Text text = BerneoxUi.CreateText(parent, name, string.Empty, size, color, TextAnchor.MiddleCenter, weight);
        text.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 160f, 50f);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = BerneoxPalette.Night.WithAlpha(0.9f);
        outline.effectDistance = new Vector2(1.8f, -1.8f);
        if (name == "Damage") text.gameObject.SetActive(false);
        return text;
    }

    private sealed class Number
    {
        public readonly Text Label;
        public Vector3 Point;
        public float Born;

        public Number(Text label) => Label = label;
    }
}
