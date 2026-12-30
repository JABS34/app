using System;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What only the first person needs on the screen: the small mark in the middle, that changes its shape when a blow
/// would land or there is something to take, and the side from which each blow comes. The button that changes
/// the view is also here, and is always on the screen.
/// </summary>
public sealed class HudSight : IDisposable
{
    private const float LookInterval = 0.1f, HurtSeconds = 1.1f;
    // Seconds of calm after the first horde.
    private const float TellAfter = 7f;
    private const float TickNear = 13f, TickFar = 24f, HurtRadius = 168f;

    private readonly SurvivalSession session;
    private readonly PrototypeMeleeAttack combat;
    private readonly PrototypePickupInteractor hands;
    private readonly RectTransform mark, ticks, ring;
    private readonly RectTransform[] tick = new RectTransform[4];
    private readonly Image[] hurts = new Image[3];
    private readonly Vector3[] hurtFrom = new Vector3[3];
    private readonly float[] hurtUntil = new float[3];
    private readonly Image icon;
    private readonly Button button;
    private bool? shownInside;
    private int nextHurt;
    private float calmSince = -1f;
    private float nextLook;

    /// <summary>What the mark says now.</summary>
    public Sight State { get; private set; }
    public bool IsShown => mark.gameObject.activeSelf;

    public HudSight(RectTransform parent, SurvivalSession session)
    {
        this.session = session;
        combat = session.Player.GetComponent<PrototypeMeleeAttack>();
        hands = session.Player.GetComponent<PrototypePickupInteractor>();

        RectTransform hurtArea = BerneoxUi.CreateRect(parent, "Hurt Marks").Place(0.5f, 0.5f, 0f, 0f, 460f, 460f).Apart();
        for (int i = 0; i < hurts.Length; i++)
        {
            hurts[i] = BerneoxUi.CreateIcon(hurtArea, "marker", BerneoxPalette.Ember);
            // Wide and low, so that it is not taken for the marks of who is coming.
            hurts[i].rectTransform.Place(0.5f, 0.5f, 0f, 0f, 118f, 46f);
            hurts[i].gameObject.SetActive(false);
        }

        mark = BerneoxUi.CreateRect(parent, "Sight").Place(0.5f, 0.5f, 0f, 0f, 64f, 64f).Apart();
        // Each piece over a dark one, to be seen the same against the sky and against the ground.
        ring = BerneoxUi.CreateRect(mark, "Take").Place(0.5f, 0.5f, 0f, 0f, 40f, 40f);
        Piece(ring, BerneoxUi.Ring, 0f, 0f, 40f, 40f, 44f, 44f);
        ticks = BerneoxUi.CreateRect(mark, "Strike").Fill();
        for (int i = 0; i < tick.Length; i++)
        {
            tick[i] = BerneoxUi.CreateRect(ticks, "Tick").Place(0.5f, 0.5f, 0f, 0f, 6f, 14f);
            tick[i].localRotation = Quaternion.Euler(0f, 0f, -90f * i);
            Piece(tick[i], BerneoxUi.Circle, 0f, 0f, 4f, 13f, 8f, 17f);
        }
        Piece(mark, BerneoxUi.Circle, 0f, 0f, 6f, 6f, 10f, 10f);
        mark.gameObject.SetActive(false);

        Image disc = BerneoxUi.CreateDisc(parent, "View", "view_eyes", BerneoxPalette.Hex(0x54412F).WithAlpha(0.94f), BerneoxPalette.Mist, 0.5f);
        HudArt.Dress(disc);
        icon = disc.transform.GetChild(disc.transform.childCount - 1).GetComponent<Image>();
        button = BerneoxUi.MakeButton(disc, PrototypeFollowCamera.Swap);
        // Beside the map: far from both thumbs, so nobody changes the view by mistake in the middle of a fight.
        ((RectTransform)button.transform).Place(1f, 1f, -254f, -112f, 84f, 84f);
        button.transform.SetSiblingIndex(0);

        session.Player.Damaged += OnDamaged;
    }

    public void Dispose()
    {
        if (session != null && session.Player != null) session.Player.Damaged -= OnDamaged;
    }

    private static void Piece(RectTransform parent, Sprite shape, float x, float y, float width, float height, float darkWidth, float darkHeight)
    {
        Image dark = BerneoxUi.CreateImage(parent, "Shade", shape, BerneoxPalette.Night.WithAlpha(0.6f)), light = BerneoxUi.CreateImage(parent, "Light", shape, BerneoxPalette.Mist);
        dark.raycastTarget = light.raycastTarget = false;
        dark.rectTransform.Place(0.5f, 0.5f, x, y, darkWidth, darkHeight);
        light.rectTransform.Place(0.5f, 0.5f, x, y, width, height);
    }

    public void Tick()
    {
        bool chosen = BerneoxPreferences.FirstPerson;
        if (shownInside != chosen)
        {
            shownInside = chosen;
            // It shows where it leads, not where one is.
            icon.SetIcon(chosen ? "view_back" : "view_eyes");
        }
        if (!BerneoxPreferences.KnowsViews) Tell();
        bool inside = PrototypeFollowCamera.ShowsHands && PrototypeFollowCamera.IsFirstPerson && session.Player.IsAlive;
        if (mark.gameObject.activeSelf != inside) mark.gameObject.SetActive(inside);
        TickHurts(inside);
        if (!inside) return;
        if (Time.time >= nextLook || Time.time < nextLook - LookInterval)
        {
            nextLook = Time.time + LookInterval;
            Show(combat.WouldLand() ? Sight.Strike : hands.Target != null ? Sight.Take : Sight.Far);
        }
        if (State != Sight.Strike) return;
        // They close as the arm gets ready again.
        float away = Mathf.Lerp(TickFar, TickNear, combat.Readiness);
        for (int i = 0; i < tick.Length; i++) tick[i].anchoredPosition = tick[i].localRotation * Vector3.up * away;
    }

    /// <summary>Only once in a life, and in the calm after the first horde: before it there is already enough to learn.</summary>
    private void Tell()
    {
        HordeCycle cycle = session.Horde.Cycle;
        if (cycle.CompletedRounds < 1 || cycle.Phase == HordePhase.Horde) { calmSince = -1f; return; }
        if (calmSince < 0f) calmSince = Time.time;
        if (Time.time - calmSince < TellAfter || !session.IsQuiet) return;
        BerneoxPreferences.KnowsViews = true;
        session.ShowMessage("Toca el ojo: primera persona");
        UiMotion.Beat((RectTransform)button.transform, 0.5f, 0.5f);
    }

    private void Show(Sight next)
    {
        State = next;
        if (ticks.gameObject.activeSelf != (next == Sight.Strike)) ticks.gameObject.SetActive(next == Sight.Strike);
        if (ring.gameObject.activeSelf != (next == Sight.Take)) ring.gameObject.SetActive(next == Sight.Take);
    }

    private void OnDamaged()
    {
        if (!PrototypeFollowCamera.IsFirstPerson || !session.Player.LastBlowFrom.HasValue) return;
        hurtFrom[nextHurt] = session.Player.LastBlowFrom.Value;
        hurtUntil[nextHurt] = Time.time + HurtSeconds;
        nextHurt = (nextHurt + 1) % hurts.Length;
    }

    /// <summary>They stay where the blow came from while the player turns towards it.</summary>
    private void TickHurts(bool inside)
    {
        for (int i = 0; i < hurts.Length; i++)
        {
            float left = Mathf.Clamp01((hurtUntil[i] - Time.time) / HurtSeconds);
            bool on = inside && left > 0f;
            if (hurts[i].gameObject.activeSelf != on) hurts[i].gameObject.SetActive(on);
            if (!on) continue;
            Vector3 ahead = session.Player.transform.forward, way = hurtFrom[i] - session.Player.transform.position;
            float side = FirstPerson.SideOf(ahead.x, ahead.z, way.x, way.z);
            Quaternion turn = Quaternion.Euler(0f, 0f, -side);
            hurts[i].rectTransform.localRotation = turn;
            hurts[i].rectTransform.anchoredPosition = turn * Vector3.up * HurtRadius;
            hurts[i].color = BerneoxPalette.Ember.WithAlpha(Mathf.Min(1f, left * 2.2f));
        }
    }
}
