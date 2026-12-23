using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// What covers the screen between two scenes. The next one loads behind it, so the way into a game and
/// the game itself meet in the same colour, without an empty frame in between.
/// </summary>
public sealed class SceneCurtain : MonoBehaviour
{
    public enum Opening
    {
        /// <summary>It simply goes away.</summary>
        Fade,
        /// <summary>Two eyelids part.</summary>
        Eyes,
        /// <summary>Two leaves of a door slide to the sides.</summary>
        Doors,
        /// <summary>It turns around like a card.</summary>
        Card
    }

    private const float CloseSeconds = 0.24f, OpenSeconds = 0.5f, TurnSeconds = 1f;

    private static SceneCurtain instance;
    private CanvasGroup group;
    /// <summary>Both leaves together.</summary>
    private RectTransform cloth;
    private RectTransform first, second;
    private Image[] leaves;
    private AsyncOperation loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => instance = null;

    private static SceneCurtain Instance
    {
        get
        {
            if (instance != null) return instance;
            RectTransform canvas = BerneoxUi.CreateCanvas("BERNEOX Curtain", new Vector2(1080f, 1920f), false, 100);
            DontDestroyOnLoad(canvas.gameObject);
            instance = canvas.gameObject.AddComponent<SceneCurtain>();
            return instance;
        }
    }

    public static bool IsBusy => instance != null && instance.loading != null;

    private void Awake()
    {
        group = gameObject.AddComponent<CanvasGroup>();
        cloth = BerneoxUi.CreateRect(transform, "Cloth").Fill();
        leaves = new[] { BerneoxUi.CreateImage(cloth, "First", null, Color.black), BerneoxUi.CreateImage(cloth, "Second", null, Color.black) };
        foreach (Image leaf in leaves) leaf.raycastTarget = true;
        first = leaves[0].rectTransform;
        second = leaves[1].rectTransform;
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

    /// <summary>Goes to another scene. The screen may already be of this colour when it is called.</summary>
    /// <param name="covered">The way in has already filled the screen with the colour.</param>
    public static void Go(string scene, Color color, Opening opening = Opening.Fade, bool covered = false)
    {
        if (!IsBusy) Prepare(scene);
        instance.StopAllCoroutines();
        instance.StartCoroutine(instance.Cross(color, opening, covered));
    }

    private IEnumerator Cross(Color color, Opening opening, bool covered)
    {
        bool still = BerneoxPreferences.ReducedMotion;
        foreach (Image leaf in leaves) leaf.color = color;
        cloth.localScale = Vector3.one;
        Place(Opening.Fade, 0f);
        float from = group.alpha;
        for (float time = 0f; time < CloseSeconds && !covered; time += Time.unscaledDeltaTime)
        {
            Show(Mathf.Lerp(from, 1f, time / CloseSeconds));
            yield return null;
        }
        Show(1f);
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
        // A game that is played on its side turns the screen, and that is better not seen.
        for (float time = 0f; time < TurnSeconds && IsTurning; time += Time.unscaledDeltaTime) yield return null;
        group.blocksRaycasts = false;
        Opening way = still ? Opening.Fade : opening;
        for (float time = 0f; time < OpenSeconds; time += Mathf.Min(0.05f, Time.unscaledDeltaTime))
        {
            float t = time / OpenSeconds;
            if (way == Opening.Fade) Show(1f - t);
            else if (way == Opening.Card) cloth.localScale = new Vector3(Mathf.Cos(t * t * Mathf.PI * 0.5f), 1f, 1f);
            else Place(way, t * t * (3f - 2f * t));
            yield return null;
        }
        Show(0f);
    }

    private static bool IsTurning => Application.isMobilePlatform && (Screen.orientation == ScreenOrientation.LandscapeLeft && Screen.width < Screen.height
        || Screen.orientation == ScreenOrientation.Portrait && Screen.width > Screen.height);

    private void Show(float alpha)
    {
        group.alpha = alpha;
        // From the moment it closes until the next scene is ready nothing can be touched.
        group.blocksRaycasts = alpha > 0f && loading != null;
        // Nothing is drawn, not even something transparent, while it is not needed.
        foreach (Image leaf in leaves) leaf.enabled = alpha > 0f;
    }

    /// <summary>The two halves, from closed at 0 to out of the screen at 1.</summary>
    private void Place(Opening opening, float open)
    {
        bool sides = opening == Opening.Doors;
        float edge = 0.5f * (1f - open);
        first.anchorMin = sides ? Vector2.zero : new Vector2(0f, 1f - edge);
        first.anchorMax = sides ? new Vector2(edge, 1f) : Vector2.one;
        second.anchorMin = sides ? new Vector2(1f - edge, 0f) : Vector2.zero;
        second.anchorMax = sides ? Vector2.one : new Vector2(1f, edge);
        // One unit of overlap, so that no line of light is left between them while they are closed.
        float lap = open > 0f ? 0f : 1f;
        first.offsetMin = new Vector2(0f, sides ? 0f : -lap);
        first.offsetMax = new Vector2(sides ? lap : 0f, 0f);
        second.offsetMin = Vector2.zero;
        second.offsetMax = Vector2.zero;
    }
}
