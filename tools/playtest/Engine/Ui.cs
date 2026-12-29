using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;
using UnityEngine.Events;

namespace UnityEngine
{
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }

    public sealed class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 anchorMax { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 pivot { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; } = new Vector2(100f, 100f);
        public Vector2 offsetMin
        {
            get => anchoredPosition - sizeDelta * pivot;
            set { Vector2 change = value - offsetMin; sizeDelta -= change; anchoredPosition += change * (Vector2.one - pivot); }
        }
        public Vector2 offsetMax
        {
            get => anchoredPosition + sizeDelta * (Vector2.one - pivot);
            set { Vector2 change = value - offsetMax; sizeDelta += change; anchoredPosition += change * pivot; }
        }
        /// <summary>Position inside the parent, from its lower left corner.</summary>
        internal Rect InParent
        {
            get
            {
                Vector2 outer = ((RectTransform)parentRaw).Size, low = outer * anchorMin + offsetMin, high = outer * anchorMax + offsetMax;
                return new Rect(low.x, low.y, high.x - low.x, high.y - low.y);
            }
        }
        internal Vector2 Size => TryGetComponent(out UI.CanvasScaler scaler) ? new Vector2(Screen.width, Screen.height) / scaler.Factor
            : parentRaw is RectTransform ? InParent.size : sizeDelta;
        public Rect rect { get { Vector2 s = Size; return new Rect(-s.x * pivot.x, -s.y * pivot.y, s.x, s.y); } }

        /// <summary>A place of the rectangle in pixels of the screen, as in a canvas that covers it.</summary>
        public new Vector3 TransformPoint(Vector3 local)
        {
            Rect on = OnScreen;
            Vector2 size = Size;
            return new Vector3(on.x + (local.x + size.x * pivot.x) * on.width / Math.Max(1e-4f, size.x), on.y + (local.y + size.y * pivot.y) * on.height / Math.Max(1e-4f, size.y), 0f);
        }

        internal float CanvasFactor { get { for (Transform t = this; t is object; t = t.parentRaw) if (t.TryGetComponent(out UI.CanvasScaler s)) return s.Factor; return 1f; } }
        /// <summary>Rectangle on the screen in pixels; rotation is ignored because nothing touchable rotates.</summary>
        internal Rect OnScreen
        {
            get
            {
                if (!(parentRaw is RectTransform outer)) return new Rect(0f, 0f, Screen.width, Screen.height);
                Rect o = outer.OnScreen, r = InParent;
                float f = o.width / Math.Max(1e-4f, outer.Size.x);
                Rect flat = new Rect(o.x + r.x * f, o.y + r.y * f, r.width * f, r.height * f);
                float s = localScale.x, tall = localScale.y;
                Vector2 hub = new Vector2(flat.x + flat.width * pivot.x, flat.y + flat.height * pivot.y);
                return new Rect(hub.x - flat.width * s * pivot.x, hub.y - flat.height * tall * pivot.y, flat.width * s, flat.height * tall);
            }
        }
    }

    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screen, Camera camera, out Vector2 local)
        {
            Rect on = rect.OnScreen;
            float f = on.width / Math.Max(1e-4f, rect.Size.x);
            local = new Vector2((screen.x - on.x) / f, (screen.y - on.y) / f) - rect.Size * rect.pivot;
            return true;
        }
    }

    /// <summary>What paints a drawing. Those of Unity ask for it and those of our own have to ask for it as well.</summary>
    public class CanvasRenderer : Component { }
    public class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public bool pixelPerfect { get; set; }
        public Canvas rootCanvas { get { Canvas root = this; for (Transform t = transform; t is object; t = t.parentRaw) if (t.TryGetComponent(out Canvas c)) root = c; return root; } }
        public float scaleFactor => ((RectTransform)transform).CanvasFactor;
        /// <summary>Those that are not inside of another one.</summary>
        internal static IEnumerable<Canvas> Roots => Object.FindObjectsByType<Canvas>().Where(c => c.enabled && (c.transform.parentRaw is null || c.transform.parentRaw.GetComponentInParent<Canvas>() is null));
    }
    public class CanvasGroup : Behaviour
    {
        public float alpha { get; set; } = 1f;
        public bool interactable { get; set; } = true;
        public bool blocksRaycasts { get; set; } = true;
    }
    public struct UIVertex { public Vector3 position; public Color32 color; public Vector4 uv0; public static UIVertex simpleVert => new UIVertex { color = Color.white }; }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T>(T value);
    public class UnityEvent { private UnityAction calls; public void AddListener(UnityAction call) => calls += call; public void Invoke() => calls?.Invoke(); }
    public class UnityEvent<T> { private UnityAction<T> calls; public void AddListener(UnityAction<T> call) => calls += call; public void Invoke(T value) => calls?.Invoke(value); }
}

namespace UnityEngine.EventSystems
{
    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData data); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData data); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData data); }
    public class PointerEventData { public int pointerId { get; set; } public Vector2 position { get; set; } public Vector2 delta { get; set; } public bool eligibleForClick { get; set; } = true; public Camera pressEventCamera => null; }
    public class BaseInputModule : MonoBehaviour { public virtual void Process() { } }
    public class PointerInputModule : BaseInputModule { public const int kMouseLeftId = -1; }
    public class EventSystem : MonoBehaviour
    {
        public static EventSystem current => Object.FindAnyObjectByType<EventSystem>();
        public bool IsPointerOverGameObject(int pointer) => InputSystem.Fingers.Get(pointer) is InputSystem.Fingers.Finger f && Ui.Hit(f.Position) is object;
        public bool IsPointerOverGameObject() => false;
    }

    /// <summary>What a finger finds on the screen, in the order Unity would offer it.</summary>
    internal static class Ui
    {
        public static UI.Graphic Hit(Vector2 screen)
        {
            foreach (Canvas canvas in Canvas.Roots.OrderByDescending(c => c.sortingOrder))
            {
                UI.Graphic found = null;
                Walk((RectTransform)canvas.transform, screen, false, ref found);
                if (found is object) return found;
            }
            return null;
        }
        /// <summary>A negative padding makes a control answer beyond its edge.</summary>
        private static bool Reaches(RectTransform at, Vector4 padding, Vector2 screen)
        {
            if (padding.x >= 0f && padding.y >= 0f && padding.z >= 0f && padding.w >= 0f) return false;
            Rect on = at.OnScreen;
            float f = on.width / Math.Max(1e-4f, at.Size.x);
            return screen.x >= on.x + padding.x * f && screen.y >= on.y + padding.y * f && screen.x < on.x + on.width - padding.z * f && screen.y < on.y + on.height - padding.w * f;
        }
        /// <param name="touches">Whether the nearest canvas above answers to the fingers.</param>
        private static void Walk(RectTransform at, Vector2 screen, bool touches, ref UI.Graphic found)
        {
            if (!at.gameObject.selfActive) return;
            if (at.TryGetComponent(out Canvas own))
            {
                if (!own.enabled) return;
                touches = at.TryGetComponent(out UI.GraphicRaycaster _);
            }
            if (at.TryGetComponent(out CanvasGroup group) && !group.blocksRaycasts) return;
            bool inside = at.OnScreen.Contains(screen);
            if (!inside && at.TryGetComponent(out UI.RectMask2D _)) return;
            if (touches && at.TryGetComponent(out UI.Graphic graphic) && graphic.raycastTarget && graphic.enabled && (inside || Reaches(at, graphic.raycastPadding, screen))) found = graphic;
            foreach (Transform child in at.children) if (child is RectTransform next) Walk(next, screen, touches, ref found);
        }
        public static T Handler<T>(Transform from) where T : class
        {
            for (; from is object; from = from.parentRaw)
                foreach (Component c in from.gameObject.components) if (c is T handler && !(c is Behaviour b && !b.enabled)) return handler;
            return null;
        }
        public static bool IsInteractable(Component c)
        {
            for (Transform t = c.transform; t is object; t = t.parentRaw) if (t.TryGetComponent(out CanvasGroup g) && !g.interactable) return false;
            return true;
        }
    }
}

namespace UnityEngine.UI
{
    public class CanvasScaler : Behaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        public ScaleMode uiScaleMode { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public Vector2 referenceResolution { get; set; } = new Vector2(800f, 600f);
        public float matchWidthOrHeight { get; set; }
        internal float Factor
        {
            get
            {
                float w = Screen.width / referenceResolution.x, h = Screen.height / referenceResolution.y;
                if (uiScaleMode != ScaleMode.ScaleWithScreenSize) return 1f;
                if (screenMatchMode == ScreenMatchMode.Expand) return Math.Min(w, h);
                if (screenMatchMode == ScreenMatchMode.Shrink) return Math.Max(w, h);
                return MathF.Pow(2f, Mathf.Lerp(MathF.Log2(w), MathF.Log2(h), matchWidthOrHeight));
            }
        }
    }
    public class GraphicRaycaster : Behaviour { }
    public class RectMask2D : Behaviour { }
    public class Mask : Behaviour { public bool showMaskGraphic { get; set; } = true; }
    public class Graphic : MonoBehaviour
    {
        public virtual Color color { get; set; } = Color.white;
        public virtual bool raycastTarget { get; set; } = true;
        public Vector4 raycastPadding { get; set; }
        public RectTransform rectTransform => (RectTransform)transform;
        public Canvas canvas => GetComponentInParent<Canvas>();
        public virtual Texture mainTexture => null;
        public virtual void SetVerticesDirty() { }
        protected virtual void OnPopulateMesh(VertexHelper mesh) { }
        internal VertexHelper Draw() { VertexHelper mesh = new VertexHelper(); OnPopulateMesh(mesh); return mesh; }
    }
    public class MaskableGraphic : Graphic { }
    public class VertexHelper
    {
        internal readonly List<UIVertex> Verts = new List<UIVertex>();
        internal readonly List<int> Indices = new List<int>();
        public int currentVertCount => Verts.Count;
        public void Clear() { Verts.Clear(); Indices.Clear(); }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0) => AddVert(new UIVertex { position = position, color = color, uv0 = uv0 });
        public void AddVert(UIVertex v) => Verts.Add(v);
        public void AddTriangle(int a, int b, int c) { Indices.Add(a); Indices.Add(b); Indices.Add(c); }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public class Image : MaskableGraphic
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public enum FillMethod { Horizontal, Vertical, Radial90, Radial180, Radial360 }
        public enum Origin360 { Bottom, Right, Top, Left }
        public Sprite sprite { get; set; }
        public Type type { get; set; }
        public FillMethod fillMethod { get; set; } = FillMethod.Radial360;
        public int fillOrigin { get; set; }
        public float fillAmount { get; set; } = 1f;
        public bool preserveAspect { get; set; }
        public float pixelsPerUnitMultiplier { get; set; } = 1f;
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public class RawImage : MaskableGraphic { public Texture texture { get; set; } }
    [RequireComponent(typeof(CanvasRenderer))]
    public class Text : MaskableGraphic
    {
        public string text { get; set; } = string.Empty;
        public Font font { get; set; }
        public int fontSize { get; set; } = 14;
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; }
        public float lineSpacing { get; set; } = 1f;
        /// <summary>About as wide as Barlow Semi Condensed writes it.</summary>
        public float preferredWidth => (text ?? string.Empty).Length * fontSize * 0.46f;
        /// <summary>The lines it takes in its own width, word by word.</summary>
        public float preferredHeight
        {
            get
            {
                float most = rectTransform.rect.width / (fontSize * 0.425f), used = 0f;
                int lines = 1;
                foreach (string word in (text ?? string.Empty).Split(' '))
                {
                    if (used > 0f && used + 1f + word.Length > most) { lines++; used = 0f; }
                    used += (used > 0f ? 1f : 0f) + word.Length;
                }
                return lines * fontSize * 1.2f;
            }
        }
    }
    public class Shadow : MonoBehaviour { public Color effectColor { get; set; } public Vector2 effectDistance { get; set; } }
    public class Outline : Shadow { }
    public struct ColorBlock
    {
        public Color normalColor { get; set; }
        public Color highlightedColor { get; set; }
        public Color pressedColor { get; set; }
        public Color selectedColor { get; set; }
        public Color disabledColor { get; set; }
        public float fadeDuration { get; set; }
        public float colorMultiplier { get; set; }
        public static ColorBlock defaultColorBlock => new ColorBlock { normalColor = Color.white, highlightedColor = Color.white, pressedColor = Color.white, selectedColor = Color.white, disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f), colorMultiplier = 1f };
    }
    public class Selectable : MonoBehaviour
    {
        public enum Transition { None, ColorTint, SpriteSwap, Animation }
        public bool interactable { get; set; } = true;
        public Graphic targetGraphic { get; set; }
        public Transition transition { get; set; } = Transition.ColorTint;
        public ColorBlock colors { get; set; } = ColorBlock.defaultColorBlock;
        public bool IsInteractable() => interactable && Ui.IsInteractable(this);
    }
    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get; } = new ButtonClickedEvent();
    }
    public class ScrollRect : MonoBehaviour, IDragHandler
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        public class ScrollRectEvent : UnityEvent<Vector2> { }
        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public bool horizontal { get; set; } = true;
        public bool vertical { get; set; } = true;
        public MovementType movementType { get; set; }
        public ScrollRectEvent onValueChanged { get; } = new ScrollRectEvent();
        public void OnDrag(PointerEventData data)
        {
            data.eligibleForClick = false;
            Vector2 pixels = data.delta;
            float free = Math.Max(0f, content.Size.x - viewport.Size.x);
            Vector2 at = content.anchoredPosition;
            if (horizontal) at.x = Mathf.Clamp(at.x + pixels.x / content.CanvasFactor, -free, 0f);
            if (vertical) at.y = Mathf.Clamp(at.y + pixels.y / content.CanvasFactor, 0f, Math.Max(0f, content.Size.y - viewport.Size.y));
            content.anchoredPosition = at;
            onValueChanged.Invoke(Vector2.zero);
        }
    }
}
