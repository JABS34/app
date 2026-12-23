using System;
using UnityEngine;

/// <summary>
/// The Android window that asks which Google account to use. The Java side is in Assets/Editor/Android~,
/// and it only travels in the app when there is an identifier of Google (see docs/CUENTA.md).
/// </summary>
public sealed class GoogleSignIn : MonoBehaviour
{
    public enum Result { Done, Cancelled, NoAccount, Unavailable, Failed }

    private const string Bridge = "com.berneox.app.GoogleBridge";
    private const string Host = "BERNEOX Google";

    private static GoogleSignIn waiting;
    private Action<Result, string> done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => waiting = null;

    /// <param name="answer">The result, and the name to show when it went well.</param>
    public static void Ask(string clientId, Action<Result, string> answer)
    {
        // One window at a time: a second touch does not open another, but it is the one that hears the answer,
        // because the page of the first one may be closed already.
        if (waiting != null)
        {
            waiting.done = answer;
            return;
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        waiting = new GameObject(Host).AddComponent<GoogleSignIn>();
        DontDestroyOnLoad(waiting.gameObject);
        waiting.done = answer;
        try
        {
            using (AndroidJavaClass bridge = new AndroidJavaClass(Bridge)) bridge.CallStatic("ask", clientId, Host);
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("BERNEOX: no se pudo abrir la entrada con Google. " + error.Message);
            waiting.Answer(Result.Unavailable, string.Empty);
        }
#else
        answer(Result.Unavailable, string.Empty);
#endif
    }

    public static void Forget()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!BerneoxAccount.IsGoogleReady) return;
        try
        {
            using (AndroidJavaClass bridge = new AndroidJavaClass(Bridge)) bridge.CallStatic("forget");
        }
        catch (AndroidJavaException error)
        {
            Debug.LogWarning("BERNEOX: no se pudo cerrar la sesión en Android. " + error.Message);
        }
#endif
    }

    /// <summary>Called from Java with the result, a line break and the name.</summary>
    public void OnGoogleAnswer(string message)
    {
        int cut = message == null ? -1 : message.IndexOf('\n');
        string word = cut < 0 ? message : message.Substring(0, cut);
        Result result = word == "done" ? Result.Done : word == "cancelled" ? Result.Cancelled : word == "none" ? Result.NoAccount : Result.Failed;
        Answer(result, cut < 0 ? string.Empty : message.Substring(cut + 1));
    }

    private void Answer(Result result, string name)
    {
        Action<Result, string> call = done;
        done = null;
        waiting = null;
        Destroy(gameObject);
        call?.Invoke(result, name);
    }
}
