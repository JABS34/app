using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What is won by fighting: the experience, the adrenaline and the streak.</summary>
public sealed class HudBoons : IDisposable
{
    private const float ShoutSeconds = 1.05f;
    // Under the banner that tells the hordes and who has arrived, while there is one.
    private const float ShoutTop = -236f, ShoutUnderBanner = -306f;
    private static readonly Color FuryTone = BerneoxPalette.Hex(0x9E3A22), Plain = BerneoxPalette.Lantern.WithAlpha(0.75f);

    private readonly SurvivalSession session;
    private readonly HudWorld world;
    private readonly RectTransform words;
    private readonly RectTransform learned;
    private readonly Image learnedLight;
    private readonly GameObject streak;
    private readonly Text streakCount;
    private readonly RectTransform streakLeft;
    private readonly Text shout;
    private readonly CanvasGroup shoutGroup;
    private readonly RectTransform furyRect;
    private readonly Image furyPicture;
    private readonly Image furyGauge;
    private readonly Image furyGlow;
    private float shownShare, flash;
    private float shoutAt = -10f;
    private int shownCount;
    private bool wasFull;

    public HudBoons(RectTransform parent, RectTransform actions, SurvivalSession session, HudWorld world)
    {
        this.session = session;
        this.world = world;
        // Along the top edge, where it is seen without looking at it.
        RectTransform line = BerneoxUi.CreateRect(parent, "Experience").Row(3f, 6f, 24f, 24f).Apart();
        Image track = BerneoxUi.CreatePanel(line, "Track", BerneoxPalette.Night.WithAlpha(0.6f), 3f);
        track.rectTransform.Fill();
        track.raycastTarget = false;
        learnedLight = BerneoxUi.CreatePanel(line, "Filled", Plain, 3f);
        learnedLight.raycastTarget = false;
        learned = learnedLight.rectTransform.Fill();

        RectTransform counter = BerneoxUi.CreateRect(parent, "Streak").Place(1f, 1f, -260f, -206f, 190f, 84f).Apart();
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
        TickExperience(delta, still);
        TickStreak();
        TickFury(still);
        float passed = Time.unscaledTime - shoutAt;
        float alpha = passed >= ShoutSeconds ? 0f : Mathf.Clamp01((ShoutSeconds - passed) * 4f);
        if (shoutGroup.alpha != alpha) shoutGroup.alpha = alpha;
        float top = world.IsAnnouncing ? ShoutUnderBanner : ShoutTop;
        if (alpha > 0f && words.anchoredPosition.y != top) words.anchoredPosition = new Vector2(0f, top);
    }

    private void TickExperience(float delta, bool still)
    {
        BoonSet boons = session.Boons;
        // A full line stays full until the choice is made.
        float share = boons.Owed > 0 ? 1f : boons.Experience / (float)boons.Needed;
        if (share < shownShare && boons.Owed == 0) shownShare = 0f;
        shownShare = still ? share : Mathf.MoveTowards(shownShare, share, delta * Mathf.Max(0.5f, (share - shownShare) * 8f));
        if (learned.anchorMax.x != shownShare) learned.anchorMax = new Vector2(shownShare, 1f);
        if (flash <= 0f) return;
        flash = Mathf.Max(0f, flash - delta * 3f);
        learnedLight.color = Color.Lerp(Plain, BerneoxPalette.Mist, flash);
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
    private void OnFury() => Shout("¡Adrenalina!", BerneoxPalette.Flame);
    private void Shout(string word) => Shout(word, session.Skills.Streak.Count >= 12 ? BerneoxPalette.Ember : BerneoxPalette.Lantern);

    private void Shout(string word, Color tone)
    {
        shout.text = word;
        shout.color = tone;
        shoutAt = Time.unscaledTime;
        UiMotion.Pop(shout.rectTransform, 0f, 0.3f);
    }

    private void OnBoonsChanged() => flash = 1f;

    private static Text Shadowed(Transform parent, string name, int size, Color color, TextAnchor anchor)
    {
        Text text = BerneoxUi.CreateText(parent, name, string.Empty, size, color, anchor, UiWeight.Display);
        Shadow shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = BerneoxPalette.Night.WithAlpha(0.85f);
        shadow.effectDistance = new Vector2(2.5f, -2.5f);
        return text;
    }
}
