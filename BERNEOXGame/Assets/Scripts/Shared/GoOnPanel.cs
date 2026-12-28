using System;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What a game says when it could go on after being lost.</summary>
public sealed class GoOnOffer
{
    public string Title;
    public string Detail;
    public string Picture;
    /// <summary>How much of the way to the next prize was done, from 0 to 1.</summary>
    public float Share;
    public Action GoOn;
    public Action GiveUp;
}

/// <summary>
/// After losing: go on with an advertisement, go on with a billete, or leave it there. It has no countdown, the
/// price is always the same and saying no is one touch away, because whoever plays may be thirteen years old.
/// </summary>
public sealed class GoOnPanel : MonoBehaviour
{
    private const float Width = 900f, ChoicesTop = 548f, ChoiceHeight = 142f, NoHeight = 136f;
    // Whoever was touching the piano or fighting must not choose without wanting to.
    private const float DeafSeconds = 0.6f;
    private const float FlySeconds = 0.42f;

    private BerneoxTheme theme;
    private UiSparks sparks;
    private GoOnOffer offer;
    private SecondChance chance;
    private bool hasShop;
    private RectTransform holder;
    private RectTransform card;
    private RectTransform choices;
    private CanvasGroup touches;
    private Image ring;
    private RectTransform heart;
    private RectTransform flying;
    private Vector2 flyFrom, flyTo;
    private Text detail;
    private float opened, accepted = -1f;
    /// <summary>The player has preferred to leave it there.</summary>
    private bool refused;

    /// <summary>Said in the results, because it is part of how they were reached. Empty if it did not happen.</summary>
    public static string Told(SecondChance chance) => chance.Used == 0 ? string.Empty : chance.Used == 1 ? "Seguiste 1 vez. " : "Seguiste " + chance.Used + " veces. ";

    /// <param name="scale">Of the card, which is drawn for a canvas 1080 units wide.</param>
    /// <param name="hasShop">There is room to open the shop over the game.</param>
    public static GoOnPanel Open(RectTransform parent, GoOnOffer offer, SecondChance chance, BerneoxTheme theme, UiSparks sparks, float scale = 1f, bool hasShop = true)
    {
        // Lighter than the other dialogs: the game that waits must still be seen.
        Image cover = BerneoxUi.CreateImage(parent, "Go On", null, BerneoxPalette.Night.WithAlpha(0.62f));
        cover.raycastTarget = true;
        cover.rectTransform.Fill(-400f, -400f, -400f, -400f);
        RectTransform holder = BerneoxUi.CreateRect(cover.transform, "Holder").Place(0.5f, 0.5f, 0f, 0f, Width, 0f);
        holder.localScale = new Vector3(scale, scale, 1f);
        RectTransform card = BerneoxUi.CreatePanel(holder, "Card", theme.Raised, 48f).rectTransform.Fill();
        GoOnPanel panel = cover.gameObject.AddComponent<GoOnPanel>();
        panel.theme = theme;
        panel.sparks = sparks;
        panel.offer = offer;
        panel.chance = chance;
        panel.hasShop = hasShop;
        panel.holder = holder;
        panel.card = card;
        panel.Build();
        return panel;
    }

    private void Build()
    {
        opened = Time.unscaledTime;
        BerneoxUi.CreateImage(card, "Halo", BerneoxUi.Soft, BerneoxPalette.Ember.WithAlpha(0.3f)).rectTransform.Place(0.5f, 1f, 0f, 30f, 460f, 460f);
        RectTransform clock = BerneoxUi.CreateRect(card, "How Near").Place(0.5f, 1f, 0f, -44f, 232f, 232f);
        BerneoxUi.CreateImage(clock, "Track", BerneoxUi.Ring, theme.Background).rectTransform.Fill();
        ring = BerneoxUi.CreateImage(clock, "Done", BerneoxUi.Ring, theme.Highlight);
        ring.rectTransform.Fill();
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillAmount = BerneoxPreferences.ReducedMotion ? offer.Share : 0f;
        heart = BerneoxUi.CreatePicture(clock, offer.Picture, true).rectTransform.Fill(50f, 50f, 50f, 50f);

        BerneoxUi.CreateText(card, "Title", offer.Title, 82, theme.Text, TextAnchor.MiddleCenter, UiWeight.Display).rectTransform.Row(300f, 100f, 30f, 30f);
        detail = BerneoxUi.CreateText(card, "Detail", offer.Detail, 44, theme.Text, TextAnchor.UpperCenter);
        detail.rectTransform.Row(408f, 120f, 60f, 60f);
        touches = card.gameObject.AddComponent<CanvasGroup>();
        touches.interactable = false;
        DrawChoices();
        UiMotion.Pop(card, 0f, 0.32f);
        BerneoxWallet.Changed += DrawChoices;
    }

    private void OnDestroy() => BerneoxWallet.Changed -= DrawChoices;

    private void DrawChoices()
    {
        if (accepted >= 0f) return;
        if (choices != null) Destroy(choices.gameObject);
        choices = BerneoxUi.CreateRect(card, "Choices").Fill(0f, ChoicesTop);
        int tickets = BerneoxWallet.Current.Balance;
        bool ad = chance.OffersAd && RewardedAds.IsReady, ticket = tickets >= SecondChance.Price;
        float top = 0f;
        // The first one is what costs nothing. Without it, the billete takes its place.
        if (ad) AddChoice("Ver un anuncio y seguir", "play", false, string.Empty, true, ref top, WatchAd);
        if (ticket) AddChoice("Usar " + BerneoxWallet.Count(SecondChance.Price), "pic_ticket", true, "Tienes " + tickets, !ad, ref top, UseTicket);
        else if (hasShop && TicketStore.IsOffered && chance.CanGoOn) AddChoice("Conseguir billetes", "pic_ticket", true, "Tienes 0", false, ref top, () => TicketShop.Open(theme, sparks));
        Image no = BerneoxUi.CreatePanel(choices, "No, gracias", Color.clear, 30f);
        no.rectTransform.Row(top, NoHeight, 60f, 60f);
        // The card is as tall as what it offers.
        holder.sizeDelta = new Vector2(Width, ChoicesTop + top + NoHeight + 30f);
        BerneoxUi.CreateText(no.transform, "Label", "No, gracias", 46, theme.Link, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        BerneoxUi.MakeButton(no, GiveUp);
    }

    private void AddChoice(string label, string icon, bool drawing, string note, bool main, ref float top, Action choose)
    {
        Color ink = main ? theme.OnAccent : theme.Text;
        Image surface = BerneoxUi.CreatePanel(choices, label, main ? theme.Accent : theme.Selected, 36f);
        surface.rectTransform.Row(top, ChoiceHeight, 48f, 48f);
        BerneoxUi.CreateIcon(surface.transform, icon, drawing ? Color.white : ink, main).rectTransform.Place(0f, 0.5f, 34f, 0f, drawing ? 96f : 60f, drawing ? 96f : 60f);
        BerneoxUi.CreateText(surface.transform, "Label", label, 46, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(drawing ? 150f : 126f, 0f, note.Length > 0 ? 210f : 20f, 0f);
        if (note.Length > 0) BerneoxUi.CreateText(surface.transform, "Note", note, 38, main ? ink : theme.Dim, TextAnchor.MiddleRight).rectTransform.Fill(500f, 0f, 36f, 0f);
        Button button = BerneoxUi.MakeButton(surface, choose);
        if (main) ButtonShine.Add(button);
        top += ChoiceHeight + 20f;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (!touches.interactable && accepted < 0f && now - opened >= DeafSeconds) touches.interactable = true;
        if (ring.fillAmount < offer.Share) ring.fillAmount = Mathf.Min(offer.Share, ring.fillAmount + Time.unscaledDeltaTime * Mathf.Max(0.12f, (offer.Share - ring.fillAmount) * 3.4f));
        if (accepted < 0f) return;
        float t = Mathf.Clamp01((now - accepted) / FlySeconds);
        if (flying != null)
        {
            // It rises in a curve until it reaches the heart of the game.
            flying.anchoredPosition = Vector2.Lerp(flyFrom, flyTo, t * t) + new Vector2(Mathf.Sin(t * Mathf.PI) * 120f, 0f);
            flying.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, t);
        }
        if (t >= 1f) Leave();
    }

    private void WatchAd() => RewardedAds.Show(result =>
    {
        // The answer comes from another application: this page may no longer be there.
        if (this == null || accepted >= 0f || refused) return;
        if (result == RewardedAds.Result.Seen && chance.TakeAd())
        {
            Accept(null);
            return;
        }
        detail.text = result == RewardedAds.Result.Closed ? "El anuncio no llegó al final. Puedes verlo otra vez, usar un billete o dejarlo aquí." : "Ahora mismo no hay ningún anuncio. No has perdido nada.";
        // Other buttons come up under the finger, and one of them spends a billete.
        opened = Time.unscaledTime;
        touches.interactable = false;
        DrawChoices();
    });

    private void UseTicket()
    {
        Transform source = choices.Find("Usar " + BerneoxWallet.Count(SecondChance.Price));
        if (accepted >= 0f || refused || !chance.TakeTicket(BerneoxWallet.Current)) return;
        BerneoxSound.Play(Sfx.Ticket, 0.7f, 0f);
        Accept(source);
        BerneoxWallet.Save();
        TicketStore.Report();
    }

    private void Accept(Transform source)
    {
        accepted = Time.unscaledTime;
        touches.interactable = false;
        if (BerneoxPreferences.ReducedMotion)
        {
            accepted -= FlySeconds;
            return;
        }
        if (source == null) return;
        flying = BerneoxUi.CreatePicture(card, "ticket").rectTransform.Place(0.5f, 1f, 0f, 0f, 150f, 150f);
        flyFrom = new Vector2(-300f, -ChoicesTop - ((RectTransform)source).rect.height);
        flyTo = new Vector2(0f, -85f);
        flying.anchoredPosition = flyFrom;
    }

    private void Leave()
    {
        BerneoxSound.Play(Sfx.GoOn, 0.8f, 0f);
        if (sparks != null) sparks.BurstOver(heart, theme.Highlight, 34, 980f);
        Destroy(gameObject);
        offer.GoOn();
    }

    /// <summary>The game ends here. Also the back gesture of the phone.</summary>
    public void GiveUp()
    {
        if (accepted >= 0f || refused) return;
        // It is still there until the frame ends, and a second finger must neither pay nor say no again.
        refused = true;
        touches.interactable = false;
        Destroy(gameObject);
        offer.GiveUp();
    }
}
