using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Berneox.Chess;
using Berneox.Duels;
using Berneox.Progress;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The three ways of playing chess.</summary>
public enum ChessWay { Rival, Mates, Friend }

/// <summary>
/// Chess on the stump by the campfire: against the animals of the forest, five checkmates to find, or against a friend, with
/// one phone or with two. The rules are in Berneox.Chess and what is seen is in <see cref="ChessTable"/>; this only joins them.
/// </summary>
public sealed partial class ChessScreen : CasualGameScreen
{
    private const string RecordsKey = "berneox.chess.records";
    private const string MemoKey = "berneox.chess.memo";
    private const string WayKey = "berneox.chess.way";
    private const string SideKey = "berneox.chess.side";
    private const string BankPath = "BERNEOX/Chess/mates";
    /// <summary>It goes up when the same number would no longer bring the same five checkmates.</summary>
    private const int BankEdition = 1;
    /// <summary>A rival that answers at once seems not to have looked at the board.</summary>
    private const float LeastThought = 0.7f, AnswerThought = 0.5f, ShowThought = 0.9f;
    /// <summary>Pixels of the page that a finger moves before it is carrying the piece.</summary>
    private const float DragStart = 26f;
    private const int TurnsBack = 3;

    /// <summary>Something that is being thought apart, so that the screen never stops.</summary>
    private sealed class Thought
    {
        public Task Work;
        public Action Then;
        public float ReadyAt;
        public volatile bool IsStopped;
    }

    private static List<MateProblem> bank;

    private readonly ChessThinker thinker = new ChessThinker();
    private ChessTable table;
    private ChessWay way;
    private int rival;
    private ChessSide side;
    private ChessGame game;
    private MateRun run;
    private Thought thought;
    private ChessMove last, advice;
    private int chosen = ChessSquare.None, pressed = ChessSquare.None;
    private Vector2 pressedAt;
    private bool carrying, wasChosen, mayCarry;
    private readonly List<int> targets = new List<int>();
    private ChessRecordKind beaten;
    private bool written;
    private StreakCheer cheer;

    protected override string Title => "Ajedrez";
    protected override string Picture => "chess";
    protected override Color UpperLight => BerneoxPalette.Lantern;
    protected override Color LowerLight => BerneoxPalette.Ember;
    protected override string[] Floating => new[] { "game_chess", "moon", "chess_pawn", "fire" };
    protected override bool HasScenery => true;

    /// <summary>Whether this version has the checkmates that it needs.</summary>
    public static bool IsReady => MateRun.IsEnough(Bank);
    public static ChessRecords LoadRecords() => BerneoxStorage.Load<ChessRecords>(RecordsKey);

    public static void DeleteRecords()
    {
        PlayerPrefs.DeleteKey(RecordsKey);
        PlayerPrefs.DeleteKey(MemoKey);
        PlayerPrefs.Save();
    }

    private static List<MateProblem> Bank
    {
        get
        {
            if (bank != null) return bank;
            TextAsset text = Resources.Load<TextAsset>(BankPath);
            return bank = text == null ? new List<MateProblem>() : MateProblem.Read(text.text);
        }
    }

    private ChessBoard Board => run != null ? run.Board : game.Board;
    private bool IsThinking => thought != null;
    /// <summary>The player can touch the pieces.</summary>
    private bool CanMove => !IsThinking && !choosing && (match == null || match.IsSettled) && (run != null ? run.Phase == MatePhase.Solving : game != null && game.IsMyTurn);

    // ---- Against a friend ------------------------------------------------------------------

    protected override DuelGame Kind => DuelGame.Chess;
    public static int Edition => BankEdition;
    public static Challenge NextDuel(int seed) => Challenge.OfChess(seed, Edition);
    protected override void Adopt(Challenge duel) => way = duel.IsMatch ? ChessWay.Friend : ChessWay.Mates;
    protected override int Steps => way == ChessWay.Mates ? MateRun.Order.Count : 0;
    protected override Challenge? Played => run != null && run.Score > 0 ? Challenge.OfChess(Seed, Edition, run.Score) : (Challenge?)null;

    protected override void Recall()
    {
        way = (ChessWay)Mathf.Clamp(PlayerPrefs.GetInt(WayKey, 0), 0, 2);
        side = PlayerPrefs.GetInt(SideKey, 0) == 1 ? ChessSide.Dark : ChessSide.Light;
        isFar = PlayerPrefs.GetInt(FarKey, 0) == 1;
    }

    protected override void HowFar(out int step, out int mark)
    {
        step = run == null ? 0 : run.Phase == MatePhase.Finished ? run.Count : run.Index + (run.Phase == MatePhase.Solving ? 0 : 1);
        mark = run == null ? 0 : Mathf.Min(Challenge.MostMark, run.Score);
    }

    protected override void Awake()
    {
        ChessGame left = LoadMemo();
        rival = left != null ? IndexOf(left.Rival) : LoadRecords().NextRival;
        base.Awake();
        table = ChessTable.Create(View);
        ShowBackdrop(false);
        BerneoxSound.SetLoops(BerneoxSound.HubMusic, 0.12f, BerneoxSound.NightAmbience, 0.16f);
        ShowTable();
    }

    protected override void OnDestroy()
    {
        StopThinking();
        base.OnDestroy();
    }

    private static int IndexOf(ChessRival one)
    {
        for (int i = 0; i < ChessRivals.Count; i++) if (ChessRivals.All[i] == one) return i;
        return 0;
    }

    private static ChessGame LoadMemo() => BerneoxStorage.Load<ChessMemo>(MemoKey).Open();

    // ---- The game ------------------------------------------------------------------------------

    private bool resuming;

    protected override void BuildGame(RectTransform page)
    {
        StopThinking();
        beaten = ChessRecordKind.None;
        written = false;
        run = null;
        game = null;
        last = advice = default;
        choosing = false;
        Release();
        if (!IsMatch) match = null;
        if (IsMatch) game = Sit();
        else if (way == ChessWay.Mates) run = MateRun.Deal(Bank, Seed);
        else if (way == ChessWay.Friend) game = new ChessGame(null, ChessSide.Light, Seed);
        else
        {
            game = resuming ? LoadMemo() : null;
            if (game == null)
            {
                Forsake();
                game = new ChessGame(ChessRivals.All[rival], side, Seed);
            }
            else if (game.Played.Count > 0) last = game.Played[game.Played.Count - 1].Move;
        }
        resuming = false;
        BuildDesk(page);
        cheer = StreakCheer.Create(page, Sparks, 330f);
        cheer.Strength = 0.4f;
        table.IsPlaying = true;
        table.Seat(way == ChessWay.Rival ? rival : -1);
        table.Turn(game != null && !game.IsFriendly ? game.Mine : ChessSide.Light, false);
        table.Show(Board, true);
        table.Feel(ChessFeeling.Calm);
        if (run != null) TellProblem();
        else TellTurn();
        Light();
    }

    protected override void Advance()
    {
        if (run != null && !IsThinking) run.Tick(Time.unscaledDeltaTime);
        if (thought != null)
        {
            if (!thought.Work.IsCompleted || Time.unscaledTime < thought.ReadyAt || table.IsMoving) return;
            Thought done = thought;
            thought = null;
            if (done.Work.IsFaulted) Debug.LogException(done.Work.Exception);
            else done.Then();
            return;
        }
        if (run != null || match != null || game.IsOver || game.IsMyTurn || table.IsMoving) return;
        // The rival thinks on its own copy of the board.
        ChessRival one = game.Rival;
        ChessBoard position = new ChessBoard(game.Board);
        int luck = game.Luck;
        ChessMove answer = default;
        table.Feel(ChessFeeling.Thinking);
        Tell("El " + one.Name + " piensa…", false);
        Think(stopped => answer = one.Choose(position, thinker, luck, stopped), LeastThought, () => Play(answer));
    }

    /// <summary>Does something apart, and what depends on it once it is ready and some time has gone by.</summary>
    private void Think(Action<Func<bool>> work, float least, Action then)
    {
        Thought next = new Thought { Then = then, ReadyAt = Time.unscaledTime + least };
        next.Work = Task.Run(() => work(() => next.IsStopped));
        thought = next;
        RefreshTools();
    }

    private void StopThinking()
    {
        if (thought == null) return;
        thought.IsStopped = true;
        thought = null;
    }

    /// <summary>A move of anybody, already allowed.</summary>
    private void Play(ChessMove move)
    {
        bool mine = game.IsMyTurn;
        if (!(match == null ? game.TryPlay(move) : match.TryPlay(move))) return;
        ChessPlayed played = game.Played[game.Played.Count - 1];
        last = move;
        advice = default;
        Release();
        table.Show(game.Board);
        if (played.Taken != ChessKind.None) BerneoxSound.Play(Sfx.Knock, 0.35f);
        if (match != null)
        {
            // It ends when the room says so: the other one may have given up before.
            if (!game.IsOver) TellTurn();
            Light();
            RefreshTools();
            return;
        }
        if (!game.IsFriendly)
        {
            table.Feel(played.Taken == ChessKind.None ? ChessFeeling.Calm : mine ? ChessFeeling.Hurt : ChessFeeling.Glad);
            Keep();
        }
        if (game.IsOver) End(played);
        else
        {
            if (game.Board.IsInCheck) BerneoxSound.Play(Sfx.Tick, 0.7f, 0f);
            TellTurn();
            if (game.IsFriendly) table.Turn(game.Board.Turn, false);
        }
        Light();
        RefreshTools();
    }

    private void End(ChessPlayed played)
    {
        bool mate = game.End == ChessEnd.Checkmate;
        Tell(ChessWords.Tell(played) + ". " + ChessWords.Why(game.End), true);
        if (mate) table.Fell(game.Board.KingOf(game.Board.Turn));
        if (!game.IsFriendly) table.Feel(game.HasWon ? ChessFeeling.Beaten : mate ? ChessFeeling.Glad : ChessFeeling.Calm);
        BerneoxSound.Play(game.IsFriendly || game.HasWon ? Sfx.LevelWon : mate ? Sfx.TimeUp : Sfx.HordeCleared, 0.7f, 0f);
        Write();
        if (mate && !game.IsFriendly && !game.HasWon)
        {
            string name = ChessRivals.All[rival].Name;
            Lose("Jaque mate del " + name, "Vuelve " + TurnsBack + " jugadas atrás y cambia el final.", Mathf.Clamp01(game.Played.Count / 60f), GoOnFromBefore, 2.4f);
        }
        else Finish(mate ? 2.6f : 1.8f);
    }

    /// <summary>The player has chosen to go on: the game goes back to when it was still open.</summary>
    private void GoOnFromBefore()
    {
        game.GoBack(TurnsBack);
        beaten = ChessRecordKind.None;
        last = game.Played.Count > 0 ? game.Played[game.Played.Count - 1].Move : default;
        table.Show(game.Board);
        table.Feel(ChessFeeling.Calm);
        Keep();
        TellTurn();
        Light();
        RefreshTools();
    }

    // ---- The five checkmates ---------------------------------------------------------------

    private void TrySolve(ChessMove move)
    {
        Release();
        advice = default;
        // It is seen on the board at once, whether it was right or not.
        ChessBoard tried = new ChessBoard(run.Board);
        tried.Make(move);
        table.Show(tried);
        last = move;
        Light();
        MateStep step = MateStep.Wrong;
        Think(_ => step = run.Try(move), 0.12f, () => Judge(step, tried));
    }

    private void Judge(MateStep step, ChessBoard tried)
    {
        switch (step)
        {
            case MateStep.Mate:
                Tell(run.LastPoints + " puntos. " + (run.Misses == 0 && !run.HasHint ? "¡A la primera!" : "¡Jaque mate!"), true);
                table.Fell(run.Board.KingOf(run.Board.Turn));
                BerneoxSound.Play(Sfx.CardPair, 0.7f, 0f);
                cheer.Follow(run.Streak, Streaks.Chess);
                Sparks.BurstOver(message.rectTransform, Theme.Gold, 22, 720f);
                break;
            case MateStep.Right:
                Tell("¡Bien! Sigue: te " + (run.MovesLeft == 1 ? "falta 1 jugada" : "faltan " + run.MovesLeft + " jugadas"), true);
                BerneoxSound.Play(Sfx.CardFlip, 0.6f, 0f);
                ChessMove answer = default;
                Think(_ => answer = run.Answer(), AnswerThought, () =>
                {
                    last = answer;
                    table.Show(run.Board);
                    Light();
                    RefreshTools();
                });
                break;
            default:
                last = default;
                table.Show(run.Board);
                BerneoxSound.Play(Sfx.CardMiss, 0.6f, 0f);
                if (!BerneoxPreferences.ReducedMotion) UiMotion.Shake(message.rectTransform, 14f);
                cheer.Follow(0, Streaks.Chess);
                if (run.Phase == MatePhase.Shown)
                {
                    Tell("Era por aquí. Mira cómo se hace.", false);
                    ShowWay();
                }
                else Tell((tried.IsInCheck ? "Es jaque, pero se escapa. " : "Así se escapa. ") + (run.TriesLeft == 1 ? "Te queda 1 intento" : "Te quedan " + run.TriesLeft + " intentos"), true);
                break;
        }
        Light();
        RefreshTools();
    }

    /// <summary>The way that had to be found, move by move.</summary>
    private void ShowWay()
    {
        ChessMove next = default;
        bool answers = false;
        Think(_ =>
        {
            answers = run.Board.Turn == ChessSide.Dark;
            next = answers ? run.Answer() : run.Show();
        }, ShowThought, () =>
        {
            last = next;
            table.Show(run.Board);
            Light();
            if (run.Board.HasMoves) ShowWay();
            else
            {
                table.Fell(run.Board.KingOf(run.Board.Turn));
                Tell("Jaque mate. El siguiente es tuyo.", false);
            }
            RefreshTools();
        });
    }

    private void NextProblem()
    {
        run.Next();
        last = advice = default;
        Release();
        if (run.Phase == MatePhase.Finished)
        {
            BerneoxSound.Play(Sfx.LevelWon, 0.7f, 0f);
            Write();
            Finish(0.3f);
            return;
        }
        table.Show(run.Board, true);
        TellProblem();
        Light();
        RefreshTools();
    }

    // ---- Help ------------------------------------------------------------------------------

    private void AskForHint()
    {
        if (!CanMove || table.IsMoving) return;
        ChessMove found = default;
        if (run != null) Think(_ => found = run.Hint(), 0f, () => Advise(found));
        else
        {
            if (!game.TakeHint())
            {
                BerneoxSound.Play(Sfx.Denied, 0.6f);
                return;
            }
            Keep();
            ChessBoard position = new ChessBoard(game.Board);
            Tell("Deja que lo piense…", false);
            Think(stopped => found = ChessRivals.Adviser.Choose(position, thinker, 0, stopped), 0.3f, () => Advise(found));
        }
    }

    private void Advise(ChessMove move)
    {
        Release();
        advice = move;
        BerneoxSound.Play(Sfx.Ember, 0.5f, 0f);
        Tell("Prueba con " + ChessWords.TheName(Board.KindAt(move.From)) + " a " + ChessSquare.Name(move.To), true);
        Light();
        RefreshTools();
    }

    private void TakeBack()
    {
        if (game == null || IsThinking || choosing || table.IsMoving || game.Regret() == 0)
        {
            BerneoxSound.Play(Sfx.Denied, 0.6f);
            return;
        }
        last = game.Played.Count > 0 ? game.Played[game.Played.Count - 1].Move : default;
        advice = default;
        Release();
        table.Show(game.Board);
        if (game.IsFriendly) table.Turn(game.Board.Turn, false);
        else Keep();
        BerneoxSound.Play(Sfx.Slide, 0.4f);
        Tell("Jugada deshecha", false);
        Light();
        RefreshTools();
    }

    // ---- The finger ------------------------------------------------------------------------

    private bool IsUseful(int square) => targets.Contains(square) || !Board.IsEmpty(square) && Board.SideAt(square) == Board.Turn;

    private void Press(Vector2 at)
    {
        pressed = ChessSquare.None;
        carrying = mayCarry = false;
        if (!CanMove || table.IsMoving) return;
        int square = table.Find(at, IsUseful, chosen);
        if (square == ChessSquare.None) return;
        pressedAt = at;
        if (targets.Contains(square))
        {
            pressed = square;
            wasChosen = false;
            // The finger may be on the piece that hides that square, to take it with it.
            mayCarry = table.Find(at, s => s == chosen) == chosen;
            return;
        }
        if (Board.IsEmpty(square) || Board.SideAt(square) != Board.Turn)
        {
            Release();
            Light();
            return;
        }
        pressed = square;
        wasChosen = chosen == square;
        if (!wasChosen) Choose(square);
    }

    private void Carry(Vector2 at)
    {
        if (pressed == ChessSquare.None || pressed != chosen && !mayCarry || !CanMove) return;
        if (!carrying && (at - pressedAt).magnitude < DragStart * Screen.width / 1080f) return;
        pressed = chosen;
        carrying = true;
        table.Carry(chosen, at);
    }

    private void Lift(Vector2 at)
    {
        int from = pressed;
        pressed = ChessSquare.None;
        if (from == ChessSquare.None || !CanMove)
        {
            table.Drop(true);
            carrying = false;
            return;
        }
        if (carrying)
        {
            carrying = false;
            int under = table.Carry(chosen, at);
            bool goes = targets.Contains(under);
            table.Drop(!goes);
            if (goes) Step(under);
            return;
        }
        if (targets.Contains(from)) Step(from);
        else if (wasChosen)
        {
            // Touching the same piece again lets it go.
            Release();
            Light();
        }
    }

    private void Choose(int square)
    {
        chosen = square;
        targets.Clear();
        if (game != null) targets.AddRange(game.From(square));
        else
            foreach (ChessMove each in run.Board.Moves())
                if (each.From == square && !targets.Contains(each.To)) targets.Add(each.To);
        BerneoxSound.Play(Sfx.Tap, 0.4f);
        Light();
    }

    private void Release()
    {
        chosen = pressed = ChessSquare.None;
        carrying = false;
        targets.Clear();
    }

    private void Step(int to)
    {
        int from = chosen;
        bool crowns = Board.KindAt(from) == ChessKind.Pawn && ChessSquare.Rank(to) == (Board.Turn == ChessSide.Light ? 7 : 0);
        if (crowns) AskForCrown(kind => Move(new ChessMove(from, to, kind)));
        else Move(new ChessMove(from, to));
    }

    private void Move(ChessMove move)
    {
        if (run != null) TrySolve(move);
        else Play(move);
    }

    private void Light()
    {
        int danger = Board.IsInCheck ? Board.KingOf(Board.Turn) : ChessSquare.None;
        table.Light(chosen, targets, last, danger, advice);
    }

    // ---- What is remembered ------------------------------------------------------------------

    /// <summary>A game against a rival stays on the phone after every move, for another day.</summary>
    private void Keep()
    {
        if (game.IsOver || game.Played.Count == 0) PlayerPrefs.DeleteKey(MemoKey);
        else BerneoxStorage.Write(MemoKey, new ChessMemo(game));
        PlayerPrefs.Save();
    }

    /// <summary>The game that was left halfway is given up: what was moved in it counts all the same.</summary>
    private static void Forsake()
    {
        ChessGame left = LoadMemo();
        if (left == null) return;
        left.GiveUp();
        ChessRecords records = LoadRecords();
        records.Register(left);
        PlayerPrefs.DeleteKey(MemoKey);
        BerneoxStorage.Save(RecordsKey, records);
    }

    private string before;

    private void Write()
    {
        if (!Counts) return;
        // A game that goes on after its end counts once: its last writing takes the place of the one before.
        if (!written) before = PlayerPrefs.GetString(RecordsKey, string.Empty);
        else PlayerPrefs.SetString(RecordsKey, before);
        written = true;
        ChessRecords records = LoadRecords();
        beaten = run != null ? records.Register(run) : records.Register(game);
        BerneoxStorage.Save(RecordsKey, records);
    }

    protected override void Suspend()
    {
        Release();
        table.Drop(true);
        Light();
    }

    protected override void Abandon()
    {
        StopThinking();
        CloseInside();
        // The one against a rival waits on the phone; the others end here.
        if (way == ChessWay.Rival || game == null || game.IsOver) return;
        // To leave the room is to give up, and it is said to the other phone on the way out.
        match = null;
        game.GiveUp();
        Write();
    }

    protected override string LeaveNote => way == ChessWay.Rival ? "La partida se guarda: puedes seguirla otro día."
        : match == null || match.Game.IsOver || match.Room.TheyAreGone ? base.LeaveNote : "Si sales, tu amigo gana esta partida.";
}
