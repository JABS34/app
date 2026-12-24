using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What is won by fighting: the embers of the lantern, the boons, the fury and the streak.</summary>
public sealed class HudBoons : IDisposable
{
    private const float IconSize = 38f, IconStep = 42f;
    private const int MostIcons = 10, IconsInRow = 5;
    private const float ShoutSeconds = 1.05f;
    // Under the banner that tells the hordes and who has arrived, while there is one.
    private const float ShoutTop = -236f, ShoutUnderBanner = -306f;
    private static readonly Color FuryTone = BerneoxPalette.Hex(0x9E3A22);

    private readonly SurvivalSession session;
    private readonly HudWorld world;
    private readonly RectTransform words;
    private readonly RectTransform embers;
    private readonly Image emberLight;
    private readonly RectTransform emberTip;
    private readonly Image[] icons = new Image[MostIcons];
    private readonly Text[] levels = new Text[MostIcons];
    private readonly GameObject streak;
    private readonly Text streakCount;
    private readonly RectTransform streakLeft;
    private readonly Text shout;
    private readonly CanvasGroup shoutGroup;
    private readonly RectTransform furyRect;
    private readonly Image furyPicture;
    private readonly Image furyGauge;
    private readonly Image furyGlow;
    private float shownEmbers, emberFlash;
    private float shoutAt = -10f;
    private int shownCount;
    private bool wasFull;

    /// <summary>Where the boons are kept.</summary>
    public RectTransform Row { get; }

    public HudBoons(RectTransform parent, RectTransform actions, SurvivalSession session, HudWorld world)
    {
        this.session = session;
        this.world = world;
        // Along the top edge, where it is seen without looking at it.
        RectTransform lantern = BerneoxUi.CreateRect(parent, "Embers").Row(4f, 9f, 24f, 24f).Apart();
        Image track = BerneoxUi.CreatePanel(lantern, "Track", BerneoxPalette.Night.WithAlpha(0.72f), 4f);
        track.rectTransform.Fill();
        track.raycastTarget = false;
        Image filled = BerneoxUi.CreatePanel(lantern, "Filled", BerneoxPalette.Flame, 4f);
        filled.raycastTarget = false;
        embers = filled.rectTransform.Fill();
        emberLight = filled;
        emberTip = BerneoxUi.CreatePicture(lantern, "ember").rectTransform.Place(0f, 0.5f, 0f, 0f, 25f, 25f);
        emberTip.pivot = new Vector2(0.5f, 0.5f);

        Row = BerneoxUi.CreateRect(parent, "Learned Boons").Place(0f, 1f, 24f, -324f, IconStep * IconsInRow, IconStep * 2f).Apart();
        for (int i = 0; i < MostIcons; i++)
        {
            Image icon = BerneoxUi.CreateImage(Row, "Boon", null, Color.white);
            icon.rectTransform.Place(0f, 1f, i % IconsInRow * IconStep, -(i / IconsInRow) * (IconStep + 4f), IconSize, IconSize);
            levels[i] = BerneoxUi.CreateText(icon.transform, "Level", string.Empty, 18, BerneoxPalette.Mist, TextAnchor.LowerRight, UiWeight.SemiBold);
            levels[i].rectTransform.Fill(0f, 0f, -3f, -4f);
            levels[i].gameObject.AddComponent<Outline>().effectColor = BerneoxPalette.Night;
            icon.gameObject.SetActive(false);
            icons[i] = icon;
        }

        RectTransform counter = BerneoxUi.CreateRect(parent, "Streak").Place(1f, 1f, -26f, -112f, 190f, 84f).Apart();
        streak = counter.gameObject;
        streakCount = Shadowed(counter, "Count", 58, BerneoxPalette.Lantern, TextAnchor.MiddleRight);
        streakCount.rectTransform.Row(0f, 62f);
        Image back = BerneoxUi.CreateImage(counter, "Left", null, BerneoxPalette.Night.WithAlpha(0.6f));
        back.rectTransform.Place(1f, 1f, 0f, -66f, 92f, 7f);
        streakLeft = BerneoxUi.CreateImage(back.transform, "Bar", null, BerneoxPalette.Lantern).rectTransform.Fill();
        streak.SetActive(false);

        words = BerneoxUi.CreateRect(parent, "Shout").Place(0.5f, 1f, 0f, ShoutTop, 700f, 74f).Apart();
        shout = Shadowed(words, "Word", 54, BerneoxPalette.Lantern, TextAnchor.MiddleCenter);
        shout.rectTransform.Fill();
        shoutGroup = words.gameObject.AddComponent<CanvasGroup>();
        shoutGroup.alpha = 0f;
        shoutGroup.blocksRaycasts = false;

        const float size = 108f, x = -104f, y = 236f;
        Image fury = BerneoxUi.CreateDisc(actions, "Fury", "pic_fury", FuryTone, Color.white, 0.62f);
        furyRect = fury.rectTransform.Place(1f, 0f, x, y, size, size);
        furyRect.pivot = new Vector2(0.5f, 0.5f);
        furyRect.anchoredPosition = new Vector2(x - size * 0.5f, y + size * 0.5f);
        // Its light and its gauge change in every frame while it is ready.
        furyRect.Apart(true);
        HudArt.Dress(fury);
        furyPicture = fury.transform.GetChild(1).GetComponent<Image>();
        furyGauge = HudArt.CreateGauge(fury.transform, "Charge", BerneoxPalette.Lantern);
        furyGlow = BerneoxUi.CreateImage(fury.transform, "Glow", BerneoxUi.Soft, BerneoxPalette.Lantern.WithAlpha(0f));
        furyGlow.rectTransform.Fill(-34f, -34f, -34f, -34f);
        furyGlow.transform.SetAsFirstSibling();
        fury.gameObject.AddComponent<HoldButton>().Changed += pressed => { if (pressed) session.Skills.TryFury(); };
        fury.gameObject.AddComponent<HudRipple>().Configure(BerneoxPalette.Lantern);
        furyRect.gameObject.SetActive(false);

        session.Boons.Changed += OnBoonsChanged;
        session.Skills.StreakGrew += Shout;
        session.Skills.PerfectlyDodged += OnPerfect;
        session.Skills.FuryStarted += OnFury;
        OnBoonsChanged();
    }

    public void Dispose()
    {
        session.Boons.Changed -= OnBoonsChanged;
        if (session.Skills == null) return;
        session.Skills.StreakGrew -= Shout;
        session.Skills.PerfectlyDodged -= OnPerfect;
        session.Skills.FuryStarted -= OnFury;
    }

    public void Tick()
    {
        float delta = Time.unscaledDeltaTime;
        bool still = BerneoxPreferences.ReducedMotion;
        TickEmbers(delta, still);
        TickStreak();
        TickFury(still);
        float passed = Time.unscaledTime - shoutAt;
        float alpha = passed >= ShoutSeconds ? 0f : Mathf.Clamp01((ShoutSeconds - passed) * 4f);
        if (shoutGroup.alpha != alpha) shoutGroup.alpha = alpha;
        float top = world.IsAnnouncing ? ShoutUnderBanner : ShoutTop;
        if (alpha > 0f && words.anchoredPosition.y != top) words.anchoredPosition = new Vector2(0f, top);
    }

    private void TickEmbers(float delta, bool still)
    {
        BoonSet boons = session.Boons;
        // A full lantern stays full until the choice is made.
        float share = boons.Owed > 0 ? 1f : boons.Embers / (float)boons.Needed;
        if (share < shownEmbers && boons.Owed == 0) shownEmbers = 0f;
        shownEmbers = still ? share : Mathf.MoveTowards(shownEmbers, share, delta * Mathf.Max(0.5f, (share - shownEmbers) * 8f));
        if (embers.anchorMax.x != shownEmbers)
        {
            embers.anchorMax = new Vector2(shownEmbers, 1f);
            emberTip.anchorMin = emberTip.anchorMax = new Vector2(shownEmbers, 0.5f);
        }
        if (emberFlash <= 0f) return;
        emberFlash = Mathf.Max(0f, emberFlash - delta * 3f);
        emberLight.color = Color.Lerp(BerneoxPalette.Flame, BerneoxPalette.Lantern, emberFlash);
        emberTip.localScale = Vector3.one * (1f + (still ? 0f : 0.45f * emberFlash));
    }

    private void TickStreak()
    {
        KillStreak run = session.Skills.Streak;
        bool shown = run.IsShown;
        if (streak.activeSelf != shown) streak.SetActive(shown);
        if (!shown)
        {
            shownCount = 0;
            return;
        }
        streakLeft.anchorMax = new Vector2(run.Remaining, 1f);
        if (shownCount == run.Count) return;
        shownCount = run.Count;
        streakCount.text = "x" + shownCount;
        streakCount.color = shownCount >= 12 ? BerneoxPalette.Ember : shownCount >= 8 ? BerneoxPalette.Flame : BerneoxPalette.Lantern;
        UiMotion.Beat(streakCount.rectTransform, 0.3f, 0.2f);
    }

    private void TickFury(bool still)
    {
        FuryMeter fury = session.Skills.Fury;
        float share = fury.IsActive ? fury.Remaining : fury.Charge / FuryMeter.Full;
        bool shown = share > 0f;
        if (furyRect.gameObject.activeSelf != shown) furyRect.gameObject.SetActive(shown);
        if (!shown) return;
        if (furyGauge.fillAmount != share) furyGauge.fillAmount = share;
        bool ready = fury.IsFull || fury.IsActive;
        if (ready && !wasFull && fury.IsFull)
        {
            UiMotion.Beat(furyRect, 0.3f, 0.36f);
            BerneoxSound.Play(Sfx.Boon, 0.35f, 0f);
        }
        if (ready != wasFull) furyPicture.color = Color.white.WithAlpha(ready ? 1f : 0.45f);
        wasFull = ready;
        float light = !fury.IsFull ? 0f : still ? 0.6f : 0.5f + 0.3f * Mathf.Sin(Time.unscaledTime * 6f);
        if (furyGlow.enabled != light > 0f) furyGlow.enabled = light > 0f;
        if (light > 0f) furyGlow.color = BerneoxPalette.Lantern.WithAlpha(light);
    }

    private void OnPerfect() => Shout("¡Esquiva perfecta!", BerneoxPalette.Breath);
    private void OnFury() => Shout("¡Furia!", BerneoxPalette.Flame);
    private void Shout(string word) => Shout(word, session.Skills.Streak.Count >= 12 ? BerneoxPalette.Ember : BerneoxPalette.Lantern);

    private void Shout(string word, Color tone)
    {
        shout.text = word;
        shout.color = tone;
        shoutAt = Time.unscaledTime;
        UiMotion.Pop(shout.rectTransform, 0f, 0.3f);
    }

    private void OnBoonsChanged()
    {
        emberFlash = 1f;
        IReadOnlyList<BoonId> carried = session.Boons.Carried;
        for (int i = 0; i < MostIcons; i++)
        {
            bool used = i < carried.Count;
            if (!used)
            {
                if (icons[i].gameObject.activeSelf) icons[i].gameObject.SetActive(false);
                continue;
            }
            int level = session.Boons.LevelOf(carried[i]);
            string text = level > 1 ? level.ToString() : string.Empty;
            bool changed = !icons[i].gameObject.activeSelf || levels[i].text != text;
            if (!changed) continue;
            icons[i].gameObject.SetActive(true);
            icons[i].SetIcon("pic_" + BoonPanel.PictureOf(carried[i]));
            levels[i].text = text;
            UiMotion.Beat(icons[i].rectTransform, 0.4f, 0.4f);
        }
    }

    private static Text Shadowed(Transform parent, string name, int size, Color color, TextAnchor anchor)
    {
        Text text = BerneoxUi.CreateText(parent, name, string.Empty, size, color, anchor, UiWeight.Display);
        Shadow shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = BerneoxPalette.Night.WithAlpha(0.85f);
        shadow.effectDistance = new Vector2(2.5f, -2.5f);
        return text;
    }
}
