using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace UnityEngine
{
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror }
    public enum TextureFormat { Alpha8 = 1, RGBA32 = 4 }
    public enum SpriteMeshType { FullRect, Tight }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4 }
    public enum FogMode { Linear = 1, Exponential = 2, ExponentialSquared = 3 }
    public enum WrapMode { Default = 0, Once = 1, Loop = 2, PingPong = 4, ClampForever = 8 }
    public enum AnimationCullingType { AlwaysAnimate, BasedOnRenderers }
    public enum ScreenOrientation { Unknown, Portrait, PortraitUpsideDown, LandscapeLeft, LandscapeRight, AutoRotation, Landscape = 3 }
    public static class SleepTimeout { public const int NeverSleep = -1, SystemSetting = -2; }

    public class Mesh : Object
    {
        public Vector3[] vertices { get; set; } = new Vector3[0];
        public int[] triangles { get; set; } = new int[0];
        internal PrimitiveType? kind;
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
        internal static Mesh Builtin(PrimitiveType type) => new Mesh { name = type.ToString(), kind = type };
        internal Bounds LocalBounds
        {
            get
            {
                if (kind == PrimitiveType.Plane) return new Bounds(Vector3.zero, new Vector3(10f, 0.02f, 10f));
                if (kind == PrimitiveType.Quad) return new Bounds(Vector3.zero, new Vector3(1f, 1f, 0.02f));
                if (kind == PrimitiveType.Cylinder || kind == PrimitiveType.Capsule) return new Bounds(Vector3.zero, new Vector3(1f, 2f, 1f));
                if (kind != null || vertices.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
                Vector3 low = vertices[0], high = vertices[0];
                foreach (Vector3 v in vertices)
                {
                    low = new Vector3(MathF.Min(low.x, v.x), MathF.Min(low.y, v.y), MathF.Min(low.z, v.z));
                    high = new Vector3(MathF.Max(high.x, v.x), MathF.Max(high.y, v.y), MathF.Max(high.z, v.z));
                }
                return new Bounds((low + high) * 0.5f, high - low);
            }
        }
    }
    public class MeshFilter : Component
    {
        private Mesh shape;
        public Mesh sharedMesh { get => shape; set => shape = value; }
        public Mesh mesh
        {
            // Reading `mesh` gives this object its own copy, as in Unity.
            get => shape = new Mesh { name = shape.name, kind = shape.kind, vertices = (Vector3[])shape.vertices.Clone(), triangles = shape.triangles };
            set => shape = value;
        }
    }

    public class Shader : Object { public static Shader Find(string name) => new Shader { name = name }; }
    public class Material : Object
    {
        public Color color { get; set; } = Color.white;
        internal Color emission = Color.clear;
        internal string texture;
        internal float tiling = 1f;
        public Material(Shader shader) { }
        public Material(Material from) { color = from.color; emission = from.emission; texture = from.texture; tiling = from.tiling; name = from.name; }
        public bool HasProperty(string property) => property == "_BaseColor" || property == "_Color" || property == "_EmissionColor";
        public void EnableKeyword(string keyword) { }
        public void SetColor(string property, Color value) { if (property == "_EmissionColor") emission = value; else color = value; }

        internal static Material Read(string path)
        {
            string text = File.ReadAllText(path);
            Material m = new Material((Shader)null) { name = Path.GetFileNameWithoutExtension(path) };
            m.color = ReadColor(text, "_BaseColor", Color.white);
            m.emission = text.Contains("_EMISSION") ? ReadColor(text, "_EmissionColor", Color.clear) : Color.clear;
            Match map = Regex.Match(text, @"- _BaseMap:\s+m_Texture: \{fileID: \d+, guid: (\w+), type: 3\}\s+m_Scale: \{x: ([\d.]+)");
            if (map.Success) { m.texture = SceneFile.PathOf(map.Groups[1].Value); m.tiling = float.Parse(map.Groups[2].Value); }
            return m;
        }
        private static Color ReadColor(string text, string name, Color fallback)
        {
            Match c = Regex.Match(text, "- " + name + @": \{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)");
            return c.Success ? new Color(float.Parse(c.Groups[1].Value), float.Parse(c.Groups[2].Value), float.Parse(c.Groups[3].Value), float.Parse(c.Groups[4].Value)) : fallback;
        }
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; } = true;
        public bool receiveShadows { get; set; } = true;
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public Material sharedMaterial { get; set; }
        public Material material { get => sharedMaterial = new Material(sharedMaterial); set => sharedMaterial = value; }
        internal string model;
        /// <summary>Box around the mesh in the world. Imported models only report where they stand.</summary>
        public Bounds bounds
        {
            get
            {
                Mesh mesh = GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh) return new Bounds(transform.position, Vector3.zero);
                Vector3 low = Vector3.one * float.MaxValue, high = -low, center = mesh.LocalBounds.center, half = mesh.LocalBounds.size * 0.5f;
                if (mesh.vertices != null && mesh.vertices.Length > 0)
                    foreach (Vector3 v in mesh.vertices) { Vector3 p = transform.TransformPoint(v); low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
                else
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = transform.TransformPoint(center + new Vector3((i & 1) == 0 ? half.x : -half.x, (i & 2) == 0 ? half.y : -half.y, (i & 4) == 0 ? half.z : -half.z));
                        low = Vector3.Min(low, p); high = Vector3.Max(high, p);
                    }
                return new Bounds((low + high) * 0.5f, high - low);
            }
        }
    }
    public class MeshRenderer : Renderer { }
    public class SkinnedMeshRenderer : Renderer { }
    public class LODGroup : Component { }

    public class Light : Behaviour
    {
        public LightType type { get; set; } = LightType.Point;
        public Color color { get; set; } = Color.white;
        public float intensity { get; set; } = 1f;
        public float range { get; set; } = 10f;
        public LightShadows shadows { get; set; }
    }

    public class Camera : Behaviour
    {
        public static Camera main => World.Objects.Where(o => o.tag == "MainCamera" && o.activeInHierarchy).Select(o => o.GetComponent<Camera>()).FirstOrDefault(c => c);
        public float fieldOfView { get; set; } = 60f;
        public float nearClipPlane { get; set; } = 0.3f;
        public float farClipPlane { get; set; } = 1000f;
        public float[] layerCullDistances { get; set; } = new float[32];
        public bool orthographic { get; set; }
        public Color backgroundColor { get; set; } = Color.black;
        public CameraClearFlags clearFlags { get; set; }
        private float HalfHeight => Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
        private static float Aspect => (float)Screen.width / Screen.height;
        public Ray ScreenPointToRay(Vector3 p)
        {
            Vector3 local = new Vector3((p.x / Screen.width * 2f - 1f) * HalfHeight * Aspect, (p.y / Screen.height * 2f - 1f) * HalfHeight, 1f);
            return new Ray(transform.position, transform.rotation * local);
        }
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            Vector3 local = transform.InverseTransformDirection(p - transform.position);
            return new Vector3(local.x / (local.z * HalfHeight * Aspect) * 0.5f + 0.5f, local.y / (local.z * HalfHeight) * 0.5f + 0.5f, local.z);
        }
        public Vector3 WorldToScreenPoint(Vector3 p) { Vector3 v = WorldToViewportPoint(p); return new Vector3(v.x * Screen.width, v.y * Screen.height, v.z); }
    }

    public class TrackedReference
    {
        public static bool operator ==(TrackedReference a, TrackedReference b) => ReferenceEquals(a, b);
        public static bool operator !=(TrackedReference a, TrackedReference b) => !ReferenceEquals(a, b);
    }
    public class AnimationClip : Object { public float length = 1f; }
    public sealed class AnimationState : TrackedReference
    {
        public string name { get; internal set; }
        public float speed { get; set; } = 1f;
        public int layer { get; set; }
        public WrapMode wrapMode { get; set; }
        internal float startedAt = -1f;
        public void AddMixingTransform(Transform t, bool recursive) { if (!t) throw new ArgumentNullException(); }
    }
    public sealed class Animation : Behaviour, IEnumerable
    {
        private Dictionary<string, AnimationState> states = new Dictionary<string, AnimationState>();
        public bool playAutomatically { get; set; } = true;
        public AnimationCullingType cullingType { get; set; }
        public AnimationState this[string clip] => states.GetValueOrDefault(clip);
        internal string Main { get; private set; }
        internal string Gesture { get; private set; }
        internal float GestureTime => Gesture == null ? 0f : Time.time - states[Gesture].startedAt;
        internal float MainTime => Main == null ? 0f : (Time.time - states[Main].startedAt) * states[Main].speed;
        public void AddClip(AnimationClip clip, string name) => states[name] = new AnimationState { name = name };
        public bool Play(string clip) { CrossFade(clip, 0f); return states.ContainsKey(clip); }
        public void CrossFade(string clip, float seconds)
        {
            if (!states.TryGetValue(clip, out AnimationState state)) { Debug.LogError("The animation state " + clip + " could not be played"); return; }
            state.startedAt = Time.time;
            if (state.layer == 0) Main = clip; else Gesture = clip;
        }
        public void Rewind(string clip) { }
        public void Stop() { Main = Gesture = null; }
        public IEnumerator GetEnumerator() => states.Values.ToArray().GetEnumerator();
    }

    public class Texture : Object
    {
        public int width { get; protected set; }
        public int height { get; protected set; }
        public FilterMode filterMode { get; set; }
        public TextureWrapMode wrapMode { get; set; }
    }
    public class Texture2D : Texture
    {
        internal Color32[] pixels;
        internal string path;
        public Texture2D(int width, int height, TextureFormat format = TextureFormat.RGBA32, bool mipChain = true) { this.width = width; this.height = height; }
        public void SetPixels32(Color32[] colors) => pixels = colors;
        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false) { }
    }
    public class Sprite : Object
    {
        internal Texture2D texture;
        internal float border;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot) => new Sprite { texture = texture, name = texture.name };
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType type, Vector4 border) =>
            new Sprite { texture = texture, name = texture.name, border = border.x };
    }
    public class Font : Object { internal string path; }

    public class TextAsset : Object { public string text { get; internal set; } }
    public static class Resources
    {
        private static string Root => Path.Combine(SceneFile.Assets, "Resources");
        public static T GetBuiltinResource<T>(string path) where T : Object => (T)(Object)new Font { name = path };
        public static T Load<T>(string path) where T : Object
        {
            string file = Path.Combine(Root, path);
            if (typeof(T) == typeof(Font)) return File.Exists(file + ".ttf") ? (T)(Object)new Font { name = Path.GetFileName(path), path = file + ".ttf" } : null;
            if (typeof(T) == typeof(Material)) return File.Exists(file + ".mat") ? (T)(Object)Material.Read(file + ".mat") : null;
            if (typeof(T) == typeof(GameObject)) return File.Exists(file + ".fbx") ? (T)(Object)Model(path, file + ".fbx") : null;
            if (typeof(T) == typeof(Sprite) || typeof(T) == typeof(Texture2D))
            {
                if (!File.Exists(file + ".png")) return null;
                Texture2D texture = new Texture2D(128, 128) { path = file + ".png", name = Path.GetFileName(path) };
                return typeof(T) == typeof(Texture2D) ? (T)(Object)texture : (T)(Object)Sprite.Create(texture, new Rect(), Vector2.zero);
            }
            if (typeof(T) == typeof(TextAsset)) return File.Exists(file + ".json") ? (T)(Object)new TextAsset { name = Path.GetFileName(path), text = File.ReadAllText(file + ".json") } : null;
            if (typeof(T) == typeof(AudioClip)) return File.Exists(file + ".wav") ? (T)(Object)new AudioClip { name = Path.GetFileName(path) } : null;
            throw new NotSupportedException(typeof(T).Name);
        }
        public static T[] LoadAll<T>(string path) where T : Object
        {
            string file = Path.Combine(Root, path + ".fbx");
            if (!File.Exists(file)) return new T[0];
            string text = Encoding.Latin1.GetString(File.ReadAllBytes(file));
            return Regex.Matches(text, @"(\w+\|\w+)\x00\x01AnimStack").Select(m => m.Groups[1].Value).Distinct().Select(n => new AnimationClip { name = n }).Cast<T>().ToArray();
        }

        private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
        private static GameObject Model(string path, string file)
        {
            if (Prefabs.TryGetValue(path, out GameObject prefab)) return prefab;
            string text = Encoding.Latin1.GetString(File.ReadAllBytes(file));
            prefab = new GameObject(Path.GetFileName(path)) { selfActive = false };   // Its parts must never wake up.
            prefab.AddComponent<MeshRenderer>().model = prefab.name;
            // Only the bones that the scripts look for by name.
            foreach (string bone in new[] { "Spine", "Grip" })
                if (text.Contains(bone + "\0\u0001Model")) new GameObject(bone).transform.SetParent(prefab.transform, false);
            if (text.Contains("AnimStack")) prefab.AddComponent<Animation>();
            World.Objects.Remove(prefab);
            foreach (Transform child in prefab.transform.children) World.Objects.Remove(child.gameObject);
            prefab.selfActive = true;
            Prefabs[path] = prefab;
            return prefab;
        }
    }

    public static class PlayerPrefs
    {
        internal static readonly Dictionary<string, object> Values = new Dictionary<string, object>();
        public static int GetInt(string key, int fallback = 0) => Values.TryGetValue(key, out object v) ? (int)v : fallback;
        public static float GetFloat(string key, float fallback = 0f) => Values.TryGetValue(key, out object v) ? (float)v : fallback;
        public static string GetString(string key, string fallback = "") => Values.TryGetValue(key, out object v) ? (string)v : fallback;
        public static void SetInt(string key, int v) => Values[key] = v;
        public static void SetFloat(string key, float v) => Values[key] = v;
        public static void SetString(string key, string v) => Values[key] = v;
        public static bool HasKey(string key) => Values.ContainsKey(key);
        public static void DeleteKey(string key) => Values.Remove(key);
        public static void Save() { }
    }
    public static class JsonUtility
    {
        private static readonly System.Text.Json.JsonSerializerOptions Options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
        public static string ToJson(object value) => System.Text.Json.JsonSerializer.Serialize(value, Options);
        public static T FromJson<T>(string json) => System.Text.Json.JsonSerializer.Deserialize<T>(json, Options);
    }
    public static class Application
    {
        public static bool isPlaying => true;
        public static int targetFrameRate { get; set; }
        public static string version => SceneFile.Setting("bundleVersion");
    }
    public static class Screen
    {
        public static int width { get; private set; } = 2400;
        public static int height { get; private set; } = 1080;
        public static Rect safeArea { get; private set; } = new Rect(0f, 0f, 2400f, 1080f);
        public static ScreenOrientation orientation { get; set; }
        public static int sleepTimeout { get; set; }
        internal static void Resize(int w, int h, float notch) { width = w; height = h; safeArea = w > h ? new Rect(notch, 0f, w - notch, h) : new Rect(0f, 0f, w, h - notch); }
    }
    public static class RenderSettings
    {
        public static bool fog { get; set; }
        public static FogMode fogMode { get; set; }
        public static Color fogColor { get; set; }
        public static float fogStartDistance { get; set; }
        public static float fogEndDistance { get; set; }
        public static Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientLight { get; set; }
        internal static Color ambientEquator, ambientGround;
    }
}
namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum AmbientMode { Skybox = 0, Trilight = 1, Flat = 3 }
}
