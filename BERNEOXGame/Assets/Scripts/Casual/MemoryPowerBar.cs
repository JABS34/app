using Berneox.Memory;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The powers at the thumb. Each one shows how many pairs in a row are missing to win it, and shines when it is in
/// hand. Touching one that is not there yet tells how it is won.
/// </summary>
public sealed class MemoryPowerBar : MonoBehaviour
{
    /// <summary>What it takes from the lower edge of the page, with the line over it.</summary>
    public const float Height = 318f;
    private const float Bottom = 48f, ButtonHeight = 190f, Gap = 24f, PictureSize = 128f;
    private const float LineSeconds = 5f, LineFade = 0.3f;

    private static readonly string[] Names = { "Ojo", "Rayo", "Reloj" };
    private static readonly string[] Pictures = { "boon_keeneye", "boon_lightning", "power_clock" };
    private static readonly Color[] Colors = { BerneoxPalette.Hex(0x6FD9C4), BerneoxPalette.Hex(0x7AC8FF), BerneoxPalette.Lantern };
    private static readonly string[] Lines =
    {
        "Ojo: todas las cartas se dejan ver un momento.",
        "Rayo: destapa una carta y él trae su pareja.",
        "Reloj: 10 segundos más cuando los necesites."
    };

    private sealed class Slot
    {
        public RectTransform Place;
        public Image Panel, Edge, Picture;
        public LiveIcon Life;
        public Text Ready;
        public Image[] Dots;
        public bool IsHeld;
        /// <summary>It has been won and is still flying to its place.</summary>
        public bool IsComing;
        public int Lit;
    }

    private readonly Slot[] slots = new Slot[MemoryPowers.Count];
    private MemoryGame game;
    private MemoryEffects effects;
    private UiSparks sparks;
    private BerneoxTheme theme;
    private Text line;
    private CanvasGroup lineGroup;
    private float lineUntil;

    /// <summary>The clock is about to end: the power that gives time asks for a look.</summary>
    public bool IsUrgent { get; set; }

    public static string PictureOf(MemoryPower power) => Pictures[(int)power];
    public static string NameOf(MemoryPower power) => Names[(int)power];
    public static Color ColorOf(MemoryPower power) => Colors[(int)power];
    public static string LineOf(MemoryPower power) => Lines[(int)power];

    public static MemoryPowerBar Create(RectTransform page, MemoryGame game, MemoryEffects effects, UiSparks sparks, BerneoxTheme theme)
    {
        // What shines changes in every frame, so it does not take the page with it.
        RectTransform area = BerneoxUi.CreateRect(page, "Powers").Apart(true);
        area.anchorMin = Vector2.zero;
        area.anchorMax = new Vector2(1f, 0f);
        area.pivot = new Vector2(0.5f, 0f);
        area.offsetMin = new Vector2(56f, 0f);
        area.offsetMax = new Vector2(-56f, Height);
        MemoryPowerBar bar = area.gameObject.AddComponent<MemoryPowerBar>();
        bar.game = game;
        bar.effects = effects;
        bar.sparks = sparks;
        bar.theme = theme;
        bar.line = BerneoxUi.CreateText(area, "Line", string.Empty, 38, theme.Text, TextAnchor.MiddleCenter, UiWeight.SemiBold);
        bar.line.rectTransform.Row(12f, 56f);
        bar.lineGroup = bar.line.gameObject.AddComponent<CanvasGroup>();
        bar.lineGroup.alpha = 0f;

        RectTransform row = BerneoxUi.CreateRect(area, "Row").Fill(0f, Height - Bottom - ButtonHeight, 0f, Bottom);
        int count = 0;
        for (int i = 0; i < MemoryPowers.Count; i++) if (MemoryPowers.IsFor((MemoryPower)i, game.Limit.HasValue)) count++;
        for (int i = 0; i < count; i++) bar.slots[i] = bar.Build(row, i, count);
        return bar;
    }

    private Slot Build(RectTransform row, int index, int count)
    {
        MemoryPower power = (MemoryPower)index;
        Slot slot = new Slot { Place = BerneoxUi.CreateRect(row, "Slot").Column(index, count, Gap) };
        slot.Edge = BerneoxUi.CreatePanel(slot.Place, "Edge", Color.clear, 44f);
        slot.Edge.raycastTarget = false;
        // It breathes in every frame while the power waits in hand, and the words of the others stay still.
        slot.Edge.rectTransform.Fill(-8f, -8f, -8f, -8f).Apart();
        slot.Panel = BerneoxUi.CreatePanel(slot.Place, "Poder " + Names[index], theme.Raised, 36f);
        slot.Panel.rectTransform.Fill();
        slot.Picture = BerneoxUi.CreatePicture(slot.Panel.transform, Pictures[index]);
        // In the middle of what it is written beside, also where there is room to spare.
        const float content = PictureSize + 20f + 122f;
        slot.Picture.rectTransform.Place(0.5f, 0.5f, PictureSize * 0.5f - content * 0.5f, 0f, PictureSize, PictureSize);
        slot.Life = slot.Picture.GetComponent<LiveIcon>();
        RectTransform side = BerneoxUi.CreateRect(slot.Panel.transform, "Side").Place(0.5f, 0.5f, content * 0.5f - 61f, 0f, 122f, 120f);
        BerneoxUi.CreateText(side, "Name", Names[index], 46, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold).rectTransform.Row(6f, 56f);
        slot.Ready = BerneoxUi.CreateText(side, "Ready", "Listo", 38, theme.Good, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        slot.Ready.rectTransform.Row(64f, 48f);
        slot.Dots = new Image[MemoryPowers.MarkOf(power)];
        for (int i = 0; i < slot.Dots.Length; i++)
            (slot.Dots[i] = BerneoxUi.CreateImage(side, "Dot", BerneoxUi.Circle, theme.Text)).rectTransform.Place(0f, 1f, i * 29f, -78f, 22f, 22f).TurnFromMiddle();
        BerneoxUi.MakeButton(slot.Panel, () => Press(power));
        slot.IsHeld = game.Has(power);
        Paint(slot);
        return slot;
    }

    // ---- What the game tells -------------------------------------------------------------

    /// <summary>Call every time that the streak changes, also when it is lost.</summary>
    public void Follow(int streak)
    {
        int step = MemoryPowers.Step(streak, game.Limit.HasValue);
        for (int i = 0; i < slots.Length && slots[i] != null; i++)
        {
            // Once it has passed by, the way to it begins again.
            int lit = step < slots[i].Dots.Length ? step : 0;
            if (lit == slots[i].Lit) continue;
            bool grows = lit > slots[i].Lit;
            slots[i].Lit = lit;
            Paint(slots[i]);
            if (grows && !slots[i].IsHeld) UiMotion.Pop(slots[i].Dots[lit - 1].rectTransform, 0.12f, 0.3f);
        }
    }

    /// <summary>It flies from the pair that won it to its place.</summary>
    public void Win(MemoryPower power, RectTransform from, bool isNew)
    {
        Slot slot = slots[(int)power];
        slot.IsComing = true;
        Paint(slot);
        BerneoxSound.Play(Sfx.Perfect, 0.6f, 0f);
        effects.Fly(Pictures[(int)power], from, slot.Picture.rectTransform, 90f, PictureSize, () =>
        {
            slot.IsComing = false;
            // Two fingers are faster than a flight: it may have been used already.
            slot.IsHeld = game.Has(power);
            Paint(slot);
            if (!slot.IsHeld) return;
            UiMotion.Beat(slot.Place, 0.16f, 0.4f);
            sparks.BurstOver(slot.Picture.rectTransform, Colors[(int)power], 20, 640f);
            BerneoxSound.Play(Sfx.Ember, 0.7f, 0f);
            if (isNew) Tell(Lines[(int)power]);
        });
    }

    /// <summary>It has been used. More time also flies to the clock.</summary>
    public void Spend(MemoryPower power)
    {
        Slot slot = slots[(int)power];
        slot.IsHeld = false;
        Paint(slot);
        UiMotion.Beat(slot.Place, 0.08f);
    }

    public RectTransform PlaceOf(MemoryPower power) => slots[(int)power].Picture.rectTransform;

    /// <summary>A few words over the powers, for as long as they take to read.</summary>
    public void Tell(string words, float seconds = LineSeconds)
    {
        line.text = words;
        lineUntil = Time.unscaledTime + seconds;
        lineGroup.alpha = 1f;
        UiMotion.Arrive(line.rectTransform, 0f, -30f, 0f, 0.25f);
    }

    // ---- Fingers -------------------------------------------------------------------------

    private void Press(MemoryPower power)
    {
        if (game.IsOver || game.Use(power) || game.Has(power)) return;
        BerneoxSound.Play(Sfx.Denied, 0.4f);
        Tell(Names[(int)power] + ": se gana con " + MemoryPowers.MarkOf(power) + " parejas seguidas.", 3f);
    }

    // ---- Looks ---------------------------------------------------------------------------

    private void Paint(Slot slot)
    {
        bool held = slot.IsHeld;
        slot.Panel.color = held ? theme.Selected : theme.Raised.WithAlpha(0.84f);
        slot.Picture.color = Color.white.WithAlpha(held ? 1f : 0.3f);
        slot.Ready.enabled = held;
        slot.Life.IsAlive = held;
        slot.Edge.enabled = held;
        for (int i = 0; i < slot.Dots.Length; i++)
        {
            slot.Dots[i].enabled = !held && !slot.IsComing;
            slot.Dots[i].color = i < slot.Lit ? theme.Highlight : theme.Text.WithAlpha(0.22f);
        }
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (lineGroup.alpha > 0f && now >= lineUntil) lineGroup.alpha = Mathf.MoveTowards(lineGroup.alpha, 0f, Time.unscaledDeltaTime / LineFade);
        for (int i = 0; i < slots.Length && slots[i] != null; i++)
        {
            Slot slot = slots[i];
            if (!slot.IsHeld) continue;
            // It breathes while it waits in hand, and hurries when it has been asked for or is needed.
            bool hurries = game.Waiting == (MemoryPower)i || IsUrgent && i == (int)MemoryPower.Clock;
            float wave = BerneoxPreferences.ReducedMotion ? hurries ? 1f : 0.4f : 0.5f + 0.5f * Mathf.Sin(now * (hurries ? 13f : 2.6f) + i);
            slot.Edge.color = Colors[i].WithAlpha(Mathf.Lerp(0.45f, 1f, wave));
        }
    }
}
