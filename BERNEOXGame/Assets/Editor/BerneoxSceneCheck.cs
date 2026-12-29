using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays each scene for a few seconds, enters as a guest, starts its game, writes down every error and keeps pictures of each one.
/// From the home it also goes into a game with its button, as a player would.
/// From a terminal, without -quit because it leaves by itself:
/// Unity -batchmode -projectPath BERNEOXGame -executeMethod BerneoxSceneCheck.Run
/// It sees whether the scenes open and how they look on this computer. It does not measure the speed of a phone.
/// </summary>
public static class BerneoxSceneCheck
{
    /// <summary>Beside Assets, in a folder that git leaves out.</summary>
    public const string Output = "Builds/escenas/";
    private const string Running = "BERNEOX.SceneCheck";
    /// <summary>What a scene may take to show the button that starts it, and what is waited once it is there. The forest has none and starts by itself.</summary>
    private const float Patience = 30f, Settle = 2.5f, AfterStart = 9f;
    private static readonly string[] Starts = { "Empezar", "Entrar como invitado", "Seguir como invitado" };

    private static readonly List<string> Problems = new List<string>();
    private static int scene = -1, shots;
    /// <summary>When the scene opened, when its button was seen, and when something was last pressed.</summary>
    private static float since, seen, pressed;
    private static RenderTexture screen;

    [MenuItem("BERNEOX/Comprobar las escenas")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(Scenes[0]);
        Problems.Clear();
        foreach (string picture in BerneoxAssetImport.BadPictures()) Problems.Add("import: " + picture + " is not a flat picture");
        // Since Unity 6 a drawing of our own does not bring by itself the component that paints it, and it is simply not seen.
        foreach (System.Type drawing in TypeCache.GetTypesDerivedFrom<Graphic>().Where(t => !t.IsAbstract && t.Assembly == typeof(BerneoxUi).Assembly))
            if (!drawing.GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>().Any(r => r.m_Type0 == typeof(CanvasRenderer))) Problems.Add("drawing: " + drawing.Name + " does not ask for a CanvasRenderer");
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
        float now = Time.realtimeSinceStartup;
        Look();
        if (shots == 0)
        {
            Button start = Find(Starts);
            if (start != null && seen < 0f) seen = now;
            if (now - since < Patience && (start == null || now - seen < Settle)) return;
            Keep();
            Press(start);
        }
        else if (shots == 1 && now - pressed > AfterStart)
        {
            // The welcome gift is in front of everything the first time.
            Button gift = scene == 0 ? Find("Recoger") : null;
            if (gift != null) { Press(gift); return; }
            Keep();
            Button play = scene == 0 ? Find("Jugar") : null;
            if (play != null) { Press(play); return; }
            if (scene == 0) Problems.Add(Name + ": there is no button to play");
            Next();
        }
        else if (shots == 2 && now - pressed > AfterStart)
        {
            // Zombie Survival asks first: the story begins in the city, which no scene shows by itself.
            Button story = FindBeginning("Empezar la historia", "Continuar capítulo", "Repetir el final");
            Button gift = story == null ? Find("Recoger") : null;
            if (gift != null) { Press(gift); shots = 1; return; }
            if (story == null && now - pressed < Patience) return;
            if (story == null) Problems.Add(Name + ": the page of the story does not open");
            Keep();
            if (story != null) Press(story); else Next();
        }
        else if (shots == 3 && now - pressed > AfterStart)
        {
            bool left = SceneManager.GetActiveScene().name != Name;
            if (!left && now - pressed < Patience) return;
            if (left && now - pressed < AfterStart * 2f) return;
            if (!left) Problems.Add(Name + ": its button to play opens nothing");
            Keep();
            Next();
        }
    }

    private static Button Find(params string[] words) =>
        Object.FindObjectsByType<Button>().FirstOrDefault(b => b.IsInteractable() && b.GetComponentsInChildren<Text>().Any(t => words.Contains(t.text)));

    private static Button FindBeginning(params string[] words) =>
        Object.FindObjectsByType<Button>().FirstOrDefault(b => b.IsInteractable() && b.GetComponentsInChildren<Text>().Any(t => words.Any(t.text.StartsWith)));

    private static void Press(Button button)
    {
        pressed = Time.realtimeSinceStartup;
        if (button != null) button.onClick.Invoke();
    }

    private static void Next()
    {
        if (scene + 1 < Scenes.Length) Open(scene + 1);
        else Finish();
    }

    private static void Open(int next)
    {
        scene = next;
        shots = 0;
        seen = -1f;
        since = Time.realtimeSinceStartup;
        if (next > 0) SceneManager.LoadScene(Name);
    }

    /// <summary>Without a window nothing reaches the screen, so the camera and the canvases draw on a picture of the size of a phone.</summary>
    private static void Look()
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        bool wide = SceneManager.GetActiveScene().name == "ZombiePrototype";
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

    private static void Keep()
    {
        shots++;
        if (Camera.main == null || screen == null)
        {
            Problems.Add(Name + ": there is no main camera");
            return;
        }
        // The home turns its camera off behind a page that covers it, and here the page is seen through that same camera.
        Camera camera = Camera.main;
        int layers = camera.cullingMask;
        camera.cullingMask = ~0;
        camera.Render();
        camera.cullingMask = layers;
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = screen;
        Texture2D picture = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0f, 0f, screen.width, screen.height), 0, 0);
        RenderTexture.active = before;
        File.WriteAllBytes(Output + Name + "_" + shots + ".png", picture.EncodeToPNG());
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
