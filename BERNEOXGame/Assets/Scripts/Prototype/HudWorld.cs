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
    private const float MapSize = 150f;
    private const float PixelsPerMetre = 2f;
    private const int MapPixels = 128;
    private const int ZombieDots = 25;
    private const int NumberCount = 12;
    private const float NumberSeconds = 0.75f;
    private const float BannerSeconds = 2.9f;
    private const float WarningSeconds = 10f;
    private const float MeetingDistance = 15f;

    private readonly SurvivalSession session;
    private readonly SurvivalWorld world;
    private readonly RectTransform area;
    private readonly RectTransform compass;
    private readonly RectTransform ground;
    private readonly RectTransform camp;
    private readonly RectTransform survivor;
    private readonly RectTransform[] places = new RectTransform[ForestPlan.Landmarks.Length];
    private readonly Image[] placeIcons = new Image[ForestPlan.Landmarks.Length];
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
    private readonly Texture2D picture;

    private float bannerUntil;
    private int nextNumber;
    private float nextMapRefresh;
    private bool warned;
    private readonly bool[] met = new bool[ZombieCatalog.Kinds];
    private float shownBoss;
    private Camera view;

    public HudWorld(RectTransform parent, SurvivalSession session)
    {
        this.session = session;
        world = SurvivalWorld.Current;
        area = BerneoxUi.CreateRect(parent, "World").Fill();
        area.SetSiblingIndex(0);

        for (int i = 0; i < NumberCount; i++) numbers[i] = new Number(CreateOutlined(area, "Damage", 30, BerneoxPalette.Mist));
        Image back = BerneoxUi.CreatePanel(area, "Name", BerneoxPalette.Night.WithAlpha(0.72f), 14f);
        back.raycastTarget = false;
        tag = back.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 160f, 34f);
        tagText = BerneoxUi.CreateText(tag, "Text", string.Empty, 20, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        tagText.rectTransform.Fill();
        tag.gameObject.SetActive(false);

        // The map turns with the camera, so what is ahead is always up.
        RectTransform map = BerneoxUi.CreateRect(area, "Map").Place(0f, 1f, 24f, -146f, MapSize, MapSize);
        BerneoxUi.CreateImage(map, "Shadow", BerneoxUi.Circle, BerneoxPalette.Night.WithAlpha(0.9f)).rectTransform.Fill(-5f, -5f, -5f, -5f);
        Image window = BerneoxUi.CreateImage(map, "Window", BerneoxUi.Circle, Color.white);
        window.rectTransform.Fill();
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        compass = BerneoxUi.CreateRect(window.transform, "Compass").Place(0.5f, 0.5f, 0f, 0f, 2f, 2f);
        ground = BerneoxUi.CreateRect(compass, "Ground").Place(0.5f, 0.5f, 0f, 0f, 160f * PixelsPerMetre, 160f * PixelsPerMetre);
        picture = DrawMap(world.Map);
        RawImage forest = ground.gameObject.AddComponent<RawImage>();
        forest.texture = picture;
        forest.raycastTarget = false;
        for (int i = 0; i < places.Length; i++)
        {
            placeIcons[i] = BerneoxUi.CreateImage(compass, "Place", BerneoxUi.Circle, BerneoxPalette.Mist.WithAlpha(0.55f));
            places[i] = placeIcons[i].rectTransform.Place(0.5f, 0.5f, 0f, 0f, 9f, 9f);
        }
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = BerneoxUi.CreateImage(compass, "Zombie", BerneoxUi.Circle, BerneoxPalette.Ember).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 9f, 9f);
            dots[i].gameObject.SetActive(false);
        }
        camp = BerneoxUi.CreateIcon(compass, "fire", BerneoxPalette.Lantern).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 22f, 22f);
        survivor = BerneoxUi.CreateIcon(map, "marker", Color.white).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 20f, 20f);
        BerneoxUi.CreateImage(map, "Rim", BerneoxUi.Ring, BerneoxPalette.Outline).rectTransform.Fill(-5f, -5f, -5f, -5f);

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
        compass.localRotation = Quaternion.Euler(0f, 0f, turned);
        survivor.localRotation = Quaternion.Euler(0f, 0f, turned - session.Player.transform.eulerAngles.y);
        Vector3 center = session.Player.transform.position;
        ground.anchoredPosition = new Vector2(-center.x, -center.z) * PixelsPerMetre;
        if (Time.unscaledTime < nextMapRefresh) return;
        nextMapRefresh = Time.unscaledTime + 0.05f;
        RefreshMap(center);
    }

    // ---- Map ------------------------------------------------------------------------------------

    private void RefreshMap(Vector3 center)
    {
        Quaternion upright = Quaternion.Inverse(compass.localRotation);
        for (int i = 0; i < places.Length; i++)
        {
            Landmark place = ForestPlan.Landmarks[i];
            places[i].anchoredPosition = ToMap(place.Spot.X, place.Spot.Z, center);
            places[i].localRotation = upright;
            if (!world.Places.IsFound(place) || placeIcons[i].sprite != BerneoxUi.Circle) continue;
            placeIcons[i].SetIcon("place");
            placeIcons[i].color = BerneoxPalette.Mist;
            places[i].sizeDelta = new Vector2(20f, 20f);
        }

        // The camp waits at the edge of the map when it is far, so the way back is always known.
        Vector2 home = ToMap(ForestPlan.FireX, ForestPlan.FireZ, center);
        float edge = MapSize * 0.5f - 13f;
        camp.anchoredPosition = home.magnitude > edge ? home.normalized * edge : home;
        camp.localRotation = upright;

        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        int shown = 0;
        for (int i = 0; i < zombies.Count && shown < dots.Length; i++)
        {
            // Whoever plays dead would not fool anybody with a red dot on top.
            if (zombies[i].IsLying) continue;
            Vector3 at = zombies[i].transform.position;
            if ((at - center).sqrMagnitude < MeetingDistance * MeetingDistance) Meet(zombies[i].Kind);
            RectTransform dot = dots[shown++];
            if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
            Vector2 point = ToMap(at.x, at.z, center);
            dot.anchoredPosition = point.magnitude > edge + 6f ? point.normalized * (edge + 6f) : point;
            float size = zombies[i].Kind == ZombieKind.Colossus ? 20f : zombies[i].Kind == ZombieKind.Brute ? 13f : 9f;
            dot.sizeDelta = new Vector2(size, size);
        }
        for (int i = shown; i < dots.Length; i++)
            if (dots[i].gameObject.activeSelf) dots[i].gameObject.SetActive(false);
    }

    private static Vector2 ToMap(float x, float z, Vector3 center) => new Vector2(x - center.x, z - center.z) * PixelsPerMetre;

    /// <summary>Turns what covers the ground into a small drawing with the colours of the interface.</summary>
    private static Texture2D DrawMap(Texture2D cover)
    {
        Color forest = BerneoxPalette.Hex(0x33503A), thicket = BerneoxPalette.Hex(0x25402F), trail = BerneoxPalette.Hex(0xC8AC78), shade = BerneoxPalette.Hex(0x1C3026);
        Color water = BerneoxPalette.Hex(0x4C94B4), outside = BerneoxPalette.Hex(0x16241F);
        var pixels = new Color[MapPixels * MapPixels];
        for (int row = 0, i = 0; row < MapPixels; row++)
            for (int column = 0; column < MapPixels; column++, i++)
            {
                float u = (column + 0.5f) / MapPixels, v = (row + 0.5f) / MapPixels, x = (u - 0.5f) * 160f, z = (v - 0.5f) * 160f;
                Color data = cover.GetPixelBilinear(u, v);
                Color color = Color.Lerp(forest, thicket, data.g);
                color = Color.Lerp(color, shade, data.b * 0.85f);
                color = Color.Lerp(color, trail, data.r * (1f - data.b * 0.6f));
                if (ForestPlan.IsWater(x, z)) color = water;
                pixels[i] = ForestPlan.IsInside(x, z) ? color : outside;
            }
        Texture2D drawing = new Texture2D(MapPixels, MapPixels, TextureFormat.RGB24, false) { name = "Small map", wrapMode = TextureWrapMode.Clamp };
        drawing.SetPixels(pixels);
        drawing.Apply(false, true);
        return drawing;
    }

    // ---- Announcements --------------------------------------------------------------------------

    private void Announce(string title, string detail, Color color)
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
        bool close = cycle.Phase == HordePhase.Preparation && cycle.TimeToNextHorde <= WarningSeconds;
        if (close && !warned)
            Announce(HordePlan.HasBoss(cycle.Round + 1) ? "El guardián despierta" : "Cae la noche", "La horda llega en " + Mathf.CeilToInt(cycle.TimeToNextHorde) + " segundos", BerneoxPalette.Lantern);
        warned = close;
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

    private void OnHordeCleared(int round) => Announce("Amanece", "Superaste la horda " + round, BerneoxPalette.Moss);
    private void OnBossArrived(PrototypeZombieEnemy boss) => Announce("El Coloso del bosque", "Sal del círculo rojo antes de que golpee", BerneoxPalette.Ember);

    private void OnPlaceFound(Landmark place)
    {
        if (session.Horde.HordeActive) return;
        Announce(place.Name, "Lugar " + world.Places.FoundCount + " de " + ForestPlan.Landmarks.Length, BerneoxPalette.Mist);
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
