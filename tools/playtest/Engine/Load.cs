using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace UnityEngine
{
    public static class GeometryUtility
    {
        /// <summary>The six sides of what a camera sees, looking inwards: left, right, bottom, top, near and far.</summary>
        public static void CalculateFrustumPlanes(Camera camera, Plane[] planes)
        {
            Transform eye = camera.transform;
            Vector3 at = eye.position, ahead = eye.forward, right = eye.right, up = eye.up;
            float tall = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = tall * Screen.width / Screen.height;
            planes[0] = new Plane(right + ahead * wide, at);
            planes[1] = new Plane(ahead * wide - right, at);
            planes[2] = new Plane(up + ahead * tall, at);
            planes[3] = new Plane(ahead * tall - up, at);
            planes[4] = new Plane(ahead, at + ahead * camera.nearClipPlane);
            planes[5] = new Plane(-ahead, at + ahead * camera.farClipPlane);
        }
        public static bool TestPlanesAABB(Plane[] planes, Bounds box)
        {
            foreach (Plane side in planes)
            {
                Vector3 n = side.normal, e = box.extents;
                if (side.GetDistanceToPoint(box.center) + Math.Abs(n.x) * e.x + Math.Abs(n.y) * e.y + Math.Abs(n.z) * e.z < 0f) return false;
            }
            return true;
        }
    }

    /// <summary>
    /// Counts what each picture asks for: objects and triangles that go to the graphics card, with the level of
    /// detail that Unity would choose. It says how much work there is and not how long it takes, which only a phone knows.
    /// </summary>
    public static class Load
    {
        private const float ShadowDistance = 40f;
        // As in BerneoxAssetImport.
        private const float SimpleTree = 0.18f, HiddenTree = 0.055f, SimpleBody = 0.16f;
        private static Dictionary<string, Size> sizes;
        private static readonly Dictionary<Mesh, Bounds> Joined = new Dictionary<Mesh, Bounds>();
        private static readonly Dictionary<Mesh, long> JoinedTriangles = new Dictionary<Mesh, long>();

        private sealed class Size { public Bounds Box; public int[] Triangles; }

        public struct Tally
        {
            /// <summary>Everything that Unity has to look at to know whether it is seen.</summary>
            public int Checked;
            public int Drawn, Casters, Bodies;
            public long Triangles, ShadowTriangles;
        }

        private static Size SizeOf(string model)
        {
            if (sizes == null)
            {
                sizes = new Dictionary<string, Size>();
                string file = Path.Combine(SceneFile.Project, "..", "tools", "playtest", "sizes.json");
                foreach (JsonProperty each in JsonDocument.Parse(File.ReadAllText(file)).RootElement.EnumerateObject())
                {
                    float[] low = each.Value.GetProperty("low").EnumerateArray().Select(v => v.GetSingle()).ToArray(), high = each.Value.GetProperty("high").EnumerateArray().Select(v => v.GetSingle()).ToArray();
                    Vector3 a = new Vector3(low[0], low[1], low[2]), b = new Vector3(high[0], high[1], high[2]);
                    sizes[each.Name] = new Size { Box = new Bounds((a + b) * 0.5f, b - a), Triangles = each.Value.GetProperty("triangles").EnumerateArray().Select(v => v.GetInt32()).ToArray() };
                }
            }
            string whole = model.EndsWith("_LOD1") ? model.Substring(0, model.Length - 5) : model;
            // Loose limbs come together in one file.
            if (whole.StartsWith("Parts_")) whole = whole.Substring(0, whole.LastIndexOf('_'));
            return sizes.TryGetValue(whole, out Size size) ? size : new Size { Box = new Bounds(Vector3.zero, Vector3.one), Triangles = new[] { 12 } };
        }

        internal static Bounds BoxOf(string model) => SizeOf(model).Box;
        internal static Bounds BoxOf(Mesh joined)
        {
            if (Joined.TryGetValue(joined, out Bounds box)) return box;
            bool first = true;
            foreach (CombineInstance part in joined.parts)
            {
                float[] m = part.transform.Rows;
                Bounds one = Turned(BoxOf(part.mesh.model), p => new Vector3(m[0] * p.x + m[1] * p.y + m[2] * p.z + m[3], m[4] * p.x + m[5] * p.y + m[6] * p.z + m[7], m[8] * p.x + m[9] * p.y + m[10] * p.z + m[11]));
                if (first) box = one; else box.Encapsulate(one);
                first = false;
            }
            return Joined[joined] = box;
        }
        internal static Bounds Turned(Bounds box, Func<Vector3, Vector3> place)
        {
            Vector3 low = Vector3.one * float.MaxValue, high = -low;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = place(box.center + new Vector3((i & 1) == 0 ? box.extents.x : -box.extents.x, (i & 2) == 0 ? box.extents.y : -box.extents.y, (i & 4) == 0 ? box.extents.z : -box.extents.z));
                low = Vector3.Min(low, p); high = Vector3.Max(high, p);
            }
            return new Bounds((low + high) * 0.5f, high - low);
        }

        private static long TrianglesOf(Mesh mesh, string model, float height)
        {
            if (mesh.parts != null)
            {
                if (!JoinedTriangles.TryGetValue(mesh, out long all)) JoinedTriangles[mesh] = all = mesh.parts.Sum(p => (long)Level(p.mesh.model));
                return all;
            }
            if (model == null) return mesh.kind != null ? 12 : mesh.triangles.Length / 3;
            int[] levels = SizeOf(model).Triangles;
            if (levels.Length < 2 || model.StartsWith("Parts_")) return model.StartsWith("Parts_") ? levels.Sum() / 4 : levels[0];
            bool body = model.StartsWith("Zombie_");
            return height >= (body ? SimpleBody : SimpleTree) ? levels[0] : body || height >= HiddenTree ? levels[1] : 0;
        }
        private static int Level(string model) { int[] levels = SizeOf(model).Triangles; return model.EndsWith("_LOD1") ? levels[1] : levels[0]; }

        private static readonly Dictionary<Canvas, int> Faces = new Dictionary<Canvas, int>();

        /// <summary>
        /// When anything of a canvas changes, Unity joins again everything that it draws. Call it once per frame.
        /// </summary>
        /// <returns>How many pieces of the interface had to be joined again since the last call.</returns>
        public static int Rejoined() => Rejoined(Faces, null);
        private static int Rejoined(Dictionary<Canvas, int> faces, Action<Canvas, int> each)
        {
            var seen = new Dictionary<Canvas, (HashCode Face, int Pieces)>();
            foreach (Canvas root in Canvas.Roots) Look((RectTransform)root.transform, null, 1f, seen);
            int joined = 0;
            foreach (KeyValuePair<Canvas, (HashCode Face, int Pieces)> one in seen)
            {
                int face = one.Value.Face.ToHashCode();
                if (!faces.TryGetValue(one.Key, out int last) || last != face)
                {
                    joined += one.Value.Pieces;
                    each?.Invoke(one.Key, one.Value.Pieces);
                }
                faces[one.Key] = face;
            }
            return joined;
        }

        private static readonly Dictionary<Canvas, int> Watched = new Dictionary<Canvas, int>();
        /// <summary>For each scene and canvas, the pieces joined again and in how many frames.</summary>
        public static readonly Dictionary<string, (long Pieces, int Frames)> Joins = new Dictionary<string, (long, int)>();
        /// <summary>For each scene, the frames that have been watched, and the most objects made in one of them after the first second.</summary>
        public static readonly Dictionary<string, (int Frames, int MostMade)> Scenes = new Dictionary<string, (int, int)>();
        private static int made, sceneFrames;
        private static string scene;

        /// <summary>Call it once per frame to know which part of the interface works, and where a frame makes many things at once.</summary>
        public static void Watch()
        {
            if (scene != World.SceneName) (scene, sceneFrames) = (World.SceneName, 0);
            (int frames, int most) = Scenes.GetValueOrDefault(scene);
            Scenes[scene] = (frames + 1, sceneFrames++ < 30 ? most : Math.Max(most, GameObject.Made - made));
            made = GameObject.Made;
            Rejoined(Watched, (canvas, pieces) =>
            {
                Transform above = canvas.transform.parent;
                string name = scene + " " + (above is null ? "" : above.name + "/") + canvas.name;
                (long all, int times) = Joins.GetValueOrDefault(name);
                Joins[name] = (all + pieces, times + 1);
            });
        }
        private static void Look(RectTransform at, Canvas canvas, float alpha, Dictionary<Canvas, (HashCode Face, int Pieces)> seen)
        {
            if (!at.gameObject.activeInHierarchy) return;
            if (at.TryGetComponent(out Canvas own)) { if (!own.enabled) return; canvas = own; }
            if (at.TryGetComponent(out CanvasGroup group)) alpha *= group.alpha;
            (HashCode Face, int Pieces) face = seen.TryGetValue(canvas, out (HashCode Face, int Pieces) known) ? known : (new HashCode(), 0);
            // Moving a whole canvas costs nothing; moving something inside of it does.
            if (own is null) { face.Face.Add(at.anchoredPosition); face.Face.Add(at.Size); face.Face.Add(at.localRotation); face.Face.Add(at.localScale); }
            if (at.TryGetComponent(out UI.Graphic graphic) && graphic.enabled)
            {
                face.Pieces++;
                face.Face.Add(graphic.color); face.Face.Add(alpha); face.Face.Add(graphic.GetHashCode());
                if (graphic is UI.Text text) face.Face.Add(text.text);
                if (graphic is UI.Image image) { face.Face.Add(image.fillAmount); face.Face.Add(image.sprite is null ? 0 : image.sprite.GetHashCode()); }
            }
            seen[canvas] = face;
            foreach (Transform child in at.children) if (child is RectTransform next) Look(next, canvas, alpha, seen);
        }

        public static Tally Count()
        {
            Tally tally = default;
            Camera camera = Camera.main;
            if (!camera) return tally;
            Plane[] planes = new Plane[6];
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            Vector3 eye = camera.transform.position;
            float half = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Light sun = World.Objects.Where(o => o.activeInHierarchy).Select(o => o.GetComponent<Light>()).FirstOrDefault(l => l && l.enabled && l.type == LightType.Directional && l.intensity > 0f);
            foreach (GameObject o in World.Objects)
            {
                if (!o.activeInHierarchy || !o.TryGetComponent(out Renderer view) || !view.enabled) continue;
                Mesh mesh = o.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh) continue;
                tally.Checked++;
                Bounds box = view.bounds;
                float away = (box.center - eye).magnitude, reach = camera.layerCullDistances[o.layer];
                if (reach > 0f && away - box.extents.magnitude > reach) continue;
                string model = view.model ?? mesh.model;
                float height = Mathf.Max(box.size.x, Mathf.Max(box.size.y, box.size.z)) / Mathf.Max(0.01f, away * 2f * half);
                long triangles = TrianglesOf(mesh, model, height);
                if (triangles == 0) continue;
                if (view.shadowCastingMode != Rendering.ShadowCastingMode.ShadowsOnly && GeometryUtility.TestPlanesAABB(planes, box))
                {
                    tally.Drawn++;
                    tally.Triangles += triangles;
                    if (model != null && (model.StartsWith("Zombie_") || model.StartsWith("Animal_"))) tally.Bodies++;
                }
                if (!sun || view.shadowCastingMode == Rendering.ShadowCastingMode.Off || away - box.extents.magnitude > ShadowDistance) continue;
                // It counts when its shadow may fall where the camera looks.
                Bounds shadow = box, end = box;
                Vector3 way = sun.transform.forward;
                end.center += way * Mathf.Min(ShadowDistance, box.size.y / Mathf.Max(0.05f, -way.y));
                shadow.Encapsulate(end);
                if (!GeometryUtility.TestPlanesAABB(planes, shadow)) continue;
                tally.Casters++;
                tally.ShadowTriangles += triangles;
            }
            return tally;
        }
    }
}
