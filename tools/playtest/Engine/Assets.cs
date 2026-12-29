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
    public enum TextureFormat { Alpha8 = 1, RGB24 = 3, RGBA32 = 4 }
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
        public Vector3[] normals { get; set; }
        public Color[] colors { get; set; }
        public Vector2[] uv { get; set; }
        internal PrimitiveType? kind;
        /// <summary>Name of the imported model this shape belongs to: its points are only known in Blender.</summary>
        internal string model;
        internal List<CombineInstance> parts;
        public Bounds bounds { get; set; }
        public int vertexCount => model != null ? 900 : parts != null ? parts.Sum(p => p.mesh.vertexCount) : vertices.Length;
        internal List<Vector3> forms;
        public void SetUVs(int channel, List<Vector3> values) { forms = values; Uploaded += values.Count * 40; }
        public void MarkDynamic() { }

        // ---- Straight into the buffers, as particles do.
        private Rendering.VertexAttributeDescriptor[] layout;
        public int subMeshCount { get; set; } = 1;
        /// <summary>Bytes sent to the graphics card, for the session that counts the work.</summary>
        public static long Uploaded;
        public void SetVertexBufferParams(int count, params Rendering.VertexAttributeDescriptor[] attributes)
        {
            layout = attributes;
            vertices = new Vector3[count];
            colors = new Color[count];
            forms = new List<Vector3>(new Vector3[count]);
        }
        public void SetVertexBufferData<T>(T[] data, int from, int to, int count, int stream = 0, Rendering.MeshUpdateFlags flags = 0) where T : struct
        {
            Span<float> all = System.Runtime.InteropServices.MemoryMarshal.Cast<T, float>(data.AsSpan(from, count));
            int stride = layout.Sum(a => a.dimension), at = 0;
            Uploaded += all.Length * 4;
            foreach (Rendering.VertexAttributeDescriptor part in layout)
            {
                for (int i = 0; i < count; i++)
                {
                    int f = i * stride + at;
                    if (part.attribute == Rendering.VertexAttribute.Position) vertices[to + i] = new Vector3(all[f], all[f + 1], all[f + 2]);
                    else if (part.attribute == Rendering.VertexAttribute.Color) colors[to + i] = new Color(all[f], all[f + 1], all[f + 2], all[f + 3]);
                    else forms[to + i] = new Vector3(all[f], all[f + 1], all[f + 2]);
                }
                at += part.dimension;
            }
        }
        private int[] indices;
        public void SetIndexBufferParams(int count, Rendering.IndexFormat format) => indices = new int[count];
        public void SetIndexBufferData(ushort[] data, int from, int to, int count, Rendering.MeshUpdateFlags flags = 0) { for (int i = 0; i < count; i++) indices[to + i] = data[from + i]; }
        public void SetSubMesh(int index, Rendering.SubMeshDescriptor part, Rendering.MeshUpdateFlags flags = 0) => triangles = indices.Skip(part.indexStart).Take(part.indexCount).ToArray();
        public void UploadMeshData(bool noLongerReadable) { }
        public void CombineMeshes(CombineInstance[] items, bool mergeSubMeshes, bool useMatrices) => parts = new List<CombineInstance>(items);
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
    public struct CombineInstance { public Mesh mesh { get; set; } public Matrix4x4 transform { get; set; } }
    public struct Matrix4x4
    {
        internal Vector3 position, scale;
        internal Quaternion rotation;
        public static Matrix4x4 TRS(Vector3 position, Quaternion rotation, Vector3 scale) => new Matrix4x4 { position = position, rotation = rotation, scale = scale };
        public Vector3 MultiplyVector(Vector3 way) => rotation * new Vector3(way.x * scale.x, way.y * scale.y, way.z * scale.z);
        public Vector3 MultiplyPoint(Vector3 point) => position + MultiplyVector(point);
        internal float[] Rows
        {
            get
            {
                Vector3 x = rotation * new Vector3(scale.x, 0f, 0f), y = rotation * new Vector3(0f, scale.y, 0f), z = rotation * new Vector3(0f, 0f, scale.z);
                return new[] { x.x, y.x, z.x, position.x, x.y, y.y, z.y, position.y, x.z, y.z, z.z, position.z };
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

    public class Shader : Object
    {
        private static readonly List<string> Names = new List<string>();
        internal static readonly Dictionary<string, Vector4> Globals = new Dictionary<string, Vector4>();
        public bool isSupported => true;
        public static Shader Find(string name) => new Shader { name = name };
        public static int PropertyToID(string name)
        {
            if (!Names.Contains(name)) Names.Add(name);
            return Names.IndexOf(name);
        }
        internal static string NameOf(int id) => Names[id];
        public static void SetGlobalVector(int id, Vector4 value) => Globals[NameOf(id)] = value;
        public static void SetGlobalTexture(int id, Texture value) { }
    }
    public class Material : Object
    {
        // What the file of the material, or a script, says about each property of its shader.
        internal Dictionary<string, object> values = new Dictionary<string, object>();
        internal bool emits;
        internal string texture;
        internal float tiling = 1f;
        public Shader shader { get; private set; }
        public Color color { get => Get("_BaseColor", Color.white); set => values["_BaseColor"] = value; }
        internal Color emission => emits ? Get("_EmissionColor", Color.clear) : Color.clear;
        public Material(Shader shader) { this.shader = shader; }
        public Material(Material from) { shader = from.shader; values = new Dictionary<string, object>(from.values); emits = from.emits; texture = from.texture; tiling = from.tiling; name = from.name; }
        private Color Get(string property, Color fallback) => values.TryGetValue(property, out object v) && v is Color c ? c : fallback;
        public bool HasProperty(string property) => property == "_BaseColor" || property == "_Color" || property == "_EmissionColor" || property == "_MapTex" && name == "Ground" || values.ContainsKey(property);
        public void EnableKeyword(string keyword) => emits |= keyword == "_EMISSION";
        public void SetColor(string property, Color value) => values[property == "_Color" ? "_BaseColor" : property] = value;
        public void SetColor(int id, Color value) => SetColor(Shader.NameOf(id), value);
        public bool HasProperty(int id) => HasProperty(Shader.NameOf(id));
        public void SetFloat(string property, float value) => values[property] = value;
        public void SetFloat(int id, float value) => values[Shader.NameOf(id)] = value;
        public void SetTexture(string property, Texture value) => values[property] = value;

        internal static Material Read(string path)
        {
            string text = File.ReadAllText(path);
            Material m = new Material(new Shader()) { name = Path.GetFileNameWithoutExtension(path) };
            foreach (Match c in Regex.Matches(text, @"- (_\w+): \{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)"))
                m.values[c.Groups[1].Value] = new Color(float.Parse(c.Groups[2].Value), float.Parse(c.Groups[3].Value), float.Parse(c.Groups[4].Value), float.Parse(c.Groups[5].Value));
            foreach (Match c in Regex.Matches(text, @"- (_\w+): ([-\d.e]+)\n")) m.values[c.Groups[1].Value] = float.Parse(c.Groups[2].Value);
            m.emits = text.Contains("_EMISSION");
            Match map = Regex.Match(text, @"- _BaseMap:\s+m_Texture: \{fileID: \d+, guid: (\w+), type: 3\}\s+m_Scale: \{x: ([\d.]+)");
            if (map.Success) { m.texture = SceneFile.PathOf(map.Groups[1].Value); m.tiling = float.Parse(map.Groups[2].Value); }
            return m;
        }
    }
    public class MaterialPropertyBlock
    {
        internal Dictionary<string, Color> values = new Dictionary<string, Color>();
        public void SetFloat(int id, float value) => values[Shader.NameOf(id)] = new Color(value, value, value, value);
        public void SetColor(int id, Color value) => values[Shader.NameOf(id)] = value;
        public void Clear() => values.Clear();
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; } = true;
        public bool receiveShadows { get; set; } = true;
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; } = Rendering.ShadowCastingMode.On;
        public Material sharedMaterial { get; set; }
        public Material material { get => sharedMaterial = new Material(sharedMaterial); set => sharedMaterial = value; }
        internal string model;
        internal Dictionary<string, Color> block;
        public void SetPropertyBlock(MaterialPropertyBlock from) => block = from is null ? null : new Dictionary<string, Color>(from.values);
        public Bounds localBounds { get; set; }
        /// <summary>Box around the mesh in the world. That of the imported models was measured in Blender.</summary>
        public Bounds bounds
        {
            get
            {
                Mesh mesh = GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh) return new Bounds(transform.position, Vector3.zero);
                if (mesh.model != null || mesh.parts != null) return Load.Turned(mesh.parts != null ? Load.BoxOf(mesh) : Load.BoxOf(mesh.model), transform.TransformPoint);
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
        public float shadowStrength { get; set; } = 1f;
    }

    public class Camera : Behaviour
    {
        public int cullingMask { get; set; } = ~0;
        public bool allowDynamicResolution { get; set; }
        public static Camera main => World.Objects.Where(o => o.tag == "MainCamera" && o.activeInHierarchy).Select(o => o.GetComponent<Camera>()).FirstOrDefault(c => c);
        public float fieldOfView { get; set; } = 60f;
        public float aspect => (float)Screen.width / Screen.height;
        public float nearClipPlane { get; set; } = 0.3f;
        public float farClipPlane { get; set; } = 1000f;
        public float[] layerCullDistances { get; set; } = new float[32];
        public bool orthographic { get; set; }
        public Color backgroundColor { get; set; } = Color.black;
        public CameraClearFlags clearFlags { get; set; }
        // A second camera only draws a picture for a shader, and the simulator does not draw: its numbers mean nothing here.
        public float depth { get; set; }
        public RenderTexture targetTexture { get; set; }
        public Matrix4x4 worldToCameraMatrix => Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one);
        public Matrix4x4 projectionMatrix { get; set; }
        public void ResetProjectionMatrix() { }
        public Matrix4x4 CalculateObliqueMatrix(Vector4 plane) => projectionMatrix;
        public void CopyFrom(Camera other) { fieldOfView = other.fieldOfView; nearClipPlane = other.nearClipPlane; farClipPlane = other.farClipPlane; cullingMask = other.cullingMask; }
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
        private float pace = 1f;
        public float speed { get => pace; set { float now = time; pace = value; time = now; } }
        public int layer { get; set; }
        public WrapMode wrapMode { get; set; }
        internal float startedAt = -1f, until = float.MaxValue;
        internal bool upper;
        public AnimationClip clip { get; internal set; }
        public float length => clip.length;
        public float weight { get; set; }
        public float time { get => (Time.time - startedAt) * speed; set => startedAt = Time.time - value / (Math.Abs(speed) < 0.01f ? 0.01f : speed); }
        public float normalizedTime { get => time / length; set => time = value * length; }
        public void AddMixingTransform(Transform t, bool recursive) { if (!t) throw new ArgumentNullException(); upper = true; }
    }
    public sealed class Animation : Behaviour, IEnumerable
    {
        private Dictionary<string, AnimationState> states = new Dictionary<string, AnimationState>();
        public bool playAutomatically { get; set; } = true;
        public AnimationCullingType cullingType { get; set; }
        public AnimationState this[string clip] => states.GetValueOrDefault(clip);
        internal string Main { get; private set; }
        internal string Gesture { get; private set; }
        internal AnimationState MainState => Main == null ? null : states[Main];
        /// <summary>The highest layer that is playing now, over the steps.</summary>
        internal AnimationState GestureState => states.Values.Where(s => s.layer > 0 && s.weight > 0f && Time.time < s.until && (s.wrapMode != WrapMode.Once || s.time < s.length)).OrderBy(s => s.layer).LastOrDefault();
        /// <summary>The whole body below a gesture that only moves the upper half.</summary>
        internal AnimationState UnderState => states.Values.Where(s => s.layer > 0 && !s.upper && s.weight > 0f && Time.time < s.until && (s.wrapMode != WrapMode.Once || s.time < s.length)).OrderBy(s => s.layer).LastOrDefault();
        /// <summary>Names of everything that has been played, for the sessions that check it.</summary>
        internal readonly HashSet<string> Played = new HashSet<string>();
        public void AddClip(AnimationClip clip, string name) => states[name] = new AnimationState { name = name, clip = clip };
        public void Blend(string clip, float weight, float seconds)
        {
            if (!states.TryGetValue(clip, out AnimationState state)) { Debug.LogError("The animation state " + clip + " could not be blended"); return; }
            if (weight > 0f) { state.weight = weight; state.until = float.MaxValue; }
            else state.until = Math.Min(state.until, Time.time + seconds);
        }
        public bool Play(string clip) { CrossFade(clip, 0f); return states.ContainsKey(clip); }
        public void CrossFade(string clip, float seconds)
        {
            if (!states.TryGetValue(clip, out AnimationState state)) { Debug.LogError("The animation state " + clip + " could not be played"); return; }
            if (state.startedAt < 0f) state.startedAt = Time.time;
            foreach (AnimationState other in states.Values) if (other.layer == state.layer && other != state) other.weight = 0f;
            state.weight = 1f;
            state.until = float.MaxValue;
            Played.Add(clip);
            if (state.layer == 0) Main = clip; else Gesture = clip;
        }
        public void Rewind(string clip) { if (states.TryGetValue(clip, out AnimationState state)) state.startedAt = Time.time; }
        public void Stop() { Main = Gesture = null; foreach (AnimationState s in states.Values) s.weight = 0f; }
        public void Stop(string clip) { if (states.TryGetValue(clip, out AnimationState state)) state.weight = 0f; if (Gesture == clip) Gesture = null; if (Main == clip) Main = null; }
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
        public static Texture2D blackTexture { get; } = new Texture2D(4, 4);
        internal Color32[] pixels;
        internal string path;
        public Texture2D(int width, int height, TextureFormat format = TextureFormat.RGBA32, bool mipChain = true, bool linear = false) { this.width = width; this.height = height; }
        public void SetPixels32(Color32[] colors) => pixels = colors;
        public void SetPixels(Color[] colors) => pixels = colors.Select(c => (Color32)c).ToArray();
        public Color GetPixelBilinear(float u, float v)
        {
            if (wrapMode == TextureWrapMode.Repeat && path is null) { u -= Mathf.Floor(u); v -= Mathf.Floor(v); }
            float x = Mathf.Clamp(u * width - 0.5f, 0f, width - 1.001f), y = Mathf.Clamp(v * height - 0.5f, 0f, height - 1.001f);
            int i = (int)x, j = (int)y;
            Color at(int column, int row) => pixels[row * width + column];
            return Color.Lerp(Color.Lerp(at(i, j), at(i + 1, j), x - i), Color.Lerp(at(i, j + 1), at(i + 1, j + 1), x - i), y - j);
        }
        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false) { }
    }
    public class Sprite : Object
    {
        public Vector4 border { get; private set; }
        public Texture2D texture { get; private set; }
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot) => new Sprite { texture = texture, name = texture.name };
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType type, Vector4 border) =>
            new Sprite { texture = texture, name = texture.name, border = border };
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
                byte[] head = new byte[24];
                using (FileStream picture = File.OpenRead(file + ".png")) picture.ReadExactly(head);
                Texture2D texture = new Texture2D(head[18] << 8 | head[19], head[22] << 8 | head[23]) { path = file + ".png", name = Path.GetFileName(path) };
                return typeof(T) == typeof(Texture2D) ? (T)(Object)texture : (T)(Object)Sprite.Create(texture, new Rect(), Vector2.zero);
            }
            if (typeof(T) == typeof(TextAsset))
            {
                string written = File.Exists(file + ".json") ? file + ".json" : file + ".txt";
                return File.Exists(written) ? (T)(Object)new TextAsset { name = Path.GetFileName(path), text = File.ReadAllText(written) } : null;
            }
            if (typeof(T) == typeof(AudioClip)) return File.Exists(file + ".wav") ? (T)(Object)new AudioClip { name = Path.GetFileName(path) } : null;
            throw new NotSupportedException(typeof(T).Name);
        }
        public static AsyncOperation UnloadUnusedAssets() => new AsyncOperation();
        public static T[] LoadAll<T>(string path) where T : Object
        {
            string file = Path.Combine(Root, path + ".fbx");
            if (!File.Exists(file)) return new T[0];
            string text = Encoding.Latin1.GetString(File.ReadAllBytes(file));
            return Regex.Matches(text, @"(\w+\|\w+)\x00\x01AnimStack").GroupBy(m => m.Groups[1].Value).Select(g => new AnimationClip { name = g.Key, length = Length(text, g.First().Index) }).Cast<T>().ToArray();
        }
        /// <summary>Seconds of a clip, from the property LocalStop of its AnimStack.</summary>
        private static float Length(string file, int stack)
        {
            const string end = "S\u0005\0\0\0KTimeS\u0004\0\0\0TimeS\0\0\0\0L";
            int stop = file.IndexOf("LocalStop", stack, StringComparison.Ordinal);
            int value = stop < 0 ? -1 : file.IndexOf(end, stop, StringComparison.Ordinal);
            if (value < 0) return 1f;
            long ticks = BitConverter.ToInt64(Encoding.Latin1.GetBytes(file.Substring(value + end.Length, 8)), 0);
            return ticks / 46186158000f;
        }

        private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
        private static GameObject Model(string path, string file)
        {
            if (Prefabs.TryGetValue(path, out GameObject prefab)) return prefab;
            string text = Encoding.Latin1.GetString(File.ReadAllBytes(file));
            prefab = new GameObject(Path.GetFileName(path)) { selfActive = false };   // Its parts must never wake up.
            prefab.AddComponent<MeshRenderer>().model = prefab.name;
            prefab.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = prefab.name, model = prefab.name };
            if (text.Contains("_LOD1\0\u0001Model"))
            {
                GameObject simple = new GameObject(prefab.name + "_LOD1");
                simple.transform.SetParent(prefab.transform, false);
                simple.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = simple.name, model = simple.name };
            }
            // Only the bones that the scripts look for by name.
            foreach (Match part in Regex.Matches(text, @"(Parts_\w+_(?:Head|ArmL|ArmR|LegR))\x00\x01Model"))
            {
                GameObject piece = new GameObject(part.Groups[1].Value);
                piece.transform.SetParent(prefab.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = piece.name, model = piece.name };
            }
            foreach (string bone in new[] { "Spine", "Grip", "GripL", "Head", "UpperArmL", "UpperArmR", "ShinR" })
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
        /// <summary>Some of what is saved, whoever saved it, says these words. Accents are written as numbers in what is saved.</summary>
        internal static bool Keeps(string words)
        {
            string all = Regex.Replace(string.Join("\n", Values.Select(v => v.Key + " " + v.Value)), @"\\u([0-9A-Fa-f]{4})",
                found => ((char)Convert.ToInt32(found.Groups[1].Value, 16)).ToString());
            return Regex.IsMatch(all, @"(?<![\p{L}\d_])" + Regex.Escape(words) + @"(?![\p{L}\d_])");
        }
        public static void DeleteKey(string key) => Values.Remove(key);
        public static void Save() { }
    }
    public static class JsonUtility
    {
        private static readonly System.Text.Json.JsonSerializerOptions Options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
        public static string ToJson(object value) => System.Text.Json.JsonSerializer.Serialize(value, Options);
        /// <summary>As in Unity, a text that is not an object is an ArgumentException.</summary>
        public static T FromJson<T>(string json)
        {
            try { return System.Text.Json.JsonSerializer.Deserialize<T>(json, Options); }
            catch (System.Text.Json.JsonException e) { throw new ArgumentException("JSON parse error: " + e.Message); }
        }
    }
    public enum ThreadPriority { Low, BelowNormal, Normal, High }
    public static class Application
    {
        /// <summary>It is not a phone, so whatever only a phone can do says so.</summary>
        public static bool isEditor => true;
        public static bool isPlaying => true;
        public static bool isMobilePlatform => true;
        public static event Action lowMemory;
        internal static void RunOutOfMemory() => lowMemory?.Invoke();
        public static int targetFrameRate { get; set; }
        public static ThreadPriority backgroundLoadingPriority { get; set; }
        public static string version => SceneFile.Setting("bundleVersion");
    }
    public static class Screen
    {
        public static int width { get; private set; } = 2400;
        public static int height { get; private set; } = 1080;
        public static Rect safeArea { get; private set; } = new Rect(0f, 0f, 2400f, 1080f);
        private static ScreenOrientation wanted;
        /// <summary>The phone turns the picture when a scene asks for it, a few frames later.</summary>
        public static ScreenOrientation orientation { get => wanted; set { wanted = value; turnsIn = value == ScreenOrientation.LandscapeLeft == width > height ? 0 : 8; } }
        private static int turnsIn;
        internal static void Tick() { if (turnsIn > 0 && --turnsIn == 0) Resize(height, width, 90f); }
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
        public static Color ambientSkyColor { get => ambientLight; set => ambientLight = value; }
        public static Color ambientEquatorColor { get; set; }
        public static Color ambientGroundColor { get; set; }
        public static Material skybox { get; set; }
    }
}
namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum VertexAttribute { Position, Normal, Tangent, Color, TexCoord0 }
    public enum VertexAttributeFormat { Float32, Float16, UNorm8 }
    public enum IndexFormat { UInt16, UInt32 }
    [Flags] public enum MeshUpdateFlags { Default = 0, DontValidateIndices = 1, DontResetBoneBounds = 2, DontNotifyMeshUsers = 4, DontRecalculateBounds = 8 }
    public struct VertexAttributeDescriptor
    {
        public VertexAttribute attribute { get; set; }
        public int dimension { get; set; }
        public VertexAttributeDescriptor(VertexAttribute attribute = 0, VertexAttributeFormat format = 0, int dimension = 3, int stream = 0) { this.attribute = attribute; this.dimension = dimension; }
    }
    public struct SubMeshDescriptor
    {
        public int indexStart { get; set; }
        public int indexCount { get; set; }
        public int vertexCount { get; set; }
        public Bounds bounds { get; set; }
        public SubMeshDescriptor(int start, int count) { indexStart = start; indexCount = count; vertexCount = 0; bounds = default; }
    }
    public enum AmbientMode { Skybox = 0, Trilight = 1, Flat = 3 }
}
