using Berneox.Survival;
using UnityEngine;

/// <summary>
/// Heads, arms and legs that come off a zombie: they fly, bounce, lie in the grass for a while and sink into
/// it. The same few pieces are used again and again, so a crowded round creates nothing new.
/// </summary>
public sealed class LooseLimbs : MonoBehaviour
{
    private const int Most = 12;
    private const float Gravity = 13f, Bounce = 0.36f, Friction = 0.5f, SlowestBounce = 1.1f;
    private const float RestSeconds = 7f, SinkSeconds = 1.4f, SinkDepth = 0.35f;
    private static readonly string[] Names = { null, "Head", "ArmL", "ArmR", "LegR" };
    // From the joint to the middle of the piece, and how high it lies on the ground.
    private static readonly Vector3[] Middles = { default, new Vector3(0f, 0.12f, 0f), new Vector3(-0.07f, -0.33f, 0f), new Vector3(0.07f, -0.33f, 0f), new Vector3(0f, -0.2f, 0f) };
    private static readonly float[] Thickness = { 0f, 0.13f, 0.06f, 0.06f, 0.08f };

    private sealed class Piece
    {
        public Transform Body;
        public MeshFilter Shape;
        public Limb Limb;
        public Vector3 Velocity, Axis;
        public float Spin, Size, LandedAt;
        public bool Flies, Lies;
        public Quaternion Bed;
    }

    private readonly Piece[] pieces = new Piece[Most];
    private int next;

    public static LooseLimbs Current { get; private set; }

    private void Awake()
    {
        Current = this;
        Material skin = BerneoxModels.GetMaterial("Body");
        for (int i = 0; i < pieces.Length; i++)
        {
            GameObject body = new GameObject("Loose Limb");
            body.transform.SetParent(transform, false);
            Piece piece = pieces[i] = new Piece { Body = body.transform, Shape = body.AddComponent<MeshFilter>() };
            body.AddComponent<MeshRenderer>().sharedMaterial = skin;
            piece.Body.gameObject.SetActive(false);
        }
        // Read before the first round, so the first blow does not have to wait for them.
        foreach (string look in CharacterModelView.ZombieLooks) SurvivalWorld.Current.Later(SurvivalWorld.Last, () => BerneoxModels.GetPart(look, Names[1]));
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    /// <param name="look">Name of the model that it comes off.</param>
    /// <param name="joint">Where it was held.</param>
    /// <param name="away">Direction of the blow.</param>
    public void Throw(string look, Limb limb, Vector3 joint, Quaternion facing, float size, Vector3 away, bool heavy)
    {
        Mesh shape = limb == Limb.None ? null : BerneoxModels.GetPart(look, Names[(int)limb]);
        if (shape == null) return;
        Piece piece = pieces[next];
        next = (next + 1) % pieces.Length;
        piece.Shape.sharedMesh = shape;
        piece.Limb = limb;
        piece.Size = size;
        piece.Body.localScale = Vector3.one * size;
        piece.Body.SetPositionAndRotation(joint + facing * (Middles[(int)limb] * size), facing);
        float strength = heavy ? 1f : 0.65f;
        Vector3 aside = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
        piece.Velocity = (away * Random.Range(2.6f, 4.2f) + aside) * strength + Vector3.up * Random.Range(3.2f, 4.8f) * (limb == Limb.Leg ? 0.7f : 1f);
        piece.Axis = (Vector3.Cross(Vector3.up, piece.Velocity) + Random.insideUnitSphere * 1.5f).normalized;
        piece.Spin = Random.Range(360f, 720f) * strength;
        piece.Flies = true;
        piece.Lies = false;
        piece.Body.gameObject.SetActive(true);
        if (SurvivalParticles.Current != null) SurvivalParticles.Current.Sever(joint, away, size);
    }

    private void Update()
    {
        float step = Time.deltaTime;
        if (step <= 0f) return;
        foreach (Piece piece in pieces)
        {
            if (piece.Flies) Fly(piece, step);
            else if (piece.Lies) Rest(piece, step);
        }
    }

    private static void Fly(Piece piece, float step)
    {
        piece.Velocity += Vector3.down * Gravity * step;
        Vector3 place = piece.Body.position + piece.Velocity * step;
        Quaternion turned = Quaternion.AngleAxis(piece.Spin * step, piece.Axis) * piece.Body.rotation;
        float ground = ForestGround.HeightAt(place.x, place.z) + Thickness[(int)piece.Limb] * piece.Size;
        if (place.y <= ground && piece.Velocity.y < 0f)
        {
            place.y = ground;
            if (SurvivalParticles.Current != null) SurvivalParticles.Current.Dust(place, 3, 0.55f);
            piece.Velocity = new Vector3(piece.Velocity.x * Friction, -piece.Velocity.y * Bounce, piece.Velocity.z * Friction);
            piece.Spin *= 0.45f;
            if (piece.Velocity.y < SlowestBounce) Land(piece, turned);
        }
        piece.Body.SetPositionAndRotation(place, turned);
    }

    /// <summary>An arm or a leg ends lying along the ground; a head stays as it fell.</summary>
    private static void Land(Piece piece, Quaternion turned)
    {
        piece.Flies = false;
        piece.Lies = true;
        piece.LandedAt = Time.time;
        piece.Bed = turned;
        if (piece.Limb == Limb.Head) return;
        Vector3 along = turned * Vector3.up;
        along.y = 0f;
        along = along.sqrMagnitude < 0.01f ? Vector3.forward : along.normalized;
        // On its side, so that a tool still held by the hand lies flat too.
        piece.Bed = Quaternion.LookRotation(Vector3.Cross(Vector3.up, along), along);
    }

    private static void Rest(Piece piece, float step)
    {
        float passed = Time.time - piece.LandedAt;
        Vector3 place = piece.Body.position;
        if (passed < 1f)
        {
            // The last of its way, rolling until it stops.
            float left = 1f - passed;
            place = ForestGround.Floor(place + new Vector3(piece.Velocity.x, 0f, piece.Velocity.z) * (left * left * step), Thickness[(int)piece.Limb] * piece.Size);
            piece.Body.SetPositionAndRotation(place, Quaternion.Slerp(piece.Body.rotation, piece.Bed, 1f - Mathf.Exp(-9f * step)));
            return;
        }
        if (passed < RestSeconds) return;
        piece.Body.position = place + Vector3.down * (SinkDepth * piece.Size / SinkSeconds * step);
        if (passed < RestSeconds + SinkSeconds) return;
        piece.Lies = false;
        piece.Body.gameObject.SetActive(false);
    }
}
