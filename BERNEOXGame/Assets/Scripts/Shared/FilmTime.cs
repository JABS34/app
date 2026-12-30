#if BERNEOX_FILM && UNITY_EDITOR
using UnityEngine;

// Only while the film of the app is made (see Editor/BerneoxFilm.cs). A picture may take much longer to be drawn and saved
// than it lasts in the film. Unity holds back the time of the game for that, and not the real one, by which the pages move.
// These take the place of the ones of Unity in every script of the app, with nothing to change in any of them.

public static class Time
{
    /// <summary>Seconds of film, when there is one.</summary>
    public static double? Film;
    public static float FilmStep;

    public static float unscaledTime => Film.HasValue ? (float)Film.Value : UnityEngine.Time.unscaledTime;
    public static float unscaledDeltaTime => Film.HasValue ? FilmStep : UnityEngine.Time.unscaledDeltaTime;
    public static float realtimeSinceStartup => Film.HasValue ? (float)Film.Value : UnityEngine.Time.realtimeSinceStartup;
    public static double realtimeSinceStartupAsDouble => Film ?? UnityEngine.Time.realtimeSinceStartupAsDouble;

    public static float time => UnityEngine.Time.time;
    public static float deltaTime => UnityEngine.Time.deltaTime;
    public static int frameCount => UnityEngine.Time.frameCount;
    public static float timeScale { get => UnityEngine.Time.timeScale; set => UnityEngine.Time.timeScale = value; }
}

public sealed class WaitForSecondsRealtime : CustomYieldInstruction
{
    private readonly float until;
    public WaitForSecondsRealtime(float seconds) => until = Time.unscaledTime + seconds;
    public override bool keepWaiting => Time.unscaledTime < until;
}
#endif
