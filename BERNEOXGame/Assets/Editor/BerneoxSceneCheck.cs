using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays each scene for a few seconds, enters as a guest, starts its game, writes down every error and keeps two pictures of each one.
/// From a terminal, without -quit because it leaves by itself:
/// Unity -batchmode -projectPath BERNEOXGame -executeMethod BerneoxSceneCheck.Run
/// It sees whether the scenes open and how they look on this computer. It does not measure the speed of a phone.
/// </summary>
public static class BerneoxSceneCheck
{
    /// <summary>Beside Assets, in a folder that git leaves out.</summary>
    public const string Output = "Builds/escenas/";
    private const string Running = "BERNEOX.SceneCheck";
    private const float BeforeStart = 9f, AfterStart = 8f;

    private static readonly List<string> Problems = new List<string>();
    private static int scene = -1, shots;
    private static float since;
    private static RenderTexture screen;

    [MenuItem("BERNEOX/Comprobar las escenas")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(Scenes[0]);
        Problems.Clear();
        foreach (string picture in BerneoxAssetImport.BadPictures()) Problems.Add("import: " + picture + " is not a flat picture");
        scene = -1;
        // This project keeps what is static when the game begins. If that ever changes, the session remembers to go on.
        SessionState.SetBool(Running, true);
        GoOn();
        EditorApplication.isPlaying = true;
    }

    private static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

    [InitializeOnLoadMethod]
    private static void GoOn()
    {
        if (!SessionState.GetBool(Running, false)) return;
        Application.logMessageReceived += Listen;
        EditorApplication.update += Step;
    }

    private static void Listen(string text, string trace, LogType type)
    {
        // The search box of the Editor makes its own list while this runs, and sometimes it trips.
        if (type == LogType.Log || type == LogType.Warning || trace.Contains("UnityEditor.Search")) return;
        Problems.Add((scene < 0 ? "start" : Name) + ": " + text + "\n" + trace);
    }

    private static string Name => Path.GetFileNameWithoutExtension(Scenes[scene]);

    private static void Step()
    {
        if (!EditorApplication.isPlaying) return;
        if (scene < 0) Open(0);
        float passed = Time.realtimeSinceStartup - since;
        Look();
        if (shots == 0 && passed > BeforeStart)
        {
            Keep("1");
            Button start = Object.FindObjectsByType<Button>().FirstOrDefault(b => b.IsInteractable() && b.GetComponentsInChildren<Text>().Any(t => t.text == "Empezar" || t.text == "Entrar como invitado"));
            if (start != null) start.onClick.Invoke();
        }
        else if (shots == 1 && passed > BeforeStart + AfterStart)
        {
            Keep("2");
            if (scene + 1 < Scenes.Length) Open(scene + 1);
            else Finish();
        }
    }

    private static void Open(int next)
    {
        scene = next;
        shots = 0;
        since = Time.realtimeSinceStartup;
        if (next > 0) SceneManager.LoadScene(Name);
    }

    /// <summary>Without a window nothing reaches the screen, so the camera and the canvases draw on a picture of the size of a phone.</summary>
    private static void Look()
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        bool wide = Name == "ZombiePrototype";
        int width = wide ? 1600 : 720, height = wide ? 720 : 1600;
        if (screen == null || screen.width != width)
        {
            camera.targetTexture = null;
            screen = new RenderTexture(width, height, 24);
        }
        if (camera.targetTexture != screen) camera.targetTexture = screen;
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + 0.05f;
        }
    }

    private static void Keep(string moment)
    {
        shots++;
        if (Camera.main == null || screen == null)
        {
            Problems.Add(Name + ": there is no main camera");
            return;
        }
        Camera.main.Render();
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = screen;
        Texture2D picture = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0f, 0f, screen.width, screen.height), 0, 0);
        RenderTexture.active = before;
        File.WriteAllBytes(Output + Name + "_" + moment + ".png", picture.EncodeToPNG());
        Object.Destroy(picture);
    }

    private static void Finish()
    {
        SessionState.SetBool(Running, false);
        EditorApplication.update -= Step;
        Application.logMessageReceived -= Listen;
        File.WriteAllLines(Output + "problemas.txt", Problems.Distinct());
        Debug.Log("BERNEOX: " + Scenes.Length + " scenes opened, " + Problems.Distinct().Count() + " different errors. Pictures in " + Path.GetFullPath(Output));
        if (Application.isBatchMode) EditorApplication.Exit(Problems.Count == 0 ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
}
