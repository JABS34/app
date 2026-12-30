using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)] public class SerializeField : Attribute { }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class MinAttribute : Attribute { public MinAttribute(float a) { } }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class DefaultExecutionOrder : Attribute { public readonly int order; public DefaultExecutionOrder(int order) { this.order = order; } }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class RequireComponent : Attribute { public readonly Type type; public RequireComponent(Type type) { this.type = type; } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen, SubsystemRegistration }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public readonly RuntimeInitializeLoadType type;
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type = RuntimeInitializeLoadType.AfterSceneLoad) { this.type = type; }
    }
    public enum FindObjectsSortMode { None, InstanceID }
    public enum FindObjectsInactive { Exclude, Include }

    public class Object
    {
        internal bool destroyed;
        public virtual string name { get; set; } = string.Empty;

        private static bool IsDead(Object o) => o is null || o.destroyed;
        public static bool operator ==(Object a, Object b) => IsDead(a) ? IsDead(b) : !IsDead(b) && ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public static implicit operator bool(Object o) => !IsDead(o);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

        public static void Destroy(Object target) => Destroy(target, 0f);
        public static void Destroy(Object target, float delay) { if (target) World.Doomed.Add((target, Time.time + delay)); }
        public static void DontDestroyOnLoad(Object target) => ((GameObject)target).persistent = true;
        public static void DestroyImmediate(Object target) { if (target) World.Kill(target); }
        public static T Instantiate<T>(T source) where T : Object => Cloner.Clone(source, null);
        public static T Instantiate<T>(T source, Transform parent, bool worldPositionStays) where T : Object => Cloner.Clone(source, parent);
        public static T FindAnyObjectByType<T>() where T : Object => FindObjectsByType<T>().FirstOrDefault();
        public static T[] FindObjectsByType<T>() where T : Object => FindObjectsByType<T>(FindObjectsInactive.Exclude);
        public static T[] FindObjectsByType<T>(FindObjectsInactive inactive) where T : Object =>
            World.Objects.Where(o => !o.destroyed && (inactive == FindObjectsInactive.Include || o.activeInHierarchy)).SelectMany(o => o.components).OfType<T>().ToArray();
    }

    public class ScriptableObject : Object { }

    public sealed class GameObject : Object
    {
        public static GameObject Find(string name) => World.Objects.FirstOrDefault(o => o.name == name && o.activeInHierarchy);
        internal readonly List<Component> components = new List<Component>();
        internal bool selfActive = true;
        internal bool persistent;

        public GameObject() : this("New Game Object") { }
        /// <summary>How many have been made since the start.</summary>
        internal static int Made { get; private set; }
        public GameObject(string name, params Type[] types)
        {
            Made++;
            this.name = name;
            World.Objects.Add(this);
            if (types.Contains(typeof(RectTransform))) Attach(new RectTransform()); else Attach(new Transform());
            foreach (Type type in types) if (type != typeof(RectTransform)) AddComponent(type);
        }
        internal GameObject(bool raw) { Made++; World.Objects.Add(this); }

        public Transform transform { get; internal set; }
        public string tag { get; set; } = "Untagged";
        public int layer { get; set; }
        public bool activeSelf => selfActive;
        public bool activeInHierarchy { get { for (Transform t = transform; t is object; t = t.parentRaw) if (!t.gameObject.selfActive) return false; return !destroyed; } }

        internal T Attach<T>(T component) where T : Component
        {
            component.gameObject = this;
            components.Add(component);
            if (component is Transform t) transform = t;
            return component;
        }

        public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));
        public Component AddComponent(Type type)
        {
            foreach (RequireComponent needed in type.GetCustomAttributes<RequireComponent>(true))
                if (!components.Any(c => needed.type.IsInstanceOfType(c))) AddComponent(needed.type);
            Component component = Attach((Component)Activator.CreateInstance(type, true));
            // Unity says nothing about it: the drawing is there, answers to the fingers and is not seen.
            if (component is UnityEngine.UI.Graphic && GetComponent<CanvasRenderer>() == null) World.Problems.Add(type.Name + " no pide CanvasRenderer y Unity no lo pintaría");
            component.OnAttached();
            if (component is Behaviour b && activeInHierarchy) World.Wake(b);
            return component;
        }

        public T GetComponent<T>() { foreach (Component c in components) if (c is T found && !c.destroyed) return found; return default; }
        public bool TryGetComponent<T>(out T found) { found = GetComponent<T>(); return found is object; }
        public T[] GetComponentsInChildren<T>(bool includeInactive = false)
        {
            List<T> found = new List<T>();
            Collect(transform, includeInactive, found);
            return found.ToArray();
        }
        private static void Collect<T>(Transform t, bool inactive, List<T> found)
        {
            if (!inactive && !t.gameObject.activeInHierarchy) return;
            foreach (Component c in t.gameObject.components) if (c is T item && !c.destroyed) found.Add(item);
            foreach (Transform child in t.children) Collect(child, inactive, found);
        }

        public void SetActive(bool value)
        {
            if (selfActive == value) return;
            bool before = activeInHierarchy;
            selfActive = value;
            if (activeInHierarchy == before) return;
            World.ColliderChanged(this);
            foreach (Behaviour b in GetAll(transform).SelectMany(o => o.components.ToArray()).OfType<Behaviour>().ToArray())
                if (value) World.Wake(b); else World.Sleep(b);
        }
        internal static IEnumerable<GameObject> GetAll(Transform t)
        {
            // Only what follows the state of this object: branches that are switched off keep their own.
            yield return t.gameObject;
            foreach (Transform child in t.children.ToArray())
                if (child.gameObject.selfActive) foreach (GameObject o in GetAll(child)) yield return o;
        }

        public static GameObject CreatePrimitive(PrimitiveType type)
        {
            GameObject o = new GameObject(type.ToString());
            o.AddComponent<MeshFilter>().sharedMesh = Mesh.Builtin(type);
            o.AddComponent<MeshRenderer>();
            if (type == PrimitiveType.Cube) o.AddComponent<BoxCollider>();
            else if (type == PrimitiveType.Sphere) o.AddComponent<SphereCollider>();
            else if (type == PrimitiveType.Capsule || type == PrimitiveType.Cylinder) o.AddComponent<CapsuleCollider>().height = 2f;
            else o.AddComponent<MeshCollider>();
            return o;
        }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public override string name { get => gameObject.name; set => gameObject.name = value; }
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
        internal virtual void OnAttached() { }
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public bool TryGetComponent<T>(out T found) => gameObject.TryGetComponent(out found);
        public T[] GetComponentsInChildren<T>() => gameObject.GetComponentsInChildren<T>(false);
        public T[] GetComponentsInChildren<T>(bool includeInactive) => gameObject.GetComponentsInChildren<T>(includeInactive);
        public T GetComponentInChildren<T>(bool includeInactive = false) => GetComponentsInChildren<T>(includeInactive).FirstOrDefault();
        public T GetComponentInParent<T>()
        {
            for (Transform t = transform; t is object; t = t.parentRaw) if (t.TryGetComponent(out T found)) return found;
            return default;
        }
    }

    public class Behaviour : Component
    {
        internal bool on = true, awake, enabledNow, started;
        public bool enabled
        {
            get => on;
            set { if (on == value) return; on = value; if (!gameObject.activeInHierarchy) return; if (value) World.Wake(this); else World.Sleep(this); }
        }
        public bool isActiveAndEnabled => on && gameObject.activeInHierarchy;
    }

    public class Coroutine { internal IEnumerator routine; internal MonoBehaviour owner; internal object wait; internal float until; internal bool done; }
    public class YieldInstruction { }
    public class AsyncOperation : YieldInstruction
    {
        internal virtual bool done { get; set; }
        public bool isDone => done;
        /// <summary>A scene that is ready waits behind the curtain until this is true.</summary>
        public bool allowSceneActivation { get; set; } = true;
        public float progress => done ? 1f : 0.9f;
    }
    public class WaitForSecondsRealtime : YieldInstruction { internal readonly float seconds; public WaitForSecondsRealtime(float seconds) { this.seconds = seconds; } }
    public class WaitForSeconds : YieldInstruction { internal readonly float seconds; public WaitForSeconds(float seconds) { this.seconds = seconds; } }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            Coroutine c = new Coroutine { routine = routine, owner = this };
            World.Coroutines.Add(c);
            World.Step(c);
            return c;
        }
        public void StopCoroutine(Coroutine c) { if (c != null) c.done = true; }
        public void StopAllCoroutines() { foreach (Coroutine c in World.Coroutines) if (c.owner == this) c.done = true; }
    }

    public enum Space { World, Self }
    public class Transform : Component, IEnumerable
    {
        internal readonly List<Transform> children = new List<Transform>();
        internal Transform parentRaw;
        private Vector3 position3, scale3 = Vector3.one;
        private Quaternion rotation4 = Quaternion.identity;
        private bool cached;
        private System.Numerics.Matrix4x4 world;

        public Transform parent { get => parentRaw; set => SetParent(value, true); }
        public int childCount => children.Count;
        public Transform GetChild(int index) => children[index];
        public IEnumerator GetEnumerator() => children.ToArray().GetEnumerator();
        public Transform root => parentRaw is null ? this : parentRaw.root;

        public Vector3 localPosition { get => position3; set { position3 = value; Changed(); } }
        public Quaternion localRotation { get => rotation4; set { rotation4 = value; Changed(); } }
        public Vector3 localScale { get => scale3; set { scale3 = value; Changed(); } }
        public Vector3 lossyScale { get { if (parentRaw is null) return scale3; return Vector3.Scale(parentRaw.lossyScale, scale3); } }
        public Quaternion rotation
        {
            get => parentRaw is null ? rotation4 : parentRaw.rotation * rotation4;
            set => localRotation = parentRaw is null ? value : Quaternion.Inverse(parentRaw.rotation) * value;
        }
        public Vector3 position
        {
            get { var m = Matrix; return new Vector3(m.M41, m.M42, m.M43); }
            set => localPosition = parentRaw is null ? value : parentRaw.InverseTransformPoint(value);
        }
        public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value); }
        public Vector3 forward { get => rotation * Vector3.forward; set => rotation = Quaternion.LookRotation(value); }
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public void Rotate(float x, float y, float z, Space space = Space.Self) { if (space == Space.Self) localRotation *= Quaternion.Euler(x, y, z); else rotation = Quaternion.Euler(x, y, z) * rotation; }
        public void SetLocalPositionAndRotation(Vector3 p, Quaternion r) { localPosition = p; localRotation = r; }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
        public Vector3 TransformDirection(Vector3 v) => rotation * v;
        public Vector3 InverseTransformDirection(Vector3 v) => Quaternion.Inverse(rotation) * v;
        public Vector3 TransformPoint(Vector3 p)
        {
            var v = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(p.x, p.y, p.z), Matrix);
            return new Vector3(v.X, v.Y, v.Z);
        }
        public Vector3 InverseTransformPoint(Vector3 p)
        {
            System.Numerics.Matrix4x4.Invert(Matrix, out var inverse);
            var v = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(p.x, p.y, p.z), inverse);
            return new Vector3(v.X, v.Y, v.Z);
        }

        internal System.Numerics.Matrix4x4 Matrix
        {
            get
            {
                if (cached) return world;
                world = System.Numerics.Matrix4x4.CreateScale(scale3.x, scale3.y, scale3.z)
                    * System.Numerics.Matrix4x4.CreateFromQuaternion(new System.Numerics.Quaternion(rotation4.x, rotation4.y, rotation4.z, rotation4.w))
                    * System.Numerics.Matrix4x4.CreateTranslation(position3.x, position3.y, position3.z);
                if (parentRaw is object) world *= parentRaw.Matrix;
                cached = true;
                return world;
            }
        }
        internal void Changed()
        {
            cached = false;
            World.ColliderMoved(this);
            foreach (Transform child in children) child.Changed();
        }

        public void SetParent(Transform next) => SetParent(next, true);
        public void SetParent(Transform next, bool worldPositionStays)
        {
            Vector3 p = position; Quaternion r = rotation; Vector3 s = lossyScale;
            bool before = gameObject.activeInHierarchy;
            parentRaw?.children.Remove(this);
            parentRaw = next ? next : null;
            parentRaw?.children.Add(this);
            if (worldPositionStays)
            {
                position = p; rotation = r;
                Vector3 outer = parentRaw is null ? Vector3.one : parentRaw.lossyScale;
                scale3 = new Vector3(s.x / outer.x, s.y / outer.y, s.z / outer.z);
            }
            Changed();
            bool after = gameObject.activeInHierarchy;
            if (before == after) return;
            foreach (Behaviour b in GameObject.GetAll(this).SelectMany(o => o.components.ToArray()).OfType<Behaviour>().ToArray())
                if (after) World.Wake(b); else World.Sleep(b);
        }
        public Transform Find(string path)
        {
            Transform at = this;
            foreach (string part in path.Split('/')) { at = at.children.FirstOrDefault(c => c.name == part); if (at is null) return null; }
            return at;
        }
        public int GetSiblingIndex() => parentRaw is null ? 0 : parentRaw.children.IndexOf(this);
        public void SetSiblingIndex(int index) { if (parentRaw is null) return; parentRaw.children.Remove(this); parentRaw.children.Insert(Math.Min(index, parentRaw.children.Count), this); }
        public void SetAsLastSibling() => SetSiblingIndex(int.MaxValue);
        public void SetAsFirstSibling() => SetSiblingIndex(0);
    }

    /// <summary>Copies a hierarchy: scripts keep only what Unity would serialise.</summary>
    internal static class Cloner
    {
        public static T Clone<T>(T source, Transform parent) where T : Object
        {
            if (!(source is GameObject) && !(source is Component)) throw new NotSupportedException("Instantiate " + typeof(T));
            GameObject origin = source is GameObject o ? o : ((Component)(Object)source).gameObject;
            Dictionary<Object, Object> map = new Dictionary<Object, Object>();
            GameObject copy = Shell(origin, map);
            foreach (KeyValuePair<Object, Object> pair in map.ToArray()) if (pair.Key is Component c) Fill(c, (Component)pair.Value, map);
            copy.name = origin.name + "(Clone)";
            copy.transform.parentRaw = parent;
            parent?.children.Add(copy.transform);
            if (copy.activeInHierarchy) World.WakeAll(GameObject.GetAll(copy.transform));
            return (T)map[source];
        }
        private static GameObject Shell(GameObject from, Dictionary<Object, Object> map)
        {
            GameObject to = new GameObject(true) { name = from.name, tag = from.tag, layer = from.layer, selfActive = from.selfActive };
            map[from] = to;
            foreach (Component c in from.components)
                if (!c.destroyed) map[c] = to.Attach((Component)Activator.CreateInstance(c.GetType(), true));
            foreach (Transform child in from.transform.children)
            {
                Transform made = Shell(child.gameObject, map).transform;
                made.parentRaw = to.transform;
                to.transform.children.Add(made);
            }
            return to;
        }
        private static void Fill(Component from, Component to, Dictionary<Object, Object> map)
        {
            bool script = from is MonoBehaviour && from.GetType().Namespace != "UnityEngine.UI";
            foreach (FieldInfo field in script ? World.SerializedFields(from.GetType()) : EngineFields(from.GetType()))
            {
                object value = field.GetValue(from);
                if (value is Object reference && map.TryGetValue(reference, out Object mapped)) value = mapped;
                field.SetValue(to, value);
            }
        }
        private static readonly HashSet<string> Own = new HashSet<string> { "children", "parentRaw", "cached", "world", "awake", "enabledNow", "started", "destroyed", "<gameObject>k__BackingField" };
        private static IEnumerable<FieldInfo> EngineFields(Type type)
        {
            for (; type != typeof(object); type = type.BaseType)
                foreach (FieldInfo f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!Own.Contains(f.Name) && !f.IsInitOnly) yield return f;
        }
    }

    /// <summary>Life cycle, coroutines and the main loop.</summary>
    public static class World
    {
        internal static readonly List<GameObject> Objects = new List<GameObject>();
        internal static readonly List<(Object, float)> Doomed = new List<(Object, float)>();
        internal static readonly List<Coroutine> Coroutines = new List<Coroutine>();
        private static readonly List<Behaviour> Running = new List<Behaviour>();
        private static readonly Dictionary<(Type, string), MethodInfo> Messages = new Dictionary<(Type, string), MethodInfo>();
        private static readonly Dictionary<Type, FieldInfo[]> Fields = new Dictionary<Type, FieldInfo[]>();
        private static string nextScene;
        private static AsyncOperation loading;

        public static readonly List<string> Problems = new List<string>();
        public static readonly Dictionary<string, long> Cost = new Dictionary<string, long>();
        /// <summary>The longest that each one has taken in a frame, as <see cref="Cost"/>.</summary>
        public static readonly Dictionary<string, long> Worst = new Dictionary<string, long>();
        /// <summary>Bytes that each script leaves for the garbage collector. Those of the substitute engine are in here too.</summary>
        public static readonly Dictionary<string, long> Garbage = new Dictionary<string, long>();
        public static string SceneName { get; private set; }
        public static int Frame { get; private set; }

        internal static void ColliderMoved(Transform t) => Physics.Dirty(t.gameObject);
        internal static void ColliderChanged(GameObject o) => Physics.DirtyAll();

        internal static FieldInfo[] SerializedFields(Type type)
        {
            if (Fields.TryGetValue(type, out FieldInfo[] found)) return found;
            List<FieldInfo> list = new List<FieldInfo>();
            for (Type t = type; t != typeof(MonoBehaviour) && t != null && t != typeof(object); t = t.BaseType)
                list.AddRange(t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(f => !f.IsInitOnly && !f.IsNotSerialized && (f.IsPublic || f.IsDefined(typeof(SerializeField)))));
            return Fields[type] = list.ToArray();
        }

        internal static void Send(Behaviour target, string message, params object[] args)
        {
            Type type = target.GetType();
            if (!Messages.TryGetValue((type, message), out MethodInfo method))
            {
                for (Type t = type; t != null && method == null && t != typeof(MonoBehaviour); t = t.BaseType)
                    method = t.GetMethod(message, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, args.Select(a => a.GetType()).ToArray(), null);
                Messages[(type, message)] = method;
            }
            if (method == null) return;
            long start = System.Diagnostics.Stopwatch.GetTimestamp(), memory = GC.GetAllocatedBytesForCurrentThread();
            try { method.Invoke(target, args); }
            catch (TargetInvocationException e) { Report(type.Name + "." + message, e.InnerException); }
            string key = type.Name + "." + message;
            Garbage[key] = Garbage.GetValueOrDefault(key) + GC.GetAllocatedBytesForCurrentThread() - memory;
            long took = System.Diagnostics.Stopwatch.GetTimestamp() - start;
            Cost[key] = Cost.GetValueOrDefault(key) + took;
            if (took > Worst.GetValueOrDefault(key)) Worst[key] = took;
        }
        internal static void Report(string where, Exception e)
        {
            string text = where + ": " + e.GetType().Name + " " + e.Message + "\n" + string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(6));
            if (!Problems.Contains(text)) Problems.Add(text);
        }

        internal static void Wake(Behaviour b)
        {
            if (b.destroyed) return;
            if (!b.awake) { b.awake = true; Send(b, "Awake"); }
            if (!b.on || b.enabledNow || b.destroyed || !b.gameObject.activeInHierarchy) return;
            b.enabledNow = true;
            Running.Add(b);
            Send(b, "OnEnable");
        }
        internal static void WakeAll(IEnumerable<GameObject> objects)
        {
            foreach (Behaviour b in objects.SelectMany(o => o.components).OfType<Behaviour>().OrderBy(Order).ToArray()) Wake(b);
        }
        internal static void Sleep(Behaviour b)
        {
            if (!b.gameObject.activeInHierarchy) foreach (Coroutine c in Coroutines) if (ReferenceEquals(c.owner, b)) c.done = true;
            if (!b.enabledNow) return;
            b.enabledNow = false;
            Running.Remove(b);
            Send(b, "OnDisable");
        }
        private static int Order(Behaviour b) => b.GetType().GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0;

        internal static void Kill(Object target)
        {
            if (target.destroyed) return;
            if (target is GameObject o)
            {
                foreach (Transform child in o.transform.children.ToArray()) Kill(child.gameObject);
                foreach (Component c in o.components.ToArray()) if (!(c is Transform)) Kill(c);
                o.transform.parentRaw?.children.Remove(o.transform);
                o.transform.destroyed = true;
                o.destroyed = true;
                Objects.Remove(o);
                Physics.DirtyAll();
                return;
            }
            if (target is Behaviour b)
            {
                if (b.enabledNow) { b.enabledNow = false; Running.Remove(b); Send(b, "OnDisable"); }
                foreach (Coroutine c in Coroutines) if (ReferenceEquals(c.owner, b)) c.done = true;
                if (b.awake) Send(b, "OnDestroy");
            }
            target.destroyed = true;
            if (target is Collider) Physics.DirtyAll();
        }

        internal static void Step(Coroutine c)
        {
            if (c.done) return;
            if (c.wait is Coroutine inner) { if (!inner.done) return; }
            else if (c.wait is AsyncOperation operation) { if (!operation.done) return; }
            else if (c.wait is WaitForSeconds) { if (Time.time < c.until) return; }
            else if (c.wait is WaitForSecondsRealtime) { if (Time.unscaledTime < c.until) return; }
            c.wait = null;
            try
            {
                if (!c.routine.MoveNext()) { c.done = true; return; }
            }
            catch (Exception e) { c.done = true; Report("Coroutine", e); return; }
            c.wait = c.routine.Current is IEnumerator nested ? c.owner.StartCoroutine(nested) : c.routine.Current;
            if (c.wait is WaitForSeconds wait) c.until = Time.time + wait.seconds;
            if (c.wait is WaitForSecondsRealtime real) c.until = Time.unscaledTime + real.seconds;
        }

        internal static int CountListeners() => Objects.Count(o => o.activeInHierarchy && o.GetComponent<AudioListener>());

        internal static AsyncOperation RequestScene(string scene) { nextScene = scene; return loading = new AsyncOperation(); }

        /// <summary>Starts the player with the first scene of the build, as Android would.</summary>
        public static void Boot(string scene)
        {
            Initialize(RuntimeInitializeLoadType.SubsystemRegistration);
            Initialize(RuntimeInitializeLoadType.BeforeSceneLoad);
            Load(scene);
            Initialize(RuntimeInitializeLoadType.AfterSceneLoad);
        }
        private static void Initialize(RuntimeInitializeLoadType type)
        {
            foreach (MethodInfo m in typeof(World).Assembly.GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)))
                if (m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>()?.type == type) m.Invoke(null, null);
        }
        private static void Load(string scene)
        {
            foreach (GameObject o in Objects.Where(o => o.transform.parentRaw is null && !o.persistent).ToArray()) Kill(o);
            Coroutines.RemoveAll(c => c.done || c.owner.destroyed);
            Doomed.Clear();
            Physics.DirtyAll();
            SceneName = scene;
            SceneFile.Load(scene);
            WakeAll(Objects.Where(o => o.activeInHierarchy).ToArray());
            SceneManager.Raise(scene);
        }

        public static void Tick(float seconds)
        {
            Frame++;
            if (nextScene != null && loading.allowSceneActivation)
            {
                string scene = nextScene;
                nextScene = null;
                loading.done = true;
                Load(scene);
            }
            Screen.Tick();
            Time.Advance(seconds);
            Behaviour[] order = Running.OrderBy(Order).ToArray();
            foreach (Behaviour b in order) if (!b.started && b.enabledNow) { b.started = true; Send(b, "Start"); }
            order = Running.Where(b => b.started).OrderBy(Order).ToArray();
            foreach (Behaviour b in order) if (b.enabledNow) Send(b, "Update");
            foreach (Coroutine c in Coroutines.ToArray()) Step(c);
            Coroutines.RemoveAll(c => c.done);
            foreach (Behaviour b in order) if (b.enabledNow) Send(b, "LateUpdate");
            foreach ((Object target, float when) in Doomed.ToArray()) if (Time.time >= when) Kill(target);
            Doomed.RemoveAll(d => d.Item1.destroyed);
            InputSystem.Fingers.EndFrame();
            if (Watches) UnityEngine.Load.Watch();
        }
        /// <summary>Also counts what the interface joins again in each frame, which makes a session slower.</summary>
        public static bool Watches;

        public static void Broadcast(string message, params object[] args) { foreach (Behaviour b in Running.ToArray()) Send(b, message, args); }
    }

    public static class Time
    {
        public static float time { get; private set; }
        public static float deltaTime { get; private set; }
        public static float unscaledTime { get; private set; }
        public static float realtimeSinceStartup => unscaledTime;
        public static double unscaledTimeAsDouble => unscaledTime;
        /// <summary>Asking the time takes half a millisecond, always the same, so that what is cut by time gives the same steps in every visit.</summary>
        public static double realtimeSinceStartupAsDouble => unscaledTime + (asked += 0.0005);
        private static double asked;
        public static float unscaledDeltaTime { get; private set; }
        public static float timeScale { get; set; } = 1f;
        public static int frameCount => World.Frame;
        /// <summary>The phone has had another app in front for a while: the next frame comes after all that time.</summary>
        public static void Slept(float seconds) => asleep += seconds;
        private static float asleep;
        internal static void Advance(float seconds)
        {
            unscaledDeltaTime = seconds + asleep;
            unscaledTime += seconds + asleep;
            asleep = 0f;
            deltaTime = seconds * timeScale;
            time += deltaTime;
        }
    }

    public static class Debug
    {
        public static bool isDebugBuild { get; set; } = true;
        public static void Log(object message) { }
        public static void LogWarning(object message) => Add("Aviso: ", message);
        public static void LogError(object message) => Add("Error: ", message);
        public static void LogException(System.Exception exception) => Add("Excepción: ", exception);
        private static void Add(string kind, object message) { string text = kind + message; if (!World.Problems.Contains(text)) World.Problems.Add(text); }
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name { get; internal set; } }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager
    {
        public static event Action<Scene, LoadSceneMode> sceneLoaded;
        internal static void Raise(string scene) => sceneLoaded?.Invoke(new Scene { name = scene }, LoadSceneMode.Single);
        public static Scene GetActiveScene() => new Scene { name = World.SceneName };
        public static void LoadScene(string scene) => World.RequestScene(Check(scene));
        public static AsyncOperation LoadSceneAsync(string scene) => World.RequestScene(Check(scene));
        // A scene that is not in the build settings cannot be opened on a phone.
        private static string Check(string scene) => SceneFile.InBuild(scene) ? scene : throw new InvalidOperationException("Scene '" + scene + "' is not in the build settings");
    }
}
