using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Berneox.Chess;
using Berneox.Duels;
using Berneox.Memory;
using Berneox.Piano;
using Berneox.Survival;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Where the film is made: inside Unity (<c>BerneoxFilm</c>), or in the simulator of tools/playtest, which tries the
/// script without waiting for Unity.
/// </summary>
public abstract class BerneoxFilmStage
{
    /// <summary>Of the phone, in pixels.</summary>
    public abstract Vector2 Size { get; }
    /// <summary>Puts a finger down and says what it found, or null.</summary>
    public abstract string Press(int finger, Vector2 at);
    public abstract void Move(int finger, Vector2 at);
    public abstract void Lift(int finger);
    public abstract bool IsDown(int finger);
    /// <summary>Where a control is seen, in pixels of the phone.</summary>
    public abstract Vector2 Middle(RectTransform control);
    /// <summary>From here on it is filmed, with these words beside the phone.</summary>
    public abstract void Roll(string title, string line);
    /// <summary>Until the next one nothing is kept.</summary>
    public abstract void Cut();
    /// <summary>Lying down for Zombie Survival, and standing for everything else.</summary>
    public abstract void Turn(bool lying);
    /// <summary>A call of the other phone to the rooms. The answer is null when there is none.</summary>
    public abstract void Send(DuelCall call, Action<DuelAnswer> answer);
    public abstract void Note(string text);
}

/// <summary>Takes a script one frame ahead at a time, with everything that it calls.</summary>
public sealed class BerneoxFilmPlayer
{
    private readonly Stack<IEnumerator> steps = new Stack<IEnumerator>();

    public BerneoxFilmPlayer(IEnumerator script) => steps.Push(script);

    /// <summary>False when it is over.</summary>
    public bool Step()
    {
        while (steps.Count > 0)
        {
            if (!steps.Peek().MoveNext()) steps.Pop();
            else if (steps.Peek().Current is IEnumerator inner) steps.Push(inner);
            else return true;
        }
        return false;
    }
}

/// <summary>
/// Plays the whole app with its fingers, as somebody who shows it to a friend: every page and every game, and at the end
/// a game of chess against another phone through the real rooms.
/// </summary>
public sealed partial class BerneoxFilmScript
{
    public const float Frame = 1f / 30f;
    /// <summary>In the order in which they are seen.</summary>
    public const string Everything = "inicio,historia,campo,horda,piano,memory,ajedrez,linea,final";
    private const BindingFlags Inside = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    private const int Left = 1, Right = 2, Keys = 40;

    private readonly BerneoxFilmStage stage;
    private readonly System.Random hand = new System.Random(7);
    private Friend friend;
    // Nobody comes near and no choice is offered, while something else is shown.
    private bool isCalm;

    public BerneoxFilmScript(BerneoxFilmStage stage) => this.stage = stage;

    /// <summary>Once every frame, whatever is being filmed: the other phone lives too.</summary>
    /// <param name="real">Seconds of the clock on the wall since the last one. The rooms are on another computer, and there nobody waits for a film.</param>
    public void Beat(float real)
    {
        friend?.Tick(real);
        if (real > Frame) DuelLink.Room?.Tick(real - Frame);
        if (isCalm && Now != null) Empty();
    }

    public IEnumerator Play(string parts)
    {
        string[] wanted = parts.Split(',');
        yield return Arrive(wanted.Contains("inicio"));
        foreach (string part in wanted)
        {
            stage.Note("parte: " + part);
            switch (part)
            {
                case "inicio": yield return Home(); break;
                case "historia": yield return Story(); break;
                case "campo": yield return Country(); break;
                case "horda": yield return Horde(); break;
                case "piano": yield return Piano(); break;
                case "memory": yield return Memory(); break;
                case "ajedrez": yield return Chess(); break;
                case "linea": yield return Online(); break;
                case "final": yield return End(); break;
                default: throw new ArgumentException("No hay ninguna parte «" + part + "». Son: " + Everything);
            }
            stage.Cut();
            yield return GoHome();
        }
    }

    // ---- The hand ---------------------------------------------------------------------------

    private static IEnumerator Wait(float seconds) { for (float t = 0f; t < seconds; t += Frame) yield return null; }

    /// <summary>Until something is so, or until it has taken too long.</summary>
    private IEnumerator Until(Func<bool> done, float most, string what)
    {
        for (float t = 0f; t < most; t += Frame)
        {
            if (done()) yield break;
            yield return null;
        }
        stage.Note("no llega: " + what);
    }

    private static RectTransform Find(string name) => Object.FindObjectsByType<Graphic>()
        .Where(g => g.name == name && g.raycastTarget && g.isActiveAndEnabled).Select(g => g.rectTransform).LastOrDefault();
    private static bool Shows(string name) => Find(name) != null;
    private static bool Reads(string text) => Object.FindObjectsByType<Text>().Any(t => t.text != null && t.text.Replace('\u00A0', ' ').Contains(text));

    private IEnumerator Tap(string name)
    {
        yield return Until(() => Shows(name), 8f, name);
        RectTransform target = Find(name);
        if (target == null) yield break;
        string hit = stage.Press(Right, stage.Middle(target));
        if (hit != name) stage.Note("al tocar " + name + " el dedo cae en " + (hit ?? "nada"));
        yield return Wait(0.1f);
        stage.Lift(Right);
        yield return Wait(0.14f);
    }

    /// <summary>Drags something, as when moving a list.</summary>
    private IEnumerator Drag(string name, Vector2 share, float seconds = 0.4f)
    {
        RectTransform target = Find(name);
        if (target == null) { stage.Note("no está: " + name); yield break; }
        Vector2 at = stage.Middle(target), way = Vector2.Scale(share, stage.Size);
        stage.Press(Right, at);
        for (float t = Frame; t <= seconds; t += Frame)
        {
            float part = t / seconds;
            stage.Move(Right, at + way * (part * (2f - part)));
            yield return null;
        }
        stage.Lift(Right);
        yield return Wait(0.1f);
    }

    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Inside).GetValue(owner);
    /// <summary>The rules behind a screen, to know what whoever plays should do.</summary>
    private static T Rules<T>(MonoBehaviour screen) where T : class => screen == null ? null : Field<T>(screen, "game");

    private static string Scene => SceneManager.GetActiveScene().name;

    // ---- Coming and going -------------------------------------------------------------------

    private IEnumerator Arrive(bool filmed)
    {
        stage.Turn(false);
        yield return Until(() => Scene == "BERNEOXHub", 20f, "el inicio");
        if (filmed)
        {
            stage.Roll("BERNEOX", "Cuatro juegos en una sola aplicación");
            yield return Until(() => Shows("Entrar como invitado"), 9f, "la entrada");
            yield return Wait(1.6f);
        }
        yield return Tap("Entrar como invitado");
        yield return Until(() => Shows("Recoger"), 5f, "el regalo");
        yield return Wait(filmed ? 1.5f : 0.4f);
        if (Shows("Recoger")) yield return Tap("Recoger");
        yield return Wait(filmed ? 1.6f : 0.5f);
        if (!filmed) stage.Cut();
    }

    private IEnumerator Gifts()
    {
        yield return Wait(0.8f);
        for (int i = 0; i < 4 && Shows("Recoger"); i++) { yield return Tap("Recoger"); yield return Wait(1.4f); }
    }

    private static readonly string[] WaysOut =
    {
        "Volver al inicio", "Aceptar", "Salir al inicio", "Seguir jugando", "Close", "Cerrar retos", "Cerrar pase", "Cerrar misiones", "Cerrar billetes", "No, gracias", "Cerrar", "Volver",
        "Elegir canción", "Elegir rival", "Jugar otra vez", "Pause"
    };

    /// <summary>From wherever it is, by the way that the page offers.</summary>
    private IEnumerator GoHome()
    {
        foreach (int finger in new[] { Left, Right }) if (stage.IsDown(finger)) stage.Lift(finger);
        for (int step = 0; step < 16 && Scene != "BERNEOXHub"; step++)
        {
            string way = WaysOut.FirstOrDefault(Shows);
            if (way != null) yield return Tap(way);
            yield return Wait(1f);
        }
        if (Scene != "BERNEOXHub") stage.Note("no se vuelve al inicio desde " + Scene);
        stage.Turn(false);
        friend = null;
        isCalm = false;
        yield return Until(() => !SceneCurtain.IsBusy, 6f, "el telón");
        yield return Gifts();
        foreach (string page in new[] { "Cerrar retos", "Cerrar pase", "Cerrar misiones", "Cerrar billetes", "Juegos" }) if (Shows(page)) { yield return Tap(page); yield return Wait(0.5f); }
    }

    /// <summary>From the home to a game, with its own way in.</summary>
    private IEnumerator Enter(string game, string scene, string title, string line)
    {
        yield return Tap(game);
        yield return Wait(1.6f);
        stage.Roll(title, line);
        yield return Wait(1.6f);
        yield return Tap("Jugar");
        yield return Until(() => Scene == scene && !SceneCurtain.IsBusy, 20f, scene);
        yield return Wait(0.6f);
    }

    // ---- The home ---------------------------------------------------------------------------

    private IEnumerator Home()
    {
        stage.Roll("BERNEOX", "Un claro con un rincón para cada juego");
        yield return Wait(1f);
        for (int i = 0; i < 3; i++) { yield return Drag("Clearing", new Vector2(-0.42f, 0f)); yield return Wait(1.7f); }
        yield return Drag("Clearing", new Vector2(-0.42f, 0f)); yield return Wait(1f);

        stage.Roll("Cada día", "Tres misiones y un camino que nunca castiga por faltar");
        yield return Tap("Misiones de hoy"); yield return Wait(2.6f);
        yield return Tap("Cerrar misiones"); yield return Wait(0.5f);

        stage.Roll("Pase", "Noches de hoguera: premios para todos y un camino dorado");
        yield return Tap("Pase"); yield return Wait(1.4f);
        yield return Drag("Levels", new Vector2(0f, 0.28f), 0.7f); yield return Wait(1.4f);
        yield return Tap("Estilos"); yield return Wait(1.8f);
        yield return Tap("Cerrar pase"); yield return Wait(0.5f);

        stage.Roll("Perfil y ajustes", "Medallas, récords y tema claro u oscuro");
        yield return Tap("Perfil"); yield return Wait(2f);
        yield return Tap("Ajustes"); yield return Wait(1.4f);
        yield return Tap("Tema oscuro"); yield return Wait(1.3f);
        yield return Tap("Juegos"); yield return Wait(2f);
        yield return Tap("Ajustes"); yield return Wait(0.7f);
        yield return Tap("Tema oscuro"); yield return Wait(0.7f);
        yield return Tap("Juegos"); yield return Wait(1f);
    }

    private IEnumerator End()
    {
        yield return Tap("Zombie Survival"); yield return Wait(1.4f);
        stage.Roll("BERNEOX", "Zombie Survival, Piano, Memory y Ajedrez");
        yield return Wait(1f);
        for (int i = 0; i < 3; i++) { yield return Drag("Clearing", new Vector2(-0.42f, 0f)); yield return Wait(1.1f); }
        yield return Wait(1.2f);
    }

    // ---- Piano ------------------------------------------------------------------------------

    private IEnumerator Piano()
    {
        yield return Enter("Piano", "Piano", "Piano", "52 canciones de dominio público en un camino en 3D");
        yield return Wait(1.6f);
        yield return Tap("Himno a la alegría"); yield return Wait(0.9f);
        yield return Tap("Empezar"); yield return Wait(1f);
        PianoGame game = Rules<PianoGame>(Object.FindAnyObjectByType<PianoScreen>());
        stage.Roll("Piano", "Cada tecla que tocas suena, y va cada vez más rápido");
        yield return Perform(game, 11f);
        stage.Roll("Piano", "La Fiebre: tocar bien enciende el teclado y todo vale el doble");
        yield return Perform(game, 40f, () => game.Fever.IsOn);
        yield return Perform(game, 5f);
        stage.Cut();
        int seen = 0;
        PianoLand land = new PianoLand(new PianoRoute(PianoSongs.All.First(s => s.Title == "Himno a la alegría")));
        for (int number = 2; number < 7 && game.Phase != PianoPhase.Finished; number += 2)
        {
            double inside = (land.StartOf(number) + land.EdgeOf(number) + 4) / PianoLens.KeyMetres;
            yield return Perform(game, 400f, () => game.Place >= inside);
            stage.Roll("Piano", seen++ == 0 ? "Un solo mapa: de la ciudad al bosque y más allá" : "Ocho paisajes que se convierten uno en otro");
            yield return Perform(game, 4.5f);
            stage.Cut();
        }
        // It ends in a slip.
        stage.Roll("Piano", "Estrellas, coronas y los metros de tu récord");
        yield return Until(() => game.Phase == PianoPhase.Finished, 12f, "el fallo");
        yield return Until(() => Shows("No, gracias") || Shows("Volver al inicio"), 6f, "el final de la canción");
        yield return Wait(1.6f);
        if (Shows("No, gracias")) { yield return Tap("No, gracias"); yield return Wait(2.6f); }
    }

    /// <summary>Touches every key when it arrives, for some time or until something happens.</summary>
    private IEnumerator Perform(PianoGame game, float seconds, Func<bool> until = null)
    {
        for (float t = 0f; t < seconds && game.Phase != PianoPhase.Finished && (until == null || !until()); t += Frame)
        {
            for (int lane = 0; lane < PianoGame.Lanes; lane++)
                if (stage.IsDown(Keys + lane) && !game.Falling.Any(k => k.IsHeld && k.Lane == lane)) stage.Lift(Keys + lane);
            // A frame is a thirtieth of a second: whoever plays aims at the middle of it.
            double late = (hand.NextDouble() - 0.5) * 0.06 * game.Speed;
            for (FallingKey next = game.Next(); next != null && (game.Phase == PianoPhase.Waiting || game.Place >= next.Start + late); next = game.Next())
            {
                int touched = game.Keys;
                Key(next.Lane);
                if (game.Keys != touched + 1) { stage.Note("la tecla " + touched + " no suena"); break; }
            }
            yield return null;
        }
        for (int lane = 0; lane < PianoGame.Lanes; lane++) if (stage.IsDown(Keys + lane)) stage.Lift(Keys + lane);
    }

    private void Key(int lane)
    {
        if (stage.IsDown(Keys + lane)) stage.Lift(Keys + lane);
        PianoLens lens = new PianoLens((double)stage.Size.x / stage.Size.y);
        lens.Project((lane + 0.5 - PianoGame.Lanes * 0.5) * lens.Lane, 0.35 * PianoLens.KeyMetres, 0, out double x, out double y);
        stage.Press(Keys + lane, new Vector2((float)x * stage.Size.x, (float)y * stage.Size.y));
    }

    // ---- Memory -----------------------------------------------------------------------------

    private IEnumerator Memory()
    {
        yield return Enter("Memory", "Memory", "Memory", "Encuentra las parejas");
        yield return Wait(0.8f);
        yield return Tap("Empezar"); yield return Wait(0.9f);
        MemoryGame game = Rules<MemoryGame>(Object.FindAnyObjectByType<MemoryScreen>());
        int first = 0, other = Enumerable.Range(1, game.Size.Cards - 1).First(i => game.DrawingOf(i) != game.DrawingOf(0));
        yield return Tap("Card " + (first + 1)); yield return Wait(0.3f); yield return Tap("Card " + (other + 1)); yield return Wait(1.1f);
        yield return Solve(game, 0.16f);
        yield return Until(() => Shows("Siguiente nivel"), 6f, "el nivel ganado"); yield return Wait(1.6f);
        yield return Tap("Siguiente nivel"); yield return Wait(1.2f);
        game = Rules<MemoryGame>(Object.FindAnyObjectByType<MemoryScreen>());
        stage.Roll("Memory", "Los poderes se ganan con parejas seguidas");
        yield return Tap("Poder Ojo"); yield return Wait(2f);
        yield return Tap("Card 1"); yield return Wait(0.35f); yield return Tap("Poder Rayo"); yield return Wait(1f);
        yield return Solve(game, 0.1f);
        yield return Wait(2.2f);
    }

    private IEnumerator Solve(MemoryGame game, float pause)
    {
        for (int i = 0; i < game.Size.Cards; i++)
        {
            if (game[i] == MemoryCard.Solved) continue;
            int partner = Enumerable.Range(0, game.Size.Cards).First(o => o != i && game.DrawingOf(o) == game.DrawingOf(i));
            if (game[i] == MemoryCard.Down) { yield return Tap("Card " + (i + 1)); yield return Wait(pause); }
            yield return Tap("Card " + (partner + 1));
            yield return Wait(pause);
        }
    }

    // ---- Chess ------------------------------------------------------------------------------

    private static ChessScreen Table => Object.FindAnyObjectByType<ChessScreen>();
    private static ChessGame Game => Rules<ChessGame>(Table);
    private static bool IsMoving => Field<ChessTable>(Table, "table").IsMoving;
    private static bool IsThinking => Field<object>(Table, "thought") != null;

    private static Vector2 At(int square)
    {
        Transform board = Field<Transform>(Field<ChessTable>(Table, "table"), "board");
        return Camera.main.WorldToScreenPoint(board.TransformPoint(new Vector3((float)ChessReach.X(square), 0.47f, (float)ChessReach.Z(square))));
    }

    private IEnumerator Settle(float most = 60f)
    {
        yield return Until(() => !IsThinking && !IsMoving && (Game.IsMyTurn || Game.IsOver), most, "su jugada");
        yield return Wait(0.25f);
    }

    /// <summary>With two touches, or taking the piece along with the finger.</summary>
    private IEnumerator Push(string move, bool drags = false)
    {
        ChessMove wanted = ChessMove.Parse(move);
        int before = Game.Played.Count;
        if (drags)
        {
            Vector2 from = At(wanted.From), to = At(wanted.To);
            stage.Press(Right, from);
            for (float t = 0f; t <= 1f; t += Frame / 0.5f) { stage.Move(Right, Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t))); yield return null; }
            stage.Move(Right, to); yield return null;
            stage.Lift(Right);
        }
        else
            foreach (int square in new[] { wanted.From, wanted.To })
            {
                stage.Press(Right, At(square)); yield return Wait(0.08f); stage.Lift(Right);
                yield return Wait(square == wanted.From ? 0.4f : 0.1f);
            }
        if (Game.Played.Count == before) stage.Note("no se juega " + move);
    }

    private IEnumerator Chess()
    {
        yield return Enter("Ajedrez", "Chess", "Ajedrez en 3D", "Seis rivales, del Conejo al Coloso");
        yield return Wait(1f);
        for (int i = 0; i < 2; i++) { yield return Tap("Siguiente rival"); yield return Wait(1.1f); }
        yield return Tap(ChessRivals.All[0].Name); yield return Wait(0.8f);
        yield return Tap("Jugar"); yield return Wait(1f);
        yield return Push("e2e4", true); yield return Settle();
        yield return Tap("Pista"); yield return Until(() => !IsThinking, 60f, "la pista"); yield return Wait(1.6f);
        yield return Push(Game.Board.Moves().Any(m => m.Equals(ChessMove.Parse("g1f3"))) ? "g1f3" : Game.Board.Moves()[0].ToString()); yield return Settle();
        yield return Wait(0.6f);
        stage.Cut();
        yield return Tap("Pause"); yield return Wait(0.5f); yield return Tap("Salir al inicio"); yield return Wait(0.5f); yield return Tap("Aceptar");
        yield return Until(() => Scene == "BERNEOXHub" && !SceneCurtain.IsBusy, 20f, "el inicio"); yield return Gifts();
        yield return Tap("Jugar"); yield return Until(() => Scene == "Chess" && !SceneCurtain.IsBusy, 20f, "Ajedrez"); yield return Wait(0.8f);

        stage.Roll("Ajedrez con un amigo", "En el mismo teléfono: el tablero gira hacia quien le toca");
        yield return Tap("Con un amigo"); yield return Wait(1.7f);
        yield return Tap("En este teléfono"); yield return Wait(0.5f);
        yield return Tap("Empezar"); yield return Wait(1f);
        foreach (string each in new[] { "f2f3", "e7e5", "g2g4" }) { yield return Push(each); yield return Settle(); yield return Wait(0.5f); }
        yield return Push("d8h4");
        yield return Until(() => Shows("Otra partida"), 9f, "el resultado"); yield return Wait(2f);
    }

    // ---- Chess online -----------------------------------------------------------------------

    /// <summary>The other phone, without a screen: it says and hears through the same rooms as this one.</summary>
    private sealed class Friend
    {
        private readonly BerneoxFilmStage stage;
        private bool isCalling;
        public readonly DuelRoom Room;
        public ChessMatch Match;

        public Friend(BerneoxFilmStage stage, string code)
        {
            this.stage = stage;
            Room = DuelRoom.Join(code, Guid.NewGuid().ToString("N"), BerneoxDuels.Editions());
        }

        public void Tick(float seconds)
        {
            Room.Tick(seconds);
            DuelCall call = isCalling ? null : Room.Next();
            if (call != null)
            {
                isCalling = true;
                stage.Send(call, answer =>
                {
                    isCalling = false;
                    if (answer == null) Room.Miss(); else Room.Hear(answer);
                });
            }
            if (Room.Phase == DuelPhase.Meeting) Room.GetReady();
            if (Room.Phase == DuelPhase.Playing && Match == null) Match = new ChessMatch(Room);
            Match?.Listen();
        }
    }

    private IEnumerator Online()
    {
        yield return Tap("Ajedrez"); yield return Wait(1f);
        yield return Tap("Jugar"); yield return Until(() => Scene == "Chess" && !SceneCurtain.IsBusy, 20f, "Ajedrez"); yield return Wait(0.8f);
        stage.Roll("Ajedrez en línea", "Cada uno en su teléfono: creas una sala y le mandas el código");
        yield return Tap("Con un amigo"); yield return Wait(0.8f);
        yield return Tap("En línea"); yield return Wait(1.5f);
        yield return Tap("Crear sala");
        yield return Until(() => DuelLink.Room != null && DuelLink.Room.Code.Length > 0, 15f, "la sala"); yield return Wait(2.2f);
        if (DuelLink.Room == null || DuelLink.Room.Code.Length == 0) yield break;
        stage.Note("sala abierta");
        friend = new Friend(stage, DuelLink.Room.Code);
        yield return Until(() => Table != null && Field<ChessMatch>(Table, "match") != null && friend.Match != null, 40f, "el amigo"); yield return Wait(1.2f);
        if (friend.Match == null) yield break;
        stage.Roll("Ajedrez en línea", "Las jugadas van y vienen por internet (aquí, el amigo es un robot)");
        // Whichever side it is, this phone knows a short way to win.
        string[] moves = Game.Mine == ChessSide.Light
            ? new[] { "e2e4", "e7e5", "d1h5", "b8c6", "f1c4", "g8f6", "h5f7" }
            : new[] { "f2f3", "e7e5", "g2g4", "d8h4" };
        foreach (string each in moves)
        {
            int before = Game.Played.Count;
            if (Game.IsMyTurn) yield return Push(each, each == "e2e4" || each == "e7e5");
            else { yield return Wait(0.9f); friend.Match.TryPlay(ChessMove.Parse(each)); }
            yield return Until(() => Game.Played.Count > before && friend.Match.Game.Played.Count > before && !IsMoving, 20f, "la jugada " + each);
            yield return Wait(0.4f);
        }
        stage.Note(Game.Board.Write() == friend.Match.Game.Board.Write() ? "los dos tableros son iguales" : "LOS TABLEROS NO SON IGUALES");
        yield return Until(() => Shows("Revancha"), 9f, "el resultado"); yield return Wait(1.4f);
        friend.Match.AskAgain();
        yield return Until(() => Reads("quiere la revancha"), 12f, "la revancha"); yield return Wait(1.6f);
    }
}
