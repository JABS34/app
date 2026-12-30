using System;
using System.Collections.Generic;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// There is enough experience: three things to learn to choose from, with the forest stopped behind. Everything
/// here is won by playing. There is no clock, nothing is sold and it can always be left for another moment.
/// </summary>
public sealed class BoonPanel : MonoBehaviour
{
    private const float CardWidth = 330f, CardHeight = 404f, CardGap = 26f, CardsTop = 116f;
    private const float FootTop = CardsTop + CardHeight + 26f, FootHeight = 76f;
    // Whoever was fighting must not choose without wanting to.
    private const float DeafSeconds = 0.55f;
    private const float DealSeconds = 0.3f, DealStep = 0.1f, ChosenSeconds = 0.34f, FlySeconds = 0.3f;
    private const float PictureSize = 158f;
    private static readonly Color RareTone = BerneoxPalette.Hex(0x7CC4FF), EpicTone = BerneoxPalette.Hex(0xBB9CFF);

    private readonly List<Card> cards = new List<Card>(BoonSet.Cards);
    private SurvivalSession session;
    private UiSparks sparks;
    private RectTransform table;
    private RectTransform target;
    private CanvasGroup touches;
    private Image cover;
    private Text title, hint;
    private GameObject change, pass;
    private Action done;
    private float dealt, chosenAt = -1f;
    private int chosen = -1;

    /// <summary>The panel on the screen, or null.</summary>
    public static BoonPanel Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => Current = null;

    public static Color ToneOf(BoonRarity rarity)
    {
        switch (rarity)
        {
            case BoonRarity.Rare: return RareTone;
            case BoonRarity.Epic: return EpicTone;
            case BoonRarity.Combined: return BerneoxPalette.Lantern;
            default: return BerneoxPalette.Moss;
        }
    }

    public static string PictureOf(BoonId id) => "boon_" + id.ToString().ToLowerInvariant();

    /// <param name="target">Where the chosen one flies to.</param>
    /// <param name="done">The player has chosen, or has preferred not to.</param>
    public static BoonPanel Open(RectTransform parent, SurvivalSession session, UiSparks sparks, RectTransform target, Action done)
    {
        Image cover = BerneoxUi.CreateImage(parent, "Boons", null, BerneoxPalette.Night.WithAlpha(0.74f));
        cover.raycastTarget = true;
        cover.rectTransform.Fill(-400f, -400f, -400f, -400f);
        BoonPanel panel = cover.gameObject.AddComponent<BoonPanel>();
        panel.cover = cover;
        panel.session = session;
        panel.sparks = sparks;
        panel.target = target;
        panel.done = done;
        panel.Build();
        Current = panel;
        return panel;
    }

    private void Build()
    {
        table = BerneoxUi.CreateRect(cover.transform, "Table").Place(0.5f, 0.5f, 0f, 0f, 1280f, 720f);
        touches = table.gameObject.AddComponent<CanvasGroup>();
        title = BerneoxUi.CreateText(table, "Title", "Elige una mejora", 46, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.Display);
        // Whoever has none yet does not know what this is.
        bool first = session.Boons.Carried.Count == 0;
        title.rectTransform.Row(first ? 16f : 38f, 60f);
        if (first) hint = BerneoxUi.CreateText(table, "Hint", "Toca una: te dura hasta el final de la partida", 25, BerneoxPalette.Mist, TextAnchor.MiddleCenter);
        if (first) hint.rectTransform.Row(74f, 32f);
        Deal();
        bool hurt = session.Player.CurrentHealth < session.Player.MaximumHealth;
        pass = AddFoot("No, gracias", hurt ? "No, gracias: curarme " + BoonSet.HealingWithoutBoons : "No, gracias", session.Boons.CanChange ? 178f : 0f, Pass);
        change = AddFoot("Cambiar", "Cambiar las tres", -178f, Change);
        change.SetActive(session.Boons.CanChange);
        BerneoxSound.Play(Sfx.Boon, 0.7f, 0f);
    }

    private void Deal()
    {
        foreach (Card old in cards) Destroy(old.Rect.gameObject);
        cards.Clear();
        dealt = Time.unscaledTime;
        touches.interactable = false;
        IReadOnlyList<BoonId> offer = session.Boons.Offer;
        for (int i = 0; i < offer.Count; i++) cards.Add(new Card(table, session.Boons, offer[i], (i - (offer.Count - 1) * 0.5f) * (CardWidth + CardGap), Choose));
        MoveCards();
    }

    private GameObject AddFoot(string name, string label, float x, Action act)
    {
        Image surface = BerneoxUi.CreatePanel(table, name, name == "Cambiar" ? BerneoxPalette.Selected : BerneoxPalette.Raised.WithAlpha(0.6f), 20f);
        surface.rectTransform.Place(0.5f, 1f, x, -FootTop, 336f, FootHeight);
        BerneoxUi.CreateText(surface.transform, "Label", label, 25, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        BerneoxUi.MakeButton(surface, act);
        return surface.gameObject;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (chosen < 0)
        {
            if (!touches.interactable && now - dealt >= DeafSeconds) touches.interactable = true;
            MoveCards();
            return;
        }
        if (BerneoxPreferences.ReducedMotion)
        {
            Leave();
            return;
        }
        float passed = now - chosenAt;
        // The chosen one comes forward while the others leave, and then it goes to join the rest of them.
        float forward = Mathf.Clamp01(passed / ChosenSeconds), away = Mathf.Clamp01((passed - ChosenSeconds) / FlySeconds);
        for (int i = 0; i < cards.Count; i++)
        {
            Card card = cards[i];
            if (i != chosen)
            {
                card.Rect.localScale = Vector3.one * (1f - 0.25f * forward);
                card.Group.alpha = 1f - forward * 1.6f;
                continue;
            }
            Vector2 place = card.Rest;
            if (away > 0f) place = Vector2.Lerp(card.Rest, FlightEnd(), away * away);
            card.Rect.anchoredPosition = place;
            card.Rect.localScale = Vector3.one * Mathf.Lerp(1f + 0.1f * Mathf.Sin(forward * Mathf.PI * 0.75f), 0.08f, away * away);
        }
        cover.color = BerneoxPalette.Night.WithAlpha(0.74f * (1f - away));
        if (away >= 1f) Leave();
    }

    /// <summary>Middle of where they are kept, in the units of the table.</summary>
    private Vector2 FlightEnd()
    {
        if (target == null) return new Vector2(-560f, 0f);
        Vector2 place = table.InverseTransformPoint(target.TransformPoint(target.rect.center));
        return new Vector2(place.x, place.y - table.rect.yMax + CardHeight * 0.5f);
    }

    /// <summary>The cards are turned over one after another.</summary>
    private void MoveCards()
    {
        float passed = Time.unscaledTime - dealt;
        for (int i = 0; i < cards.Count; i++)
        {
            float t = BerneoxPreferences.ReducedMotion ? 1f : Mathf.Clamp01((passed - i * DealStep) / DealSeconds);
            if (cards[i].IsDealt) continue;
            cards[i].Turn(t);
            if (t < 1f) continue;
            cards[i].IsDealt = true;
            if (cards[i].Info.Rarity >= BoonRarity.Epic && sparks != null) sparks.BurstOver(cards[i].Rect, ToneOf(cards[i].Info.Rarity), 26, 760f);
        }
    }

    private void Choose(BoonId id)
    {
        if (chosen >= 0) return;
        int index = cards.FindIndex(card => card.Info.Id == id);
        if (index < 0) return;
        chosen = index;
        chosenAt = Time.unscaledTime;
        touches.interactable = false;
        title.text = cards[index].Info.Name;
        if (hint != null) hint.enabled = false;
        cards[index].Rect.SetAsLastSibling();
        BerneoxSound.Play(Sfx.BoonTaken, 0.8f, 0f);
        if (sparks != null) sparks.BurstOver(cards[index].Rect, ToneOf(cards[index].Info.Rarity), 34, 980f);
    }

    private void Change()
    {
        if (chosen >= 0 || !session.Boons.Change()) return;
        change.SetActive(false);
        ((RectTransform)pass.transform).anchoredPosition = new Vector2(0f, -FootTop);
        Deal();
    }

    /// <summary>Goes on without learning anything. Also the back gesture of the phone.</summary>
    public void Pass()
    {
        if (chosen >= 0 || !touches.interactable) return;
        session.Boons.Pass();
        session.Player.Heal(BoonSet.HealingWithoutBoons);
        Close();
    }

    private void Leave()
    {
        session.Boons.Take(cards[chosen].Info.Id);
        Close();
    }

    private void Close()
    {
        if (Current == this) Current = null;
        // It is still there until the frame ends, and a second finger must not choose again.
        touches.interactable = false;
        Destroy(gameObject);
        done();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private sealed class Card
    {
        public readonly BoonInfo Info;
        public readonly RectTransform Rect;
        public readonly CanvasGroup Group;
        public readonly Vector2 Rest;
        public bool IsDealt;

        public Card(RectTransform table, BoonSet boons, BoonId id, float x, Action<BoonId> choose)
        {
            Info = BoonCatalog.Get(id);
            int level = boons.LevelOf(id) + 1;
            Color tone = ToneOf(Info.Rarity);
            Image surface = BerneoxUi.CreatePanel(table, "Mejora " + Info.Name, BerneoxPalette.Raised, 30f);
            Rect = surface.rectTransform.Place(0.5f, 1f, x, -CardsTop, CardWidth, CardHeight);
            // It grows and flies from its middle.
            Rect.pivot = new Vector2(0.5f, 0.5f);
            Rect.anchoredPosition = Rest = new Vector2(x, -CardsTop - CardHeight * 0.5f);
            Group = Rect.gameObject.AddComponent<CanvasGroup>();
            Image head = BerneoxUi.CreatePanel(Rect, "Head", Color.Lerp(BerneoxPalette.Raised, tone, 0.3f), 24f);
            head.raycastTarget = false;
            head.rectTransform.Row(8f, 186f, 8f, 8f);
            BerneoxUi.CreateImage(head.transform, "Halo", BerneoxUi.Soft, tone.WithAlpha(0.45f)).rectTransform.Place(0.5f, 0.5f, 0f, 0f, 260f, 200f);
            BerneoxUi.CreatePicture(head.transform, PictureOf(id)).rectTransform.Place(0.5f, 0.5f, 0f, 4f, PictureSize, PictureSize);
            BerneoxUi.CreateText(Rect, "Name", Info.Name, 32, BerneoxPalette.Mist, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(200f, 42f, 10f, 10f);
            string rank = Info.Rarity == BoonRarity.Combined ? "Mejora especial" : level == 1 ? "Nuevo" : "Nivel " + level;
            BerneoxUi.CreateText(Rect, "Rank", rank, 22, tone, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(240f, 30f, 10f, 10f);
            BerneoxUi.CreateText(Rect, "Text", Info.Text(level).Replace(" %", "\u00A0%"), 24, BerneoxPalette.Mist, TextAnchor.UpperCenter).rectTransform.Row(276f, 62f, 18f, 18f);
            BoonInfo joined = boons.PartnerOf(id);
            if (joined != null)
            {
                BoonId other = joined.First == id ? joined.Second : joined.First;
                bool near = boons.Has(other);
                BerneoxUi.CreateText(Rect, "Hint", near ? "Con " + BoonCatalog.Get(other).Name + " sale una mejora especial" : "Combina con " + BoonCatalog.Get(other).Name, 20,
                    near ? BerneoxPalette.Lantern : BerneoxPalette.Dim, TextAnchor.MiddleCenter).rectTransform.Row(340f, 52f, 16f, 16f);
            }
            BerneoxUi.MakeButton(surface, () => choose(id));
        }

        /// <param name="t">0 with its back to us and 1 facing us.</param>
        public void Turn(float t)
        {
            Rect.localScale = new Vector3(Mathf.Max(0.02f, t < 1f ? UiMotion.Overshoot(t) : 1f), 1f, 1f);
            Rect.anchoredPosition = Rest - new Vector2(0f, 90f * (1f - t) * (1f - t));
            Group.alpha = Mathf.Clamp01(t * 3f);
        }
    }
}
