using System;
using Berneox.Account;
using Berneox.Progress;
using Berneox.Wallet;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The page of the billetes: what they are for, how they are won and, when the owner has connected Google Play,
/// how they are bought. It opens over any upright page and leaves it as it was.
/// </summary>
public sealed class TicketShop : MonoBehaviour
{
    private const float Margin = 56f;
    private const float PackHeight = 128f, PackGap = 18f;
    private static readonly string[] Pictures = { "ticket", "tickets", "ticket_pile" };

    private static TicketShop open;

    private BerneoxTheme theme;
    private UiSparks sparks;
    private RectTransform safe;
    private RectTransform page;
    private Text balance;
    private bool askingGoogle;
    private string accountNote;

    public static bool IsOpen => open != null;

    public static void Open(BerneoxTheme theme, UiSparks sparks)
    {
        if (open != null) return;
        RectTransform canvas = BerneoxUi.CreateCanvas("Ticket Shop", new Vector2(1080f, 1920f), 15);
        open = canvas.gameObject.AddComponent<TicketShop>();
        open.theme = theme;
        open.sparks = sparks;
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, theme.Background);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        BerneoxUi.CreateImage(canvas, "Light", BerneoxUi.Soft, BerneoxPalette.Hex(0x2FA9A4).WithAlpha(BerneoxPreferences.DarkTheme ? 0.26f : 0.34f)).rectTransform.Place(0.5f, 1f, 260f, 420f, 1500f, 1500f);
        UiGrain.Add(canvas, theme.Text);
        open.safe = BerneoxUi.CreateSafeArea(canvas);
        // First of all, because it forgets what was said the last time.
        TicketStore.Open();
        open.Draw();
        for (int i = 0; i < open.page.childCount; i++) UiMotion.Arrive((RectTransform)open.page.GetChild(i), 0f, -90f, 0.03f + 0.04f * i);
        TicketStore.Changed += open.Draw;
        TicketStore.Bought += open.Celebrate;
    }

    /// <returns>False when it was not open.</returns>
    public static bool Close()
    {
        if (open == null) return false;
        Destroy(open.gameObject);
        open = null;
        return true;
    }

    private void OnDestroy()
    {
        TicketStore.Changed -= Draw;
        TicketStore.Bought -= Celebrate;
        if (open == this) open = null;
    }

    private void Draw()
    {
        if (page != null) Destroy(page.gameObject);
        page = BerneoxUi.CreateRect(safe, "Page").Fill();
        Button back = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(page, "Cerrar billetes", "back", theme.Raised, theme.Text), () => Close()).Reaching();
        ((RectTransform)back.transform).Place(0f, 1f, Margin - 8f, -30f, 112f, 112f);
        BerneoxUi.CreateText(page, "Title", "Billetes", 100, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 200f, 300f);
        BerneoxUi.CreatePicture(page, "ticket", true).rectTransform.Place(1f, 1f, -Margin + 12f, -34f, 108f, 108f);
        balance = BerneoxUi.CreateText(page, "Balance", BerneoxWallet.Current.Balance.ToString(), 76, theme.Text, TextAnchor.MiddleRight, UiWeight.Display);
        balance.rectTransform.Row(34f, 108f, 600f, Margin + 112f);
        AddText("What For", 186f, 110f, "Un billete sirve para seguir una partida que acabas de perder. Empezar otra siempre es gratis.");

        float top = 330f;
        AddHeading(top, "Se ganan jugando");
        AddCard(top + 84f);
        top += 84f + 300f + 24f;
        AddText("Medals", top, 60f, "Cada medalla nueva da " + BerneoxWallet.Count(TicketGifts.ForMedal) + " más.");
        top += 60f + 50f;
        if (TicketStore.IsOffered) AddPacks(top);
    }

    /// <summary>The card of the days: one square for each one with its three missions done, in the order in which it comes.</summary>
    private void AddCard(float top)
    {
        Image panel = BerneoxUi.CreatePanel(page, "Card", theme.Raised.WithAlpha(0.9f), 40f);
        panel.raycastTarget = false;
        panel.rectTransform.Row(top, 300f, Margin, Margin);
        int stamps = TicketGifts.Stamps(PlayerProgress.LoadDaily().completed);
        BerneoxUi.CreateText(panel.transform, "Name", "Días con las tres misiones", 44, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(26f, 56f, 36f, 36f);
        for (int i = 0; i < TicketGifts.CardSize; i++)
        {
            int worth = TicketGifts.Worth(i + 1);
            bool done = i < stamps;
            RectTransform cell = BerneoxUi.CreateRect(panel.transform, "Square").Place(i / (TicketGifts.CardSize - 1f), 1f, Mathf.Lerp(36f, -36f, i / (TicketGifts.CardSize - 1f)), -98f, 140f, 140f);
            BerneoxUi.CreateImage(cell, "Disc", BerneoxUi.Circle, done ? theme.Gold.WithAlpha(0.28f) : theme.Selected.WithAlpha(0.7f)).rectTransform.Fill();
            if (i == stamps) BerneoxUi.CreateImage(cell, "Next", BerneoxUi.Ring, theme.Gold).rectTransform.Fill();
            BerneoxUi.CreatePicture(cell, worth > 1 ? "ticket_pile" : "ticket", i == stamps, done ? 0.35f : 1f).rectTransform.Fill(22f, 22f, 22f, 22f);
            if (done) BerneoxUi.CreateIcon(cell, "check", theme.Good).rectTransform.Fill(36f, 36f, 36f, 36f);
            BerneoxUi.CreateText(cell, "Worth", "+" + worth, 36, done ? theme.Dim : theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Place(0.5f, 0f, 0f, -50f, 120f, 44f);
        }
    }

    /// <summary>One under another, all alike: what it is and what it costs are read on the same line, and the whole line is the button.</summary>
    private void AddPacks(float top)
    {
        AddHeading(top, "Se compran");
        top += 84f;
        bool guest = BerneoxAccount.PurchaseGate == PurchaseGate.NeedsAccount && BerneoxAccount.OffersGoogle;
        RectTransform row = BerneoxUi.CreateRect(page, "Packs").Row(top, 420f, Margin, Margin);
        for (int i = 0; i < TicketPacks.All.Count; i++)
        {
            TicketPack pack = TicketPacks.All[i];
            Image tile = BerneoxUi.CreatePanel(row, pack.Tickets + " billetes", theme.Raised.WithAlpha(0.9f), 36f);
            tile.rectTransform.Row(i * (PackHeight + PackGap), PackHeight);
            BerneoxUi.CreatePicture(tile.transform, Pictures[Mathf.Min(i, Pictures.Length - 1)]).rectTransform.Place(0f, 0.5f, 26f, 0f, 112f, 112f);
            BerneoxUi.CreateText(tile.transform, "Tickets", pack.Tickets + " billetes", 48, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(166f, 0f, 320f, 0f);
            Image price = BerneoxUi.CreatePanel(tile.transform, "Price", theme.Selected, 28f);
            price.raycastTarget = false;
            price.rectTransform.Place(1f, 0.5f, -22f, 0f, 270f, 84f);
            BerneoxUi.CreateText(price.transform, "Label", TicketStore.LabelOf(pack), 42, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
            Button buy = BerneoxUi.MakeButton(tile, () => TicketStore.Buy(pack));
            buy.interactable = !guest && !TicketStore.IsBusy;
        }
        top += 420f + 26f;
        string note = accountNote ?? (TicketStore.IsBusy ? "Esperando a Google Play…" : TicketStore.Note);
        AddText("Note", top, 156f, note ?? (guest ? "Para comprar hace falta tu cuenta de Google. Lo que se gana jugando funciona sin ella."
            : "El precio y el pago son de Google Play. Si eres menor de edad, pide permiso a quien paga. Los billetes no se cambian por dinero."));
        top += 156f + 10f;
        LegalPage.AddRefundsLink(page, theme).Row(guest ? top + 130f + 10f : top, 116f, Margin, Margin);
        if (!guest) return;
        Button enter = BerneoxUi.CreateButton(page, askingGoogle ? "Esperando a Google…" : "Entrar con Google", Color.white, BerneoxPalette.Hex(0x1F1F1F), EnterWithGoogle, 46, 36f);
        ((RectTransform)enter.transform).Row(top, 130f, Margin, Margin);
        BerneoxUi.CreateImage(enter.transform, "Google", Resources.Load<Sprite>("BERNEOX/Logo/Google"), Color.white).rectTransform.Place(0f, 0.5f, 40f, 0f, 56f, 56f);
    }

    private void EnterWithGoogle()
    {
        if (askingGoogle) return;
        askingGoogle = true;
        accountNote = null;
        Draw();
        BerneoxAccount.EnterWithGoogle(problem =>
        {
            askingGoogle = false;
            accountNote = string.IsNullOrEmpty(problem) ? null : problem;
            // The answer can come when this page is closed already.
            if (this == null) return;
            Draw();
            if (problem == null) TicketStore.Open();
        });
    }

    private void Celebrate(int more)
    {
        Draw();
        UiMotion.Count(balance, BerneoxWallet.Current.Balance);
        UiMotion.Beat(balance.rectTransform, 0.5f, 0.5f);
        BerneoxSound.Play(Sfx.Gift, 0.8f, 0f);
        if (sparks != null) sparks.BurstOver(balance.rectTransform, theme.Gold, 40, 1000f);
    }

    private void AddHeading(float top, string text) =>
        BerneoxUi.CreateText(page, "Heading " + text, text, 54, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(top, 66f, Margin, Margin);

    private void AddText(string name, float top, float height, string text) =>
        BerneoxUi.CreateText(page, name, text, 40, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(top, height, Margin, Margin);
}
