using System;
using Berneox.Choices;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Where a player of the game for two writes a name. It has its own letters instead of the keyboard of the
/// phone: only what a name may have can be written, and no keyboard learns it.
/// </summary>
public sealed class NamePad : MonoBehaviour
{
    private const float Margin = 56f;
    private const int Columns = 6;
    private const float KeyHeight = 140f, KeyGap = 14f;

    private BerneoxTheme theme;
    private Text label;
    private string placeholder;
    private string draft;

    /// <param name="page">It covers this page until it is closed.</param>
    /// <param name="placeholder">What the player is called without a name.</param>
    /// <param name="done">Receives the name, which is empty if there is none.</param>
    public static NamePad Open(RectTransform page, BerneoxTheme theme, string picture, string placeholder, string name, Action<string> done)
    {
        Image cover = BerneoxUi.CreatePanel(page, "Name Pad", theme.Background, 0f);
        // Beyond the safe area on purpose, as the dialogs do.
        cover.rectTransform.Fill(-200f, -400f, -200f, -400f);
        NamePad pad = cover.gameObject.AddComponent<NamePad>();
        pad.theme = theme;
        pad.placeholder = placeholder;
        pad.draft = name;
        RectTransform room = BerneoxUi.CreateRect(cover.transform, "Room").Fill(200f, 400f, 200f, 400f);
        pad.Build(room, picture, done);
        UiMotion.Slide(room, 0f, -120f);
        return pad;
    }

    public void Close() => Destroy(gameObject);

    private void Build(RectTransform room, string picture, Action<string> done)
    {
        BerneoxUi.MakeButton(BerneoxUi.CreateDisc(room, "Cerrar", "back", theme.Raised, theme.Text), Close).Reaching();
        ((RectTransform)room.Find("Cerrar")).Place(0f, 1f, Margin - 8f, -30f, 112f, 112f);
        BerneoxUi.CreateText(room, "Title", "¿Cómo te llamas?", 100, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 200f, Margin);

        // What is above the letters takes the height that they leave, whatever the phone.
        float keys = (PairNames.Keys.Length + 3) / Columns * (KeyHeight + KeyGap) + 250f;
        RectTransform upper = BerneoxUi.CreateRect(BerneoxUi.CreateRect(room, "Upper").Fill(Margin, 160f, Margin, keys), "Middle").Place(0.5f, 0.5f, 0f, 0f, 1080f - Margin * 2f, 680f);
        BerneoxUi.CreatePicture(upper, picture, true).rectTransform.Place(0.5f, 1f, 0f, -20f, 300f, 300f);
        Image field = BerneoxUi.CreatePanel(upper, "Field", theme.Raised, 40f);
        field.raycastTarget = false;
        field.rectTransform.Row(350f, 170f, 90f, 90f);
        label = BerneoxUi.CreateText(field.transform, "Name", string.Empty, 104, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        label.rectTransform.Fill(20f, 0f, 20f, 0f);
        BerneoxUi.CreateText(upper, "Note", "Si quieres. Solo sirve para esta partida:\nno se guarda ni sale del teléfono.", 40, theme.Dim, TextAnchor.UpperCenter)
            .rectTransform.Row(546f, 110f);

        RectTransform board = BerneoxUi.CreateRect(room, "Keys");
        board.anchorMin = Vector2.zero;
        board.anchorMax = new Vector2(1f, 0f);
        board.offsetMin = new Vector2(Margin, 236f);
        board.offsetMax = new Vector2(-Margin, keys);
        RectTransform row = null;
        int place = 0;
        void Add(string name, int size, Action touch)
        {
            if (place % Columns == 0) row = BerneoxUi.CreateRect(board, "Row").Row(place / Columns * (KeyHeight + KeyGap), KeyHeight);
            Button key = BerneoxUi.CreateButton(row, name, theme.Raised, theme.Text, touch, size, 28f);
            ((RectTransform)key.transform).Column(place++ % Columns, Columns, KeyGap);
        }
        foreach (char letter in PairNames.Keys) Add(letter.ToString(), 64, () => Write(PairNames.Type(draft, letter)));
        Add("Tilde", 40, () => Write(PairNames.Accent(draft)));
        Add("Espacio", 40, () => Write(PairNames.Type(draft, ' ')));
        Add("Borrar", 40, () => Write(PairNames.Erase(draft)));

        Button ready = BerneoxUi.CreateButton(room, "Listo", theme.Accent, theme.OnAccent, () =>
        {
            Close();
            done(PairNames.Clean(draft));
        }, 52, 36f);
        RectTransform rect = (RectTransform)ready.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.offsetMin = new Vector2(Margin, 56f);
        rect.offsetMax = new Vector2(-Margin, 204f);
        Write(draft);
    }

    private void Write(string name)
    {
        draft = name;
        label.text = name.Length > 0 ? name : placeholder;
        label.color = name.Length > 0 ? theme.Text : theme.Dim.WithAlpha(0.6f);
    }
}
