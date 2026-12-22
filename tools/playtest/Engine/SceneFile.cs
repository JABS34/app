using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace UnityEngine
{
    /// <summary>Reads the scenes of the project as the editor saved them.</summary>
    public static class SceneFile
    {
        public static string Project { get; set; }
        public static string Assets => Path.Combine(Project, "Assets");
        private static Dictionary<string, string> paths;
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        public static string PathOf(string guid)
        {
            if (paths == null)
            {
                paths = new Dictionary<string, string>();
                foreach (string meta in Directory.EnumerateFiles(Assets, "*.meta", SearchOption.AllDirectories))
                {
                    string id = File.ReadLines(meta).FirstOrDefault(l => l.StartsWith("guid: "));
                    if (id == null) continue;
                    if (!paths.TryAdd(id.Substring(6).Trim(), meta.Substring(0, meta.Length - 5))) World.Problems.Add("GUID repetido: " + meta);
                }
            }
            return paths.GetValueOrDefault(guid);
        }
        public static string Setting(string key) => Regex.Match(File.ReadAllText(Path.Combine(Project, "ProjectSettings/ProjectSettings.asset")), key + ": (.*)").Groups[1].Value.Trim();
        public static string[] BuildScenes() => Regex.Matches(File.ReadAllText(Path.Combine(Project, "ProjectSettings/EditorBuildSettings.asset")), @"enabled: 1\s+path: (.*)").Select(m => m.Groups[1].Value.Trim()).ToArray();
        public static bool InBuild(string scene) => BuildScenes().Any(p => Path.GetFileNameWithoutExtension(p) == scene);

        private sealed class Entry { public int Kind; public Dictionary<string, object> Data; public Object Made; }

        public static void Load(string scene)
        {
            string file = Path.Combine(Project, BuildScenes().First(p => Path.GetFileNameWithoutExtension(p) == scene));
            Dictionary<long, Entry> entries = new Dictionary<long, Entry>();
            foreach (string part in Regex.Split(File.ReadAllText(file), @"^--- !u!", RegexOptions.Multiline).Skip(1))
            {
                Match head = Regex.Match(part, @"^(\d+) &(-?\d+)");
                using StringReader reader = new StringReader(part);
                reader.ReadLine();
                Dictionary<string, object> outer = (Dictionary<string, object>)new Yaml(reader).Read();
                entries[long.Parse(head.Groups[2].Value)] = new Entry { Kind = int.Parse(head.Groups[1].Value), Data = (Dictionary<string, object>)outer.Values.First() };
            }

            foreach (Entry e in entries.Values)
                switch (e.Kind)
                {
                    case 1: e.Made = new GameObject(true) { name = Text(e, "m_Name"), tag = Text(e, "m_TagString"), selfActive = Number(e, "m_IsActive") == 1f }; break;
                    case 43: e.Made = ReadMesh(e); break;
                    case 21: e.Made = ReadMaterial(e); break;
                    case 104: ReadRenderSettings(e); break;
                }
            foreach (Entry e in entries.Values)
            {
                Component c = Create(e);
                if (c is null || !(Resolve(entries, e.Data["m_GameObject"]) is GameObject owner)) continue;
                e.Made = owner.Attach(c);
            }
            foreach (Entry e in entries.Values)
            {
                if (e.Kind != 4) continue;
                Transform t = (Transform)e.Made;
                t.parentRaw = Resolve(entries, e.Data["m_Father"]) as Transform;
                foreach (object child in (IList)e.Data["m_Children"]) if (Resolve(entries, child) is Transform made) t.children.Add(made);
            }
            foreach (Entry e in entries.Values) if (e.Made is Component c && !(c is Transform)) Fill(c, e, entries);
            Physics.DirtyAll();
        }

        private static Component Create(Entry e)
        {
            switch (e.Kind)
            {
                case 4:
                    return new Transform { localPosition = Vector(e.Data["m_LocalPosition"]), localRotation = Turn(e.Data["m_LocalRotation"]), localScale = Vector(e.Data["m_LocalScale"]) };
                case 20: return new Camera { fieldOfView = Number(e, "field of view"), backgroundColor = Tint(e.Data["m_BackGroundColor"]), clearFlags = (CameraClearFlags)(int)Number(e, "m_ClearFlags") };
                case 23: return new MeshRenderer();
                case 33: return new MeshFilter();
                case 64: return new MeshCollider();
                case 65: return new BoxCollider();
                case 81: return new AudioListener();
                case 108: return new Light { type = (LightType)(int)Number(e, "m_Type"), color = Tint(e.Data["m_Color"]), intensity = Number(e, "m_Intensity"), range = Number(e, "m_Range"), shadows = (LightShadows)(int)Number((Dictionary<string, object>)e.Data["m_Shadows"], "m_Type") };
                case 135: return new SphereCollider();
                case 136: return new CapsuleCollider();
                case 143: return new CharacterController();
                case 114:
                    string script = PathOf((string)((Dictionary<string, object>)e.Data["m_Script"])["guid"]);
                    if (script == null) return null;   // A package script, such as the lighting data of URP.
                    Type type = typeof(SceneFile).Assembly.GetType(Path.GetFileNameWithoutExtension(script));
                    if (type == null) { World.Problems.Add("Script sin clase: " + script); return null; }
                    return (Component)Activator.CreateInstance(type);
                default: return null;
            }
        }

        private static void Fill(Component c, Entry e, Dictionary<long, Entry> entries)
        {
            if (c is Behaviour b && e.Data.ContainsKey("m_Enabled")) b.on = Number(e, "m_Enabled") == 1f;
            switch (c)
            {
                case MeshFilter filter: filter.sharedMesh = ReadMeshReference(e.Data["m_Mesh"], entries); break;
                case Renderer renderer:
                    renderer.enabled = Number(e, "m_Enabled") == 1f;
                    renderer.sharedMaterial = ((IList)e.Data["m_Materials"]).Cast<object>().Select(m => ReadMaterialReference(m, entries)).FirstOrDefault();
                    break;
                case Collider collider:
                    collider.enabled = Number(e, "m_Enabled") == 1f;
                    collider.isTrigger = e.Data.ContainsKey("m_IsTrigger") && Number(e, "m_IsTrigger") == 1f;
                    if (collider is MeshCollider mesh)
                    {
                        Bounds area = ReadMeshReference(e.Data["m_Mesh"], entries).LocalBounds;
                        mesh.center = area.center; mesh.size = area.size;
                    }
                    else if (collider is BoxCollider box) { box.center = Vector(e.Data["m_Center"]); box.size = Vector(e.Data["m_Size"]); }
                    else if (collider is CapsuleCollider capsule) { capsule.center = Vector(e.Data["m_Center"]); capsule.radius = Number(e, "m_Radius"); capsule.height = Number(e, "m_Height"); }
                    else if (collider is SphereCollider sphere) { sphere.center = Vector(e.Data["m_Center"]); sphere.radius = Number(e, "m_Radius"); }
                    break;
                case MonoBehaviour script:
                    FieldInfo[] fields = World.SerializedFields(script.GetType());
                    foreach (KeyValuePair<string, object> saved in e.Data)
                    {
                        if (saved.Key.StartsWith("m_")) continue;
                        FieldInfo field = fields.FirstOrDefault(f => f.Name == saved.Key);
                        if (field == null) World.Problems.Add("Dato de escena sin campo: " + script.GetType().Name + "." + saved.Key);
                        else field.SetValue(script, Convert(saved.Value, field.FieldType, entries));
                    }
                    break;
            }
        }

        private static object Convert(object value, Type type, Dictionary<long, Entry> entries)
        {
            if (typeof(Object).IsAssignableFrom(type))
            {
                if (type == typeof(Material)) return ReadMaterialReference(value, entries);
                Object found = Resolve(entries, value);
                if (found is GameObject o && typeof(Component).IsAssignableFrom(type)) found = o.components.FirstOrDefault(type.IsInstanceOfType);
                return type.IsInstanceOfType(found) ? found : null;
            }
            if (type == typeof(Vector3)) return Vector(value);
            if (type == typeof(Vector2)) { Vector3 v = Vector(value); return new Vector2(v.x, v.y); }
            if (type == typeof(Color)) return Tint(value);
            if (type == typeof(string)) return value as string ?? string.Empty;
            if (type == typeof(bool)) return (string)value == "1";
            if (type.IsEnum) return Enum.ToObject(type, int.Parse((string)value));
            if (type.IsArray || type.IsGenericType)
            {
                Type item = type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];
                List<object> items = ((IList)value).Cast<object>().Select(v => Convert(v, item, entries)).ToList();
                Array array = Array.CreateInstance(item, items.Count);
                for (int i = 0; i < items.Count; i++) array.SetValue(items[i], i);
                return type.IsArray ? array : Activator.CreateInstance(type, array);
            }
            return System.Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
        }

        private static Object Resolve(Dictionary<long, Entry> entries, object reference) =>
            reference is Dictionary<string, object> r && !r.ContainsKey("guid") && entries.TryGetValue(long.Parse((string)r["fileID"]), out Entry e) ? e.Made : null;
        private static Mesh ReadMeshReference(object reference, Dictionary<long, Entry> entries)
        {
            if (Resolve(entries, reference) is Mesh own) return own;
            switch (((Dictionary<string, object>)reference)["fileID"])
            {
                case "10202": return Mesh.Builtin(PrimitiveType.Cube);
                case "10206": return Mesh.Builtin(PrimitiveType.Cylinder);
                case "10207": return Mesh.Builtin(PrimitiveType.Sphere);
                case "10208": return Mesh.Builtin(PrimitiveType.Capsule);
                case "10209": return Mesh.Builtin(PrimitiveType.Plane);
                case "10210": return Mesh.Builtin(PrimitiveType.Quad);
                default: return new Mesh();
            }
        }
        private static Material ReadMaterialReference(object reference, Dictionary<long, Entry> entries)
        {
            if (Resolve(entries, reference) is Material own) return own;
            if (!(reference is Dictionary<string, object> r) || !r.TryGetValue("guid", out object guid)) return null;
            if (Materials.TryGetValue((string)guid, out Material found)) return found;
            string path = PathOf((string)guid);
            return Materials[(string)guid] = path != null && path.EndsWith(".mat") ? Material.Read(path) : null;
        }
        private static Material ReadMaterial(Entry e)
        {
            Dictionary<string, object> saved = (Dictionary<string, object>)e.Data["m_SavedProperties"];
            Material m = new Material((Shader)null) { name = Text(e, "m_Name") };
            foreach (Dictionary<string, object> color in (IList)saved["m_Colors"])
                if (color.TryGetValue("_BaseColor", out object value)) m.color = Tint(value);
                else if (color.TryGetValue("_EmissionColor", out value) && e.Data["m_ValidKeywords"] is IList keys && keys.Contains("_EMISSION")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Tint(value)); }
            foreach (Dictionary<string, object> map in (IList)saved["m_TexEnvs"])
                if (map.TryGetValue("_BaseMap", out object value) && ((Dictionary<string, object>)((Dictionary<string, object>)value)["m_Texture"]).TryGetValue("guid", out object guid))
                {
                    m.texture = PathOf((string)guid);
                    m.tiling = Vector(((Dictionary<string, object>)value)["m_Scale"]).x;
                }
            return m;
        }
        private static Mesh ReadMesh(Entry e)
        {
            Mesh mesh = new Mesh { name = Text(e, "m_Name") };
            Dictionary<string, object> data = (Dictionary<string, object>)e.Data["m_VertexData"];
            int count = (int)Number(data, "m_VertexCount");
            byte[] bytes = Hex((string)data["_typelessdata"]), index = Hex((string)e.Data["m_IndexBuffer"]);
            if (count == 0 || bytes.Length == 0) return mesh;
            // Position is always the first channel, as three floats at the start of each vertex.
            int stride = 0;
            foreach (Dictionary<string, object> channel in (IList)data["m_Channels"])
                if (Number(channel, "stream") == 0f && Number(channel, "dimension") > 0f)
                    stride = Math.Max(stride, (int)Number(channel, "offset") + ((int)Number(channel, "dimension") & 15) * (Number(channel, "format") == 0f ? 4 : Number(channel, "format") == 1f ? 2 : 1));
            Vector3[] points = new Vector3[count];
            for (int i = 0; i < count; i++) points[i] = new Vector3(BitConverter.ToSingle(bytes, i * stride), BitConverter.ToSingle(bytes, i * stride + 4), BitConverter.ToSingle(bytes, i * stride + 8));
            mesh.vertices = points;
            bool wide = Number(e, "m_IndexFormat") == 1f;
            int[] triangles = new int[index.Length / (wide ? 4 : 2)];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = wide ? BitConverter.ToInt32(index, i * 4) : BitConverter.ToUInt16(index, i * 2);
            mesh.triangles = triangles;
            return mesh;
        }
        // Unity 6 closes these strings with a "y".
        private static byte[] Hex(string text) => string.IsNullOrEmpty(text) ? new byte[0] : System.Convert.FromHexString(text.Replace(" ", string.Empty).TrimEnd('y'));
        private static void ReadRenderSettings(Entry e)
        {
            RenderSettings.fog = Number(e, "m_Fog") == 1f;
            RenderSettings.fogColor = Tint(e.Data["m_FogColor"]);
            RenderSettings.fogMode = (FogMode)(int)Number(e, "m_FogMode");
            RenderSettings.fogStartDistance = Number(e, "m_LinearFogStart");
            RenderSettings.fogEndDistance = Number(e, "m_LinearFogEnd");
            RenderSettings.ambientMode = (Rendering.AmbientMode)(int)Number(e, "m_AmbientMode");
            RenderSettings.ambientLight = Tint(e.Data["m_AmbientSkyColor"]);
            RenderSettings.ambientEquatorColor = Tint(e.Data["m_AmbientEquatorColor"]);
            RenderSettings.ambientGroundColor = Tint(e.Data["m_AmbientGroundColor"]);
        }

        private static string Text(Entry e, string key) => e.Data[key] as string ?? string.Empty;
        private static float Number(Entry e, string key) => Number(e.Data, key);
        private static float Number(Dictionary<string, object> d, string key) => float.Parse((string)d[key], CultureInfo.InvariantCulture);
        private static float Part(object d, string key) => ((Dictionary<string, object>)d).TryGetValue(key, out object v) ? float.Parse((string)v, CultureInfo.InvariantCulture) : 0f;
        private static Vector3 Vector(object d) => new Vector3(Part(d, "x"), Part(d, "y"), Part(d, "z"));
        private static Quaternion Turn(object d) => new Quaternion(Part(d, "x"), Part(d, "y"), Part(d, "z"), Part(d, "w"));
        private static Color Tint(object d) => new Color(Part(d, "r"), Part(d, "g"), Part(d, "b"), Part(d, "a"));

        /// <summary>The subset of YAML that Unity writes.</summary>
        private sealed class Yaml
        {
            private readonly List<(int indent, string text)> lines = new List<(int, string)>();
            private int at;
            public Yaml(TextReader reader)
            {
                for (string line = reader.ReadLine(); line != null; line = reader.ReadLine())
                {
                    string text = line.TrimStart(' ');
                    if (text.Length > 0) lines.Add((line.Length - text.Length, text));
                }
            }
            public object Read() => Block(lines[at].indent);
            private object Block(int indent) => lines[at].text.StartsWith("- ") || lines[at].text == "-" ? (object)List(indent) : Map(indent);
            private List<object> List(int indent)
            {
                List<object> list = new List<object>();
                while (at < lines.Count && lines[at].indent == indent && lines[at].text.StartsWith("-"))
                {
                    string rest = lines[at].text.Substring(1).TrimStart();
                    if (rest.Length > 0 && rest[0] != '{' && rest[0] != '\'' && rest[0] != '"' && Regex.IsMatch(rest, @"^[\w ]+:( |$)"))
                    {
                        lines[at] = (indent + 2, rest);
                        list.Add(Map(indent + 2));
                    }
                    else { at++; list.Add(Scalar(rest)); }
                }
                return list;
            }
            private Dictionary<string, object> Map(int indent)
            {
                Dictionary<string, object> map = new Dictionary<string, object>();
                while (at < lines.Count && lines[at].indent == indent && !lines[at].text.StartsWith("- "))
                {
                    string text = lines[at].text;
                    int colon = text.IndexOf(": ", StringComparison.Ordinal);
                    string key = colon < 0 ? text.TrimEnd(':') : text.Substring(0, colon), rest = colon < 0 ? string.Empty : text.Substring(colon + 2).Trim();
                    at++;
                    if (rest.Length == 0 && at < lines.Count && (lines[at].indent > indent || lines[at].indent == indent && lines[at].text.StartsWith("- "))) map[key] = Block(lines[at].indent);
                    else
                    {
                        // Long inline values continue on the next, deeper lines.
                        while (at < lines.Count && lines[at].indent > indent) rest += " " + lines[at++].text;
                        map[key] = Scalar(rest);
                    }
                }
                return map;
            }
            private static object Scalar(string text)
            {
                if (text == "[]") return new List<object>();
                if (text.Length > 1 && (text[0] == '\'' || text[0] == '"')) return text.Substring(1, text.Length - 2);
                if (text.Length == 0 || text[0] != '{') return text;
                Dictionary<string, object> map = new Dictionary<string, object>();
                foreach (string pair in text.Trim('{', '}').Split(',')) { string[] p = pair.Split(':', 2); if (p.Length == 2) map[p[0].Trim()] = p[1].Trim(); }
                return map;
            }
        }
    }
}
