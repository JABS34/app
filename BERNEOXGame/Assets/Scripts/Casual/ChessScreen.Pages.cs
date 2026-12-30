using System;
using Berneox.Chess;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The pages of chess: who to play with, the desk under the board and how it ended.</summary>
public sealed partial class ChessScreen
{
    private const float PanelBottom = 234f, PanelHeight = 404f, WaysTop = 178f, WaysHeight = 112f;
    private const float DeskHeight = 392f;
    private static readonly string[] WayNames = { "Rivales", "Mates", "Con un amigo" };
    private static readonly ChessKind[] Crowns = { ChessKind.Queen, ChessKind.Knight, ChessKind.Rook, ChessKind.Bishop };
    private static readonly string[] Icons = { null, "chess_pawn", "game_chess", "chess_bishop", "chess_rook", "chess_queen", "chess_king" };

    private Text heading, detail, message;
    private RectTransform tools, chooser;
    private Image[] dots;
    private bool choosing;

    // ---- Start ---------------------------------------------------------------------------------

    protected override void BuildStart(RectTransform page)
    {
        run = null;
        game = null;
        match = null;
        StopThinking();
        ShowTable();
        // Three ways, in a row of tabs.
        RectTransform tabs = BerneoxUi.CreatePanel(page, "Ways", Theme.Raised.WithAlpha(Glass), WaysHeight * 0.5f).rectTransform.Row(WaysTop, WaysHeight, Margin, Margin);
        for (int i = 0; i < WayNames.Length; i++)
        {
            ChessWay each = (ChessWay)i;
            bool active = each == way;
            Image tab = BerneoxUi.CreatePanel(tabs, WayNames[i], active ? Theme.Selected : Color.clear, WaysHeight * 0.5f);
            tab.rectTransform.Column(i, WayNames.Length, 0f);
            BerneoxUi.CreateText(tab.transform, "Name", WayNames[i], 44, active ? Theme.Text : Theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
            if (active) BerneoxUi.CreatePanel(tab.transform, "Here", Theme.Gold, 4f).rectTransform.Place(0.5f, 0f, 0f, 10f, 56f, 8f);
            BerneoxUi.MakeButton(tab, () =>
            {
                if (each == way) return;
                way = each;
                PlayerPrefs.SetInt(WayKey, (int)each);
                PlayerPrefs.Save();
                Refresh();
            });
        }
        Image panel = BerneoxUi.CreatePanel(page, "Panel", Theme.Raised.WithAlpha(Glass), 40f);
        AtBottom(panel.rectTransform, PanelBottom, PanelHeight);
        Room(WaysTop + WaysHeight + 20f, PanelBottom + PanelHeight + 20f);
        if (way == ChessWay.Rival) BuildRival(page, panel.rectTransform);
        else if (way == ChessWay.Mates)
        {
            ChessRecords records = LoadRecords();
            AddPanelTitle(panel.rectTransform, "Cinco mates", records.bestRun > 0 ? "Récord: " + records.bestRun : string.Empty);
            AddPanelText(panel.rectTransform, "Juegas con las claras y ellas ganan siempre: encuentra cómo. Los dos primeros se resuelven en una jugada, y el último en tres. Fallar o pedir una pista quita puntos.", 104f);
            AddActions(page, "Empezar", Begin);
        }
        else BuildFriend(page, panel.rectTransform);
    }

    private void BuildRival(RectTransform page, RectTransform panel)
    {
        ChessRecords records = LoadRecords();
        ChessRival one = ChessRivals.All[rival];
        int won = records.wins[rival];
        AddPanelTitle(panel, one.Name, won == 0 ? string.Empty : won == 1 ? "1 victoria" : won + " victorias");
        BerneoxUi.CreateText(panel, "Detail", one.Detail, 38, Theme.Dim).rectTransform.Row(90f, 50f, 40f, 40f);
        // From the easiest to the hardest: each one can be touched, and shows whether it has been beaten.
        RectTransform row = BerneoxUi.CreateRect(panel, "Rivals").Row(148f, 112f, 28f, 28f);
        for (int i = 0; i < ChessRivals.Count; i++)
        {
            int each = i;
            Image spot = BerneoxUi.CreatePanel(row, ChessRivals.All[i].Name, i == rival ? Theme.Selected : Color.clear, 26f);
            spot.rectTransform.Column(i, ChessRivals.Count, 12f);
            bool crown = records.crowns[i] > 0, beatenBefore = records.wins[i] > 0;
            BerneoxUi.CreateIcon(spot.transform, crown ? "memory_crown" : beatenBefore ? "check" : Icons[i + 1], crown ? Theme.Gold : beatenBefore ? Theme.Good : i == rival ? Theme.Text : Theme.Dim)
                .rectTransform.Place(0.5f, 0.5f, 0f, 0f, 58f, 58f);
            BerneoxUi.MakeButton(spot, () => Meet(each));
        }
        RectTransform sides = BerneoxUi.CreateRect(panel, "Sides").Row(272f, 112f, 28f, 28f);
        AddSide(sides, 0, ChessSide.Light, "Claras");
        AddSide(sides, 1, ChessSide.Dark, "Oscuras");
        AddArrow(page, "back", 0f, -1);
        AddArrow(page, "next", 1f, 1);

        ChessGame left = LoadMemo();
        if (left != null && IndexOf(left.Rival) == rival)
            AddActions(page, "Seguir la partida", () =>
            {
                resuming = true;
                side = left.Mine;
                Begin();
            }, "Empezar otra", Begin);
        else AddActions(page, "Jugar", Begin);
        if (left != null && IndexOf(left.Rival) == rival)
        {
            // There are two buttons under it.
            AtBottom(panel, PanelBottom + 172f, PanelHeight);
            Room(WaysTop + WaysHeight + 20f, PanelBottom + PanelHeight + 192f);
        }
    }

    private void Meet(int next)
    {
        if (next == rival) return;
        rival = next;
        Refresh();
        table.Feel(ChessFeeling.Glad);
    }

    private void AddArrow(RectTransform page, string icon, float edge, int step)
    {
        int next = rival + step;
        if (next < 0 || next >= ChessRivals.Count) return;
        Image disc = BerneoxUi.CreateDisc(page, step < 0 ? "Anterior" : "Siguiente rival", icon, Theme.Raised, Theme.Text);
        disc.rectTransform.Place(edge, 1f, edge == 0f ? Margin : -Margin, -(WaysTop + WaysHeight + 130f), 116f, 116f);
        BerneoxUi.MakeButton(disc, () => Meet(next)).Reaching();
    }

    private void AddSide(RectTransform row, int column, ChessSide each, string name)
    {
        bool active = side == each;
        Image chip = BerneoxUi.CreatePanel(row, name, active ? Theme.Selected : Theme.Background.WithAlpha(0.35f), 30f);
        chip.rectTransform.Column(column, 2, 16f);
        BerneoxUi.CreateIcon(chip.transform, "chess_pawn", each == ChessSide.Light ? BerneoxPalette.Hex(0xF1E8D8) : BerneoxPalette.Hex(0x4A3A34)).rectTransform.Place(0f, 0.5f, 30f, 0f, 56f, 56f);
        BerneoxUi.CreateText(chip.transform, "Name", name, 42, active ? Theme.Text : Theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(104f, 0f, 70f, 0f);
        if (active) BerneoxUi.CreateIcon(chip.transform, "check", Theme.Highlight).rectTransform.Place(1f, 0.5f, -24f, 0f, 44f, 44f);
        BerneoxUi.MakeButton(chip, () =>
        {
            if (side == each) return;
            side = each;
            PlayerPrefs.SetInt(SideKey, each == ChessSide.Dark ? 1 : 0);
            PlayerPrefs.Save();
            Refresh();
        });
    }

    private void AddPanelTitle(RectTransform panel, string title, string right)
    {
        BerneoxUi.CreateText(panel, "Title", title, 62, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(20f, 76f, 40f, 330f);
        BerneoxUi.CreateText(panel, "Right", right, 38, Theme.Highlight, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Row(24f, 72f, 520f, 40f);
    }

    private void AddPanelText(RectTransform panel, string text, float top) =>
        BerneoxUi.CreateText(panel, "Text", text, 40, Theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(top, 250f, 40f, 40f);

    private static void AtBottom(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Margin, bottom);
        rect.offsetMax = new Vector2(-Margin, bottom + height);
    }

    /// <summary>What there is on the table while nobody plays.</summary>
    private void ShowTable()
    {
        if (table == null) return;
        table.IsPlaying = false;
        table.Seat(way == ChessWay.Rival ? rival : -1);
        table.Turn(way == ChessWay.Rival ? side : ChessSide.Light, false);
        table.Show(way == ChessWay.Mates && Bank.Count > 0 ? new ChessBoard(Bank[0].Position) : new ChessBoard(), true);
        table.Light(ChessSquare.None, null, default, ChessSquare.None, default);
        table.Feel(ChessFeeling.Calm);
    }

    /// <summary>The page leaves this room for the table: units from its upper edge and from the lower one.</summary>
    private void Room(float top, float bottom)
    {
        if (table == null)
        {
            wantedTop = top;
            wantedBottom = bottom;
            return;
        }
        Rect safe = Screen.safeArea;
        // The reference of the pages always fits whole in the screen.
        float unit = Mathf.Max(1080f / Screen.width, 1920f / Screen.height), tall = Screen.height * unit;
        table.Fit(2f * (safe.yMin * unit + bottom) / tall - 1f, 1f - 2f * ((Screen.height - safe.yMax) * unit + top) / tall);
    }

    private float wantedTop = WaysTop + WaysHeight + 20f, wantedBottom = PanelBottom + PanelHeight + 20f;

    protected override void Start()
    {
        // The first page was drawn before there was a table.
        Room(wantedTop, wantedBottom);
        base.Start();
    }

    // ---- The desk under the board ----------------------------------------------------------------

    private void BuildDesk(RectTransform page)
    {
        Image touch = BerneoxUi.CreateImage(page, "Board", null, Color.clear);
        touch.raycastTarget = true;
        touch.rectTransform.Fill(-60f, 160f, -60f, DeskHeight);
        touch.transform.SetAsFirstSibling();
        ChessTouch finger = touch.gameObject.AddComponent<ChessTouch>();
        finger.Down += Press;
        finger.Moved += Carry;
        finger.Up += Lift;

        heading = BerneoxUi.CreateText(page, "Heading", string.Empty, 60, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display);
        heading.rectTransform.Row(30f, 72f, Margin, 200f);
        detail = BerneoxUi.CreateText(page, "Detail", string.Empty, 38, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        detail.rectTransform.Row(100f, 52f, Margin, 200f);
        dots = null;
        if (run != null)
        {
            dots = new Image[run.Count];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = BerneoxUi.CreatePanel(page, "Dot", Theme.Selected, 9f);
                dots[i].raycastTarget = false;
                dots[i].rectTransform.Place(1f, 1f, -210f - (dots.Length - 1 - i) * 40f, -58f, 28f, 18f);
            }
        }

        Image panel = BerneoxUi.CreatePanel(page, "Message", Theme.Raised.WithAlpha(Glass), 36f);
        panel.raycastTarget = false;
        AtBottom(panel.rectTransform, 228f, 128f);
        message = BerneoxUi.CreateText(panel.transform, "Text", string.Empty, 42, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        message.rectTransform.Fill(28f, 0f, 28f, 0f);
        tools = BerneoxUi.CreateRect(page, "Tools");
        AtBottom(tools, 56f, 148f);
        chooser = null;
        Room(170f, DeskHeight);
        RefreshTools();
    }

    private void Tell(string text, bool stands)
    {
        if (message == null) return;
        message.text = BerneoxUi.Together(text);
        message.fontSize = text.Length > 74 ? 34 : text.Length > 40 ? 38 : 42;
        if (stands) UiMotion.Beat(message.rectTransform, 0.06f, 0.24f);
    }

    /// <summary>The last move in words, and whose turn it is.</summary>
    private void TellTurn()
    {
        ChessPlayed? played = game.Played.Count > 0 ? game.Played[game.Played.Count - 1] : (ChessPlayed?)null;
        heading.text = match != null ? game.IsMyTurn ? "Tu turno" : "Juega tu amigo" : game.IsFriendly ? "Juegan las " + ChessWords.SideName(game.Board.Turn) : game.Rival.Name;
        TellAhead();
        string danger = game.Board.IsInCheck ? "¡Jaque! " : string.Empty;
        if (!played.HasValue) Tell(game.IsMyTurn ? "Empiezas tú: toca una pieza" : match != null ? "Empieza tu amigo" : "Empieza tu rival", false);
        else if (match != null || game.IsFriendly || played.Value.Side != game.Mine) Tell(danger + ChessWords.Tell(played.Value), danger.Length > 0);
    }

    /// <summary>The worth of what each one has taken, unless there is something more urgent to say.</summary>
    private void TellAhead()
    {
        int ahead = game.Ahead(game.IsFriendly ? game.Board.Turn : game.Mine);
        string note = match == null ? null : LineNote;
        detail.text = note ?? (ahead == 0 ? game.IsFriendly || game.Played.Count == 0 ? string.Empty : "Van iguales" : ahead > 0 ? "+" + ahead + " a tu favor" : "+" + -ahead + " en contra");
    }

    private void TellProblem()
    {
        heading.text = "Mate en " + run.Problem.Moves;
        detail.text = run.Score == 0 ? "Problema " + (run.Index + 1) + " de " + run.Count : run.Score + " puntos";
        Tell(run.Problem.Moves == 1 ? "Mueves una vez y no hay salida" : "Gana en " + run.Problem.Moves + " jugadas, haga lo que haga", false);
        for (int i = 0; i < dots.Length; i++) dots[i].color = i == run.Index ? Theme.Gold : i < run.Index ? Theme.Highlight : Theme.Selected;
    }

    private void RefreshTools()
    {
        if (tools == null) return;
        for (int i = tools.childCount - 1; i >= 0; i--) Destroy(tools.GetChild(i).gameObject);
        if (run != null)
        {
            detail.text = run.Score == 0 ? "Problema " + (run.Index + 1) + " de " + run.Count : run.Score + " puntos";
            if (run.Phase == MatePhase.Solved || run.Phase == MatePhase.Shown)
            {
                if (IsThinking || run.Board.HasMoves) return;
                Button next = BerneoxUi.CreateButton(tools, run.Index + 1 == run.Count ? "Ver resultado" : "Siguiente", Theme.Accent, Theme.OnAccent, NextProblem, 52, 36f);
                ((RectTransform)next.transform).Fill();
                ButtonShine.Add(next);
                return;
            }
            AddTool(0, 2, "hint", run.HasHint ? "Ver la pista" : "Pista", run.HasHint ? string.Empty : "−" + MateRun.HintCost, CanMove, AskForHint);
            AddTool(1, 2, "heart", run.TriesLeft == 1 ? "1 intento" : run.TriesLeft + " intentos", string.Empty, true, null);
            return;
        }
        if (match != null) AddMatchTools();
        else if (game.IsFriendly) AddTool(0, 1, "undo", "Deshacer", string.Empty, game.CanRegret, TakeBack);
        else
        {
            AddTool(0, 2, "hint", "Pista", game.HintsLeft.ToString(), CanMove && game.HintsLeft > 0, AskForHint);
            AddTool(1, 2, "undo", "Deshacer", game.RegretsLeft.ToString(), !IsThinking && game.CanRegret, TakeBack);
        }
    }

    private void AddTool(int column, int count, string icon, string name, string left, bool ready, Action act)
    {
        Image tile = BerneoxUi.CreatePanel(tools, name, act == null ? Color.clear : Theme.Raised.WithAlpha(ready ? 1f : 0.55f), 36f);
        tile.rectTransform.Column(column, count, 24f);
        Color ink = act == null || ready ? Theme.Text : Theme.Dim;
        BerneoxUi.CreateIcon(tile.transform, icon, act == null ? BerneoxPalette.Ember : ready ? Theme.Gold : Theme.Dim).rectTransform.Place(0f, 0.5f, 40f, 0f, 68f, 68f);
        BerneoxUi.CreateText(tile.transform, "Name", name, 44, ink, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Fill(130f, 0f, 70f, 0f);
        BerneoxUi.CreateText(tile.transform, "Left", left, 42, Theme.Highlight, TextAnchor.MiddleRight, UiWeight.SemiBold).rectTransform.Fill(200f, 0f, 36f, 0f);
        if (act != null) BerneoxUi.MakeButton(tile, act);
        else tile.raycastTarget = false;
    }

    /// <summary>A pawn has got to the end: what it turns into.</summary>
    private void AskForCrown(Action<ChessKind> choose)
    {
        choosing = true;
        Image panel = BerneoxUi.CreatePanel(tools.parent, "Crown", Theme.Raised, 40f);
        chooser = panel.rectTransform;
        AtBottom(chooser, 56f, 320f);
        BerneoxUi.CreateText(chooser, "Title", "¿En qué se convierte?", 46, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(16f, 70f);
        RectTransform row = BerneoxUi.CreateRect(chooser, "Row").Row(98f, 196f, 24f, 24f);
        for (int i = 0; i < Crowns.Length; i++)
        {
            ChessKind each = Crowns[i];
            string name = ChessWords.Name(each);
            name = char.ToUpperInvariant(name[0]) + name.Substring(1);
            Image tile = BerneoxUi.CreatePanel(row, name, i == 0 ? Theme.Accent : Theme.Selected, 32f);
            tile.rectTransform.Column(i, Crowns.Length, 16f);
            Color ink = i == 0 ? Theme.OnAccent : Theme.Text;
            BerneoxUi.CreateIcon(tile.transform, Icons[(int)each], ink).rectTransform.Place(0.5f, 1f, 0f, -20f, 108f, 108f);
            BerneoxUi.CreateText(tile.transform, "Name", name, 38, ink, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(136f, 50f);
            BerneoxUi.MakeButton(tile, () =>
            {
                CloseChooser();
                choose(each);
            });
        }
        UiMotion.Pop(chooser, 0f, 0.24f);
    }

    private void CloseChooser()
    {
        choosing = false;
        if (chooser != null) Destroy(chooser.gameObject);
        chooser = null;
    }

    protected override bool CloseInside()
    {
        if (!choosing) return false;
        CloseChooser();
        Release();
        table.Show(Board);
        Light();
        return true;
    }

    // ---- Results -------------------------------------------------------------------------------

    protected override void BuildResults(RectTransform page)
    {
        const float height = 640f, bottom = 404f;
        table.Rest();
        Image panel = BerneoxUi.CreatePanel(page, "Panel", Theme.Background.WithAlpha(0.88f), 44f);
        AtBottom(panel.rectTransform, bottom, height);
        Room(170f, bottom + height + 16f);
        ChessRecords records = LoadRecords();
        string title, why;
        if (run != null)
        {
            title = run.Score + (run.Score == 1 ? " punto" : " puntos");
            why = GoneOn + (run.Solved == run.Count ? "Los cinco, resueltos." : run.Solved == 0 ? "Esta vez se escaparon los cinco." : "Resolviste " + run.Solved + " de " + run.Count + ".");
        }
        else
        {
            title = match != null ? MatchTitle() : game.IsFriendly ? game.Winner == null ? "Tablas" : "Ganan las " + ChessWords.SideName(game.Winner.Value) : game.HasWon ? "¡Ganaste!" : game.Winner == null ? "Tablas" : "Gana el " + game.Rival.Name;
            why = GoneOn + (beaten.HasFlag(ChessRecordKind.Crown) ? "Sin pistas ni deshacer: te llevas su corona." : beaten.HasFlag(ChessRecordKind.Rival) ? "Es tu primera victoria contra el " + game.Rival.Name + "." : match != null ? HowItEnded() : ChessWords.Why(game.End));
        }
        BerneoxUi.CreateText(page, "Title", title, title.Length > 16 ? 76 : 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(30f, 124f, Margin, Margin);
        Text note = BerneoxUi.CreateText(panel.transform, "Why", why, why.Length > 46 ? 36 : 40, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        note.rectTransform.Row(20f, 72f, 30f, 30f);
        RectTransform upper = BerneoxUi.CreateRect(panel.transform, "Upper").Row(104f, 192f, 30f, 30f), lower = BerneoxUi.CreateRect(panel.transform, "Lower").Row(316f, 192f, 30f, 30f);
        if (run != null)
        {
            AddFigure(upper, 0, run.Solved + " de " + run.Count, "Mates resueltos", false);
            AddFigure(upper, 1, records.bestRun.ToString(), "Tu mejor marca", beaten.HasFlag(ChessRecordKind.Score));
            AddFigure(lower, 0, run.BestStreak.ToString(), "Seguidos a la primera", beaten.HasFlag(ChessRecordKind.Streak));
            AddFigure(lower, 1, records.matesSolved.ToString(), "Mates en total", false);
        }
        else if (game.IsFriendly)
        {
            AddFigure(upper, 0, ((game.Played.Count + 1) / 2).ToString(), "Jugadas", false);
            AddFigure(upper, 1, game.TakenBy(ChessSide.Light).Count + " y " + game.TakenBy(ChessSide.Dark).Count, "Piezas comidas", false);
        }
        else if (match != null)
        {
            AddFigure(upper, 0, match.MyWins.ToString(), match.MyWins == 1 ? "Ganada por ti" : "Ganadas por ti", false);
            AddFigure(upper, 1, match.TheirWins.ToString(), match.TheirWins == 1 ? "Ganada por tu amigo" : "Ganadas por tu amigo", false);
            AddFigure(lower, 0, ((game.Played.Count + 1) / 2).ToString(), "Jugadas", false);
            AddFigure(lower, 1, game.TakenBy(game.Mine).Count.ToString(), "Piezas comidas", false);
        }
        else
        {
            int place = IndexOf(game.Rival);
            AddFigure(upper, 0, ((game.Played.Count + 1) / 2).ToString(), "Jugadas", false);
            AddFigure(upper, 1, game.TakenBy(game.Mine).Count.ToString(), "Piezas comidas", false);
            AddFigure(lower, 0, records.wins[place].ToString(), "Victorias contra él", beaten.HasFlag(ChessRecordKind.Rival));
            AddFigure(lower, 1, records.RivalsBeaten + " de " + ChessRivals.Count, "Rivales vencidos", false);
        }
        AddPrizeNote(panel.rectTransform, game != null && game.IsFriendly ? 330f : 524f);

        again = null;
        if (match != null) AddRematch(page, note);
        else if (run != null) AddActions(page, "Otros cinco", IsDuel ? (Action)Refresh : Begin, "Volver al inicio", Leave);
        else if (!game.IsFriendly && game.HasWon && rival + 1 < ChessRivals.Count) AddActions(page, "Jugar contra el " + ChessRivals.All[rival + 1].Name, () =>
        {
            rival++;
            Begin();
        }, "Elegir rival", Refresh);
        else AddActions(page, game.IsFriendly ? "Otra partida" : "Revancha", Begin, game.IsFriendly ? "Volver al inicio" : "Elegir rival", game.IsFriendly ? (Action)Leave : Refresh);
    }
}
