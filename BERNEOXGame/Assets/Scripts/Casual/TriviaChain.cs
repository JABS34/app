using Berneox.Trivia;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The ten questions of a game as a string of lanterns. Each right answer lights its own, and while the streak
/// lasts the string between them glows too, warmer every time, with a note higher than the one before.
/// </summary>
public sealed class TriviaChain : MonoBehaviour
{
    private const float Size = 64f, Gap = 20f;
    /// <summary>The recording of the piano that is played at other speeds, and the scale that the streak climbs over it.</summary>
    private const string StringPath = "BERNEOX/Audio/Piano_66";
    private static readonly int[] Scale = { -6, -4, -2, -1, 1, 3, 5, 6, 8, 10 };
    private const int Fifth = 7;
    private static readonly Color[] Heat =
    {
        BerneoxPalette.Lantern, BerneoxPalette.Lantern, BerneoxPalette.Hex(0xFFB03E), BerneoxPalette.Hex(0xFFB03E), BerneoxPalette.Hex(0xFF9540),
        BerneoxPalette.Hex(0xFF9540), BerneoxPalette.Hex(0xFF7F45), BerneoxPalette.Hex(0xFF7F45), BerneoxPalette.Hex(0xFF7F45), BerneoxPalette.Hex(0xB48CFF)
    };

    private struct Lantern
    {
        public Image Halo, String, Disc, Icon;
        public Text Number;
    }

    private BerneoxTheme theme;
    private Lantern[] lanterns;
    private RectTransform ring;
    private AudioSource low, high;

    public static TriviaChain Create(RectTransform page, BerneoxTheme theme, float left, float top, int count)
    {
        RectTransform layer = BerneoxUi.CreateRect(page, "Chain").Place(0f, 1f, left, -top, count * (Size + Gap) - Gap, Size).Apart();
        TriviaChain chain = layer.gameObject.AddComponent<TriviaChain>();
        chain.theme = theme;
        chain.lanterns = new Lantern[count];
        // First what goes behind, so that no string crosses over a lantern.
        for (int i = 0; i < count; i++)
        {
            chain.lanterns[i].Halo = BerneoxUi.CreateImage(layer, "Halo", BerneoxUi.Soft, Color.clear);
            chain.lanterns[i].Halo.enabled = false;
            chain.lanterns[i].Halo.rectTransform.Place(0f, 0.5f, i * (Size + Gap) - 48f, 0f, Size + 96f, Size + 96f);
        }
        for (int i = 1; i < count; i++)
        {
            chain.lanterns[i].String = BerneoxUi.CreateImage(layer, "String", null, theme.Raised);
            chain.lanterns[i].String.rectTransform.Place(0f, 0.5f, i * (Size + Gap) - Gap - 4f, 0f, Gap + 8f, 8f);
        }
        Image ring = BerneoxUi.CreateImage(layer, "Ring", BerneoxUi.Ring, theme.Highlight);
        // It beats in every frame: on its own, so that the lanterns are not joined again each time.
        chain.ring = ring.rectTransform.Place(0f, 0.5f, 0f, 0f, Size + 18f, Size + 18f).Apart();
        // It is placed by its middle and grows from it.
        chain.ring.pivot = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < count; i++)
        {
            Image disc = BerneoxUi.CreateImage(layer, "Lantern " + (i + 1), BerneoxUi.Circle, theme.Raised);
            disc.rectTransform.Place(0f, 0.5f, i * (Size + Gap), 0f, Size, Size);
            chain.lanterns[i].Disc = disc;
            chain.lanterns[i].Number = BerneoxUi.CreateText(disc.transform, "Number", (i + 1).ToString(), 34, theme.Dim, TextAnchor.MiddleCenter, UiWeight.SemiBold);
            chain.lanterns[i].Number.rectTransform.Fill();
            Image icon = BerneoxUi.CreateImage(disc.transform, "Mark", null, theme.Text);
            icon.preserveAspect = true;
            icon.enabled = false;
            icon.rectTransform.Fill(13f, 13f, 13f, 13f);
            chain.lanterns[i].Icon = icon;
        }
        chain.low = chain.AddVoice();
        chain.high = chain.AddVoice();
        return chain;
    }

    private AudioSource AddVoice()
    {
        AudioSource voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.clip = Resources.Load<AudioClip>(StringPath);
        return voice;
    }

    /// <summary>Colour of a streak of this length.</summary>
    public static Color HeatOf(int streak) => Heat[Mathf.Clamp(streak - 1, 0, Heat.Length - 1)];

    /// <summary>Puts every lantern as the game has it.</summary>
    public void Show(TriviaGame game)
    {
        int streak = 0;
        for (int i = 0; i < lanterns.Length; i++)
        {
            TriviaMark mark = game.MarkOf(i);
            Lantern each = lanterns[i];
            bool isCurrent = i == game.Index;
            if (mark == TriviaMark.Right) streak++;
            else if (mark == TriviaMark.Wrong) streak = 0;
            bool isLit = mark == TriviaMark.Right || mark == TriviaMark.RightAtSecond;
            Color heat = HeatOf(streak);
            each.Disc.color = mark == TriviaMark.Right ? heat : isLit ? Color.Lerp(heat, theme.Raised, 0.45f) : isCurrent ? theme.Selected : theme.Raised;
            each.Halo.enabled = mark == TriviaMark.Right;
            each.Halo.color = heat.WithAlpha(Mathf.Min(0.75f, 0.2f + 0.07f * streak));
            // The second chance keeps the streak, so the string goes on through it.
            if (each.String != null) each.String.color = isLit && game.MarkOf(i - 1) != TriviaMark.Wrong ? heat : theme.Raised;
            each.Number.enabled = mark == TriviaMark.None;
            each.Number.color = isCurrent ? theme.Text : theme.Dim;
            each.Icon.enabled = mark != TriviaMark.None;
            if (mark == TriviaMark.None) continue;
            // Each result has its own symbol: colour alone would not be enough.
            each.Icon.SetIcon(isLit ? "check" : "close");
            each.Icon.color = isLit ? BerneoxPalette.Night : theme.Alert;
        }
        ring.anchoredPosition = new Vector2(game.Index * (Size + Gap) + Size * 0.5f, 0f);
    }

    /// <summary>The lantern of the question that has just been answered.</summary>
    public RectTransform Light(TriviaGame game)
    {
        Show(game);
        RectTransform lantern = lanterns[game.Index].Disc.rectTransform;
        if (!game.WasRight) return lantern;
        UiMotion.Pop(lantern, 0f, 0.42f);
        if (!BerneoxPreferences.Effects || low.clip == null) return lantern;
        int step = Scale[Mathf.Clamp(game.Streak - 1, 0, Scale.Length - 1)];
        Sound(low, step, 0.55f);
        // From the third one on, two strings ring together.
        if (game.Streak > 2) Sound(high, step + Fifth, 0.35f);
        return lantern;
    }

    private static void Sound(AudioSource voice, int semitones, float volume)
    {
        voice.pitch = Mathf.Pow(2f, semitones / 12f);
        voice.volume = volume;
        voice.Play();
    }

    private void Awake() => enabled = !BerneoxPreferences.ReducedMotion;

    private void Update() => ring.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f));
}
