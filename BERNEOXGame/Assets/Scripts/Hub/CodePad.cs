using System;
using Berneox.Duels;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Where a code is written: twelve letters of a challenge or six of a room. It has only the letters that the codes use, and
/// it says what is behind a code before anybody plays it.
/// </summary>
public sealed class CodePad : MonoBehaviour
{
    private const float Margin = 56f;
    private const int Columns = 7;
    private const float KeyHeight = 128f, KeyGap = 12f;

    private BerneoxTheme theme;
    private Text label, title, detail;
    private Button go;
    private Text goLabel;
    private string draft = string.Empty;
    private Action closed;
    private Action<Challenge> play;
    private Action<string> enter;
    /// <summary>What was just tried and why it did not work. Any letter takes it away.</summary>
    private string problem;

    /// <param name="page">It covers this page until it is closed.</param>
    /// <param name="closed">What its way back does. Without it, it only closes.</param>
    /// <param name="play">Receives a challenge that can be played.</param>
    /// <param name="enter">Receives the code of a room, or null when nobody can play online.</param>
    public static CodePad Open(RectTransform page, BerneoxTheme theme, Action closed, Action<Challenge> play, Action<string> enter)
    {
        Image cover = BerneoxUi.CreatePanel(page, "Code Pad", theme.Background, 0f);
        // Beyond the safe area on purpose, as the dialogs do.
        cover.rectTransform.Fill(-200f, -400f, -200f, -400f);
        CodePad pad = cover.gameObject.AddComponent<CodePad>();
        pad.theme = theme;
        pad.closed = closed;
        pad.play = play;
        pad.enter = enter;
        RectTransform room = BerneoxUi.CreateRect(cover.transform, "Room").Fill(200f, 400f, 200f, 400f);
        pad.Build(room);
        UiMotion.Slide(room, 0f, -120f);
        return pad;
    }

    public void Close() => Destroy(gameObject);

    private void Build(RectTransform room)
    {
        BerneoxUi.MakeButton(BerneoxUi.CreateDisc(room, "Cerrar", "back", theme.Raised, theme.Text), closed ?? Close).Reaching();
        ((RectTransform)room.Find("Cerrar")).Place(0f, 1f, Margin - 8f, -30f, 112f, 112f);
        BerneoxUi.CreateText(room, "Title", "Escribe el código", 92, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 200f, Margin);

        int rows = ChallengeCode.Letters.Length / Columns + 1;
        float keys = rows * (KeyHeight + KeyGap) + 236f;
        // What is above the letters takes the height that they leave, whatever the phone.
        RectTransform upper = BerneoxUi.CreateRect(BerneoxUi.CreateRect(room, "Upper").Fill(Margin, 160f, Margin, keys), "Middle").Place(0.5f, 0.5f, 0f, 0f, 1080f - Margin * 2f, 640f);
        Image field = BerneoxUi.CreatePanel(upper, "Field", theme.Raised, 40f);
        field.raycastTarget = false;
        field.rectTransform.Row(20f, 180f);
        label = BerneoxUi.CreateText(field.transform, "Letters", string.Empty, 84, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        label.rectTransform.Fill(20f, 0f, 20f, 0f);
        title = BerneoxUi.CreateText(upper, "What", string.Empty, 50, theme.Text, TextAnchor.LowerCenter, UiWeight.SemiBold);
        title.rectTransform.Row(230f, 130f);
        detail = BerneoxUi.CreateText(upper, "Goal", string.Empty, 42, theme.Highlight, TextAnchor.UpperCenter);
        detail.rectTransform.Row(376f, 170f);

        RectTransform board = BerneoxUi.CreateRect(room, "Keys");
        board.anchorMin = Vector2.zero;
        board.anchorMax = new Vector2(1f, 0f);
        board.offsetMin = new Vector2(Margin, 236f);
        board.offsetMax = new Vector2(-Margin, keys);
        RectTransform row = null;
        for (int i = 0; i < ChallengeCode.Letters.Length; i++)
        {
            if (i % Columns == 0) row = BerneoxUi.CreateRect(board, "Row").Row(i / Columns * (KeyHeight + KeyGap), KeyHeight);
            char letter = ChallengeCode.Letters[i];
            Button key = BerneoxUi.CreateButton(row, letter.ToString(), theme.Raised, theme.Text, () => Write(ChallengeCode.Clean(draft + letter)), 60, 28f);
            ((RectTransform)key.transform).Column(i % Columns, Columns, KeyGap);
        }
        row = BerneoxUi.CreateRect(board, "Row").Row((rows - 1) * (KeyHeight + KeyGap), KeyHeight);
        ((RectTransform)BerneoxUi.CreateButton(row, "Pegar", theme.Selected, theme.Text, Paste, 44, 28f).transform).Column(0, 2, KeyGap);
        ((RectTransform)BerneoxUi.CreateButton(row, "Borrar", theme.Selected, theme.Text, () => Write(draft.Length == 0 ? draft : draft.Substring(0, draft.Length - 1)), 44, 28f).transform).Column(1, 2, KeyGap);

        go = BerneoxUi.CreateButton(room, "Empezar", theme.Accent, theme.OnAccent, Go, 52, 36f);
        goLabel = go.GetComponentInChildren<Text>();
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.offsetMin = new Vector2(Margin, 56f);
        rect.offsetMax = new Vector2(-Margin, 204f);
        Write(string.Empty);
    }

    /// <summary>The whole message can be copied: the code is looked for in it.</summary>
    private void Paste()
    {
        if (ChallengeCode.Find(BerneoxDuels.Paste(), out string code) != CodeKind.None)
        {
            Write(code);
            return;
        }
        BerneoxSound.Play(Sfx.Denied, 0.5f);
        Show(null, "No hay ningún código copiado.", "Copia el mensaje de tu amigo y vuelve a tocar «Pegar».", false);
    }

    private void Write(string letters)
    {
        draft = letters;
        problem = null;
        Look();
    }

    /// <summary>A room could not be entered.</summary>
    public void Tell(string why)
    {
        problem = why;
        BerneoxSound.Play(Sfx.Denied, 0.5f);
        Look();
    }

    private void Look()
    {
        if (problem != null) Show(null, "No se pudo entrar", problem, false);
        else if (draft.Length == ChallengeCode.Length)
        {
            if (!ChallengeCode.TryRead(draft, out Challenge duel)) Show(null, "Ese código no existe", "Alguna letra no es la que era. Revísalas.", false);
            else
            {
                string wrong = BerneoxDuels.ProblemOf(duel);
                Show("Empezar", DuelWords.What(duel), wrong ?? DuelWords.Goal(duel), wrong == null);
            }
        }
        else if (draft.Length == ChallengeCode.RoomLength && enter != null) Show("Entrar en la sala", "¿Es el código de una sala?", "Tu amigo te está esperando ahora mismo.\nSi es un reto, sigue escribiendo.", true);
        else Show(null, "Es el que te mandó tu amigo", enter == null ? "Los retos tienen 12 letras." : "Los retos tienen 12 letras y las salas, 6.", false);
    }

    private void Show(string action, string what, string more, bool ready)
    {
        label.text = draft.Length > 0 ? ChallengeCode.Show(draft) : "– – –";
        label.color = draft.Length > 0 ? theme.Text : theme.Dim.WithAlpha(0.6f);
        title.text = what;
        detail.text = more;
        go.interactable = ready;
        go.targetGraphic.color = ready ? theme.Accent : theme.Raised;
        goLabel.color = ready ? theme.OnAccent : theme.Dim;
        goLabel.text = action ?? "Empezar";
    }

    private void Go()
    {
        if (draft.Length == ChallengeCode.RoomLength) enter?.Invoke(draft);
        else if (ChallengeCode.TryRead(draft, out Challenge duel)) play(duel);
    }
}
