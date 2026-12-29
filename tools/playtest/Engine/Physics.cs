using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }

    public class Collider : Component
    {
        private bool on = true;
        public bool enabled { get => on; set { on = value; Physics.DirtyAll(); } }
        public bool isTrigger { get; set; }
        internal override void OnAttached() => Physics.DirtyAll();
        internal Bounds bounds;
        /// <summary>Nearest point of the solid; the point itself when it is inside.</summary>
        internal virtual Vector3 Closest(Vector3 p) => p;
        internal virtual Bounds Measure() => new Bounds();
    }
    public class BoxCollider : Collider
    {
        private Vector3 offset, dimensions = Vector3.one;
        public Vector3 center { get => offset; set { offset = value; Physics.Dirty(gameObject); } }
        public Vector3 size { get => dimensions; set { dimensions = value; Physics.Dirty(gameObject); } }
        internal Vector3 Half => Abs(Vector3.Scale(transform.lossyScale, size)) * 0.5f;
        internal Vector3 Middle => transform.TransformPoint(center);
        // Solids that stand still are measured once; moving one makes the grid measure it again.
        private Vector3 half, middle;
        private Quaternion turn, back;
        internal override Vector3 Closest(Vector3 p)
        {
            Vector3 local = back * (p - middle);
            return middle + turn * new Vector3(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y), Mathf.Clamp(local.z, -half.z, half.z));
        }
        internal override Bounds Measure()
        {
            Vector3 h = half = Half; Quaternion r = turn = transform.rotation;
            middle = Middle;
            back = Quaternion.Inverse(turn);
            Vector3 x = Abs(r * new Vector3(h.x, 0f, 0f)), y = Abs(r * new Vector3(0f, h.y, 0f)), z = Abs(r * new Vector3(0f, 0f, h.z));
            return new Bounds(Middle, (x + y + z) * 2f);
        }
        private static Vector3 Abs(Vector3 v) => new Vector3(MathF.Abs(v.x), MathF.Abs(v.y), MathF.Abs(v.z));
    }
    /// <summary>A shape made of triangles. A regular net of heights, as a piece of land is, is followed exactly; the rest answers with its box.</summary>
    public class MeshCollider : BoxCollider
    {
        public bool convex { get; set; }
        private Mesh shape;
        public Mesh sharedMesh { get => shape; set { shape = value; Read(); Physics.DirtyAll(); } }
        internal bool IsLand => heights != null;
        private float[,] heights;
        private float left, back, stepX, stepZ, lowest, highest;
        internal override void OnAttached()
        {
            Mesh mesh = GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh) { center = mesh.LocalBounds.center; size = mesh.LocalBounds.size; }
            base.OnAttached();
        }
        private void Read()
        {
            heights = null;
            if (!shape || shape.vertices.Length < 9) return;
            int side = (int)MathF.Round(MathF.Sqrt(shape.vertices.Length));
            Vector3[] points = shape.vertices;
            if (side * side != points.Length || points[1].x != points[0].x || points[side].z != points[0].z) return;
            left = points[0].x; back = points[0].z;
            stepX = (points[^1].x - left) / (side - 1); stepZ = (points[^1].z - back) / (side - 1);
            heights = new float[side, side];
            lowest = float.MaxValue; highest = float.MinValue;
            for (int i = 0; i < side; i++) for (int j = 0; j < side; j++)
            {
                float high = heights[i, j] = points[i * side + j].y;
                lowest = MathF.Min(lowest, high); highest = MathF.Max(highest, high);
            }
        }
        internal bool Covers(Vector3 p)
        {
            Vector3 at = p - transform.position;
            int last = heights.GetLength(0) - 1;
            return at.x >= left - 1e-4f && at.z >= back - 1e-4f && at.x <= left + stepX * last + 1e-4f && at.z <= back + stepZ * last + 1e-4f;
        }
        /// <summary>Height of the surface over or under a point, and which way it looks.</summary>
        internal float Surface(Vector3 p, out Vector3 normal)
        {
            Vector3 at = p - transform.position;
            int last = heights.GetLength(0) - 1;
            float x = Mathf.Clamp((at.x - left) / stepX, 0f, last), z = Mathf.Clamp((at.z - back) / stepZ, 0f, last);
            int i = Math.Min(last - 1, (int)x), j = Math.Min(last - 1, (int)z);
            float u = x - i, v = z - j, a = heights[i, j], b = heights[i + 1, j], c = heights[i, j + 1], d = heights[i + 1, j + 1], alongX, alongZ, y;
            if (u + v <= 1f) { alongX = b - a; alongZ = c - a; y = a + alongX * u + alongZ * v; }
            else { alongX = d - c; alongZ = d - b; y = d - alongX * (1f - u) - alongZ * (1f - v); }
            normal = new Vector3(-alongX / stepX, 1f, -alongZ / stepZ).normalized;
            return y + transform.position.y;
        }
        internal override Vector3 Closest(Vector3 p)
        {
            if (heights == null) return base.Closest(p);
            int last = heights.GetLength(0) - 1;
            Vector3 origin = transform.position, inside = new Vector3(Mathf.Clamp(p.x, origin.x + left, origin.x + left + stepX * last), p.y, Mathf.Clamp(p.z, origin.z + back, origin.z + back + stepZ * last));
            float over = inside.y - Surface(inside, out Vector3 normal);
            // Under the land everything is solid.
            return over <= 0f ? inside : inside - normal * (over * normal.y);
        }
        internal override Bounds Measure()
        {
            if (heights == null) return base.Measure();
            int last = heights.GetLength(0) - 1;
            Vector3 low = transform.position + new Vector3(left, lowest - 4f, back), high = transform.position + new Vector3(left + stepX * last, highest, back + stepZ * last);
            return new Bounds((low + high) * 0.5f, high - low);
        }
    }
    public class SphereCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; } = 0.5f;
        private float Reach { get { Vector3 s = transform.lossyScale; return radius * MathF.Max(MathF.Abs(s.x), MathF.Max(MathF.Abs(s.y), MathF.Abs(s.z))); } }
        internal override Vector3 Closest(Vector3 p) { Vector3 c = transform.TransformPoint(center); return c + Vector3.ClampMagnitude(p - c, Reach); }
        internal override Bounds Measure() => new Bounds(transform.TransformPoint(center), Vector3.one * Reach * 2f);
    }
    public class CapsuleCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; } = 0.5f;
        public float height { get; set; } = 1f;
        public int direction { get; set; } = 1;
        internal (Vector3 a, Vector3 b, float r) Shape
        {
            get
            {
                Vector3 s = transform.lossyScale;
                float r = radius * MathF.Max(MathF.Abs(s.x), MathF.Abs(s.z)), half = MathF.Max(0f, height * MathF.Abs(s.y) * 0.5f - r);
                Vector3 c = transform.TransformPoint(center), axis = transform.rotation * Vector3.up * half;
                return (c - axis, c + axis, r);
            }
        }
        internal override Vector3 Closest(Vector3 p)
        {
            var (a, b, r) = this is CharacterController ? Shape : still;
            Vector3 along = b - a;
            float t = along.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, along) / along.sqrMagnitude);
            Vector3 c = a + along * t;
            return c + Vector3.ClampMagnitude(p - c, r);
        }
        private (Vector3 a, Vector3 b, float r) still;
        internal override Bounds Measure()
        {
            var (a, b, r) = still = Shape;
            Vector3 d = b - a;
            return new Bounds((a + b) * 0.5f, new Vector3(MathF.Abs(d.x), MathF.Abs(d.y), MathF.Abs(d.z)) + Vector3.one * r * 2f);
        }
    }

    public class CharacterController : CapsuleCollider
    {
        public CharacterController() { height = 2f; }
        public float slopeLimit { get; set; } = 45f;
        public float stepOffset { get; set; } = 0.3f;
        public float skinWidth { get; set; } = 0.08f;
        public bool isGrounded { get; private set; }
        public Vector3 velocity { get; private set; }
        public CollisionFlags collisionFlags { get; private set; }

        public CollisionFlags Move(Vector3 motion)
        {
            Physics.Steps++;
            Vector3 start = transform.position;
            isGrounded = false;
            CollisionFlags flags = CollisionFlags.None;
            // Several short steps, pushing the capsule out of whatever it entered.
            int steps = Mathf.Max(1, Mathf.CeilToInt(motion.magnitude / 0.15f));
            Vector3 at = start;
            for (int i = 0; i < steps; i++)
            {
                at += motion / steps;
                for (int pass = 0; pass < 3; pass++) if (!Separate(ref at, ref flags)) break;
            }
            transform.position = at;
            if (Time.deltaTime > 0f) velocity = (at - start) / Time.deltaTime;
            return collisionFlags = flags;
        }
        private bool Separate(ref Vector3 at, ref CollisionFlags flags)
        {
            float scale = transform.lossyScale.x, r = radius * scale, half = height * transform.lossyScale.y * 0.5f;
            bool moved = false;
            Vector3 low = at + center - Vector3.up * (half - r), high = at + center + Vector3.up * (half - r);
            foreach (Collider other in Physics.Near(new Bounds(at + center, new Vector3(r * 2f + 0.2f, half * 2f + 0.2f, r * 2f + 0.2f))))
            {
                if (ReferenceEquals(other, this) || other.isTrigger) continue;
                if (other is MeshCollider { IsLand: true } land)
                {
                    // Land lifts whoever walks on it, and nobody slides down a slope that can be walked.
                    if (!land.Covers(at)) continue;
                    float surface = land.Surface(low, out Vector3 up), lift = surface + r / MathF.Max(0.2f, up.y) - low.y;
                    if (lift <= 0f) continue;
                    if (up.y > MathF.Cos(slopeLimit * MathF.PI / 180f)) { isGrounded = true; flags |= CollisionFlags.Below; } else flags |= CollisionFlags.Sides;
                    Vector3 raise = Vector3.up * (lift + 0.0005f);
                    at += raise; low += raise; high += raise;
                    moved = true;
                    continue;
                }
                Vector3 best = Vector3.zero;
                float depth = 0f;
                for (int i = 0; i <= 4; i++)
                {
                    Vector3 p = Vector3.Lerp(low, high, i / 4f), gap = p - other.Closest(p);
                    float distance = gap.magnitude;
                    if (distance >= r || r - distance <= depth) continue;
                    depth = r - distance;
                    best = distance > 1e-4f ? gap / distance : Vector3.up;
                }
                if (depth <= 0f) continue;
                if (best.y > 0.7f) { isGrounded = true; flags |= CollisionFlags.Below; }
                else { flags |= best.y < -0.7f ? CollisionFlags.Above : CollisionFlags.Sides; if (best.y > -0.7f && best.y < 0.7f) best = new Vector3(best.x, 0f, best.z).normalized; }
                Vector3 push = best * (depth + 0.0005f);
                at += push; low += push; high += push;
                moved = true;
            }
            return moved;
        }
    }

    public struct RaycastHit
    {
        public Collider collider { get; internal set; }
        public float distance { get; internal set; }
        public Vector3 normal { get; internal set; }
        public Vector3 point { get; internal set; }
        public Transform transform => collider.transform;
    }

    /// <summary>
    /// Approximate physics: solids answer with their nearest point and casts advance by that distance.
    /// There are no rigid bodies, slopes or friction.
    /// </summary>
    public static class Physics
    {
        private const float Cell = 6f;
        public const int DefaultRaycastLayers = -5, AllLayers = -1;
        public static Vector3 gravity => new Vector3(0f, -9.81f, 0f);
        private static readonly Dictionary<(int, int), List<Collider>> Grid = new Dictionary<(int, int), List<Collider>>();
        private static readonly List<Collider> Large = new List<Collider>();
        private static readonly HashSet<Collider> Moving = new HashSet<Collider>();
        private static readonly List<Collider> Found = new List<Collider>();
        private static readonly HashSet<GameObject> Changed = new HashSet<GameObject>();
        private static bool stale = true;
        internal static int Rebuilds;
        internal static readonly Dictionary<string, int> Movers = new Dictionary<string, int>();
        /// <summary>Questions asked to the physics and steps of characters, for the session that counts the work.</summary>
        public static int Queries, Steps;

        internal static void DirtyAll() => stale = true;
        internal static void Dirty(GameObject o)
        {
            if (stale) return;
            foreach (Component c in o.components) if (c is Collider && c && !(c is CharacterController)) { stale = true; Movers[o.name] = Movers.GetValueOrDefault(o.name) + 1; return; }
        }

        private static void Refresh()
        {
            if (stale)
            {
                stale = false;
                Rebuilds++;
                Grid.Clear(); Large.Clear(); Moving.Clear();
                foreach (GameObject o in World.Objects)
                    foreach (Component c in o.components)
                    {
                        if (!(c is Collider collider) || c.destroyed || !collider.enabled || !o.activeInHierarchy) continue;
                        if (c is CharacterController) { Moving.Add(collider); continue; }
                        collider.bounds = collider.Measure();
                        Vector3 low = collider.bounds.min, high = collider.bounds.max;
                        if (high.x - low.x > Cell * 6f || high.z - low.z > Cell * 6f) { Large.Add(collider); continue; }
                        for (int x = Mathf.FloorToInt(low.x / Cell); x <= Mathf.FloorToInt(high.x / Cell); x++)
                            for (int z = Mathf.FloorToInt(low.z / Cell); z <= Mathf.FloorToInt(high.z / Cell); z++)
                            {
                                if (!Grid.TryGetValue((x, z), out List<Collider> cell)) Grid[(x, z)] = cell = new List<Collider>();
                                cell.Add(collider);
                            }
                    }
            }
        }
        internal static List<Collider> Near(Bounds area)
        {
            Refresh();
            Found.Clear();
            Vector3 low = area.min, high = area.max;
            foreach (Collider c in Large) if (Touches(c.bounds, low, high)) Found.Add(c);
            foreach (Collider c in Moving) if (Touches(c.Measure(), low, high)) Found.Add(c);
            for (int x = Mathf.FloorToInt(low.x / Cell); x <= Mathf.FloorToInt(high.x / Cell); x++)
                for (int z = Mathf.FloorToInt(low.z / Cell); z <= Mathf.FloorToInt(high.z / Cell); z++)
                    if (Grid.TryGetValue((x, z), out List<Collider> cell))
                        foreach (Collider c in cell) if (Touches(c.bounds, low, high) && !Found.Contains(c)) Found.Add(c);
            return new List<Collider>(Found);
        }
        private static bool Touches(Bounds b, Vector3 low, Vector3 high)
        {
            Vector3 min = b.min, max = b.max;
            return min.x <= high.x && max.x >= low.x && min.y <= high.y && max.y >= low.y && min.z <= high.z && max.z >= low.z;
        }
        private static bool Skips(Collider c, int mask, QueryTriggerInteraction triggers) => (mask & 1 << c.gameObject.layer) == 0 || c.isTrigger && triggers == QueryTriggerInteraction.Ignore;

        public static bool CheckSphere(Vector3 p, float radius, int mask, QueryTriggerInteraction triggers)
        {
            foreach (Collider c in Near(new Bounds(p, Vector3.one * radius * 2f)))
                if (!Skips(c, mask, triggers) && (p - c.Closest(p)).sqrMagnitude < radius * radius) return true;
            return false;
        }
        public static int RaycastNonAlloc(Vector3 origin, Vector3 direction, RaycastHit[] hits, float distance, int mask, QueryTriggerInteraction triggers) =>
            SphereCastNonAlloc(origin, 0.005f, direction, hits, distance, mask, triggers);
        public static int SphereCastNonAlloc(Vector3 origin, float radius, Vector3 direction, RaycastHit[] hits, float distance, int mask, QueryTriggerInteraction triggers)
        {
            Queries++;
            direction = direction.normalized;
            Vector3 end = origin + direction * distance, span = end - origin;
            Bounds area = new Bounds((origin + end) * 0.5f, new Vector3(MathF.Abs(span.x), MathF.Abs(span.y), MathF.Abs(span.z)) + Vector3.one * radius * 2f);
            int count = 0;
            foreach (Collider c in Near(area))
            {
                if (Skips(c, mask, triggers) || count == hits.Length) continue;
                float t = 0f;
                for (int i = 0; i < 64 && t <= distance; i++)
                {
                    Vector3 p = origin + direction * t, near = c.Closest(p), gap = p - near;
                    float free = gap.magnitude - radius;
                    if (free < 0.004f)
                    {
                        // Like Unity, a sweep that starts inside reports no distance and faces back.
                        hits[count++] = new RaycastHit { collider = c, distance = t, normal = gap.sqrMagnitude > 1e-8f ? gap.normalized : -direction, point = near };
                        break;
                    }
                    t += free;
                }
            }
            return count;
        }
        public static int OverlapSphereNonAlloc(Vector3 center, float radius, Collider[] results, int mask, QueryTriggerInteraction triggers)
        {
            Queries++;
            int count = 0;
            foreach (Collider c in Near(new Bounds(center, Vector3.one * radius * 2f)))
                if (count < results.Length && !Skips(c, mask, triggers) && (center - c.Closest(center)).sqrMagnitude < radius * radius) results[count++] = c;
            return count;
        }
        public static int OverlapBoxNonAlloc(Vector3 center, Vector3 half, Collider[] results, Quaternion turn, int mask, QueryTriggerInteraction triggers)
        {
            float reach = half.magnitude;
            int count = 0;
            foreach (Collider c in Near(new Bounds(center, Vector3.one * reach * 2f)))
            {
                if (Skips(c, mask, triggers) || count == results.Length) continue;
                // Alternating projections meet at a common point when the two convex solids overlap.
                Vector3 p = center;
                bool meets = false;
                for (int i = 0; i < 24 && !meets; i++)
                {
                    Vector3 other = c.Closest(p), local = Quaternion.Inverse(turn) * (other - center);
                    p = center + turn * new Vector3(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y), Mathf.Clamp(local.z, -half.z, half.z));
                    meets = (p - other).sqrMagnitude < 1e-6f;
                }
                if (meets) results[count++] = c;
            }
            return count;
        }
    }
}
