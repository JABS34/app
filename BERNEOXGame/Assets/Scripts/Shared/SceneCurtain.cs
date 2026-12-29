using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// What covers the screen between two scenes. The next one loads and raises itself behind it, so the way into
/// a game and the game itself meet in the same colour, without an empty frame in between.
/// </summary>
public sealed class SceneCurtain : MonoBehaviour
{
    public enum Opening
    {
        /// <summary>It simply goes away.</summary>
        Fade,
        /// <summary>Two eyelids part.</summary>
        Eyes,
        /// <summary>A table of cards that turn over.</summary>
        Card,
        /// <summary>A light that grows from a point.</summary>
        Light,
        /// <summary>Four keys of a piano that go down one after another.</summary>
        Keys,
        /// <summary>The squares of a board: first those of one colour, and then the others.</summary>
        Squares
    }

    private const float CloseSeconds = 0.24f, TurnSeconds = 1f;

    private static SceneCurtain instance;
    private CanvasGroup group;
    private CurtainCloth cloth;
    private UiSkeleton skeleton;
    private AsyncOperation loading;
    /// <summary>True while the scene behind is still being raised.</summary>
    private Func<bool> raising;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => instance = null;

    private static SceneCurtain Instance
    {
        get
        {
            if (instance != null) return instance;
            RectTransform canvas = BerneoxUi.CreateCanvas("BERNEOX Curtain", new Vector2(1080f, 1920f), 100);
            DontDestroyOnLoad(canvas.gameObject);
            instance = canvas.gameObject.AddComponent<SceneCurtain>();
            return instance;
        }
    }

    public static bool IsBusy => instance != null && (instance.loading != null || instance.raising != null);

    private void Awake()
    {
        group = gameObject.AddComponent<CanvasGroup>();
        cloth = CurtainCloth.Create(transform, "Cloth", Color.black);
        cloth.raycastTarget = true;
        skeleton = UiSkeleton.Create((RectTransform)transform);
        Show(0f);
    }

    /// <summary>Starts to load while something else still moves on the screen.</summary>
    public static void Prepare(string scene)
    {
        if (IsBusy) return;
        // The animation goes first: loading takes what is left of each frame.
        Application.backgroundLoadingPriority = ThreadPriority.Low;
        Instance.loading = SceneManager.LoadSceneAsync(scene);
        instance.loading.allowSceneActivation = false;
    }

    /// <summary>
    /// A scene that raises itself little by little asks, when it wakes up, to stay covered until it is ready.
    /// If nobody had closed the curtain, because the scene was opened by itself, it is closed now.
    /// </summary>
    public static void HoldWhile(Func<bool> stillRaising)
    {
        bool alone = Instance.loading == null;
        instance.raising = stillRaising;
        if (!alone) return;
        instance.StopAllCoroutines();
        instance.cloth.color = BerneoxPalette.Night;
        instance.cloth.Open(Opening.Fade, 0f);
        instance.skeleton.Await(SceneManager.GetActiveScene().name, BerneoxPalette.Night);
        instance.Show(1f);
        instance.StartCoroutine(instance.Reveal(Opening.Fade));
    }

    /// <summary>Goes to another scene. The screen may already be of this colour when it is called.</summary>
    /// <param name="covered">The way in has already filled the screen with the colour.</param>
    public static void Go(string scene, Color color, Opening opening = Opening.Light, bool covered = false)
    {
        if (!IsBusy) Prepare(scene);
        instance.StopAllCoroutines();
        instance.StartCoroutine(instance.Cross(scene, color, opening, covered));
    }

    private IEnumerator Cross(string scene, Color color, Opening opening, bool covered)
    {
        cloth.color = color;
        cloth.Open(Opening.Fade, 0f);
        float from = group.alpha;
        for (float time = 0f; time < CloseSeconds && !covered; time += Time.unscaledDeltaTime)
        {
            Show(Mathf.Lerp(from, 1f, time / CloseSeconds));
            yield return null;
        }
        Show(1f);
        skeleton.Await(scene, color);
        yield return null;
        Application.backgroundLoadingPriority = ThreadPriority.High;
        // The forest does not have to wait in memory while somebody plays Memory: Unity frees what nobody keeps.
        BerneoxModels.Forget();
        BerneoxUi.ForgetIcons();
        loading.allowSceneActivation = true;
        while (!loading.isDone) yield return null;
        loading = null;
        Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
        // The first frame of a scene is the slowest one, and it should not eat the opening.
        yield return null;
        yield return null;
        yield return Reveal(opening);
    }

    private IEnumerator Reveal(Opening opening)
    {
        while (raising != null && raising()) yield return null;
        raising = null;
        // A game that is played on its side turns the screen, and that is better not seen.
        for (float time = 0f; time < TurnSeconds && IsTurning; time += Time.unscaledDeltaTime) yield return null;
        group.blocksRaycasts = false;
        skeleton.Leave();
        Opening way = BerneoxPreferences.ReducedMotion ? Opening.Fade : opening;
        float length = Seconds(way);
        for (float time = 0f; time < length; time += Mathf.Min(0.05f, Time.unscaledDeltaTime))
        {
            cloth.Open(way, time / length, Middle);
            yield return null;
        }
        Show(0f);
    }

    private static readonly Vector2 Middle = new Vector2(0.5f, 0.45f);

    /// <summary>The scene behind already answers while it opens, so nobody has to wait for it.</summary>
    private static float Seconds(Opening opening) => opening == Opening.Fade ? 0.4f : opening == Opening.Light ? 0.65f : opening == Opening.Eyes ? 0.9f : 0.8f;

    private static bool IsTurning => Application.isMobilePlatform && (Screen.orientation == ScreenOrientation.LandscapeLeft && Screen.width < Screen.height
        || Screen.orientation == ScreenOrientation.Portrait && Screen.width > Screen.height);

    private void Show(float alpha)
    {
        group.alpha = alpha;
        // From the moment it closes until the next scene is ready nothing can be touched.
        group.blocksRaycasts = alpha > 0f && IsBusy;
        // Nothing is drawn, not even something transparent, while it is not needed.
        cloth.enabled = alpha > 0f;
    }
}
