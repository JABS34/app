using Berneox.Chess;
using Berneox.Duels;
using Berneox.Progress;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The same table with a friend who is somewhere else, with their own phone. The rules of what both say to each other are
/// in <see cref="ChessMatch"/>; this only shows it.
/// </summary>
public sealed partial class ChessScreen
{
    private const string FarKey = "berneox.chess.far";
    private static readonly string[] FriendFloors = { "En este teléfono", "En línea" };

    private enum Line { Fine, Sending, Cut, Silent }

    /// <summary>What the button to play again says.</summary>
    private enum Rematch { None, Free, Asked, Waiting, Gone }

    private ChessMatch match;
    private bool isFar, ended;
    private Line line;
    private float unsettledAt;
    private int shownOffers;
    private Rematch rematch;
    private Button again;
    private Text againNote;

    protected override (string Icon, string Title, string Detail)[] MatchLines
    {
        get
        {
            DuelRoom room = DuelLink.Room;
            bool begins = room == null || ChessMatch.SideOf(room.Seat, room.Game.Seed, 0) == ChessSide.Light;
            return new[]
            {
                ("chess_pawn", begins ? "Te tocan las claras." : "Te tocan las oscuras.", begins ? "Empiezas tú. En la revancha cambian." : "Empieza tu amigo. En la revancha cambian."),
                ("clock", "Sin prisa: no hay reloj.", "Si se corta la conexión, la partida espera."),
                ("friends", "Aquí no hay pistas ni se deshace.", "Pero siempre se pueden ofrecer tablas.")
            };
        }
    }

    // ---- Start -----------------------------------------------------------------------------

    private void BuildFriend(RectTransform page, RectTransform panel)
    {
        bool far = isFar && DuelLink.IsConnected;
        AddPanelTitle(panel, "Con un amigo", string.Empty);
        AddPanelText(panel, far ? "Cada uno en su teléfono, desde donde estén. Crea una sala y envíale el código, o escribe el que te mandó."
            : "Juegan por turnos en este teléfono. Tras cada jugada el tablero gira hacia quien le toca, y pueden deshacer las que quieran.", 104f);
        if (DuelLink.IsConnected)
        {
            RectTransform floors = BerneoxUi.CreateRect(panel, "Where").Row(272f, 112f, 28f, 28f);
            AddFloor(floors, 0, "friends", far);
            AddFloor(floors, 1, "wifi", far);
        }
        if (!far)
        {
            AddActions(page, "Empezar", Begin);
            return;
        }
        AddActions(page, "Crear sala", () => OpenDoor(DuelDoor.Room), "Escribir un código", () => OpenDoor(DuelDoor.Code));
        AtBottom(panel, PanelBottom + 172f, PanelHeight);
        Room(WaysTop + WaysHeight + 20f, PanelBottom + PanelHeight + 192f);
    }

    private void AddFloor(RectTransform row, int column, string icon, bool far)
    {
        bool active = far == (column == 1);
        Image chip = BerneoxUi.CreatePanel(row, FriendFloors[column], active ? Theme.Selected : Theme.Background.WithAlpha(0.35f), 30f);
        chip.rectTransform.Column(column, 2, 16f);
        BerneoxUi.CreateIcon(chip.transform, icon, active ? Theme.Gold : Theme.Dim).rectTransform.Place(0f, 0.5f, 26f, 0f, 52f, 52f);
        BerneoxUi.CreateText(chip.transform, "Name", FriendFloors[column], 38, active ? Theme.Text : Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(94f, 0f, 60f, 0f);
        if (active) BerneoxUi.CreateIcon(chip.transform, "check", Theme.Highlight).rectTransform.Place(1f, 0.5f, -18f, 0f, 38f, 38f);
        BerneoxUi.MakeButton(chip, () =>
        {
            if (active) return;
            isFar = column == 1;
            PlayerPrefs.SetInt(FarKey, column);
            PlayerPrefs.Save();
            Refresh();
        });
    }

    // ---- The game --------------------------------------------------------------------------

    /// <summary>The room keeps the games one after the other: the first one is dealt here, and the rest by both.</summary>
    private ChessGame Sit()
    {
        if (match == null || match.Room != DuelLink.Room) match = new ChessMatch(DuelLink.Room);
        ended = false;
        line = Line.Fine;
        unsettledAt = -1f;
        return match.Game;
    }

    protected override void Animate() => Follow();
    protected override void Linger() => Follow();

    /// <summary>Hears the room all the time, also with the menu open and on the page of the results.</summary>
    private void Follow()
    {
        if (match == null) return;
        ChessNews news = match.Listen();
        if (news.HasFlag(ChessNews.Began))
        {
            BerneoxSound.Play(Sfx.Ember, 0.6f, 0f);
            PlayOn();
            return;
        }
        if (ended)
        {
            ShowRematch();
            return;
        }
        if (news.HasFlag(ChessNews.Moved) || news.HasFlag(ChessNews.Undone)) ShowTheirs(news.HasFlag(ChessNews.Moved));
        if (news.HasFlag(ChessNews.Ended))
        {
            EndMatch();
            return;
        }
        if (match.Room.Phase == DuelPhase.Lost)
        {
            // A checkmate that never got there is still one.
            if (game.IsOver) EndMatch();
            else GetUp();
            return;
        }
        if (news.HasFlag(ChessNews.Offered))
        {
            BerneoxSound.Play(Sfx.Ember, 0.6f, 0f);
            Tell("Tu amigo ofrece tablas. ¿Lo dejan aquí?", true);
        }
        else if (news.HasFlag(ChessNews.Declined) && !news.HasFlag(ChessNews.Moved)) Tell("Tu amigo prefiere seguir jugando", true);
        // What can be done about a draw changes also with what this phone says, once it gets there.
        int offers = (match.TheyOffer ? 1 : 0) + (match.IOffer ? 2 : 0) + (match.CanOffer ? 4 : 0);
        if (offers != shownOffers) RefreshTools();
        shownOffers = offers;
        TellLine();
    }

    /// <summary>The other one has moved, or the last move from here did not count.</summary>
    private void ShowTheirs(bool moved)
    {
        table.Drop(true);
        if (choosing) CloseChooser();
        Release();
        ChessPlayed? played = game.Played.Count > 0 ? game.Played[game.Played.Count - 1] : (ChessPlayed?)null;
        last = played?.Move ?? default;
        table.Show(game.Board);
        if (moved && played.HasValue && played.Value.Taken != ChessKind.None) BerneoxSound.Play(Sfx.Knock, 0.35f);
        if (moved && !game.IsOver) BerneoxSound.Play(Sfx.Tick, game.Board.IsInCheck ? 0.7f : 0.35f, 0f);
        TellTurn();
        Light();
    }

    /// <summary>How the line between the two phones is, under the name of whoever plays.</summary>
    private void TellLine()
    {
        if (match.IsSettled) unsettledAt = -1f;
        else if (unsettledAt < 0f) unsettledAt = Time.unscaledTime;
        Line now = match.Room.IsShaky ? Line.Cut : match.Room.TheyAreGone ? Line.Silent : unsettledAt >= 0f && Time.unscaledTime > unsettledAt + 2.5f ? Line.Sending : Line.Fine;
        if (now == line) return;
        line = now;
        TellAhead();
    }

    private string LineNote => line == Line.Cut ? "Sin conexión: la partida te espera" : line == Line.Silent ? "Tu amigo no da señales por ahora" : line == Line.Sending ? "Enviando tu jugada…" : null;

    private void EndMatch()
    {
        ended = true;
        CloseDialogs();
        if (choosing) CloseChooser();
        table.Drop(true);
        Release();
        bool mate = game.End == ChessEnd.Checkmate;
        heading.text = MatchTitle();
        Tell(HowItEnded(), true);
        if (mate || game.End == ChessEnd.GivenUp) table.Fell(game.Board.KingOf(ChessBoard.Against(game.Winner.Value)));
        BerneoxSound.Play(game.HasWon ? Sfx.LevelWon : game.Winner == null ? Sfx.HordeCleared : Sfx.TimeUp, 0.7f, 0f);
        Light();
        RefreshTools();
        Write();
        Finish(mate ? 2.6f : 2f);
    }

    private string MatchTitle() => game.HasWon ? "¡Ganaste!" : game.Winner == null ? "Tablas" : "Gana tu amigo";
    private string HowItEnded() => game.End != ChessEnd.GivenUp ? ChessWords.Why(game.End) : game.HasWon ? "Tu amigo se rindió" : "Te rendiste";

    /// <summary>The room is not there any more, with the game halfway.</summary>
    private void GetUp()
    {
        string why = match.Room.Problem;
        match = null;
        CloseDialogs();
        if (choosing) CloseChooser();
        table.Drop(true);
        Release();
        ShowLost(why, "Se cerró la sala");
    }

    // ---- What there is to say ----------------------------------------------------------------

    private void AddMatchTools()
    {
        if (game.IsOver) return;
        if (match.TheyOffer)
        {
            AddTool(0, 2, "check", "Aceptar tablas", string.Empty, true, () => AnswerDraw(true));
            AddTool(1, 2, "close", "Seguir jugando", string.Empty, true, () => AnswerDraw(false));
            return;
        }
        AddTool(0, 2, "friends", match.IOffer ? "Tablas ofrecidas" : "Ofrecer tablas", string.Empty, match.CanOffer, OfferDraw);
        AddTool(1, 2, "flag", "Rendirse", string.Empty, true, () => Ask("¿Rendirte?", "Sí, me rindo", "Tu amigo gana esta partida. Después pueden jugar la revancha.", () =>
        {
            CloseDialogs();
            if (match == null || game.IsOver) return;
            match.Resign();
            Tell("Te rindes…", false);
        }));
    }

    private void OfferDraw()
    {
        if (!match.CanOffer)
        {
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            return;
        }
        match.OfferDraw();
        Tell("Le ofreces tablas a tu amigo", true);
        RefreshTools();
    }

    private void AnswerDraw(bool accepts)
    {
        if (!match.TheyOffer) return;
        match.AnswerDraw(accepts);
        Tell(accepts ? "Aceptas las tablas…" : "La partida sigue", false);
    }

    // ---- Afterwards ------------------------------------------------------------------------

    /// <param name="note">The line that says how it ended. What the friend does afterwards takes its place.</param>
    private void AddRematch(RectTransform page, Text note)
    {
        againNote = note;
        again = AddActions(page, "Revancha", () =>
        {
            if (match == null || !match.CanPlayAgain)
            {
                Refresh();
                return;
            }
            match.AskAgain();
            ShowRematch();
        }, "Volver al inicio", Leave);
        rematch = Rematch.None;
        ShowRematch();
    }

    private void ShowRematch()
    {
        if (again == null) return;
        Rematch now = !match.CanPlayAgain ? Rematch.Gone : match.IWantAgain ? Rematch.Waiting : match.TheyWantAgain ? Rematch.Asked : Rematch.Free;
        if (now == rematch) return;
        rematch = now;
        again.GetComponentInChildren<Text>().text = now == Rematch.Gone ? "Jugar de otra forma" : now == Rematch.Asked ? "Aceptar la revancha" : now == Rematch.Waiting ? "Esperando a tu amigo…" : "Revancha";
        again.interactable = now != Rematch.Waiting;
        againNote.text = now == Rematch.Gone ? match.Room.TheyLeft ? "Tu amigo ya se fue." : "La sala se cerró." : now == Rematch.Asked ? "¡Tu amigo quiere la revancha!" : HowItEnded();
        if (now != Rematch.Asked) return;
        BerneoxSound.Play(Sfx.Ember, 0.6f, 0f);
        UiMotion.Beat(againNote.rectTransform, 0.1f);
    }
}
