using Berneox.Progress;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// How a page answers to a streak: a word that jumps in when it gets to a mark, and a light on the edges of the
/// screen that stays while the streak lasts and grows with it.
/// </summary>
public sealed class StreakCheer : MonoBehaviour
{
    private const float Seconds = 1.05f;
    private static readonly Color[] Colors = { BerneoxPalette.Lantern, BerneoxPalette.Lantern, BerneoxPalette.Flame, BerneoxPalette.Ember, BerneoxPalette.Hex(0xB48CFF) };

    private UiSparks sparks;
    private Text word;
    private CanvasGroup wordGroup;
    private Image light;
    private float until;
    private float flare;
    private int level;

    /// <summary>How strong the light of the edges is. Less where there is a landscape to be seen through it.</summary>
    public float Strength { get; set; } = 1f;
    /// <summary>The word is on the screen.</summary>
    public bool IsTalking => wordGroup.alpha > 0f;

    /// <param name="top">Where the word appears, from the upper edge of the page.</param>
    public static StreakCheer Create(RectTransform page, UiSparks sparks, float top)
    {
        RectTransform layer = BerneoxUi.CreateRect(page, "Streak Cheer").Fill();
        layer.Apart();
        StreakCheer cheer = layer.gameObject.AddComponent<StreakCheer>();
        cheer.sparks = sparks;
        cheer.light = BerneoxUi.CreateImage(layer, "Light", BerneoxUi.Vignette, Color.clear);
        // Up to the edges of the screen, past the strip of the camera.
        cheer.light.rectTransform.Fill(-60f, -140f, -60f, -140f);
        cheer.word = BerneoxUi.CreateText(layer, "Word", string.Empty, 170, BerneoxPalette.Lantern, TextAnchor.MiddleCenter, UiWeight.Display);
        cheer.word.rectTransform.Row(top, 200f, 20f, 20f);
        Outline edge = cheer.word.gameObject.AddComponent<Outline>();
        edge.effectColor = BerneoxPalette.Night.WithAlpha(0.7f);
        edge.effectDistance = new Vector2(5f, -5f);
        cheer.wordGroup = cheer.word.gameObject.AddComponent<CanvasGroup>();
        cheer.wordGroup.alpha = 0f;
        cheer.wordGroup.blocksRaycasts = false;
        return cheer;
    }

    /// <summary>Call every time that the streak changes, also when it is lost.</summary>
    public void Follow(int streak, int[] marks)
    {
        level = Streaks.Level(streak, marks);
        if (!Streaks.IsMark(streak, marks)) return;
        word.text = Streaks.Word(level);
        word.color = Colors[level];
        wordGroup.alpha = 1f;
        until = Time.unscaledTime + Seconds;
        flare = 1f;
        UiMotion.Pop(word.rectTransform, 0f, 0.34f);
        sparks.BurstOver(word.rectTransform, Colors[level], 14 + 8 * level, 760f + 120f * level);
        BerneoxSound.Play(level >= 3 ? Sfx.Streak3 : level == 2 ? Sfx.Streak2 : Sfx.Streak1, 0.6f, 0f);
    }

    /// <summary>The word goes away before its time, because what it was over is no longer there. The light stays.</summary>
    public void Hush() => until = 0f;

    private void Update()
    {
        float step = Time.unscaledDeltaTime;
        if (wordGroup.alpha > 0f && Time.unscaledTime >= until) wordGroup.alpha = Mathf.MoveTowards(wordGroup.alpha, 0f, step * 4f);
        flare = Mathf.MoveTowards(flare, 0f, step * 1.6f);
        float target = 0.13f * Strength * level + (BerneoxPreferences.ReducedMotion ? 0f : 0.45f * Strength * flare * flare);
        Color now = light.color;
        if (target <= 0f && now.a <= 0f) return;
        Color wanted = Colors[level].WithAlpha(Mathf.MoveTowards(now.a, target, step * 2.4f));
        light.color = wanted;
    }
}
