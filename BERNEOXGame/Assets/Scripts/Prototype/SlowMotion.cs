using UnityEngine;

/// <summary>
/// Slows the forest for an instant, to enjoy what has just been done. It never starts over a pause,
/// a pause ends it, and with reduced motion it does nothing.
/// </summary>
public sealed class SlowMotion : MonoBehaviour
{
    private static SlowMotion instance;
    private float scale;
    private float until;
    // The way back to the normal pace is not a jump.
    private const float ReturnSeconds = 0.16f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => instance = null;

    public static bool IsOn => instance != null && instance.enabled;

    /// <param name="seconds">Of the clock on the wall.</param>
    public static void Play(float scale, float seconds)
    {
        if (BerneoxPreferences.ReducedMotion || Time.timeScale <= 0f) return;
        if (instance == null) instance = new GameObject("Slow Motion").AddComponent<SlowMotion>();
        instance.scale = scale;
        instance.until = Time.unscaledTime + seconds;
        instance.enabled = true;
        Time.timeScale = scale;
    }

    public static void Stop()
    {
        if (!IsOn) return;
        instance.enabled = false;
        if (Time.timeScale > 0f) Time.timeScale = 1f;
    }

    private void Update()
    {
        // Somebody has stopped the game: whoever stopped it will set it going again at its normal pace.
        if (Time.timeScale <= 0f)
        {
            enabled = false;
            return;
        }
        float left = until - Time.unscaledTime;
        if (left <= 0f) Stop();
        else if (left < ReturnSeconds) Time.timeScale = Mathf.Lerp(1f, scale, left / ReturnSeconds);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        if (enabled && Time.timeScale > 0f) Time.timeScale = 1f;
    }
}
