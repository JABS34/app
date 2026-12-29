using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The first thing that is seen: light comes from the edges of the screen, draws the B of BERNEOX in the
/// middle, and a lightning bolt splits it. After it, the way in: with Google or as a guest.
/// The drawing follows the storyboard of the owner (art/logo/storyboard.png).
/// </summary>
public sealed class LogoIntro : MonoBehaviour
{
    private const string Folder = "BERNEOX/Logo/";
    // The logo was drawn on a canvas of 1152 x 1536 whose left edge is at -10.
    private const float CanvasWidth = 1152f, CanvasHeight = 1536f, CanvasLeft = -10f;
    private const float FrameHeight = 900f, FrameY = 130f;
    private const float Unit = FrameHeight / CanvasHeight;

    private const float Gather = 0.15f, StemAt = 0.5f, ArcAt = 0.82f, BowlAt = 1.18f, WholeAt = 1.66f, BoltAt = 1.86f, BurstAt = 1.98f, EndAt = 3.3f;

    public static readonly Color Night = BerneoxPalette.Hex(0x0F0B1E);
    private static readonly Color Upper = BerneoxPalette.Hex(0x261A45), Halo = BerneoxPalette.Hex(0x4B2590), Violet = BerneoxPalette.Hex(0xB06BFF), Pale = BerneoxPalette.Hex(0xF0DCFF);

    private CanvasGroup group;
    private RectTransform frame;
    private UiSparks sparks;
    private Image ground, sky, halo, glow, whole, body, shard, bolt, word, ring;
    private readonly Image[] lightning = new Image[2];
    private readonly LogoRibbon[] strokes = new LogoRibbon[3], trails = new LogoRibbon[3];
    private bool skipped;
    private float shake;

    public static LogoIntro Create()
    {
        RectTransform canvas = BerneoxUi.CreateCanvas("BERNEOX Logo", new Vector2(1080f, 1920f), 50);
        LogoIntro intro = canvas.gameObject.AddComponent<LogoIntro>();
        intro.Build(canvas);
        return intro;
    }

    // ---- The pieces ------------------------------------------------------------------------------

    private void Build(RectTransform canvas)
    {
        group = gameObject.AddComponent<CanvasGroup>();
        ground = BerneoxUi.CreateImage(canvas, "Ground", null, Night);
        ground.rectTransform.Fill();
        BerneoxUi.MakeButton(ground, () => skipped = true).transition = Selectable.Transition.None;
        sky = BerneoxUi.CreateImage(canvas, "Sky", BerneoxUi.FadeUp, Upper);
        sky.rectTransform.Fill();
        sky.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        halo = BerneoxUi.CreateImage(canvas, "Halo", BerneoxUi.Soft, Halo.WithAlpha(0f));
        halo.rectTransform.Place(0.5f, 0.5f, 0f, FrameY, 1700f, 1900f);

        sparks = BerneoxUi.CreateRect(canvas, "Sparks").Fill().gameObject.AddComponent<UiSparks>();
        sparks.raycastTarget = false;
        sparks.SetMotes(0.12f, false, Violet.WithAlpha(0.55f), Pale.WithAlpha(0.35f), Violet.WithAlpha(0.3f));

        frame = BerneoxUi.CreateRect(canvas, "Logo").Place(0.5f, 0.5f, 0f, FrameY, CanvasWidth * Unit, FrameHeight);
        for (int i = 0; i < lightning.Length; i++)
        {
            lightning[i] = Layer("Logo_Lightning_" + (char)('A' + i), 0f);
            lightning[i].rectTransform.Place(0.5f, 0.5f, 0f, 0f, 1500f, 1500f);
        }
        glow = Layer("Logo_Glow", 0f);
        glow.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 1616f * Unit, 2156f * Unit);
        ring = Layer("Logo_Wave", 0f);
        ring.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 1000f, 1000f);

        whole = Layer("Logo_Whole", 0f);
        body = Layer("Logo_Body", 0f);
        shard = Layer("Logo_Shard", 0f);
        bolt = Layer("Logo_Bolt", 0f);
        word = Layer("Logo_Word", 0f);
        word.rectTransform.Place(0.5f, 0f, 0f, -190f, 860f, 215f);

        BuildStroke(0, 118f, new Vector2(-420f, 1900f), new Vector2(-60f, 40f), P(328f, 380f), P(302f, 590f), P(254f, 830f), P(231f, 960f), P(207f, 1110f), P(215f, 1330f));
        BuildStroke(1, 138f, new Vector2(-420f, -500f), new Vector2(-260f, 60f), P(130f, 214f), P(420f, 212f), P(715f, 212f), P(885f, 285f), P(942f, 450f), P(880f, 625f), P(715f, 710f), P(560f, 712f), P(400f, 712f));
        BuildStroke(2, 138f, new Vector2(1700f, 300f), new Vector2(1500f, 560f), P(700f, 710f), P(840f, 730f), P(955f, 840f), P(988f, 972f), P(945f, 1125f), P(840f, 1215f), P(715f, 1232f), P(500f, 1232f), P(300f, 1232f), P(110f, 1232f));
    }

    private Image Layer(string picture, float alpha)
    {
        Image image = BerneoxUi.CreateImage(frame, picture, Resources.Load<Sprite>(Folder + picture), Color.white.WithAlpha(alpha));
        image.rectTransform.Fill();
        return image;
    }

    /// <summary>From the canvas where it was drawn, whose vertical axis goes down, to the middle of the frame.</summary>
    private static Vector2 P(float x, float y) => new Vector2((x - CanvasLeft - CanvasWidth * 0.5f) * Unit, (CanvasHeight * 0.5f - y) * Unit);

    /// <summary>One stroke of the letter, and the comet that comes from outside the screen to draw it.</summary>
    private void BuildStroke(int index, float half, Vector2 outside, Vector2 bend, params Vector2[] path)
    {
        strokes[index] = LogoRibbon.Create(frame, "Stroke " + index, whole.sprite != null ? whole.sprite.texture : null, half * Unit, Color.white, path);
        Vector2[] entry = new Vector2[path.Length + 2];
        entry[0] = P(outside.x, outside.y);
        entry[1] = P(bend.x, bend.y);
        path.CopyTo(entry, 2);
        trails[index] = LogoRibbon.Create(frame, "Trail " + index, null, 46f, Pale, entry);
    }

    // ---- The drawing -----------------------------------------------------------------------------

    public IEnumerator Play()
    {
        if (BerneoxPreferences.ReducedMotion)
        {
            yield return PlayStill();
            yield break;
        }
        int sound = 0;
        for (float time = 0f; time < EndAt && !skipped; time += Step())
        {
            if (sound == 0 && time >= Gather) { sound++; sparks.Gather(new Vector2(0f, FrameY), Violet, 70, 0.75f); BerneoxSound.Play(Sfx.IntroDraw, 0.7f, 0f); }
            if (sound == 1 && time >= BoltAt - 0.05f) { sound++; BerneoxSound.Play(Sfx.IntroBolt, 0.9f, 0f); }
            if (sound == 2 && time >= BurstAt)
            {
                sound++;
                shake = 1f;
                sparks.Burst(new Vector2(0f, FrameY), Violet, 60, 1500f);
                sparks.Burst(new Vector2(-90f, FrameY - 40f), Pale, 26, 900f);
            }
            Draw(time);
            yield return null;
        }
        Draw(EndAt);
    }

    private void Draw(float time)
    {
        Stroke(0, Mathf.InverseLerp(Gather, StemAt, time), Mathf.InverseLerp(StemAt, StemAt + 0.38f, time));
        Stroke(1, Mathf.InverseLerp(StemAt - 0.12f, ArcAt, time), Mathf.InverseLerp(ArcAt, ArcAt + 0.46f, time));
        Stroke(2, Mathf.InverseLerp(ArcAt, BowlAt, time), Mathf.InverseLerp(BowlAt, WholeAt, time));

        float done = Mathf.InverseLerp(WholeAt - 0.02f, WholeAt + 0.08f, time);
        bool struck = time >= BoltAt;
        whole.color = Color.white.WithAlpha(struck ? 0f : done);
        for (int i = 0; i < strokes.Length; i++) strokes[i].enabled = done < 1f;
        body.color = shard.color = Color.white.WithAlpha(struck ? 1f : 0f);

        // The bolt falls into its place, and the corner that it cuts off jumps and comes back.
        float fall = Mathf.InverseLerp(BoltAt - 0.1f, BoltAt + 0.06f, time), after = Mathf.Max(0f, time - BoltAt);
        bolt.color = Color.white.WithAlpha(Mathf.Clamp01(fall * 3f));
        bolt.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(150f, 620f), Vector2.zero, fall * fall);
        bolt.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, fall);
        float jump = Mathf.Exp(-after * 5f) * Mathf.Cos(after * 13f) * (struck ? 1f : 0f);
        shard.rectTransform.anchoredPosition = new Vector2(-34f, 22f) * jump;
        shard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f * jump);

        float flash = struck ? Mathf.Exp(-after * 4f) : 0f, drawn = Mathf.InverseLerp(StemAt, WholeAt, time), breath = 0.06f * Mathf.Sin(time * 3f);
        halo.color = Halo.WithAlpha(0.25f + 0.4f * drawn + 0.35f * flash);
        glow.color = Color.Lerp(Violet, Color.white, flash * 0.6f).WithAlpha(Mathf.Clamp01(0.55f * done + breath * done + 0.6f * flash));
        for (int i = 0; i < lightning.Length; i++)
        {
            float beat = Mathf.InverseLerp(BurstAt + i * 0.13f, BurstAt + i * 0.13f + 0.42f, time);
            bool on = time >= BurstAt + i * 0.13f && beat < 1f && Mathf.Repeat(beat * 5f, 1f) < 0.72f;
            lightning[i].color = Color.white.WithAlpha(on ? 1f - beat : 0f);
            lightning[i].rectTransform.localScale = Vector3.one * (0.75f + 0.4f * beat);
        }
        float wave = Mathf.InverseLerp(BurstAt, BurstAt + 0.55f, time);
        ring.color = Color.white.WithAlpha(time >= BurstAt ? 1f - wave : 0f);
        ring.rectTransform.localScale = Vector3.one * (0.2f + 2.1f * (1f - (1f - wave) * (1f - wave)));

        float name = Mathf.InverseLerp(BurstAt + 0.06f, BurstAt + 0.5f, time);
        word.color = Color.white.WithAlpha(Mathf.Clamp01(name * 2f));
        word.rectTransform.localScale = Vector3.one * (name <= 0f ? 0.01f : Mathf.LerpUnclamped(0.7f, 1f, UiMotion.Overshoot(name)));

        shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.6f);
        float push = shake * shake * 20f;
        frame.anchoredPosition = new Vector2(Mathf.Sin(time * 71f) * push, FrameY + Mathf.Cos(time * 83f) * push);
        frame.localScale = Vector3.one * (1f + 0.05f * flash);
    }

    private void Stroke(int index, float entering, float drawing)
    {
        strokes[index].Show(0f, drawing);
        LogoRibbon trail = trails[index];
        // After its two first corners the trail follows the stroke, so its head is always the tip of the brush.
        float edge = trail.ShareOf(2), head = drawing > 0f ? Mathf.Lerp(edge, 1f, drawing) : edge * entering;
        trail.Show(head - 0.32f, head);
        trail.color = Pale.WithAlpha(1f - Mathf.InverseLerp(0.9f, 1f, drawing));
    }

    /// <summary>Without journeys: the finished logo appears and waits.</summary>
    private IEnumerator PlayStill()
    {
        BerneoxSound.Play(Sfx.IntroBolt, 0.5f, 0f);
        Draw(EndAt);
        for (float time = 0f; time < 1.5f && !skipped; time += Step()) yield return null;
    }

    // ---- The way in ------------------------------------------------------------------------------

    /// <summary>Asks how to enter. The logo stays above, still alive.</summary>
    public IEnumerator Ask()
    {
        RectTransform safe = BerneoxUi.CreateSafeArea((RectTransform)transform);
        RectTransform page = BerneoxUi.CreateRect(safe, "Entry").Fill();
        bool google = BerneoxAccount.OffersGoogle, entered = false, waiting = false;

        Text note = BerneoxUi.CreateText(page, "Note", "Como invitado juegas a todo. Para mejorar o comprar algo hará falta entrar con tu cuenta.", 38, Pale.WithAlpha(0.8f), TextAnchor.UpperCenter);
        AtBottom(note.rectTransform, 122f, 104f);
        // It can be read before going in, and it never gets in the way of who only wants to play.
        Image terms = BerneoxUi.CreateImage(page, "Al entrar aceptas las condiciones y la privacidad", null, Color.clear);
        AtBottom(terms.rectTransform, 6f, 116f);
        BerneoxUi.CreateText(terms.transform, "Label", terms.name, 38, Pale, TextAnchor.MiddleCenter, UiWeight.SemiBold).rectTransform.Fill();
        BerneoxUi.MakeButton(terms, () => LegalPage.Open(BerneoxTheme.Current)).Reaching(8f);
        // What this is, for whoever opens it for the first time. Whoever comes back knows it.
        if (!BerneoxAccount.Current.HasEntered)
        {
            Text about = BerneoxUi.CreateText(page, "About", About(), 46, Pale, TextAnchor.LowerCenter);
            AtBottom(about.rectTransform, google ? 618f : 444f, 130f);
            UiMotion.Arrive(about.rectTransform, 0f, -120f, 0.1f);
        }
        // One main action: without Google there is only one way in, and it is the one that shines.
        Button guest = BerneoxUi.CreateButton(page, BerneoxAccount.Current.HasEntered ? "Seguir como invitado" : "Entrar como invitado", google ? Violet.WithAlpha(0.16f) : Violet,
            google ? Pale : Night, () =>
        {
            BerneoxAccount.EnterAsGuest();
            entered = true;
        }, 50, 40f).Reaching(8f);
        AtBottom((RectTransform)guest.transform, 256f, 136f);
        UiMotion.Arrive((RectTransform)guest.transform, 0f, -160f, 0.18f);
        if (google)
        {
            Button enter = BerneoxUi.CreateButton(page, "Continuar con Google", Color.white, BerneoxPalette.Hex(0x1F1F1F), null, 50, 40f);
            AtBottom((RectTransform)enter.transform, 416f, 156f);
            Image mark = BerneoxUi.CreateImage(enter.transform, "Google", Resources.Load<Sprite>(Folder + "Google"), Color.white);
            mark.rectTransform.Place(0f, 0.5f, 54f, 0f, 64f, 64f);
            Text label = enter.GetComponentInChildren<Text>();
            enter.onClick.AddListener(() =>
            {
                if (waiting) return;
                waiting = true;
                label.text = "Esperando a Google…";
                BerneoxAccount.EnterWithGoogle(problem =>
                {
                    // Google can be late, when whoever plays has gone in as a guest already.
                    if (page == null) return;
                    waiting = false;
                    label.text = "Continuar con Google";
                    entered = problem == null;
                    if (string.IsNullOrEmpty(problem)) return;
                    note.text = problem;
                    note.color = Pale;
                    UiMotion.Shake(note.rectTransform);
                });
            });
            UiMotion.Arrive((RectTransform)enter.transform, 0f, -200f, 0.08f);
        }

        bool still = BerneoxPreferences.ReducedMotion;
        float up = google ? 330f : 270f;
        for (float time = 0f; !entered; time += Step())
        {
            float t = still ? 1f : Mathf.SmoothStep(0f, 1f, time / 0.45f);
            frame.anchoredPosition = new Vector2(0f, Mathf.Lerp(FrameY, up, t) + (still ? 0f : Mathf.Sin(time * 1.3f) * 9f * t));
            frame.localScale = Vector3.one * Mathf.Lerp(1f, 0.86f, t);
            halo.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(FrameY, up, t));
            if (!still) Breathe(time);
            yield return null;
        }
        CanvasGroup going = page.gameObject.AddComponent<CanvasGroup>();
        going.blocksRaycasts = false;
        for (float time = 0f; time < 0.16f; time += Step())
        {
            going.alpha = 1f - time / 0.16f;
            yield return null;
        }
        Destroy(safe.gameObject);
    }

    /// <summary>The games that can be played, each one in a word.</summary>
    private static string About()
    {
        var words = new System.Collections.Generic.List<string>();
        foreach (BerneoxGame game in BerneoxCatalog.Games) if (game.IsPlayable) words.Add(game.Word);
        string last = words[words.Count - 1];
        words.RemoveAt(words.Count - 1);
        return "Juegos cortos junto a una hoguera:\n" + string.Join(", ", words) + (words.Count > 0 ? " y " : string.Empty) + last;
    }

    /// <summary>The light behind the logo goes up and down, and now and then a crack of lightning runs around it.</summary>
    private void Breathe(float time)
    {
        glow.color = Violet.WithAlpha(0.52f + 0.14f * Mathf.Sin(time * 2.2f));
        float turn = Mathf.Repeat(time, 3.4f), beat = Mathf.InverseLerp(2.9f, 3.3f, turn);
        Image crack = lightning[(int)(time / 3.4f) % 2];
        bool on = beat > 0f && beat < 1f && Mathf.Repeat(beat * 4f, 1f) < 0.6f;
        crack.color = Color.white.WithAlpha(on ? 0.7f * (1f - beat) : 0f);
        shard.rectTransform.anchoredPosition = new Vector2(-1f, 0.6f) * (4f + 4f * Mathf.Sin(time * 1.7f));
        bolt.rectTransform.anchoredPosition = new Vector2(-0.4f, -1f) * (3f + 3f * Mathf.Sin(time * 1.7f + 1f));
    }

    /// <summary>
    /// The bolt leaves the letter and falls where the campfire is. The light that it makes opens the night
    /// from that point, and behind it the clearing is already there.
    /// </summary>
    /// <param name="fire">Receives the strength of the fire while it catches.</param>
    /// <param name="at">Where the fire is, as a share of the screen.</param>
    public IEnumerator Leave(Action<float> fire, Vector2 at)
    {
        group.blocksRaycasts = false;
        bool still = BerneoxPreferences.ReducedMotion, struck = false;
        RectTransform canvas = (RectTransform)transform;
        Image flash = BerneoxUi.CreateImage(transform, "Flash", null, Pale.WithAlpha(0f));
        flash.rectTransform.Fill();
        CanvasGroup letters = frame.gameObject.AddComponent<CanvasGroup>();
        CurtainCloth night = null;
        Vector2 seat = bolt.rectTransform.anchoredPosition, size = canvas.rect.size;
        // The bolt is a child of the logo, which is scaled and not in the middle.
        Vector2 target = (Vector2.Scale(at - Vector2.one * 0.5f, size) - frame.anchoredPosition) / Mathf.Max(0.01f, frame.localScale.x);
        float skyLevel = sky.color.a, haloLevel = halo.color.a, length = still ? 0.3f : 1.25f, big = frame.localScale.x;
        for (float time = 0f; time < length; time += Step())
        {
            if (still) group.alpha = 1f - time / length;
            else
            {
                float ready = Mathf.InverseLerp(0f, 0.14f, time), fall = Mathf.InverseLerp(0.14f, 0.36f, time), after = time - 0.36f;
                // It gathers itself upwards, and then it drops.
                bolt.rectTransform.anchoredPosition = Vector2.Lerp(seat + new Vector2(0f, 60f * Mathf.Sin(ready * Mathf.PI * 0.5f)), target, fall * fall);
                bolt.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f + 0.08f * ready, 0.3f, fall * fall);
                float dusk = 1f - Mathf.InverseLerp(0f, 0.34f, time);
                sky.color = sky.color.WithAlpha(skyLevel * dusk);
                halo.color = halo.color.WithAlpha(haloLevel * dusk);
                if (after >= 0f && !struck)
                {
                    struck = true;
                    BerneoxSound.Play(Sfx.Craft, 0.6f);
                    bolt.enabled = ground.enabled = sky.enabled = halo.enabled = false;
                    night = CurtainCloth.Create(transform, "Night", Night);
                    night.raycastTarget = false;
                    night.transform.SetSiblingIndex(0);
                    sparks.Burst(Vector2.Scale(at - Vector2.one * 0.5f, size), BerneoxPalette.Lantern, 34, 1100f);
                }
                if (struck) night.Open(SceneCurtain.Opening.Light, Mathf.Clamp01(after / 0.85f), at);
                flash.color = Pale.WithAlpha(struck ? 0.5f * Mathf.Exp(-after * 10f) : 0f);
                letters.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, time));
                frame.localScale = Vector3.one * (big * (1f + 0.16f * Mathf.InverseLerp(0.3f, 0.75f, time)));
                // A flare first, and then the fire settles.
                float catching = Mathf.InverseLerp(0.36f, 1.2f, time);
                fire(Mathf.SmoothStep(0f, 1f, catching * 1.4f) + 0.6f * Mathf.Sin(catching * Mathf.PI));
            }
            yield return null;
        }
        fire(1f);
        Destroy(gameObject);
    }

    private static void AtBottom(RectTransform rect, float bottom, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(72f, bottom);
        rect.offsetMax = new Vector2(-72f, bottom + height);
    }

    /// <summary>The first frames of an app are slow, and they must not eat the drawing.</summary>
    private static float Step() => Mathf.Min(0.04f, Time.unscaledDeltaTime);
}
