using System;
using Berneox.Duels;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What a quick game does when it is played against a friend: the page before it, the race while it lasts and who has won.
/// A game only says what is played, how far it is and what was done.
/// </summary>
public abstract partial class CasualGameScreen
{
    private const float TellEvery = 0.25f;
    /// <summary>Where the mark to beat waits on the line. There is still room to go beyond it.</summary>
    private const float MarkPlace = 0.82f;

    private Duel duel;
    private DuelTrack track;
    private float tellAt;
    private int shownCount;
    private Text status;
    private RectTransform statusPicture;

    /// <summary>What it is called in the codes.</summary>
    protected abstract DuelGame Kind { get; }
    /// <summary>Takes back what the player had chosen in this game.</summary>
    protected abstract void Recall();
    /// <summary>Takes the way of playing of a duel, without forgetting the one of the player.</summary>
    protected abstract void Adopt(Challenge game);
    /// <summary>Steps of the whole game, or 0 when it has no end.</summary>
    protected abstract int Steps { get; }
    /// <summary>How far the game is: steps, and the mark that it would leave now.</summary>
    protected abstract void HowFar(out int step, out int mark);
    /// <summary>The game that has just been played, if somebody else can play the same one and there is a mark to beat.</summary>
    protected abstract Challenge? Played { get; }
    /// <summary>Whether a usual game has to be played again to send it: its questions depended on what the player had already seen.</summary>
    protected virtual bool NeedsItsOwnGame => false;

    protected bool IsDuel => duel != null;
    /// <summary>A challenge that is repeated is known already: it leaves no record.</summary>
    protected bool Counts => duel == null || duel.Counts;
    /// <summary>The number from which this game comes out.</summary>
    protected int Seed { get; private set; }
    private bool IsLive => duel != null && duel.Role == DuelRole.Live;
    /// <summary>Both play on the same board, move by move, and not each one their own game.</summary>
    protected bool IsMatch => duel != null && duel.Game.IsMatch;
    /// <summary>What there is to know before a match: a drawing and two lines for each thing.</summary>
    protected virtual (string Icon, string Title, string Detail)[] MatchLines => null;
    /// <summary>The room is of another game, and goes there with the player.</summary>
    private bool takesRoom;

    // ---- From here -------------------------------------------------------------------------

    /// <summary>Goes straight to a new room of this game, or to write the code of one.</summary>
    protected void OpenDoor(DuelDoor door)
    {
        if (!SceneCurtain.IsBusy) DuelPage.Open(Theme, BerneoxCatalog.Find(BerneoxDuels.IdOf(Kind)), PlayFromCode, door);
    }

    private void PlayFromCode(string id)
    {
        BerneoxGame next = BerneoxCatalog.Find(id);
        if (next == null || !next.IsPlayable || SceneCurtain.IsBusy) return;
        if (id == BerneoxDuels.IdOf(Kind))
        {
            ShowDuel(BerneoxDuels.Take(Kind));
            return;
        }
        takesRoom = true;
        BerneoxStory.PlayEndless();
        SceneCurtain.Go(next.Scene, BerneoxPalette.Night);
    }

    // ---- Before ----------------------------------------------------------------------------

    private void ShowDuel(Duel next)
    {
        duel = next;
        stage = Stage.Meeting;
        Adopt(duel.Game);
        RectTransform content = NewPage();
        AddVeil(content);
        BerneoxUi.CreateText(content, "Title", IsLive ? "A la vez" : duel.Role == DuelRole.Making ? "Tu reto" : "Te retan", 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(44f, 124f, Margin, Margin);
        string what = DuelWords.What(duel.Game);
        BerneoxUi.CreateText(content, "What", what, what.Length > 36 ? 38 : 46, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(168f, 62f, Margin, Margin);
        AddHero(content, 270f, 1130f, Picture);

        RectTransform upper = BerneoxUi.CreateRect(content, "Rows").Fill(Margin, 0f, Margin, 420f);
        upper.anchorMax = new Vector2(1f, 0f);
        upper.offsetMax = new Vector2(-Margin, 1110f);
        if (IsMatch) for (int i = 0; i < MatchLines.Length; i++) AddLine(upper, i, MatchLines[i].Icon, MatchLines[i].Title, MatchLines[i].Detail);
        else AddUsualLines(upper);
        if (IsLive)
        {
            status = BerneoxUi.CreateText(content, "Status", string.Empty, 60, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
            PlaceAbove(status.rectTransform, 228f, 148f);
            PlaceAtBottom(BerneoxUi.CreateButton(content, "Salir", Theme.Raised, Theme.Text, Leave, 46, 36f), 56f);
            if (DuelLink.Room != null) DuelLink.Room.GetReady();
        }
        else AddActions(content, "Empezar", BeginDuel, "Ahora no", () => ShowStart(true));
        Enter(content);
    }

    private void AddUsualLines(RectTransform upper)
    {
        AddLine(upper, 0, "check", DuelWords.Same(duel.Game.Game), duel.Role == DuelRole.Making ? "Empiezan igual tú y a quien se lo mandes." : "Empiezan igual tú y tu rival.");
        AddLine(upper, 1, duel.Role == DuelRole.Making ? "memory_star" : "trophy", duel.Role == DuelRole.Making ? "Juega y deja tu marca." : IsLive ? "Gana quien llegue más lejos." : DuelWords.Goal(duel.Game),
            duel.Role == DuelRole.Making ? "Al terminar tendrás un código para enviar." : "Arriba, el gato eres tú y el pez es tu rival.");
        AddLine(upper, 2, "heart", IsLive ? "Si se corta la conexión, sigue jugando." : "Aquí no se puede seguir con billetes.", IsLive ? "Lo que hagas le llega cuando vuelva." : "Los dos juegan en las mismas condiciones.");
    }

    /// <summary>What a game leaves behind the page stays far enough to read it.</summary>
    private void AddVeil(RectTransform content)
    {
        if (HasScenery) BerneoxUi.CreateImage(content, "Veil", null, Theme.Background.WithAlpha(0.86f)).rectTransform.Fill(-400f, -400f, -400f, -400f);
    }

    private void AddLine(RectTransform room, int place, string icon, string title, string detail)
    {
        RectTransform row = BerneoxUi.CreatePanel(room, title, Theme.Raised.WithAlpha(Glass), 36f).rectTransform.Row(place * 226f, 204f);
        BerneoxUi.CreateIcon(row, icon, Theme.Gold).rectTransform.Place(0f, 0.5f, 40f, 0f, 84f, 84f);
        BerneoxUi.CreateText(row, "Title", title, title.Length > 38 ? 38 : 42, Theme.Text, TextAnchor.LowerLeft, UiWeight.SemiBold).rectTransform.Row(20f, 86f, 164f, 24f);
        BerneoxUi.CreateText(row, "Detail", detail, 35, Theme.Dim, TextAnchor.UpperLeft).rectTransform.Row(114f, 80f, 164f, 24f);
    }

    private static void PlaceAbove(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Margin, bottom);
        rect.offsetMax = new Vector2(-Margin, bottom + height);
    }

    private void BeginDuel()
    {
        // Two at once are in different places of it each time, but one that is known counts once.
        if (duel.Counts && !IsMatch) duel.Counts = BerneoxDuels.Begin(duel.Game);
        StartGame();
        if (duel.Role == DuelRole.Making || IsMatch) return;
        track = DuelTrack.Create(page, Theme, Margin, Margin, 2f);
        tellAt = 0f;
        ShowRace();
    }

    /// <summary>Another game in the same room.</summary>
    protected void PlayOn() => StartGame();

    /// <summary>The page before a game at the same time: who is there, and three, two, one.</summary>
    private void WaitForRival()
    {
        DuelRoom room = DuelLink.Room;
        if (room == null || room.Phase == DuelPhase.Lost)
        {
            ShowLost(room == null ? "La sala se ha cerrado." : room.Problem);
            return;
        }
        if (room.Phase == DuelPhase.Playing)
        {
            BeginDuel();
            return;
        }
        int count = room.Phase == DuelPhase.Counting ? Mathf.CeilToInt((float)room.StartsIn) : 0;
        string words = count > 0 ? "Empieza en " + count : room.TheyAreGone ? "Tu amigo tiene que volver a BERNEOX…" : "Esperando a tu amigo…";
        if (words == status.text) return;
        status.text = words;
        status.fontSize = words.Length > 30 ? 46 : 60;
        if (count <= 0) return;
        BerneoxSound.Play(Sfx.Tick, 0.6f, 0f);
        UiMotion.Beat(status.rectTransform, 0.12f);
    }

    protected void ShowLost(string why, string title = "No se pudo jugar")
    {
        DuelLink.Leave();
        duel = null;
        stage = Stage.Results;
        RectTransform content = NewPage();
        AddVeil(content);
        BerneoxUi.CreateText(content, "Title", title, 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(84f, 124f, Margin, Margin);
        BerneoxUi.CreateText(content, "Detail", why, 46, Theme.Highlight, TextAnchor.UpperLeft, UiWeight.SemiBold).rectTransform.Row(224f, 180f, Margin, Margin);
        AddHero(content, 460f, 460f, "moon");
        AddActions(content, "Jugar por mi cuenta", () => ShowStart(true), "Volver al inicio", Leave, false);
        Enter(content);
    }

    // ---- Meanwhile -------------------------------------------------------------------------

    /// <summary>Both faces on their line, and what the other phone has to know.</summary>
    private void ShowRace()
    {
        if (track == null || Time.unscaledTime < tellAt) return;
        tellAt = Time.unscaledTime + TellEvery;
        HowFar(out int step, out int mark);
        if (!IsLive)
        {
            float goal = Mathf.Max(1, duel.Game.Mark);
            // On the board the other one goes on at the pace that they had; in the rest their mark waits.
            if (Kind == DuelGame.Memory) track.Show((float)step / Steps, mark / goal, false);
            else track.Show(mark / goal * MarkPlace, MarkPlace, false);
            return;
        }
        DuelRoom room = DuelLink.Room;
        if (room == null) return;
        room.Tell(step, mark);
        bool away = room.TheyAreGone || room.IsShaky || room.Phase == DuelPhase.Lost;
        if (Steps > 0) track.Show((float)step / Steps, (float)room.TheirStep / Steps, away);
        else
        {
            float most = Mathf.Max(200, Mathf.Max(mark, room.TheirMark)) / MarkPlace;
            track.Show(mark / most, room.TheirMark / most, away);
        }
    }

    /// <summary>The game has ended: the other phone is told at once, while this one is still seeing how.</summary>
    private void TellTheEnd()
    {
        if (!IsLive || IsMatch || DuelLink.Room == null) return;
        HowFar(out _, out int mark);
        DuelLink.Room.Finish(mark);
    }

    // ---- Afterwards ------------------------------------------------------------------------

    private void ShowEnd()
    {
        if (duel.Role == DuelRole.Making) ShowReady();
        else if (!IsLive) ShowVerdict(duel.Game.Mark, null);
        else if (!TryJudge()) ShowWaiting();
    }

    /// <summary>It has been played and has a mark: now it can be sent.</summary>
    private void ShowReady()
    {
        HowFar(out _, out int mark);
        Challenge made = duel.Game.With(mark);
        RectTransform content = NewEnd("Tu reto está listo", DuelWords.What(made));
        if (!made.IsSane)
        {
            // Without having solved the board there is nothing to beat.
            BerneoxUi.CreateText(content, "Why", "Para enviarlo hay que terminar el tablero. Prueba otra vez: las cartas serán otras.", 44, Theme.Text, TextAnchor.UpperLeft).rectTransform.Row(330f, 180f, Margin, Margin);
            AddHero(content, 540f, 460f, "moon");
            AddActions(content, "Probar otra vez", () => ShowDuel(new Duel(DuelRole.Making, BerneoxDuels.New(Kind))), "Ver mi partida", ShowResults, false);
        }
        else
        {
            DuelCard.AddCode(content, 320f, Margin, Theme, ChallengeCode.Write(made), "Tu marca: " + DuelWords.Mark(Kind, mark));
            AddParagraph(content, 660f, 110f, "Se escribe en «Retos», junto al botón de jugar. " + DuelWords.Same(Kind));
            AddHero(content, 790f, 460f, Picture);
            DuelCard.AddShare(content, Theme, DuelWords.Invite(made), Theme.Accent, Theme.OnAccent, Margin, 228f);
            PlaceAtBottom(BerneoxUi.CreateButton(content, "Ver mi partida", Theme.Raised, Theme.Text, ShowResults, 46, 36f), 56f);
        }
        Enter(content);
    }

    private RectTransform NewEnd(string title, string detail)
    {
        stage = Stage.Verdict;
        status = null;
        RectTransform content = NewPage();
        AddVeil(content);
        BerneoxUi.CreateText(content, "Title", title, 100, Theme.Text, TextAnchor.MiddleLeft, UiWeight.Display).rectTransform.Row(84f, 124f, Margin, Margin);
        BerneoxUi.CreateText(content, "Detail", detail, detail.Length > 40 ? 36 : 44, Theme.Highlight, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(210f, 64f, Margin, Margin);
        return content;
    }

    /// <summary>This player has ended first.</summary>
    private void ShowWaiting()
    {
        HowFar(out _, out int mark);
        RectTransform content = NewEnd("Terminaste primero", "Hiciste " + DuelWords.Mark(Kind, mark) + ".");
        statusPicture = BerneoxUi.CreatePicture(content, DuelTrack.TheirFace, true).rectTransform.Place(0.5f, 0.5f, 0f, 60f, 420f, 420f);
        status = BerneoxUi.CreateText(content, "Status", string.Empty, 50, Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        status.rectTransform.Place(0.5f, 0.5f, 0f, -230f, 960f, 140f);
        shownCount = -1;
        PlaceAtBottom(BerneoxUi.CreateButton(content, "No esperar más", Theme.Raised, Theme.Text, () => Judge(), 46, 36f), 56f);
        Enter(content);
    }

    /// <summary>Nothing else is going to come from the other phone.</summary>
    private bool TryJudge()
    {
        DuelRoom room = DuelLink.Room;
        if (room != null && room.Phase != DuelPhase.Over && room.Phase != DuelPhase.Lost) return false;
        Judge();
        return true;
    }

    private void Judge()
    {
        DuelRoom room = DuelLink.Room;
        bool known = room != null && (room.TheyAreDone || Kind != DuelGame.Memory && room.TheirMark > 0);
        string note = room == null ? "La sala se ha cerrado." : room.TheyAreDone ? null : room.Phase == DuelPhase.Lost ? "Se cortó la conexión: es lo último que se supo de tu rival." : "Tu rival se fue antes de terminar.";
        int theirs = !known ? -1 : room.TheirMark;
        DuelLink.Leave();
        ShowVerdict(theirs, note);
    }

    private void WaitForTheEnd()
    {
        if (status == null || TryJudge()) return;
        DuelRoom room = DuelLink.Room;
        int step = room.TheyAreGone ? -2 : room.TheirStep;
        if (step == shownCount) return;
        shownCount = step;
        status.text = step == -2 ? "Tu rival no da señales. ¿Se habrá quedado sin conexión?" : Steps > 0 ? "Tu rival va por " + Mathf.Min(step, Steps) + " de " + Steps + "…" : "Tu rival lleva " + DuelWords.Mark(Kind, room.TheirMark) + "…";
        UiMotion.Beat(statusPicture, 0.08f);
    }

    /// <param name="theirs">What the other one did, or -1 when it could not be known.</param>
    private void ShowVerdict(int theirs, string note)
    {
        HowFar(out _, out int mine);
        bool known = theirs >= 0;
        DuelVerdict? verdict = known ? DuelWords.Judge(Kind, mine, theirs) : (DuelVerdict?)null;
        RectTransform content = NewEnd(known ? DuelWords.Title(Kind, mine, theirs) : "Sin respuesta", known ? DuelWords.Detail(Kind, mine, theirs) : note);
        float top = 330f;
        RectTransform row = BerneoxUi.CreateRect(content, "Marks").Row(top, 300f, Margin, Margin);
        AddMark(row, 0, DuelTrack.MyFace, "Tú", DuelWords.Mark(Kind, mine), verdict == DuelVerdict.Won);
        AddMark(row, 1, DuelTrack.TheirFace, "Tu rival", known ? DuelWords.Mark(Kind, theirs) : "No se sabe", verdict == DuelVerdict.Lost);
        top += 330f;
        if (note != null && known || !duel.Counts)
        {
            AddParagraph(content, top, 100f, note ?? "Ya habías jugado este reto: esta vez no cuenta para tus récords.");
            top += 100f;
        }
        AddHero(content, top, 420f, verdict == DuelVerdict.Won ? "crown" : verdict == DuelVerdict.Lost ? "moon" : Picture);
        BerneoxSound.Play(verdict == DuelVerdict.Lost ? Sfx.TimeUp : Sfx.LevelWon, 0.8f);
        // To try again is what somebody who has lost wants; whoever has won wants to say it.
        if (verdict == DuelVerdict.Lost && !IsLive) AddActions(content, "Intentar otra vez", () => ShowDuel(duel), "Ver mi partida", ShowResults, false);
        else if (!IsLive && duel.Game.With(mine).IsSane)
        {
            DuelCard.AddShare(content, Theme, DuelWords.Invite(duel.Game.With(mine)), Theme.Accent, Theme.OnAccent, Margin, 228f, "Devolver el reto");
            PlaceAtBottom(BerneoxUi.CreateButton(content, "Ver mi partida", Theme.Raised, Theme.Text, ShowResults, 46, 36f), 56f);
        }
        else AddActions(content, "Ver mi partida", ShowResults, "Volver al inicio", Leave, false);
        Enter(content);
        if (verdict == DuelVerdict.Won) Sparks.Burst(new Vector2(540f, 1200f), Theme.Gold, 60, 1300f);
    }

    private void AddMark(RectTransform row, int column, string face, string who, string mark, bool wins)
    {
        Image tile = BerneoxUi.CreatePanel(row, who, wins ? Theme.Selected : Theme.Raised.WithAlpha(Glass), 36f);
        tile.raycastTarget = false;
        tile.rectTransform.Column(column, 2, 24f);
        BerneoxUi.CreatePicture(tile.transform, face, wins).rectTransform.Place(0.5f, 1f, 0f, -20f, 136f, 136f);
        BerneoxUi.CreateText(tile.transform, "Who", who, 38, Theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(160f, 50f, 10f, 10f);
        BerneoxUi.CreateText(tile.transform, "Mark", mark, mark.Length > 11 ? 48 : 58, wins ? Theme.Highlight : Theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Row(208f, 76f, 10f, 10f);
        if (wins) UiMotion.Pop(BerneoxUi.CreatePicture(tile.transform, "crown", true).rectTransform.Place(1f, 1f, -14f, -10f, 92f, 92f), 0.6f, 0.4f);
    }

    // ---- From the results --------------------------------------------------------------------

    /// <summary>Beside the way back, on the page of results: quiet, and only when there is something to send.</summary>
    private Action WayToChallenge()
    {
        if (GoneOn.Length > 0) return null;
        Challenge? played = Played;
        if (played.HasValue && played.Value.IsSane) return () => DuelCard.Open(safe, Theme, played.Value);
        return NeedsItsOwnGame && !IsDuel ? () => ShowDuel(new Duel(DuelRole.Making, BerneoxDuels.New(Kind))) : (Action)null;
    }
}
