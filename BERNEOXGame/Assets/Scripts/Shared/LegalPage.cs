using System;
using System.Collections.Generic;
using Berneox.Legal;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The conditions, the privacy, the refunds and the licence, to be read inside the app and without a connection.
/// It opens over any upright page, the entry included, and leaves it as it was.
/// </summary>
public sealed class LegalPage : MonoBehaviour
{
    private const string Folder = "BERNEOX/Legal/";
    /// <summary>Above the logo of the entry (50) and below the curtain that changes scene.</summary>
    private const int Order = 55;
    private const float Margin = 56f, Width = 1080f - 2f * Margin, PointIndent = 44f;
    private const float RowHeight = 168f, RowGap = 18f;

    private static LegalPage open;

    private BerneoxTheme theme;
    private RectTransform safe, page;
    /// <summary>It opened on one text, so going back closes it.</summary>
    private bool direct;
    private bool reading;

    public static bool IsOpen => open != null;

    /// <summary>What this version really does with data and money.</summary>
    public static LegalFeatures Features =>
        (BerneoxAccount.IsGoogleReady ? LegalFeatures.Google : 0) | (BerneoxWallet.Keys.HasAds ? LegalFeatures.Ads : 0) | (TicketStore.IsConnected ? LegalFeatures.Shop : 0) | (DuelLink.IsConnected ? LegalFeatures.Duels : 0);

    /// <summary>Where something is sold, how to get the money back is one touch away.</summary>
    public static RectTransform AddRefundsLink(Transform parent, BerneoxTheme theme)
    {
        Image area = BerneoxUi.CreateImage(parent, "Condiciones y devoluciones", null, Color.clear);
        BerneoxUi.CreateText(area.transform, "Label", area.name, 38, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        BerneoxUi.MakeButton(area, () => Open(theme, "reembolsos")).Reaching(8f);
        return area.rectTransform;
    }

    /// <param name="id">One of <see cref="LegalTexts.All"/>, or nothing to choose among them.</param>
    public static void Open(BerneoxTheme theme, string id = null)
    {
        if (open != null) return;
        RectTransform canvas = BerneoxUi.CreateCanvas("Legal Page", new Vector2(1080f, 1920f), Order);
        open = canvas.gameObject.AddComponent<LegalPage>();
        open.theme = theme;
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, theme.Background);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        open.safe = BerneoxUi.CreateSafeArea(canvas);
        LegalDocument document = LegalTexts.Find(id);
        open.direct = document != null;
        if (document != null) open.Read(document);
        else open.List();
    }

    /// <summary>From a text to the list, and from the list to where it was opened.</summary>
    /// <returns>False when it was not open.</returns>
    public static bool Back()
    {
        if (open == null) return false;
        if (open.reading && !open.direct) open.List();
        else
        {
            Destroy(open.gameObject);
            open = null;
        }
        return true;
    }

    private void OnDestroy()
    {
        if (open == this) open = null;
    }

    private void Begin(string title)
    {
        if (page != null) Destroy(page.gameObject);
        page = BerneoxUi.CreateRect(safe, "Page").Fill();
        Button back = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(page, reading && !direct ? "Volver a los documentos" : "Cerrar documentos", "back", theme.Raised, theme.Text), () => Back()).Reaching();
        ((RectTransform)back.transform).Place(0f, 1f, Margin - 8f, -26f, 120f, 120f);
        BerneoxUi.CreateText(page, "Title", title, title.Length > 20 ? 62 : 80, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 208f, Margin);
    }

    private void List()
    {
        reading = false;
        Begin("Documentos");
        float top = 190f;
        foreach (LegalDocument document in LegalTexts.All)
        {
            Image row = BerneoxUi.CreatePanel(page, document.Title, theme.Raised.WithAlpha(0.84f), 36f);
            row.rectTransform.Row(top, RowHeight, Margin, Margin);
            BerneoxUi.CreateText(row.transform, "Name", document.Title, 48, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(28f, 60f, 36f, 36f);
            BerneoxUi.CreateText(row.transform, "Summary", document.Summary, 38, theme.Dim).rectTransform.Row(90f, 50f, 36f, 36f);
            BerneoxUi.MakeButton(row, () => Read(document));
            UiMotion.Arrive(row.rectTransform, 0f, -70f, (top - 190f) / 4000f);
            top += RowHeight + RowGap;
        }
    }

    private void Read(LegalDocument document)
    {
        reading = true;
        LegalOwner owner = Owner;
        List<LegalPart> parts = LegalTexts.Read(TextOf(document.Id), owner, Features);
        Begin(document.Title);

        Image area = BerneoxUi.CreateImage(page, "Scroll", null, Color.clear);
        area.raycastTarget = true;
        area.rectTransform.Fill(0f, 178f, 0f, 0f);
        area.gameObject.AddComponent<RectMask2D>();
        // As wide as a phone also on a tablet: a line that is too long is hard to follow.
        RectTransform text = BerneoxUi.CreateRect(area.transform, "Text");
        float top = 6f;
        if (!owner.IsComplete) AddBox(text, ref top, "Borrador. Falta completar quién responde de BERNEOX y que lo revise una persona que sepa de leyes.");
        // The title is above already.
        for (int i = 1; i < parts.Count; i++) AddPart(text, ref top, parts[i]);
        text.Place(0.5f, 1f, 0f, 0f, Width, top + 90f);

        ScrollRect scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.content = text;
        scroll.viewport = area.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }

    private void AddPart(RectTransform parent, ref float top, LegalPart part)
    {
        bool heading = part.Kind == LegalKind.Heading, point = part.Kind == LegalKind.Point;
        int size = (heading ? 50 : 40) + (BerneoxPreferences.LargeText ? 6 : 0);
        float left = point ? PointIndent : 0f;
        if (heading) top += 34f;
        if (point) BerneoxUi.CreateImage(parent, "Dot", BerneoxUi.Circle, theme.Highlight).rectTransform.Place(0f, 1f, 8f, -top - size * 0.6f + 7f, 14f, 14f);
        Text line = BerneoxUi.CreateText(parent, heading ? "Heading" : "Line", part.Text, size, heading ? theme.Text : theme.Text.WithAlpha(0.88f), TextAnchor.UpperLeft, heading ? UiWeight.SemiBold : UiWeight.Regular);
        top += Lay(line, left, top, Width - left) + (heading ? 14f : 20f);
    }

    private void AddBox(RectTransform parent, ref float top, string text)
    {
        Image box = BerneoxUi.CreatePanel(parent, "Draft", theme.Raised, 32f);
        box.raycastTarget = false;
        Text line = BerneoxUi.CreateText(box.transform, "Text", text, 40, theme.Highlight, TextAnchor.UpperLeft, UiWeight.SemiBold);
        float height = Lay(line, 34f, 26f, Width - 68f) + 52f;
        box.rectTransform.Place(0f, 1f, 0f, -top, Width, height);
        top += height + 26f;
    }

    /// <summary>Its width is a number and not a share of the screen, so its height can be asked before anything is laid out.</summary>
    private static float Lay(Text text, float left, float top, float width)
    {
        text.rectTransform.Place(0f, 1f, left, -top, width, 60f);
        float height = Mathf.CeilToInt(text.preferredHeight);
        text.rectTransform.Place(0f, 1f, left, -top, width, height);
        return height;
    }

    private static string TextOf(string name)
    {
        TextAsset file = Resources.Load<TextAsset>(Folder + name);
        return file == null ? string.Empty : file.text;
    }

    private static LegalOwner Owner
    {
        get
        {
            try
            {
                return JsonUtility.FromJson<LegalOwner>(TextOf("owner")) ?? new LegalOwner();
            }
            catch (ArgumentException)
            {
                return new LegalOwner();
            }
        }
    }
}
