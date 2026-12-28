using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The owl of Trivia and what it says: advice while one thinks, and the explanation afterwards.</summary>
public sealed class TriviaOwl
{
    private const float Side = 224f, BubbleLeft = 244f, Padding = 34f;
    private const float LineHeight = 1.2f;

    private readonly BerneoxTheme theme;
    private readonly RectTransform room;
    private readonly RectTransform bubble;
    private readonly Image picture;
    private readonly LiveIcon life;
    private readonly Text title, body, note;
    private readonly bool isLarge;

    /// <param name="onTouch">Whoever pokes it gets an answer.</param>
    public TriviaOwl(RectTransform parent, BerneoxTheme theme, string drawing, Action onTouch)
    {
        this.theme = theme;
        isLarge = BerneoxPreferences.LargeText;
        room = BerneoxUi.CreateRect(parent, "Owl");
        picture = BerneoxUi.CreatePicture(room, drawing, true);
        picture.rectTransform.Place(0f, 0.5f, 0f, 0f, Side, Side);
        life = picture.GetComponent<LiveIcon>();
        Image touch = BerneoxUi.CreateImage(room, "Búho", null, Color.clear);
        touch.rectTransform.Place(0f, 0.5f, 0f, 0f, Side, Side);
        BerneoxUi.MakeButton(touch, () =>
        {
            life.Play();
            onTouch();
        });

        bubble = BerneoxUi.CreateRect(room, "Bubble");
        Image tail = BerneoxUi.CreatePanel(bubble, "Tail", theme.Raised, 8f);
        tail.raycastTarget = false;
        tail.rectTransform.Place(0f, 0.5f, 4f, 0f, 44f, 44f);
        tail.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image panel = BerneoxUi.CreatePanel(bubble, "Panel", theme.Raised, 40f);
        panel.raycastTarget = false;
        panel.rectTransform.Fill();
        title = BerneoxUi.CreateText(bubble, "Verdict", string.Empty, 48, theme.Text, TextAnchor.MiddleLeft, UiWeight.SemiBold);
        body = BerneoxUi.CreateText(bubble, "Explanation", string.Empty, isLarge ? 46 : 40, theme.Text, TextAnchor.UpperLeft);
        note = BerneoxUi.CreateText(bubble, "Note", string.Empty, 34, theme.Dim, TextAnchor.MiddleLeft, UiWeight.SemiBold);
    }

    public RectTransform Room => room;

    /// <summary>A couple of lines in passing.</summary>
    public void Say(string text)
    {
        title.enabled = note.enabled = false;
        body.text = BerneoxUi.Together(text);
        body.alignment = TextAnchor.MiddleLeft;
        body.color = theme.Text;
        float height = Padding * 1.4f + LinesOf(text) * body.fontSize * LineHeight;
        Resize(Mathf.Max(132f, height));
        body.rectTransform.Fill(Padding, 0f, Padding * 0.6f, 0f);
        Enter();
    }

    /// <summary>Something to read with calm: a title, the text, and a last line that can be missing.</summary>
    public void Explain(string heading, Color headingColor, string text, string last, Color lastColor)
    {
        title.enabled = true;
        title.text = heading;
        title.color = headingColor;
        body.text = BerneoxUi.Together(text);
        body.alignment = TextAnchor.UpperLeft;
        body.color = theme.Text;
        note.enabled = !string.IsNullOrEmpty(last);
        note.text = last ?? string.Empty;
        note.color = lastColor;
        float words = LinesOf(text) * body.fontSize * LineHeight, end = note.enabled ? 52f : 0f;
        Resize(24f + 62f + 6f + words + end + 24f);
        title.rectTransform.Row(24f, 62f, Padding, Padding * 0.6f);
        body.rectTransform.Row(92f, words, Padding, Padding * 0.6f);
        note.rectTransform.Row(92f + words + 8f, 44f, Padding, Padding * 0.6f);
        Enter();
    }

    /// <summary>It hops when all goes well and shakes its head when not.</summary>
    public void React(bool isGlad)
    {
        if (isGlad) life.Play();
        else UiMotion.Shake(picture.rectTransform, 14f);
    }

    public RectTransform Picture => picture.rectTransform;

    private void Resize(float height)
    {
        bubble.anchorMin = new Vector2(0f, 0.5f);
        bubble.anchorMax = new Vector2(1f, 0.5f);
        bubble.pivot = new Vector2(0f, 0.5f);
        bubble.offsetMin = new Vector2(BubbleLeft, -height * 0.5f);
        bubble.offsetMax = new Vector2(0f, height * 0.5f);
    }

    // It grows from the side of the owl.
    private void Enter() => UiMotion.Arrive(bubble, -50f, 0f, 0f, 0.26f);

    /// <summary>Lines that a text will take, word by word as the page breaks them, and a little on the safe side.</summary>
    private int LinesOf(string text)
    {
        // The narrowest screen is the reference: on a wider one the text only has room left over.
        float width = (1080f - 2f * 56f - BubbleLeft - Padding * 1.6f) / body.fontSize * 0.99f, line = 0f, word = 0f;
        int lines = 1;
        foreach (char each in text)
        {
            word += WidthOf(each);
            if (each != ' ' && each != '\n') continue;
            Close();
            if (each != '\n') continue;
            lines++;
            line = 0f;
        }
        Close();
        return lines;

        void Close()
        {
            if (line > 0f && line + word > width)
            {
                lines++;
                line = 0f;
            }
            line += word;
            word = 0f;
        }
    }

    /// <summary>Width of a letter of this typeface when its height is 1.</summary>
    private static float WidthOf(char letter)
    {
        if ("ijlI .,;:¡!()í\n".IndexOf(letter) >= 0) return 0.26f;
        if ("frtyz17¿?-".IndexOf(letter) >= 0) return 0.38f;
        if ("mwMW".IndexOf(letter) >= 0) return 0.73f;
        return char.IsUpper(letter) || "«»".IndexOf(letter) >= 0 ? 0.55f : 0.47f;
    }
}
