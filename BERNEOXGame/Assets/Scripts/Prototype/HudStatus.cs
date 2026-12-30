using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What the player reads during a run: health, materials, breath, the clock of the sky, the next goal and messages.</summary>
public sealed class HudStatus : IDisposable
{
    private const int MarkerCount = 4;
    private const float MessageSeconds = 2.4f;
    /// <summary>It stays a moment once full, and then there is nothing to say.</summary>
    private const float BreathSeconds = 0.5f, BreathSize = 38f;

    private readonly SurvivalSession session;
    private readonly Image vignette;
    private readonly RectTransform healthFill;
    private readonly Image healthColor;
    private readonly Text healthText;
    private readonly RectTransform breath;
    private readonly CanvasGroup breathGroup;
    private readonly Image breathLeft;
    private float breathUntil;
    private readonly Text[] resourceTexts = new Text[ItemCatalog.Resources.Length];
    private readonly SkyDial dial;
    private int shownDay;
    private readonly Text dayText, partText;
    private readonly Text clockText;
    private readonly Text phaseText;
    private readonly Text goalTitle;
    private readonly Text goalDetail;
    // Under the feet of the survivor, who stands in the middle of the screen.
    private const float MessageHeight = 110f;
    private const float MessageHeightWhileBuilding = 236f;
    // On each side of it, for the thumbs.
    private const float MessageLeft = 52f, MessageRight = 20f, MessageAside = 390f;

    private readonly RectTransform bubbleRect;
    private readonly CanvasGroup message;
    private readonly Text messageText;
    private readonly Image messageIcon;
    private readonly RectTransform[] markers = new RectTransform[MarkerCount];
    private readonly RectTransform markerArea;
    private readonly PrototypeZombieEnemy[] unseen = new PrototypeZombieEnemy[MarkerCount];
    private readonly float[] unseenAt = new float[MarkerCount];
    private Camera view;

    private float shownHealth = 1f;
    private float damageFlash;
    private float messageUntil;
    private float nextTextRefresh;
    private bool resting;
    private bool hordeShown;
    private readonly Image heart;
    private readonly RectTransform[] resourceIcons = new RectTransform[ItemCatalog.Resources.Length];
    private readonly int[] shownAmounts = new int[ItemCatalog.Resources.Length];

    public HudStatus(RectTransform parent, SurvivalSession session, Image vignette)
    {
        this.session = session;
        this.vignette = vignette;

        markerArea = BerneoxUi.CreateRect(parent, "Danger Markers").Fill().Apart();
        for (int i = 0; i < MarkerCount; i++)
        {
            markers[i] = BerneoxUi.CreateIcon(markerArea, "marker", BerneoxPalette.Ember).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 44f, 44f);
            markers[i].gameObject.SetActive(false);
        }

        RectTransform vitals = BerneoxUi.CreateRect(parent, "Vitals").Place(0f, 1f, 24f, -20f, 366f, 88f).Apart();
        heart = BerneoxUi.CreateIcon(vitals, "heart", BerneoxPalette.Moss);
        heart.rectTransform.Place(0f, 1f, 0f, 0f, 32f, 32f);
        healthFill = CreateBar(vitals, 40f, -4f, 250f, 24f, BerneoxPalette.Moss, out healthColor);
        healthText = BerneoxUi.CreateText(vitals, "Health", "100", 24, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        healthText.rectTransform.Place(0f, 1f, 300f, 0f, 70f, 32f);

        Image counts = BerneoxUi.CreatePanel(vitals, "Materials", BerneoxPalette.Night.WithAlpha(0.62f), 14f);
        counts.raycastTarget = false;
        counts.rectTransform.Place(0f, 1f, 0f, -42f, 366f, 46f);
        for (int i = 0; i < ItemCatalog.Resources.Length; i++)
        {
            float x = 8f + i * 71f;
            resourceIcons[i] = BerneoxUi.CreateIcon(counts.transform, HudFormat.Icon(ItemCatalog.Resources[i]), Color.white).rectTransform.Place(0f, 0.5f, x, 0f, 36f, 36f);
            resourceTexts[i] = BerneoxUi.CreateText(counts.transform, "Amount", "0", 22, BerneoxPalette.Mist, TextAnchor.MiddleLeft, UiWeight.SemiBold);
            resourceTexts[i].rectTransform.Place(0f, 0.5f, x + 39f, 0f, 34f, 30f);
        }

        // Beside the head of the survivor, where the eyes already are.
        breath = BerneoxUi.CreateRect(parent, "Breath").Place(0.5f, 0.5f, 0f, 0f, BreathSize, BreathSize).Apart();
        breath.SetSiblingIndex(0);
        breathGroup = breath.gameObject.AddComponent<CanvasGroup>();
        breathGroup.blocksRaycasts = false;
        BerneoxUi.CreateImage(breath, "Shade", BerneoxUi.Circle, BerneoxPalette.Night.WithAlpha(0.62f)).rectTransform.Fill(-3f, -3f, -3f, -3f);
        breathLeft = BerneoxUi.CreateImage(breath, "Left", BerneoxUi.Band, BerneoxPalette.Breath);
        breathLeft.type = Image.Type.Filled;
        breathLeft.fillMethod = Image.FillMethod.Radial360;
        breathLeft.fillOrigin = (int)Image.Origin360.Top;
        breathLeft.rectTransform.Fill();
        breath.gameObject.SetActive(false);

        RectTransform clock = BerneoxUi.CreateRect(parent, "Moon Clock").Place(0.5f, 1f, 0f, -14f, 420f, 170f).Apart();
        BerneoxUi.CreateImage(clock, "Moon Shadow", BerneoxUi.Circle, BerneoxPalette.Night.WithAlpha(0.88f)).rectTransform.Place(0.5f, 1f, -66f, 0f, 84f, 84f);
        dial = BerneoxUi.CreateRect(clock, "Sky").Place(0.5f, 1f, -66f, -5f, 74f, 74f).gameObject.AddComponent<SkyDial>();
        dial.raycastTarget = false;
        BerneoxUi.CreateImage(clock, "Moon Rim", BerneoxUi.Ring, BerneoxPalette.Outline).rectTransform.Place(0.5f, 1f, -66f, 0f, 84f, 84f);
        clockText = CreateShadowed(clock, "Clock", 40, BerneoxPalette.Mist, UiWeight.SemiBold);
        clockText.alignment = TextAnchor.MiddleLeft;
        clockText.rectTransform.Place(0.5f, 1f, 86f, -4f, 200f, 44f);
        phaseText = CreateShadowed(clock, "Phase", 22, BerneoxPalette.Dim, UiWeight.Regular);
        phaseText.alignment = TextAnchor.MiddleLeft;
        phaseText.rectTransform.Place(0.5f, 1f, 86f, -46f, 200f, 30f);
        dayText = CreateShadowed(clock, "Day", 30, BerneoxPalette.Mist, UiWeight.SemiBold);
        dayText.alignment = TextAnchor.MiddleRight;
        dayText.rectTransform.Place(0.5f, 1f, -186f, -8f, 140f, 38f);
        partText = CreateShadowed(clock, "Part", 22, BerneoxPalette.Dim, UiWeight.Regular);
        partText.alignment = TextAnchor.MiddleRight;
        partText.rectTransform.Place(0.5f, 1f, -186f, -46f, 140f, 30f);
        goalTitle = CreateShadowed(clock, "Goal", 25, BerneoxPalette.Lantern, UiWeight.SemiBold);
        goalTitle.rectTransform.Row(92f, 32f);
        goalDetail = CreateShadowed(clock, "Goal Detail", 21, BerneoxPalette.Mist, UiWeight.Regular);
        goalDetail.rectTransform.Row(122f, 28f);

        Image bubble = BerneoxUi.CreatePanel(parent, "Message", BerneoxPalette.Night.WithAlpha(0.86f), 20f);
        bubble.raycastTarget = false;
        bubble.rectTransform.Place(0.5f, 0f, 0f, MessageHeight, 470f, 48f);
        bubbleRect = bubble.rectTransform;
        message = bubble.gameObject.AddComponent<CanvasGroup>();
        message.alpha = 0f;
        message.blocksRaycasts = false;
        messageIcon = BerneoxUi.CreateIcon(bubble.transform, "check", Color.white);
        messageIcon.rectTransform.Place(0f, 0.5f, 12f, 0f, 36f, 36f);
        messageText = BerneoxUi.CreateText(bubble.transform, "Text", string.Empty, 23, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        messageText.rectTransform.Fill(MessageLeft, 0f, MessageRight, 0f);

        session.Player.HealthChanged += OnHealthChanged;
        session.Player.Damaged += OnDamaged;
        session.Backpack.Changed += RefreshResources;
        session.MessageShown += ShowMessage;
        RefreshResources();
        OnHealthChanged(session.Player.CurrentHealth, session.Player.MaximumHealth);
    }

    public void Dispose()
    {
        if (session.Player != null)
        {
            session.Player.HealthChanged -= OnHealthChanged;
            session.Player.Damaged -= OnDamaged;
        }
        if (session.Inventory != null) session.Backpack.Changed -= RefreshResources;
        session.MessageShown -= ShowMessage;
    }

    public void Tick()
    {
        float target = session.Player.CurrentHealth / session.Player.MaximumHealth;
        shownHealth = Mathf.MoveTowards(shownHealth, target, Time.unscaledDeltaTime * 1.6f);
        SetFill(healthFill, shownHealth);
        TickBreath();

        damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.unscaledDeltaTime * 1.8f);
        // Low health stays visible and only breathes with the heart, softly: blinking would be uncomfortable for some players.
        float steady = target < 0.3f && session.Player.IsAlive ? 0.32f + (BerneoxPreferences.ReducedMotion ? 0f : 0.16f * ForestDread.Pulse) : 0f;
        float hurt = Mathf.Max(steady, damageFlash * 0.62f);
        vignette.color = BerneoxPalette.Ember.WithAlpha(hurt);
        // It covers the whole screen: when it shows nothing, it is not painted either.
        if (vignette.enabled != hurt > 0f) vignette.enabled = hurt > 0f;

        message.alpha = Mathf.MoveTowards(message.alpha, Time.unscaledTime < messageUntil ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        RefreshMarkers();

        if (Time.unscaledTime < nextTextRefresh) return;
        nextTextRefresh = Time.unscaledTime + 0.2f;
        RefreshClock();
        bool rests = session.Player.IsByTheFire && session.Player.IsHurt;
        if (rests && !resting) ShowMessage("Descansas junto a la hoguera", null);
        resting = rests;
    }

    /// <summary>What is left to run, jump and dodge with. Only while some of it is missing.</summary>
    private void TickBreath()
    {
        if (view == null) view = Camera.main;
        PrototypePlayerController legs = session.Movement;
        float share = legs.CurrentStamina / legs.MaximumStamina;
        if (share < 0.995f) breathUntil = Time.unscaledTime + BreathSeconds;
        bool wanted = view != null && session.Player.IsAlive && Time.unscaledTime < breathUntil, was = breath.gameObject.activeSelf;
        if (!wanted && breathGroup.alpha <= 0f && !was) return;
        breathGroup.alpha = Mathf.MoveTowards(was ? breathGroup.alpha : 0f, wanted ? 1f : 0f, Time.unscaledDeltaTime * 7f);
        if (was != breathGroup.alpha > 0f) breath.gameObject.SetActive(!was);
        if (view == null) return;
        Vector2 at = new Vector2(62f, 40f);
        if (!PrototypeFollowCamera.IsFirstPerson)
        {
            Transform eye = view.transform;
            Vector3 seen = view.WorldToViewportPoint(session.Player.transform.position + eye.right * 0.52f + Vector3.up * 0.98f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(markerArea, new Vector2(seen.x * Screen.width, seen.y * Screen.height), null, out at);
        }
        // The camera moves after this is placed, so it follows softly instead of trembling.
        breath.anchoredPosition = was ? Vector2.Lerp(breath.anchoredPosition, at, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime)) : at;
        breathLeft.fillAmount = share;
        breathLeft.color = legs.CurrentStamina < legs.DodgeStamina ? BerneoxPalette.Ember : BerneoxPalette.Breath;
    }

    private void RefreshClock()
    {
        HordeCycle cycle = session.Horde.Cycle;
        bool horde = cycle.Phase == HordePhase.Horde;
        if (horde != hordeShown) UiMotion.Beat(dial.rectTransform, 0.5f, 0.5f);
        hordeShown = horde;
        float hours = ForestSky.Clock;
        bool sun = ForestDay.IsSun(hours);
        dial.Show(sun, ForestDay.WayOf(hours), Color.Lerp(ForestSky.High, Color.white, 0.08f), Color.Lerp(ForestSky.Low, Color.white, 0.12f), sun ? BerneoxPalette.Lantern : BerneoxPalette.Mist);
        int day = ForestDay.NumberOf(hours);
        if (day != shownDay) dayText.text = "Día " + (shownDay = day);
        SetText(partText, ForestDay.NameOf(ForestDay.PartOf(hours)));
        StoryDirector story = session.Story;
        bool waits = cycle.IsHeld && !horde;
        SetText(clockText, horde ? cycle.Remaining.ToString() : waits ? "Capítulo " + story.Chapter.Number : HudFormat.Clock(cycle.TimeToNextHorde));
        clockText.color = horde ? BerneoxPalette.Ember : BerneoxPalette.Mist;
        SetText(phaseText, horde ? (cycle.Remaining == 1 ? "zombi, horda " : "zombis, horda ") + cycle.Round : waits ? story.Chapter.Title : "para la horda " + (cycle.Round + 1));

        if (story != null)
        {
            ShowGoal(story.Run, session.Shelter.IsBuilding);
            return;
        }
        GuideStep step = SurvivalGuide.Next(session.Backpack, cycle, session.Shelter.PieceCount, session.Player.IsHurt);
        bool building = session.Shelter.IsBuilding;
        // During a horde the clock already says how many are left.
        SetText(goalTitle, building ? "Modo construcción" : horde ? string.Empty : step.Title);
        SetText(goalDetail, building ? PrototypeFollowCamera.IsFirstPerson ? "Mira al suelo donde la quieres" : "Camina o toca el suelo para elegir el lugar" : horde ? string.Empty : step.Detail);
    }

    /// <summary>In the story what there is to do is always there, also during a horde.</summary>
    private void ShowGoal(StoryRun run, bool building)
    {
        string title = building ? "Modo construcción" : run.Title;
        if (goalTitle.text != title && title.Length > 0) UiMotion.Beat(goalTitle.rectTransform, 0.14f, 0.4f);
        SetText(goalTitle, title);
        SetText(goalDetail, building ? PrototypeFollowCamera.IsFirstPerson ? "Mira al suelo donde la quieres" : "Camina o toca el suelo para elegir el lugar" : run.IsFinished ? string.Empty : run.Goal.Detail);
    }

    private void RefreshResources()
    {
        for (int i = 0; i < resourceTexts.Length; i++)
        {
            int amount = session.Backpack.GetAmount(ItemCatalog.Resources[i]);
            if (amount == shownAmounts[i]) continue;
            // What has just been gathered jumps, and what is spent only changes.
            if (amount > shownAmounts[i]) UiMotion.Beat(resourceIcons[i], 0.45f, 0.32f);
            shownAmounts[i] = amount;
            resourceTexts[i].text = amount.ToString();
        }
    }

    private void OnHealthChanged(float current, float maximum)
    {
        SetText(healthText, Mathf.CeilToInt(current).ToString());
        bool low = current / maximum < 0.3f;
        healthColor.color = heart.color = low ? BerneoxPalette.Ember : BerneoxPalette.Moss;
        heart.GetComponent<LiveIcon>().IsAlive = low;
    }

    /// <summary>The build bar takes the usual place of the messages.</summary>
    public void SetBuilding(bool building) =>
        bubbleRect.anchoredPosition = new Vector2(0f, building ? MessageHeightWhileBuilding : MessageHeight);

    private void OnDamaged()
    {
        damageFlash = 1f;
        UiMotion.Beat(heart.rectTransform, 0.5f, 0.3f);
    }

    private void ShowMessage(string text, ItemId? item)
    {
        SetText(messageText, text);
        // In one line when there is room for it, and in two when there is not.
        float wanted = messageText.preferredWidth + MessageLeft + MessageRight + 8f, room = markerArea.rect.width - MessageAside * 2f;
        bubbleRect.sizeDelta = new Vector2(Mathf.Clamp(wanted, 260f, Mathf.Max(420f, room)), wanted > room ? 72f : 48f);
        messageIcon.enabled = false;
        if (item.HasValue) messageIcon.SetIcon(HudFormat.Icon(item.Value));
        messageUntil = Time.unscaledTime + MessageSeconds;
        UiMotion.Beat(messageIcon.rectTransform, 0.4f, 0.3f);
        message.alpha = 1f;
    }

    /// <summary>Arrows at the edge of the screen for the nearest zombies that cannot be seen.</summary>
    private void RefreshMarkers()
    {
        if (view == null) view = Camera.main;
        int found = 0;
        Vector3 origin = session.Player.transform.position;
        IReadOnlyList<PrototypeZombieEnemy> zombies = session.Horde.ActiveZombies;
        for (int i = 0; i < zombies.Count && view != null; i++)
        {
            PrototypeZombieEnemy zombie = zombies[i];
            Vector3 place = zombie.transform.position;
            if (zombie.IsHidden || zombie.IsCalm || zombie.Darkness > 0.5f || IsVisible(view, place)) continue;
            // Only the nearest ones have a place, in order.
            float away = (place - origin).sqrMagnitude;
            int at = found;
            while (at > 0 && unseenAt[at - 1] > away) at--;
            if (at >= MarkerCount) continue;
            if (found < MarkerCount) found++;
            for (int k = found - 1; k > at; k--)
            {
                unseen[k] = unseen[k - 1];
                unseenAt[k] = unseenAt[k - 1];
            }
            unseen[at] = zombie;
            unseenAt[at] = away;
        }

        Vector2 half = markerArea.rect.size * 0.5f - new Vector2(70f, 150f);
        // Looking at the ground or at the sky does not change on which side they are.
        Quaternion ahead = view != null ? Quaternion.Inverse(Quaternion.Euler(0f, view.transform.eulerAngles.y, 0f)) : Quaternion.identity;
        bool inside = PrototypeFollowCamera.IsFirstPerson;
        float beat = BerneoxPreferences.ReducedMotion ? 1f : 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 11f);
        for (int i = 0; i < MarkerCount; i++)
        {
            bool used = i < found;
            if (markers[i].gameObject.activeSelf != used) markers[i].gameObject.SetActive(used);
            if (!used) continue;
            Vector3 local = ahead * (unseen[i].transform.position - origin);
            Vector2 direction = new Vector2(local.x, local.z).normalized;
            markers[i].anchoredPosition = new Vector2(direction.x * half.x, direction.y * half.y);
            markers[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            // From inside nobody sees their own back, so whoever comes near it is shown larger and larger.
            float alarm = inside ? FirstPerson.Alarm(Mathf.Sqrt(unseenAt[i])) : 0f;
            markers[i].localScale = Vector3.one * (1f + alarm * 0.75f * (alarm >= 1f ? beat : 1f));
        }
    }

    private static bool IsVisible(Camera view, Vector3 point)
    {
        Vector3 at = view.WorldToViewportPoint(point);
        return at.z > 0f && at.x > 0.02f && at.x < 0.98f && at.y > 0.02f && at.y < 1f;
    }

    private static RectTransform CreateBar(Transform parent, float x, float y, float width, float height, Color color, out Image fill)
    {
        Image back = BerneoxUi.CreatePanel(parent, "Bar", BerneoxPalette.Night.WithAlpha(0.8f), height * 0.5f);
        back.raycastTarget = false;
        back.rectTransform.Place(0f, 1f, x, y, width, height);
        fill = BerneoxUi.CreatePanel(back.transform, "Fill", color, height * 0.5f - 2f);
        fill.raycastTarget = false;
        return fill.rectTransform.Fill(2f, 2f, 2f, 2f);
    }

    private static void SetFill(RectTransform fill, float ratio)
    {
        // Below this width the rounded ends would overlap and look broken.
        ratio = ratio <= 0.001f ? 0f : Mathf.Lerp(0.06f, 1f, ratio);
        if (Mathf.Approximately(fill.anchorMax.x, ratio)) return;
        fill.anchorMax = new Vector2(ratio, 1f);
        fill.offsetMax = new Vector2(ratio <= 0f ? 0f : -2f, -2f);
    }

    /// <summary>Text drawn straight over the forest, with an outline so it reads on any background.</summary>
    private static Text CreateShadowed(Transform parent, string name, int size, Color color, UiWeight weight)
    {
        Text text = BerneoxUi.CreateText(parent, name, string.Empty, size, color, TextAnchor.MiddleCenter, weight);
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = BerneoxPalette.Night.WithAlpha(0.9f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);
        return text;
    }

    private static void SetText(Text label, string value)
    {
        if (label.text != value) label.text = value;
    }
}
