using System.Collections.Generic;
using Berneox.Chess;
using UnityEngine;

/// <summary>How whoever sits across the board takes what has just happened.</summary>
public enum ChessFeeling { Calm, Thinking, Glad, Hurt, Beaten }

/// <summary>
/// The old stump by the campfire with the board on it: the pieces, which go by themselves to where they have to be, the
/// lights that say where they can go, and the animal that sits across. A square is a metre. It knows no rules: the screen
/// tells it what there is on the board and what to light.
/// </summary>
public sealed class ChessTable : MonoBehaviour
{
    /// <summary>The ground, as far under the wood as the stump is tall.</summary>
    private const float GroundLevel = -6.6f, WoodLevel = 0.42f;
    private const float FloorSize = 170f, MapSize = 90f;
    private const int MapPixels = 64;
    private const float TraySize = 0.6f, LeastTime = 0.24f, TimePerSquare = 0.045f, MostTime = 0.52f;
    private const float TurnSeconds = 0.9f, FirePower = 120f, FireReach = 46f;
    /// <summary>Whoever looks around sees the forest; whoever plays, the board from higher up.</summary>
    private const float SeatDistance = 21f, RestPitch = 40f, PlayPitch = 53f, PitchSpeed = 1.1f;
    private static readonly Vector3 FirePlace = new Vector3(-8.6f, GroundLevel, 11.5f);
    private static readonly string[] Kinds = { null, "Pawn", "Knight", "Bishop", "Rook", "Queen", "King" };

    private static readonly ForestMood NightMood = new ForestMood
    {
        Sun = Rgb(0xA9BCEB), SunPower = 1.15f, SunPitch = 50f, SunYaw = 34f,
        AmbientSky = Rgb(0x59628C), AmbientSide = Rgb(0x54485A), AmbientGround = Rgb(0x3A2C22),
        Top = Rgb(0x05060D), Middle = Rgb(0x141A2C), Horizon = Rgb(0x3B3A4A), Cloud = Rgb(0x252A3C), Clouds = 0.6f, Halo = 0.5f, SunSize = 0.04f, Stars = 0.9f,
        Fog = Rgb(0x1E1D27), FogStart = 26f, FogLength = 52f, FogMost = 0.96f, SunFog = Rgb(0x55608A), SunFogAmount = 0.5f,
        FarHills = Rgb(0x262838), NearHills = Rgb(0x1A1A24), Night = 1f, Wind = 0.8f
    };
    private static readonly ForestMood DawnMood = new ForestMood
    {
        Sun = Rgb(0xFFD8AC), SunPower = 1.25f, SunPitch = 46f, SunYaw = 34f,
        AmbientSky = Rgb(0xA9AEC4), AmbientSide = Rgb(0xB59E8C), AmbientGround = Rgb(0x6A5A44),
        Top = Rgb(0x8FA9CE), Middle = Rgb(0xDCCBC6), Horizon = Rgb(0xF6DDBA), Cloud = Rgb(0xFFF1DE), Clouds = 0.6f, Halo = 0.8f, SunSize = 0.03f,
        Fog = Rgb(0xE4D5BD), FogStart = 26f, FogLength = 56f, FogMost = 0.94f, SunFog = Rgb(0xFBE0B4), SunFogAmount = 0.7f,
        FarHills = Rgb(0xCDBFB4), NearHills = Rgb(0xA79C92), Night = 0.12f, Wind = 0.6f
    };

    /// <summary>Where each rival sits, how big it is here and how high its head gets.</summary>
    private readonly struct Guest
    {
        public readonly string Model;
        public readonly Vector3 Seat;
        public readonly float Size, Head;

        public Guest(string model, float height, float away, float size, float head)
        {
            Model = model;
            Seat = new Vector3(0f, height, away);
            Size = size;
            Head = head;
        }
    }

    /// <summary>In the order of <see cref="ChessRivals.All"/>. The small ones climb onto the stump; the big ones look over it.</summary>
    private static readonly Guest[] Guests =
    {
        new Guest("Animal_Rabbit", 0f, 7f, 12f, 4.3f), new Guest("Animal_Crow", 0f, 7f, 11.5f, 4.4f), new Guest("Animal_Fox", 0f, 7.6f, 6.4f, 4.1f),
        new Guest("Animal_Deer", GroundLevel, 10.6f, 6f, 4.9f), new Guest("Animal_Owl_Wise", 0f, 6.4f, 7f, 4.6f), new Guest("Zombie_Colossus", GroundLevel, 9f, 5.2f, 5f)
    };

    private sealed class Piece
    {
        public Transform Body;
        public ChessKind Kind;
        /// <summary>What it turns into when it arrives, or none.</summary>
        public ChessKind Becomes;
        public ChessSide Side;
        /// <summary>None beside the board.</summary>
        public int Square = ChessSquare.None;
        /// <summary>Its place in the row of those that have been taken, or -1.</summary>
        public int Slot = -1;
        public Vector3 From, To;
        public float FromSize, ToSize, Since, Length, Lift, Weight;
        public bool Moves;
    }

    private readonly List<Piece> pieces = new List<Piece>();
    private readonly List<int> targets = new List<int>();
    private Camera view;
    private Light sun, fire;
    private CampfireFlames flames;
    private SurvivalParticles sparks;
    private Material sky;
    private ForestMood mood;
    private Transform board, guest;
    private Guest seat;
    private int seated = -1;
    private ChessFeeling feeling;
    private float felt, wind, nextFirefly;
    private float turn, turnFrom, turnTo, turnedAt = -10f;
    private int chosen = ChessSquare.None, lastFrom = ChessSquare.None, lastTo = ChessSquare.None, check = ChessSquare.None;
    private ChessMove hint;
    private ChessBoard shown;
    private Piece held;
    private float highest = -1f, lowest = 1f;
    private float lift;
    /// <summary>How near the camera has come to the king that has fallen.</summary>
    private float near, laid;
    private int fallen = ChessSquare.None;
    private bool isWatching;

    /// <summary>Something is still on its way.</summary>
    public bool IsMoving
    {
        get
        {
            if (Time.time < turnedAt + TurnSeconds) return true;
            foreach (Piece each in pieces) if (each.Moves && each != held) return true;
            return false;
        }
    }

    public static ChessTable Create(Camera view)
    {
        ChessTable table = new GameObject("Chess Table").AddComponent<ChessTable>();
        table.view = view;
        table.Build();
        return table;
    }

    // ---- What there is on the board --------------------------------------------------------------

    /// <summary>
    /// Takes every piece to its place in a position: those that are already there stay, the others go, and those that are
    /// not in it are put beside the board. It works the same to play a move, to take it back and to begin again.
    /// </summary>
    /// <param name="isNew">Another game: what is left over is put away and not beside the board.</param>
    public void Show(ChessBoard position, bool isNew = false)
    {
        shown = position;
        fallen = ChessSquare.None;
        held = null;
        List<Piece> loose = new List<Piece>(), away = new List<Piece>();
        List<int> wanted = new List<int>();
        for (int square = 0; square < ChessSquare.Numbers; square++)
            if (ChessSquare.IsInside(square) && !position.IsEmpty(square)) wanted.Add(square);
        foreach (Piece each in pieces)
        {
            if (each.Square == ChessSquare.None) away.Add(each);
            else if (!position.IsEmpty(each.Square) && position.KindAt(each.Square) == Settled(each) && position.SideAt(each.Square) == each.Side)
            {
                wanted.Remove(each.Square);
                // It may have been dragged and let go.
                Send(each, Place(each.Square), 1f, 0.12f, 0f);
            }
            else loose.Add(each);
        }
        if (isNew)
        {
            // Those of the game before do not count as taken in this one.
            foreach (Piece each in away) each.Slot = -1;
        }
        int landed = 0;
        foreach (int square in wanted)
        {
            ChessKind kind = position.KindAt(square);
            ChessSide side = position.SideAt(square);
            Piece found = Nearest(loose, p => p.Side == side && Settled(p) == kind, square) ?? Nearest(away, p => p.Side == side && Settled(p) == kind, square);
            if (found == null)
            {
                found = Nearest(loose, p => p.Side == side && ChessSquare.File(p.Square) - ChessSquare.File(square) is int files && files >= -1 && files <= 1, square);
                if (found != null && !isNew) found.Becomes = kind;
                else found = null;
            }
            if (found != null)
            {
                loose.Remove(found);
                away.Remove(found);
                bool wasAway = found.Square == ChessSquare.None;
                found.Square = square;
                found.Slot = -1;
                Send(found, Place(square), 1f, wasAway || isNew ? MostTime : 0f, found.Kind == ChessKind.Knight || wasAway ? 1.5f : 0.35f);
                continue;
            }
            // It comes down onto its square, one after the other.
            found = new Piece { Kind = kind, Side = side, Square = square, Body = Carve(kind, side) };
            pieces.Add(found);
            found.Body.localPosition = Place(square) + Vector3.up * 5f;
            found.Body.localScale = Vector3.zero;
            Send(found, Place(square), 1f, 0.42f, 0f);
            found.Since += 0.018f * landed++;
        }
        foreach (Piece each in loose)
        {
            each.Square = ChessSquare.None;
            each.Becomes = ChessKind.None;
            each.Slot = isNew ? -1 : FreeSlot(each.Side);
            if (isNew) Send(each, each.Body.localPosition + Vector3.up * 1.5f, 0f, 0.3f, 0f);
            else
            {
                Send(each, SlotPlace(each.Side, each.Slot), TraySize, MostTime, 2.2f);
                // Whoever takes it has to get there first.
                each.Since += 0.2f;
            }
        }
        if (!isNew) return;
        foreach (Piece each in away) if (each.Square == ChessSquare.None) Send(each, each.Body.localPosition + Vector3.up * 1.5f, 0f, 0.3f, 0f);
    }

    private static ChessKind Settled(Piece piece) => piece.Becomes == ChessKind.None ? piece.Kind : piece.Becomes;

    private static Piece Nearest(List<Piece> all, System.Predicate<Piece> fits, int square)
    {
        Piece best = null;
        float nearest = float.MaxValue;
        foreach (Piece each in all)
        {
            if (!fits(each)) continue;
            float away = (each.Body.localPosition - Place(square)).sqrMagnitude;
            if (away >= nearest) continue;
            nearest = away;
            best = each;
        }
        return best;
    }

    /// <summary>Horses are only known by their profile, so they stand a little to the side.</summary>
    private static Quaternion Facing(ChessKind kind, ChessSide side) => Quaternion.Euler(0f, (side == ChessSide.Light ? 0f : 180f) + (kind == ChessKind.Knight ? -52f : 0f), 0f);

    private Transform Carve(ChessKind kind, ChessSide side)
    {
        if (!BerneoxModels.TrySpawn("Chess_" + side + "_" + Kinds[(int)kind], board, out GameObject body)) body = new GameObject(kind.ToString());
        body.transform.SetParent(board, false);
        // The horses look at the other side.
        body.transform.localRotation = Facing(kind, side);
        return body.transform;
    }

    /// <param name="length">Zero for the time that its way deserves.</param>
    private void Send(Piece piece, Vector3 to, float size, float length, float lift)
    {
        Vector3 from = piece.Body.localPosition;
        float way = Vector3.Distance(from, to);
        if (way < 0.001f && Mathf.Abs(piece.Body.localScale.x - size) < 0.001f && piece.Becomes == ChessKind.None)
        {
            piece.Moves = false;
            return;
        }
        piece.Body.gameObject.SetActive(true);
        piece.From = from;
        piece.To = to;
        piece.FromSize = piece.Body.localScale.x;
        piece.ToSize = size;
        piece.Length = length > 0f ? length : Mathf.Min(MostTime, LeastTime + TimePerSquare * way);
        piece.Lift = lift;
        piece.Weight = way > 0.2f && size > 0f ? 1f : 0f;
        piece.Since = Time.time;
        piece.Moves = true;
        if (BerneoxPreferences.ReducedMotion) piece.Length = Mathf.Min(piece.Length, 0.2f);
    }

    private static Vector3 Place(int square) => new Vector3((float)ChessReach.X(square), WoodLevel, (float)ChessReach.Z(square));

    /// <summary>Those that have been taken stand in two rows at each side, the light ones on the right.</summary>
    private static Vector3 SlotPlace(ChessSide side, int slot)
    {
        float x = 5.03f + 0.5f * (slot / 8 % 2);
        // Around the middle, which is where there is room at the sides of the screen from both seats.
        return new Vector3(side == ChessSide.Light ? x : -x, 0f, (side == ChessSide.Light ? 1f : -1f) * (1.75f - 0.5f * (slot % 8)));
    }

    private int FreeSlot(ChessSide side)
    {
        int slot = 0;
        while (pieces.Exists(p => p.Side == side && p.Slot == slot)) slot++;
        return slot;
    }

    /// <summary>What to light: the piece in the hand and where it can go, the last move, the king in danger and the way of a hint.</summary>
    public void Light(int square, List<int> ways, ChessMove last, int inCheck, ChessMove advice)
    {
        chosen = square;
        targets.Clear();
        if (ways != null) targets.AddRange(ways);
        lastFrom = last.IsNone ? ChessSquare.None : last.From;
        lastTo = last.IsNone ? ChessSquare.None : last.To;
        check = inCheck;
        hint = advice;
    }

    /// <summary>The king lies down and the camera comes near to see it.</summary>
    public void Fell(int king)
    {
        fallen = king;
        laid = 0f;
        isWatching = true;
    }

    /// <summary>The camera goes back to its seat, and the king stays as it fell.</summary>
    public void Rest() => isWatching = false;

    // ---- The finger ------------------------------------------------------------------------------

    /// <summary>The square that is touched in the screen, in pixels.</summary>
    public int Find(Vector2 screen, System.Func<int, bool> useful, int chosen = ChessSquare.None)
    {
        Ray ray = view.ScreenPointToRay(screen);
        Vector3 from = board.InverseTransformPoint(ray.origin) - Vector3.up * WoodLevel, way = board.InverseTransformDirection(ray.direction);
        return ChessReach.Find(shown, from.x, from.y, from.z, way.x, way.y, way.z, useful, chosen);
    }

    /// <summary>The piece of a square goes with the finger, a little over the wood.</summary>
    /// <returns>The square that is under it.</returns>
    public int Carry(int square, Vector2 screen)
    {
        held = pieces.Find(p => p.Square == square);
        if (held == null) return ChessSquare.None;
        Ray ray = view.ScreenPointToRay(screen);
        Vector3 from = board.InverseTransformPoint(ray.origin), way = board.InverseTransformDirection(ray.direction);
        if (way.y > -0.01f) return ChessSquare.None;
        Vector3 at = from + way * ((WoodLevel - from.y) / way.y);
        held.Moves = false;
        held.Body.localPosition = new Vector3(Mathf.Clamp(at.x, -4.8f, 4.8f), WoodLevel + 0.45f, Mathf.Clamp(at.z, -4.8f, 4.8f));
        return ChessReach.SquareAt(at.x, at.z);
    }

    /// <summary>The finger has gone: the piece waits to be sent somewhere, or goes back to its square.</summary>
    public void Drop(bool goesBack)
    {
        if (held != null && goesBack) Send(held, Place(held.Square), 1f, 0f, 0f);
        held = null;
    }

    // ---- Whoever sits across ---------------------------------------------------------------------

    /// <param name="rival">Its place in <see cref="ChessRivals.All"/>, or -1 for nobody.</param>
    public void Seat(int rival)
    {
        if (seated == rival) return;
        bool hadGuest = guest != null;
        seated = rival;
        if (hadGuest) Destroy(guest.gameObject);
        guest = null;
        feeling = ChessFeeling.Calm;
        felt = Time.time;
        if (rival < 0) return;
        seat = Guests[rival];
        if (!BerneoxModels.TrySpawnCharacter(seat.Model, transform, out guest, out Animation player)) return;
        guest.localPosition = seat.Seat;
        guest.localRotation = Quaternion.Euler(0f, 180f, 0f);
        guest.localScale = Vector3.one * seat.Size;
        AnimationState idle = player["Idle"];
        if (idle == null) return;
        idle.wrapMode = WrapMode.Loop;
        if (BerneoxPreferences.ReducedMotion) idle.speed = 0f;
        player.Play("Idle");
        if (hadGuest) sparks.Dust(seat.Seat, 8, 3f);
    }

    public void Feel(ChessFeeling next)
    {
        if (feeling == next && next != ChessFeeling.Glad && next != ChessFeeling.Hurt) return;
        feeling = next;
        felt = Time.time;
    }

    /// <summary>The board is turned on the table, so that a side is the near one.</summary>
    public void Turn(ChessSide side, bool atOnce)
    {
        float to = side == ChessSide.Light ? 0f : 180f;
        if (Mathf.Approximately(to, turnTo)) return;
        turnFrom = turn;
        turnTo = to;
        turnedAt = atOnce || BerneoxPreferences.ReducedMotion ? -10f : Time.time;
    }

    /// <summary>Somebody is playing.</summary>
    public bool IsPlaying { get; set; }

    /// <summary>The part of the screen that the interface leaves free for the board: 1 is the top and -1 the bottom.</summary>
    public void Fit(float bottom, float top)
    {
        lowest = bottom;
        highest = top;
    }

    // ---- Every frame -----------------------------------------------------------------------------

    private void Update()
    {
        bool still = BerneoxPreferences.ReducedMotion;
        float time = Time.time;
        turn = Mathf.Lerp(turnFrom, turnTo, Mathf.SmoothStep(0f, 1f, (time - turnedAt) / TurnSeconds));
        board.localRotation = Quaternion.Euler(0f, turn, 0f);
        foreach (Piece each in pieces) if (each.Moves && each != held) Walk(each, time);
        Shine(time, still);
        if (guest != null) Live(time, still);
        float lick = still ? 0.5f : 0.5f * Mathf.PerlinNoise(time * 5f, 0.3f) + 0.5f * Mathf.PerlinNoise(0.7f, time * 11f);
        fire.intensity = FirePower * (0.84f + 0.32f * lick) * Mathf.Lerp(0.35f, 1f, mood.Night);
        if (!still)
        {
            sparks.Embers(FirePlace + Vector3.up * 2.4f);
            if (mood.Night > 0.5f && time >= nextFirefly)
            {
                nextFirefly = time + 0.3f;
                sparks.AddFirefly(new Vector3(Random.Range(-9f, 9f), Random.Range(-3f, 3.4f), Random.Range(5f, 15f)));
            }
        }
        mood.Light(sun, mood.SunPower, mood.Sun, Quaternion.Euler(mood.SunPitch, mood.SunYaw, 0f), Vector3.up * 50f);
        wind = mood.Blow(wind);
        if (sky != null) mood.Paint(sky, mood.SunPower, mood.Sun);
        Frame(still);
    }

    private void Walk(Piece piece, float time)
    {
        float t = Mathf.Clamp01((time - piece.Since) / piece.Length), eased = Mathf.SmoothStep(0f, 1f, t);
        Vector3 at = Vector3.Lerp(piece.From, piece.To, eased);
        // What falls from above does not float down.
        if (piece.From.y > piece.To.y + 3f) at.y = Mathf.Lerp(piece.From.y, piece.To.y, t * t);
        at.y += piece.Lift * 4f * eased * (1f - eased);
        piece.Body.localPosition = at;
        piece.Body.localScale = Vector3.one * Mathf.Lerp(piece.FromSize, piece.ToSize, eased);
        if (t < 1f) return;
        piece.Moves = false;
        if (piece.ToSize <= 0f) piece.Body.gameObject.SetActive(false);
        if (piece.Becomes != ChessKind.None)
        {
            Destroy(piece.Body.gameObject);
            piece.Kind = piece.Becomes;
            piece.Becomes = ChessKind.None;
            piece.Body = Carve(piece.Kind, piece.Side);
            piece.Body.localPosition = piece.To;
            sparks.Sparkle(board.TransformPoint(piece.To + Vector3.up), BerneoxPalette.Lantern);
        }
        if (piece.Weight <= 0f || piece.Square == ChessSquare.None) return;
        BerneoxSound.Play(Sfx.WoodHit, piece.From.y > 3f ? 0.16f : 0.42f, 0.12f);
        sparks.Dust(board.TransformPoint(piece.To), 2, 0.5f);
    }

    private void Shine(float time, bool still)
    {
        float beat = still ? 0.75f : 0.75f + 0.25f * Mathf.Sin(time * 4f);
        Mark(lastFrom, 0.5f, BerneoxPalette.Lantern, 0.22f);
        Mark(lastTo, 0.62f, BerneoxPalette.Lantern, 0.34f);
        if (check != ChessSquare.None) Mark(check, 0.75f, BerneoxPalette.Hex(0xFF4A32), 0.9f * beat);
        if (!hint.IsNone)
        {
            Ring(hint.From, 0.5f, BerneoxPalette.Lantern, 1.5f * beat);
            Ring(hint.To, 0.5f, BerneoxPalette.Lantern, 1.5f * beat);
        }
        if (chosen == ChessSquare.None) return;
        Ring(chosen, 0.52f, BerneoxPalette.Flame, 1.7f);
        foreach (int each in targets)
            if (shown.IsEmpty(each))
            {
                Mark(each, 0.42f, BerneoxPalette.Flame, 1.7f * beat);
                Ring(each, 0.2f, BerneoxPalette.Lantern, 1.6f * beat);
            }
            else Ring(each, 0.52f, BerneoxPalette.Ember, 2.1f * beat);
    }

    private void Mark(int square, float radius, Color color, float level)
    {
        if (square != ChessSquare.None) sparks.Glow(board.TransformPoint(Place(square) + Vector3.up * 0.02f), radius, color, level);
    }

    private void Ring(int square, float radius, Color color, float level) => sparks.Outline(board.TransformPoint(Place(square) + Vector3.up * 0.03f), radius, color, level);

    /// <summary>It breathes with its own animation; what it feels is only how it leans, hops and shakes.</summary>
    private void Live(float time, bool still)
    {
        float since = time - felt, hop = 0f, lean = 0f, shake = 0f, sink = 0f;
        switch (feeling)
        {
            case ChessFeeling.Thinking:
                lean = 7f * Mathf.SmoothStep(0f, 1f, since * 2f) + (still ? 0f : 1.5f * Mathf.Sin(since * 2.4f));
                break;
            case ChessFeeling.Glad:
                hop = Mathf.Exp(-since * 1.6f) * Mathf.Abs(Mathf.Sin(since * 7f)) * 0.7f;
                break;
            case ChessFeeling.Hurt:
                shake = Mathf.Exp(-since * 2.4f) * Mathf.Sin(since * 26f) * 11f;
                break;
            case ChessFeeling.Beaten:
                lean = 13f * Mathf.SmoothStep(0f, 1f, since * 1.2f);
                sink = 0.35f * Mathf.SmoothStep(0f, 1f, since * 1.2f);
                shake = Mathf.Exp(-since * 1.8f) * Mathf.Sin(since * 18f) * 8f;
                break;
        }
        if (still) hop = shake = 0f;
        guest.localPosition = seat.Seat + new Vector3(0f, hop - sink, 0f);
        guest.localRotation = Quaternion.Euler(lean, 180f + shake, 0f);
    }

    private void Frame(bool still)
    {
        lift = still ? IsPlaying ? 1f : 0f : Mathf.MoveTowards(lift, IsPlaying ? 1f : 0f, Time.deltaTime * PitchSpeed);
        float pitch = Mathf.Lerp(RestPitch, PlayPitch, Mathf.SmoothStep(0f, 1f, lift));
        Vector3 eye = Quaternion.Euler(pitch, 0f, 0f) * Vector3.back * SeatDistance;
        // What has to be seen: the near corners of the board, and the head of whoever sits across or the far edge.
        float side = Tangent(eye, new Vector3(4.86f, 0f, -4.75f), pitch, out _);
        Tangent(eye, new Vector3(0f, 0f, -4.9f), pitch, out float low);
        Tangent(eye, seated >= 0 ? new Vector3(0f, seat.Head, seat.Seat.z) : new Vector3(0f, 1.6f, 5f), pitch, out float high);
        float aspect = Mathf.Max(0.3f, (float)Screen.width / Screen.height), clear = Mathf.Max(0.2f, highest - lowest), half = side / aspect, look = pitch;
        for (int i = 0; i < 4; i++)
        {
            float bottom = Mathf.Tan((look - low) * Mathf.Deg2Rad), top = Mathf.Tan((look - high) * Mathf.Deg2Rad);
            half = Mathf.Max(side / aspect, (top - bottom) / clear);
            // The middle of what is seen goes to the middle of the room that there is for it.
            look += Mathf.Atan((highest + lowest) * 0.5f * half - (top + bottom) * 0.5f) * Mathf.Rad2Deg;
        }
        if (highest <= lowest) return;
        near = Mathf.MoveTowards(near, fallen == ChessSquare.None || still || !isWatching ? 0f : 1f, Time.deltaTime * 0.7f);
        laid = still ? 1f : Mathf.Min(1f, laid + Time.deltaTime * 1.3f);
        float closer = Mathf.SmoothStep(0f, 1f, near);
        Quaternion way = Quaternion.Euler(look, 0f, 0f);
        if (closer > 0f)
        {
            Vector3 king = board.TransformPoint(Place(fallen == ChessSquare.None ? ChessSquare.At(4, 4) : fallen));
            way = Quaternion.Slerp(way, Quaternion.LookRotation(king - eye) * Quaternion.Euler(look - pitch, 0f, 0f), 0.42f * closer);
        }
        if (!still) way *= Quaternion.Euler((Mathf.PerlinNoise(Time.time * 0.2f, 0.4f) - 0.5f) * 0.5f, (Mathf.PerlinNoise(0.8f, Time.time * 0.2f) - 0.5f) * 0.7f, 0f);
        view.fieldOfView = 2f * Mathf.Atan(half * (1f - 0.2f * closer)) * Mathf.Rad2Deg;
        view.transform.SetPositionAndRotation(eye, way);
        Topple(Mathf.InverseLerp(0.3f, 1f, laid));
    }

    /// <summary>Tangent across of a point seen from the seat, and the degrees under the horizon at which it is.</summary>
    private static float Tangent(Vector3 eye, Vector3 point, float pitch, out float under)
    {
        Vector3 to = point - eye;
        under = Mathf.Atan2(-to.y, to.z) * Mathf.Rad2Deg;
        float ahead = Vector3.Dot(to, Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward);
        return Mathf.Abs(to.x) / ahead;
    }

    private void Topple(float amount)
    {
        Piece king = fallen == ChessSquare.None ? null : pieces.Find(p => p.Square == fallen && p.Kind == ChessKind.King);
        foreach (Piece each in pieces)
        {
            if (each.Kind != ChessKind.King) continue;
            float lying = each == king ? amount * amount : 0f;
            each.Body.localRotation = Facing(each.Kind, each.Side) * Quaternion.Euler(0f, 0f, -84f * lying);
            if (each == king && !each.Moves) each.Body.localPosition = Place(each.Square) + Vector3.up * 0.32f * lying;
        }
    }

    // ---- The place -------------------------------------------------------------------------------

    private void Build()
    {
        view.nearClipPlane = 0.5f;
        view.farClipPlane = 130f;
        mood = BerneoxPreferences.DarkTheme ? NightMood : DawnMood;
        view.backgroundColor = mood.Fog;
        sun = new GameObject("Chess Moon", typeof(Light)).GetComponent<Light>();
        sun.transform.SetParent(transform, false);
        sun.type = LightType.Directional;
        sun.shadows = PictureLook.Shadows;
        sun.shadowStrength = 0.85f;
        Material paint = BerneoxModels.GetMaterial("Sky");
        if (paint != null)
        {
            sky = new Material(paint);
            RenderSettings.skybox = sky;
            view.clearFlags = CameraClearFlags.Skybox;
        }
        sparks = gameObject.AddComponent<SurvivalParticles>();
        BuildFloor();
        Put("Chess_Table", Vector3.zero, 0f, 1f);
        board = new GameObject("Board").transform;
        board.SetParent(transform, false);
        if (BerneoxModels.TrySpawn("Chess_Board", board, out GameObject wood)) wood.transform.localPosition = Vector3.up * WoodLevel;

        Put("Hub_Campfire", FirePlace, 20f, 4f);
        flames = CampfireFlames.Create(transform, FirePlace + Vector3.up * 0.3f);
        flames.transform.localScale = Vector3.one * 4f;
        Berneox.Pass.Look look = BerneoxPass.Worn(Berneox.Pass.LookKind.Fire);
        flames.Dress(look == null ? (Color?)null : BerneoxPass.ColorOf(look));
        fire = new GameObject("Fire Light", typeof(Light)).GetComponent<Light>();
        fire.transform.SetParent(transform, false);
        fire.transform.localPosition = new Vector3(-7.4f, 4.6f, 4.5f);
        fire.type = LightType.Point;
        fire.shadows = LightShadows.None;
        fire.color = look == null ? BerneoxPalette.Hex(0xFF9448) : BerneoxPass.ColorOf(look, 1);
        fire.range = FireReach;

        // Only the part of the forest that is seen from the seat. The same place always.
        var random = new System.Random(5);
        float Between(float from, float to) => from + (float)random.NextDouble() * (to - from);
        string[] trees = { "Tree_Pine_A", "Tree_Twisted_A", "Tree_Pine_B", "Tree_Bare_A", "Tree_Pine_C" };
        for (int i = 0; i < 18; i++)
        {
            float angle = -58f + 116f * (i + 0.5f) / 18f + Between(-2f, 2f), away = i % 2 == 0 ? Between(24f, 29f) : Between(33f, 44f);
            Put(trees[i % trees.Length], Ground(angle, away), Between(0f, 360f), Between(3f, 4.2f));
        }
        string[] small = { "Plant_Fern", "Plant_Mushroom_Glow", "Plant_Grass_A", "Bush_Dry_A", "Rock_B", "Plant_Mushroom_Red", "Plant_Grass_B", "Log_Mossy" };
        for (int i = 0; i < 22; i++)
        {
            Vector3 at = Ground(-66f + 132f * (i + 0.5f) / 22f, Between(12.5f, 20f));
            if ((at - FirePlace).sqrMagnitude > 16f) Put(small[i % small.Length], at, Between(0f, 360f), Between(2.6f, 3.8f));
        }
    }

    private static Vector3 Ground(float angle, float away) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward * away + Vector3.up * GroundLevel;

    private void Put(string model, Vector3 position, float yaw, float size)
    {
        if (!BerneoxModels.TrySpawn(model, transform, out GameObject item)) return;
        item.transform.localPosition = position;
        item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        item.transform.localScale = Vector3.one * size;
    }

    private void BuildFloor()
    {
        Material paint = BerneoxModels.GetMaterial("Ground");
        if (paint != null && paint.HasProperty("_MapTex"))
        {
            paint = new Material(paint);
            paint.SetTexture("_MapTex", PaintMap());
            paint.SetFloat("_MapSize", MapSize);
        }
        const float half = FloorSize * 0.5f;
        Mesh mesh = new Mesh
        {
            name = "Chess Floor", vertices = new[] { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) },
            normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
        mesh.RecalculateBounds();
        GameObject floor = new GameObject("Chess Floor", typeof(MeshFilter), typeof(MeshRenderer));
        floor.transform.SetParent(transform, false);
        floor.transform.localPosition = Vector3.up * GroundLevel;
        floor.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = paint;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Trodden earth around the fire and the stump, and fallen leaves beyond.</summary>
    private static Texture2D PaintMap()
    {
        var pixels = new Color32[MapPixels * MapPixels];
        for (int y = 0; y < MapPixels; y++)
        for (int x = 0; x < MapPixels; x++)
        {
            Vector2 at = new Vector2((x + 0.5f) / MapPixels - 0.5f, (y + 0.5f) / MapPixels - 0.5f) * MapSize;
            float away = Mathf.Min(at.magnitude - 4f, (at - new Vector2(FirePlace.x, FirePlace.z)).magnitude);
            float litter = Mathf.PerlinNoise(at.x * 0.12f + 40f, at.y * 0.12f + 40f) * Mathf.InverseLerp(6f, 14f, away);
            pixels[y * MapPixels + x] = new Color(Mathf.InverseLerp(11f, 5f, away), litter, Mathf.InverseLerp(16f, 26f, away) * 0.6f, 1f - litter * 0.6f);
        }
        Texture2D map = new Texture2D(MapPixels, MapPixels, TextureFormat.RGBA32, false, true) { name = "Chess Map", wrapMode = TextureWrapMode.Clamp };
        map.SetPixels32(pixels);
        map.Apply(false, true);
        return map;
    }

    private void OnDestroy()
    {
        ForestMood.Clear();
        RenderSettings.fog = false;
        if (sky != null) Destroy(sky);
    }

    private static Color Rgb(int value) => BerneoxPalette.Hex(value);
}
