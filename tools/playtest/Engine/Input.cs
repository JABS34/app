using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Utilities
{
    public struct ReadOnlyArray<T> : IEnumerable<T>
    {
        private readonly T[] items;
        public ReadOnlyArray(T[] items) { this.items = items; }
        public int Count => items.Length;
        public T this[int i] => items[i];
        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)items).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
namespace UnityEngine.InputSystem.Controls
{
    public class InputControl<T> where T : struct { internal T value; public T ReadValue() => value; }
    public class ButtonControl : InputControl<float>
    {
        public bool isPressed { get; internal set; }
        public bool wasPressedThisFrame { get; internal set; }
        public bool wasReleasedThisFrame { get; internal set; }
    }
    public class KeyControl : ButtonControl { }
    public class Vector2Control : InputControl<Vector2> { }
    public class DeltaControl : Vector2Control { }
    public class IntegerControl : InputControl<int> { }
    public class TouchPressControl : ButtonControl { }
    public class TouchControl
    {
        public TouchPressControl press { get; } = new TouchPressControl();
        public Vector2Control position { get; } = new Vector2Control();
        public DeltaControl delta { get; } = new DeltaControl();
        public IntegerControl touchId { get; } = new IntegerControl();
    }
}
namespace UnityEngine.InputSystem
{
    public class InputActionAsset : ScriptableObject { }
    public class Keyboard
    {
        // The back gesture of Android arrives as Escape, so the phone has a keyboard with that key.
        public static Keyboard current { get; } = new Keyboard();
        private readonly KeyControl idle = new KeyControl();
        public KeyControl escapeKey { get; } = new KeyControl();
        public KeyControl vKey { get; } = new KeyControl();
        public KeyControl aKey => idle; public KeyControl bKey => idle; public KeyControl cKey => idle; public KeyControl dKey => idle; public KeyControl eKey => idle;
        public KeyControl fKey => idle; public KeyControl iKey => idle; public KeyControl mKey => idle; public KeyControl qKey => idle; public KeyControl rKey => idle; public KeyControl sKey => idle;
        public KeyControl wKey => idle; public KeyControl xKey => idle; public KeyControl spaceKey => idle; public KeyControl enterKey => idle; public KeyControl leftShiftKey => idle;
        public KeyControl upArrowKey => idle; public KeyControl downArrowKey => idle; public KeyControl leftArrowKey => idle; public KeyControl rightArrowKey => idle;
        public KeyControl digit1Key => idle; public KeyControl digit2Key => idle; public KeyControl digit3Key => idle; public KeyControl digit4Key => idle; public KeyControl digit5Key => idle;
    }
    public class Pointer { public Vector2Control position { get; } = new Vector2Control(); public DeltaControl delta { get; } = new DeltaControl(); }
    public class Mouse : Pointer { public static Mouse current => null; public ButtonControl leftButton => null; public ButtonControl rightButton => null; }
    public class Touchscreen : Pointer
    {
        public static Touchscreen current { get; } = new Touchscreen();
        public ReadOnlyArray<TouchControl> touches => new ReadOnlyArray<TouchControl>(Fingers.All.Select(f => f.Control).ToArray());
    }

    /// <summary>Fingers of the simulated player: they reach the game only through the interface and the touch screen.</summary>
    public static class Fingers
    {
        public sealed class Finger
        {
            internal readonly TouchControl Control = new TouchControl();
            internal UnityEngine.UI.Graphic Pressed;
            internal PointerEventData Data;
            public Vector2 Position => Control.position.ReadValue();
        }
        private static readonly Dictionary<int, Finger> Down = new Dictionary<int, Finger>();
        private static readonly List<Finger> Lifted = new List<Finger>();
        internal static IEnumerable<Finger> All => Down.Values.Concat(Lifted);
        internal static Finger Get(int id) => Down.TryGetValue(id, out Finger f) ? f : Lifted.FirstOrDefault(l => l.Control.touchId.value == id);

        /// <summary>Puts a finger on the screen. Returns the name of what it touched, or null for the world.</summary>
        public static string Press(int id, Vector2 at)
        {
            Finger f = Down[id] = new Finger();
            f.Control.touchId.value = id;
            f.Control.position.value = at;
            f.Control.press.isPressed = f.Control.press.wasPressedThisFrame = true;
            f.Data = new PointerEventData { pointerId = id, position = at };
            f.Pressed = Ui.Hit(at);
            if (f.Pressed is object) Ui.Handler<IPointerDownHandler>(f.Pressed.transform)?.OnPointerDown(f.Data);
            return f.Pressed is object ? f.Pressed.name : null;
        }
        public static void Move(int id, Vector2 at)
        {
            Finger f = Down[id];
            f.Control.delta.value = f.Data.delta = at - f.Position;
            f.Control.position.value = f.Data.position = at;
            if (f.Pressed) Ui.Handler<IDragHandler>(f.Pressed.transform)?.OnDrag(f.Data);
        }
        public static void Lift(int id)
        {
            if (!Down.Remove(id, out Finger f)) return;
            f.Control.press.isPressed = f.Control.press.wasPressedThisFrame = false;
            f.Control.press.wasReleasedThisFrame = true;
            f.Control.delta.value = Vector2.zero;
            Lifted.Add(f);
            if (!f.Pressed) return;
            Ui.Handler<IPointerUpHandler>(f.Pressed.transform)?.OnPointerUp(f.Data);
            UnityEngine.UI.Graphic now = Ui.Hit(f.Position);
            UnityEngine.UI.Button button = Ui.Handler<UnityEngine.UI.Button>(f.Pressed.transform);
            if (f.Data.eligibleForClick && button is object && button.IsInteractable() && now is object && ReferenceEquals(Ui.Handler<UnityEngine.UI.Button>(now.transform), button)) button.onClick.Invoke();
        }
        public static bool IsDown(int id) => Down.ContainsKey(id);
        /// <summary>The view of Zombie Survival, on a computer.</summary>
        public static void PressView() { Keyboard.current.vKey.wasPressedThisFrame = true; }
        public static void PressBack() { Keyboard.current.escapeKey.wasPressedThisFrame = true; }
        internal static void EndFrame()
        {
            Lifted.Clear();
            Keyboard.current.escapeKey.wasPressedThisFrame = false;
            Keyboard.current.vKey.wasPressedThisFrame = false;
            foreach (Finger f in Down.Values) { f.Control.press.wasPressedThisFrame = false; f.Control.delta.value = Vector2.zero; }
        }
    }
}
namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : BaseInputModule { public InputActionAsset actionsAsset { get; set; } public void AssignDefaultActions() { } }
}
