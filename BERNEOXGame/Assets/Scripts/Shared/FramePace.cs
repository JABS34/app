using System;
using Berneox.Device;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// The only place that decides how often and how sharply the phone draws. A page that nobody touches is
/// drawn half of the times, a phone that cannot keep up gets a smaller 3D picture under the same sharp
/// interface, and one that is getting hot is given a rest before Android slows it down by force.
/// </summary>
public sealed class FramePace : MonoBehaviour
{
    private const int PicturesPerSecond = 60;
    private const float StillSeconds = 4f, HeatInterval = 15f, WarmCeiling = 0.85f;
    // Levels of PowerManager.getCurrentThermalStatus, from Android 10 on.
    private const int Warm = 2, Hot = 3;

    private static FramePace instance;
    private readonly FrameTiming[] timings = new FrameTiming[1];
    private PictureScale scale = new PictureScale();
    private bool rests, hasScenery;
    private Camera lens;
    private float touchedAt, nextHeat;
    private int heat;
    private static bool toldReady;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        toldReady = false;
    }

    /// <summary>The player has chosen another detail for the picture.</summary>
    public static void Refit()
    {
        if (instance == null || instance.lens == null) return;
        instance.scale = new PictureScale();
        PictureLook.Begin();
        PictureLook.Dress(instance.lens);
        ScalableBufferManager.ResizeBuffers(1f, 1f);
    }

    /// <summary>Call when a scene begins, once its camera exists.</summary>
    /// <param name="rests">Nothing is lost if it is drawn less often while nobody touches it.</param>
    /// <param name="hasScenery">There is a 3D scene, and not only interface.</param>
    public static void Begin(bool rests, bool hasScenery)
    {
        if (instance == null)
        {
            instance = new GameObject("Frame Pace").AddComponent<FramePace>();
            DontDestroyOnLoad(instance.gameObject);
        }
        instance.rests = rests;
        instance.hasScenery = hasScenery;
        instance.touchedAt = Time.unscaledTime;
        instance.lens = null;
        Application.targetFrameRate = PicturesPerSecond;
        OnDemandRendering.renderFrameInterval = 1;
        PictureLook.Begin();
    }

    /// <summary>
    /// The app can be used now. Android writes down how long that took ("Fully drawn" in its log), so that it can be
    /// measured on a phone. The first picture is measured by Android alone. Nothing is sent anywhere.
    /// </summary>
    public static void TellReady()
    {
        if (toldReady) return;
        toldReady = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                activity.Call("reportFullyDrawn");
        }
        catch (Exception error)
        {
            Debug.LogWarning("BERNEOX: Android no ha podido anotar cuánto tardó en abrir. " + error.Message);
        }
#endif
    }

    private void OnEnable() => Application.lowMemory += FreeMemory;
    private void OnDisable() => Application.lowMemory -= FreeMemory;

    private void Update()
    {
        float now = Time.unscaledTime;
        if (IsTouched() || UiMotion.IsMoving || SceneCurtain.IsBusy) touchedAt = now;
        if (now >= nextHeat)
        {
            nextHeat = now + HeatInterval;
            heat = ReadHeat();
        }
        int interval = heat >= Hot || rests && now - touchedAt > StillSeconds ? 2 : 1;
        if (OnDemandRendering.renderFrameInterval != interval) OnDemandRendering.renderFrameInterval = interval;
        if (hasScenery && interval == 1 && !SceneCurtain.IsBusy) FitPicture();
    }

    private void FitPicture()
    {
        if (lens == null)
        {
            lens = Camera.main;
            if (lens == null) return;
            lens.allowDynamicResolution = true;
            PictureLook.Dress(lens);
            ScalableBufferManager.ResizeBuffers(scale.Value, scale.Value);
        }
        FrameTimingManager.CaptureFrameTimings();
        float drawing = FrameTimingManager.GetLatestTimings(1, timings) > 0 ? (float)(timings[0].gpuFrameTime * 0.001) : 0f;
        float before = scale.Value;
        if (!scale.Measure(Time.unscaledDeltaTime, drawing, 1f / PicturesPerSecond, heat >= Warm ? WarmCeiling : 1f)) return;
        // Being fluid comes first. One slow moment only makes the picture a little smaller; if it goes on, what is only
        // pretty is taken away, and the picture is whole again.
        if (scale.Value < before && before < 1f && heat < Warm && PictureLook.StepDown(lens)) scale = new PictureScale();
        ScalableBufferManager.ResizeBuffers(scale.Value, scale.Value);
    }

    private static bool IsTouched()
    {
        Touchscreen screen = Touchscreen.current;
        if (screen != null)
        {
            var touches = screen.touches;
            for (int i = 0; i < touches.Count; i++)
                if (touches[i].press.isPressed) return true;
        }
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.isPressed;
    }

    /// <summary>What was only kept to have it at hand is let go before Android closes the app.</summary>
    private static void FreeMemory()
    {
        BerneoxModels.Forget();
        BerneoxUi.ForgetIcons();
        Resources.UnloadUnusedAssets();
    }

    /// <summary>How hot Android says that the phone is, or 0 when it does not say.</summary>
    private static int ReadHeat()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                if (version.GetStatic<int>("SDK_INT") < 29) return 0;
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject power = activity.Call<AndroidJavaObject>("getSystemService", "power"))
                return power == null ? 0 : power.Call<int>("getCurrentThermalStatus");
        }
        catch (Exception)
        {
            // Some phones do not implement it. Playing goes on without knowing.
            return 0;
        }
#else
        return 0;
#endif
    }
}
