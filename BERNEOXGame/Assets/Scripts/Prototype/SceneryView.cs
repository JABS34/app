using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Knows what the camera sees, and keeps the forest readable and cheap to draw. The scenery is kept by
/// squares of land: those behind the camera are switched off whole, unless their shadow falls ahead.
/// Trees that would cover the survivor leave only their shadow, and small things stop being drawn
/// where the haze already hides them.
/// </summary>
[DefaultExecutionOrder(50)]
public sealed class SceneryView : MonoBehaviour
{
    /// <summary>Things that stop being drawn a little before the haze hides them.</summary>
    public const int DetailLayer = 8;
    private const float DetailDistance = 42f;
    private const float DetailSize = 1.6f;
    private const float CellSize = 16f;
    // The wind bends the trees, and those that are cut fall to one side.
    private const float CellMargin = 2f;
    // The longest of the shadow distances in Assets/Settings.
    private const float ShadowDistance = 50f;
    // Whoever looks around quickly does not make the same trees come and go.
    private const float HideAfter = 0.5f;
    // Trees in front of the survivor must stay visible while they are being cut.
    private const float ClearBeforePlayer = 2.6f;
    private const float ClearRadius = 2.6f;
    private const float ClearReach = 12f;

    private readonly List<Tree> trees = new List<Tree>();
    private readonly List<Cell> cells = new List<Cell>();
    private readonly Dictionary<Vector3Int, Cell> cellAt = new Dictionary<Vector3Int, Cell>();
    private readonly Plane[] planes = new Plane[6];
    private readonly Vector3[] sides = new Vector3[6];
    private readonly float[] offsets = new float[6];
    private Camera eye;
    private Transform view;
    private bool knows;

    public static SceneryView Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => Current = null;

    private void Awake() => Current = this;

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Start()
    {
        eye = Camera.main;
        if (eye == null) return;
        view = eye.transform;
        float[] distances = new float[32];
        distances[DetailLayer] = DetailDistance;
        eye.layerCullDistances = distances;
    }

    /// <summary>True when a ball around that point may be on the screen. Without a camera everything is.</summary>
    public static bool Sees(Vector3 point, float radius) => Current == null || !Current.knows || Current.IsInSight(point, radius);

    /// <summary>A tree, which steps aside when it would cover the survivor. It has to be in its place already.</summary>
    public void AddTree(Transform root)
    {
        Renderer[] parts = root.GetComponentsInChildren<Renderer>(true);
        trees.Add(new Tree { Place = root.position, Parts = parts });
        foreach (Renderer part in parts) Add(part);
    }

    /// <summary>Something that never moves from where it is now.</summary>
    public void Add(Renderer item)
    {
        Bounds box = item.bounds;
        Vector3 middle = box.center;
        bool small = item.gameObject.layer == DetailLayer;
        // What is seen from less far away is kept apart.
        var key = new Vector3Int(Mathf.FloorToInt(middle.x / CellSize), small ? 1 : 0, Mathf.FloorToInt(middle.z / CellSize));
        box.Expand(CellMargin * 2f);
        if (!cellAt.TryGetValue(key, out Cell cell)) cells.Add(cellAt[key] = cell = new Cell { Box = box, IsSmall = small });
        else cell.Box.Encapsulate(box);
        cell.Items.Add(item);
        item.enabled = cell.IsOn;
    }

    public static void MarkIfSmall(Renderer item)
    {
        if (item.bounds.size.magnitude < DetailSize) item.gameObject.layer = DetailLayer;
    }

    private void LateUpdate()
    {
        if (view == null) return;
        // In the order in which they usually leave something out: the sides first.
        GeometryUtility.CalculateFrustumPlanes(eye, planes);
        for (int i = 0; i < planes.Length; i++)
        {
            sides[i] = planes[i].normal;
            offsets[i] = planes[i].distance;
        }
        knows = true;
        ShowCells();
        SurvivalSession session = SurvivalSession.Current;
        if (session != null) ClearTheWay(session.Player.transform.position);
    }

    // ---- What is behind -------------------------------------------------------------------------

    private void ShowCells()
    {
        Vector3 from = view.position, shade = ForestSky.LightWay;
        float now = Time.unscaledTime, shadows = ShadowDistance;
        foreach (Cell cell in cells)
        {
            Vector3 middle = cell.Box.center, half = cell.Box.extents;
            float away = DistanceTo(from, middle, half);
            // Something behind whoever looks still throws its shadow ahead.
            float reach = away > shadows || cell.IsSmall ? 0f : Mathf.Min(shadows, (middle.y + half.y) / Mathf.Max(0.05f, -shade.y));
            bool seen = !(cell.IsSmall && away > DetailDistance) && IsInSight(middle, half, shade * reach);
            if (seen) cell.SeenAt = now;
            if (seen == cell.IsOn || !seen && now - cell.SeenAt < HideAfter) continue;
            cell.IsOn = seen;
            foreach (Renderer item in cell.Items) if (item != null) item.enabled = seen;
        }
    }

    private static float DistanceTo(Vector3 from, Vector3 middle, Vector3 half)
    {
        float x = Mathf.Max(0f, Mathf.Abs(from.x - middle.x) - half.x), z = Mathf.Max(0f, Mathf.Abs(from.z - middle.z) - half.z);
        return Mathf.Sqrt(x * x + z * z);
    }

    private bool IsInSight(Vector3 point, float radius)
    {
        for (int i = 0; i < sides.Length; i++)
            if (Vector3.Dot(sides[i], point) + offsets[i] < -radius) return false;
        return true;
    }

    /// <param name="sweep">The box also counts anywhere along this way, which is how far its shadow goes.</param>
    private bool IsInSight(Vector3 middle, Vector3 half, Vector3 sweep)
    {
        for (int i = 0; i < sides.Length; i++)
        {
            Vector3 side = sides[i];
            float nearest = Vector3.Dot(side, middle) + offsets[i] + Mathf.Abs(side.x) * half.x + Mathf.Abs(side.y) * half.y + Mathf.Abs(side.z) * half.z;
            if (nearest + Mathf.Max(0f, Vector3.Dot(side, sweep)) < 0f) return false;
        }
        return true;
    }

    // ---- What is in the way ---------------------------------------------------------------------

    private void ClearTheWay(Vector3 player)
    {
        Vector3 from = view.position, path = player - from;
        path.y = 0f;
        float length = path.magnitude;
        path = length > 0.01f ? path / length : Vector3.forward;
        length = Mathf.Max(0f, length - ClearBeforePlayer);
        // From the eyes of the survivor there is nobody behind the trees to be uncovered.
        bool outside = !PrototypeFollowCamera.ShowsHands;
        foreach (Tree tree in trees)
        {
            Vector3 offset = tree.Place - from;
            offset.y = 0f;
            bool covers = false;
            if (outside && offset.sqrMagnitude < ClearReach * ClearReach)
            {
                Vector3 nearest = path * Mathf.Clamp(Vector3.Dot(offset, path), 0f, length);
                covers = (offset - nearest).sqrMagnitude < ClearRadius * ClearRadius;
            }
            if (covers == tree.Hidden) continue;
            tree.Hidden = covers;
            foreach (Renderer part in tree.Parts)
                part.shadowCastingMode = covers ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }

    private sealed class Tree
    {
        public Vector3 Place;
        public Renderer[] Parts;
        public bool Hidden;
    }

    private sealed class Cell
    {
        public Bounds Box;
        public readonly List<Renderer> Items = new List<Renderer>();
        public bool IsSmall;
        public bool IsOn = true;
        public float SeenAt;
    }
}
