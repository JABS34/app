using Berneox.Duels;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The card with the code of a game that has just been played, ready to be sent.</summary>
public static class DuelCard
{
    private const float Width = 900f, Height = 920f;
    private static GameObject open;

    /// <param name="scale">It is drawn for the 1080 units of an upright page.</param>
    public static void Open(RectTransform parent, BerneoxTheme theme, Challenge duel, float scale = 1f)
    {
        Close();
        RectTransform card = BerneoxUi.CreateDialog(parent, "Duel Card", Width, Height, out open, theme.Background);
        // The size goes on what holds the card: the card itself grows to its whole size as it comes in.
        RectTransform holder = BerneoxUi.CreateRect(open.transform, "Holder").Place(0.5f, 0.5f, 0f, 0f, Width, Height);
        holder.localScale = new Vector3(scale, scale, 1f);
        card.SetParent(holder, false);
        BerneoxUi.CreateText(card, "Title", "Reta a un amigo", 84, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(36f, 100f, 48f, 170f);
        Button close = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(card, "Cerrar", "close", theme.Raised, theme.Text, 0.42f), () => Close()).Reaching();
        ((RectTransform)close.transform).Place(1f, 1f, -36f, -32f, 108f, 108f);
        string what = DuelWords.What(duel);
        BerneoxUi.CreateText(card, "What", what, what.Length > 34 ? 36 : 44, theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(150f, 60f, 48f, 48f);
        AddCode(card, 236f, 48f, theme, ChallengeCode.Write(duel), duel.Game == DuelGame.Choices ? "Al final verán en cuántas coinciden" : "Tu marca: " + DuelWords.Mark(duel.Game, duel.Mark));
        BerneoxUi.CreateText(card, "How", DuelWords.Same(duel.Game) + " Se escribe en «Retos», junto al botón de jugar.", 38, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(576f, 110f, 48f, 48f);
        AddShare(card, theme, DuelWords.Invite(duel), theme.Accent, theme.OnAccent, 48f, 56f);
        UiMotion.Pop(card, 0f, 0.24f);
    }

    /// <returns>False when it was not open.</returns>
    public static bool Close()
    {
        if (open == null) return false;
        Object.Destroy(open);
        open = null;
        return true;
    }

    /// <summary>The code in large letters, as it is read aloud.</summary>
    public static void AddCode(RectTransform parent, float top, float side, BerneoxTheme theme, string code, string below)
    {
        Image panel = BerneoxUi.CreatePanel(parent, "Code", theme.Raised, 40f);
        panel.raycastTarget = false;
        panel.rectTransform.Row(top, 310f, side, side);
        string shown = ChallengeCode.Show(code);
        BerneoxUi.CreateText(panel.transform, "Label", code.Length == ChallengeCode.RoomLength ? "Código de la sala" : "Código del reto", 38, theme.Dim, TextAnchor.MiddleCenter).rectTransform.Row(30f, 50f, 20f, 20f);
        Text letters = BerneoxUi.CreateText(panel.transform, "Letters", shown, code.Length == ChallengeCode.RoomLength ? 136 : 92, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        letters.rectTransform.Row(70f, 168f, 10f, 10f);
        BerneoxUi.CreateText(panel.transform, "Below", below, 40, theme.Highlight, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(232f, 54f, 20f, 20f);
    }

    /// <summary>The button that sends a message. Where there is nobody to send it to, it is copied, and it says so.</summary>
    public static Button AddShare(RectTransform parent, BerneoxTheme theme, string message, Color fill, Color ink, float side, float bottom, string label = "Enviar a un amigo")
    {
        Button share = null;
        share = BerneoxUi.CreateButton(parent, label, fill, ink, () =>
        {
            if (BerneoxDuels.Share(message)) return;
            BerneoxSound.Play(Sfx.Discover, 0.5f);
            Text words = share.GetComponentInChildren<Text>();
            words.text = "Copiado. Pégalo en un mensaje";
            UiMotion.Beat(words.rectTransform, 0.08f);
        }, 50, 36f);
        RectTransform at = (RectTransform)share.transform;
        at.anchorMin = Vector2.zero;
        at.anchorMax = new Vector2(1f, 0f);
        at.pivot = new Vector2(0.5f, 0f);
        at.offsetMin = new Vector2(side, bottom);
        at.offsetMax = new Vector2(-side, bottom + 148f);
        ButtonShine.Add(share);
        return share;
    }
}
