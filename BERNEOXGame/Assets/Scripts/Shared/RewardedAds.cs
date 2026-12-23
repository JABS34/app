using System;
using Berneox.Wallet;
using UnityEngine;

/// <summary>
/// The advertisement that somebody chooses to see in order to go on. There are no others in BERNEOX: none
/// appears by itself. The Android side is in Assets/Editor/Android~ and only travels in the app when the owner
/// has written the identifiers of AdMob (see docs/MONETIZACION.md).
/// </summary>
public sealed class RewardedAds : MonoBehaviour
{
    public enum Result
    {
        /// <summary>Seen to the end.</summary>
        Seen,
        /// <summary>Left before the end: there is no prize, and nothing is lost either.</summary>
        Closed,
        Failed
    }

    private const string Bridge = "com.berneox.app.AdsBridge";
    private const string Host = "BERNEOX Ads";
    // Google forgets an advertisement an hour after giving it.
    private const float Freshness = 3300f;
    private const float RetryAfter = 30f;
    // An answer that takes longer than this will not come.
    private const float Patience = 60f;

    private static RewardedAds instance;
    private static Action<Result> showing;
    private static bool ready, seen;
    private static float readyAt, nextTry;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        showing = null;
        ready = seen = OffersPrivacy = false;
        readyAt = nextTry = 0f;
    }

    private static bool IsConnected => BerneoxWallet.Keys.HasAds;

    /// <summary>
    /// Whether one can be seen now. Whoever develops without identifiers sees a test page of BERNEOX instead,
    /// which says that it is one. In a version for players without identifiers nothing is offered.
    /// </summary>
    public static bool IsReady => IsConnected ? ready && Time.realtimeSinceStartup - readyAt < Freshness : Debug.isDebugBuild;

    /// <summary>Asks for one beforehand, so that nobody has to wait after losing. Call it as often as needed.</summary>
    public static void Prepare()
    {
        if (!IsConnected || IsReady || Time.realtimeSinceStartup < nextTry) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (instance == null)
        {
            instance = new GameObject(Host).AddComponent<RewardedAds>();
            DontDestroyOnLoad(instance.gameObject);
        }
        ready = false;
        nextTry = Time.realtimeSinceStartup + Patience;
        StoreKeys keys = BerneoxWallet.Keys;
        // While developing the ads are those that Google gives for tests: touching real ones can close the account.
        Call("prepare", keys.adMobApplication, Debug.isDebugBuild ? StoreKeys.TestRewarded : keys.rewardedAd, Host);
#endif
    }

    /// <summary>Google asks for a way back to the choices about privacy in the countries that have them.</summary>
    public static bool OffersPrivacy { get; private set; }

    public static void OpenPrivacy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        Call("privacy");
#endif
    }

    public static void Show(Action<Result> done)
    {
        if (showing != null) return;
        if (!IsReady)
        {
            done(Result.Failed);
            return;
        }
        if (!IsConnected)
        {
            TestAd.Show(done);
            return;
        }
        showing = done;
        seen = ready = false;
        AudioListener.pause = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Call("show")) Answer(Result.Failed);
#else
        Answer(Result.Failed);
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool Call(string method, params object[] values)
    {
        try
        {
            using (AndroidJavaClass bridge = new AndroidJavaClass(Bridge)) bridge.CallStatic(method, values);
            return true;
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("BERNEOX: no se pudo usar AdMob. " + error.Message);
            nextTry = Time.realtimeSinceStartup + RetryAfter;
            return false;
        }
    }
#endif

    /// <summary>Called from Java with one word.</summary>
    public void OnAd(string word)
    {
        switch (word)
        {
            case "ready":
                ready = true;
                readyAt = Time.realtimeSinceStartup;
                nextTry = 0f;
                break;
            case "none":
                ready = false;
                nextTry = Time.realtimeSinceStartup + RetryAfter;
                break;
            case "choices":
                OffersPrivacy = true;
                break;
            case "seen":
                seen = true;
                break;
            case "closed":
                Answer(seen ? Result.Seen : Result.Closed);
                break;
            default:
                Answer(Result.Failed);
                break;
        }
    }

    private static void Answer(Result result)
    {
        Action<Result> call = showing;
        showing = null;
        AudioListener.pause = false;
        call?.Invoke(result);
        Prepare();
    }
}
