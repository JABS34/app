using System;
using Berneox.Duels;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What the page shows first.</summary>
public enum DuelDoor
{
    /// <summary>All the ways of playing with a friend.</summary>
    Menu,
    /// <summary>A new room of the game in sight.</summary>
    Room,
    /// <summary>Where a code is written.</summary>
    Code
}

/// <summary>
/// Everything about playing with a friend: to write the code that they sent, to leave a mark for them, or to play both at
/// once. There are no names, no messages and no strangers: only whoever has the code comes in.
/// </summary>
public sealed class DuelPage : MonoBehaviour
{
    private const float Margin = 56f;
    private const float TokenSize = 132f;

    private static DuelPage open;

    private BerneoxTheme theme;
    private RectTransform safe, page;
    private Action<string> play;
    private BerneoxGame game;
    private CodePad pad;
    /// <summary>The page is that of a room, and this is what it says.</summary>
    private Text status;
    private DuelPhase shown;
    /// <summary>The player has written the code of a room and waits at the door.</summary>
    private bool isKnocking;
    /// <summary>It was opened from a game to do only one thing, and closes when that is over.</summary>
    private bool isDirect;

    public static bool IsOpen => open != null;

    /// <param name="game">The one that was in sight.</param>
    /// <param name="play">Goes straight into a game.</param>
    public static void Open(BerneoxTheme theme, BerneoxGame game, Action<string> play, DuelDoor door = DuelDoor.Menu)
    {
        if (open != null) return;
        RectTransform canvas = BerneoxUi.CreateCanvas("Duel Page", new Vector2(1080f, 1920f), 15);
        open = canvas.gameObject.AddComponent<DuelPage>();
        open.theme = theme;
        open.play = play;
        open.game = game.IsPlayable ? game : BerneoxCatalog.Games[0];
        Image cover = BerneoxUi.CreateImage(canvas, "Cover", null, theme.Background);
        cover.raycastTarget = true;
        cover.rectTransform.Fill();
        BerneoxUi.CreateImage(canvas, "Warm Light", BerneoxUi.Soft, BerneoxPalette.Flame.WithAlpha(BerneoxPreferences.DarkTheme ? 0.2f : 0.26f)).rectTransform.Place(0f, 1f, -460f, 420f, 1500f, 1500f);
        BerneoxUi.CreateImage(canvas, "Light", BerneoxUi.Soft, BerneoxPalette.Hex(0x3F7FA8).WithAlpha(BerneoxPreferences.DarkTheme ? 0.28f : 0.24f)).rectTransform.Place(1f, 0f, 520f, -420f, 1400f, 1400f);
        UiGrain.Add(canvas, theme.Text);
        open.safe = BerneoxUi.CreateSafeArea(canvas);
        open.isDirect = door != DuelDoor.Menu;
        if (door == DuelDoor.Code)
        {
            open.OpenPad();
            return;
        }
        if (door == DuelDoor.Room) open.OpenRoom();
        else open.DrawMenu();
        for (int i = 0; i < open.page.childCount; i++) UiMotion.Arrive((RectTransform)open.page.GetChild(i), 0f, -90f, 0.03f + 0.03f * i);
    }

    /// <summary>One step back, or out.</summary>
    /// <returns>False when it was not open.</returns>
    public static bool Back()
    {
        if (open == null) return false;
        if (open.pad != null) open.ClosePad();
        else if (open.status != null) open.CloseRoom();
        else Close();
        return true;
    }

    private static void Close()
    {
        if (open == null) return;
        Destroy(open.gameObject);
        open = null;
    }

    private void OnDestroy()
    {
        if (open == this) open = null;
    }

    private RectTransform NewPage(string title, Action back)
    {
        if (page != null) Destroy(page.gameObject);
        status = null;
        page = BerneoxUi.CreateRect(safe, "Page").Fill();
        Button button = BerneoxUi.MakeButton(BerneoxUi.CreateDisc(page, "Cerrar retos", "back", theme.Raised, theme.Text), back).Reaching();
        ((RectTransform)button.transform).Place(0f, 1f, Margin - 8f, -26f, 120f, 120f);
        BerneoxUi.CreateText(page, "Title", title, 92, theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(24f, 124f, 208f, Margin);
        return page;
    }

    // ---- The three ways --------------------------------------------------------------------

    private void DrawMenu()
    {
        NewPage("Retos", () => Close());
        // The two that run against each other in the games are also the ones who wait here.
        RectTransform faces = BerneoxUi.CreateRect(page, "Faces").Row(170f, 330f);
        AddFace(faces, DuelTrack.MyFace, -170f, BerneoxPalette.Flame, -8f);
        AddFace(faces, DuelTrack.TheirFace, 170f, BerneoxPalette.Hex(0x3F7FA8), 8f);
        BerneoxUi.CreateText(page, "Line", "Los dos juegan lo mismo. Gana quien lo haga mejor.", 42, theme.Text, TextAnchor.MiddleCenter).rectTransform.Row(510f, 60f, Margin, Margin);

        BerneoxUi.CreateText(page, "Which", "Reta a un amigo en…", 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(636f, 60f, Margin, Margin);
        RectTransform tokens = BerneoxUi.CreateRect(page, "Tokens").Row(716f, TokenSize, Margin, Margin);
        int count = BerneoxCatalog.Games.Count;
        for (int i = 0; i < count; i++)
        {
            BerneoxGame each = BerneoxCatalog.Games[i];
            bool active = each == game;
            float side = i / (count - 1f);
            Image token = BerneoxUi.CreateImage(tokens, each.Title, BerneoxUi.Circle, active ? theme.Selected : theme.Raised.WithAlpha(0.7f));
            token.rectTransform.Place(side, 0.5f, 0f, 0f, TokenSize, TokenSize);
            if (active) BerneoxUi.CreateImage(token.transform, "Rim", BerneoxUi.Ring, theme.Gold).rectTransform.Fill();
            float inset = active ? 14f : 22f;
            BerneoxUi.CreatePicture(token.transform, each.Picture, active, each.IsPlayable ? 1f : 0.4f).rectTransform.Fill(inset, inset, inset, inset);
            Button choose = BerneoxUi.MakeButton(token, () => Choose(each)).Reaching(8f);
            choose.interactable = each.IsPlayable;
        }
        bool isChess = game.Id == BerneoxDuels.IdOf(DuelGame.Chess);
        AddWay(880f, "Dejar mi marca", isChess ? "Cinco mates con tu marca. Tu amigo juega cuando quiera." : "Juega y envía el código. Tu amigo juega cuando quiera.", "next", () => Go(new Duel(DuelRole.Making, NewGame())));
        if (DuelLink.IsOffered)
        {
            bool works = DuelLink.IsConnected;
            Button both = AddWay(1080f, "Jugar los dos a la vez", works ? isChess ? "En línea: una partida, cada uno en su teléfono." : "En línea: crea una sala y pásale el código." : "En línea. Falta conectar el servidor: docs/EN_LINEA.md.", "wifi", OpenRoom);
            both.interactable = works;
        }

        Button write = BerneoxUi.CreateButton(page, "Escribir un código", theme.Accent, theme.OnAccent, OpenPad, 54, 40f);
        PlaceAtBottom((RectTransform)write.transform, 56f, 150f);
        ButtonShine.Add(write);
        RectTransform asked = BerneoxUi.CreateText(page, "Asked", "¿Te mandaron un reto?", 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform;
        PlaceAtBottom(asked, 224f, 60f);
    }

    private static void AddFace(RectTransform room, string picture, float x, Color color, float tilt)
    {
        Image disc = BerneoxUi.CreateImage(room, picture, BerneoxUi.Circle, color.WithAlpha(0.32f));
        disc.rectTransform.Place(0.5f, 0.5f, x, 0f, 300f, 300f);
        RectTransform face = BerneoxUi.CreatePicture(disc.transform, picture, true).rectTransform.Fill(18f, 18f, 18f, 18f);
        face.localRotation = Quaternion.Euler(0f, 0f, tilt);
    }

    private Button AddWay(float top, string title, string detail, string icon, Action touch)
    {
        Image row = BerneoxUi.CreatePanel(page, title, theme.Raised.WithAlpha(0.9f), 40f);
        row.rectTransform.Row(top, 180f, Margin, Margin);
        BerneoxUi.CreateText(row.transform, "Title", title, 48, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(26f, 62f, 40f, 140f);
        BerneoxUi.CreateText(row.transform, "Detail", detail, 36, theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(92f, 76f, 40f, 140f);
        BerneoxUi.CreateIcon(row.transform, icon, theme.Gold).rectTransform.Place(1f, 0.5f, -36f, 0f, 76f, 76f);
        return BerneoxUi.MakeButton(row, touch);
    }

    private static void PlaceAtBottom(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Margin, bottom);
        rect.offsetMax = new Vector2(-Margin, bottom + height);
    }

    private void Choose(BerneoxGame next)
    {
        if (next == game) return;
        game = next;
        DrawMenu();
    }

    private Challenge NewGame() => BerneoxDuels.New(BerneoxDuels.GameOf(game.Id));

    private void Go(Duel duel)
    {
        BerneoxDuels.Prepare(duel);
        Action<string> way = play;
        Close();
        way(BerneoxDuels.IdOf(duel.Game.Game));
    }

    // ---- With a code -----------------------------------------------------------------------

    private void OpenPad() => pad = CodePad.Open(safe, theme, isDirect ? (Action)ClosePad : null, duel => Go(new Duel(DuelRole.Answering, duel)), DuelLink.IsConnected ? Knock : (Action<string>)null);

    private void ClosePad()
    {
        if (isKnocking) DuelLink.Leave();
        isKnocking = false;
        if (isDirect)
        {
            Close();
            return;
        }
        pad.Close();
        pad = null;
    }

    private void Knock(string code)
    {
        if (isKnocking) return;
        isKnocking = true;
        DuelLink.Join(code);
    }

    // ---- A room ----------------------------------------------------------------------------

    private void OpenRoom()
    {
        DuelLink.Open(BerneoxDuels.NewTogether(BerneoxDuels.GameOf(game.Id)));
        DrawRoom();
    }

    private void CloseRoom()
    {
        DuelLink.Leave();
        if (isDirect) Close();
        else DrawMenu();
    }

    private void DrawRoom()
    {
        DuelRoom room = DuelLink.Room;
        shown = room.Phase;
        NewPage("A la vez", CloseRoom);
        string what = DuelWords.What(room.Game);
        BerneoxUi.CreateText(page, "What", what, what.Length > 36 ? 38 : 46, theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(156f, 62f, 208f, Margin);
        bool isOpen = shown == DuelPhase.Waiting, isLost = shown == DuelPhase.Lost;
        if (isOpen) DuelCard.AddCode(page, 270f, Margin, theme, room.Code, "Solo entra quien lo tenga");
        BerneoxUi.CreatePicture(page, DuelTrack.TheirFace, true).rectTransform.Place(0.5f, 0.5f, 0f, isOpen ? -150f : 120f, 380f, 380f);
        status = BerneoxUi.CreateText(page, "Status", isLost ? room.Problem : isOpen ? "Esperando a que entre tu amigo…" : "Preparando la sala…", 48, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        status.rectTransform.Place(0.5f, 0.5f, 0f, isOpen ? -400f : -150f, 960f, 130f);
        if (isLost) PlaceAtBottom((RectTransform)BerneoxUi.CreateButton(page, "Crear otra sala", theme.Accent, theme.OnAccent, OpenRoom, 52, 36f).transform, 56f, 148f);
        else if (isOpen) DuelCard.AddShare(page, theme, DuelWords.InviteToRoom(room.Code, room.Game), theme.Accent, theme.OnAccent, Margin, 56f);
    }

    private void Update()
    {
        DuelRoom room = DuelLink.Room;
        if (room == null || status == null && !isKnocking) return;
        if (room.Phase == DuelPhase.Meeting || room.Phase == DuelPhase.Counting)
        {
            Go(new Duel(DuelRole.Live, room.Game));
            return;
        }
        if (isKnocking)
        {
            if (room.Phase != DuelPhase.Lost) return;
            isKnocking = false;
            pad.Tell(room.Problem);
            DuelLink.Leave();
        }
        else if (room.Phase != shown) DrawRoom();
    }
}
