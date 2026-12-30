#if BERNEOX_FILM
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Berneox.Device;
using Berneox.Duels;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.LowLevel;
using UnityEngine.Networking;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Films the whole app: <see cref="BerneoxFilmScript"/> plays it, and this draws a phone with what is seen in it, picture by
/// picture, with its sound. It is the real app inside the Editor: it says nothing of the speed of a phone.
/// Before, a file Assets/csc.rsp with the line -define:BERNEOX_FILM; delete it afterwards. Then, from a terminal and without -quit:
/// Unity -batchmode -projectPath BERNEOXGame -executeMethod BerneoxFilm.Run [-partes inicio,horda]
/// What the player had saved on this computer is put aside, and comes back at the end.
/// </summary>
public static class BerneoxFilm
{
    /// <summary>Beside Assets, in a folder that git leaves out.</summary>
    public const string Output = "Builds/video/";
    private const string Aside = Output + "guardado.json";
    private const int Width = 1920, Height = 1080, Rate = 30, Layer = 31, Interface = 5, Fades = 8, ThumbEvery = 4 * Rate;
    private const float Edge = 13f;

    private static readonly StringBuilder Said = new StringBuilder();
    private static readonly List<Texture2D> Thumbs = new List<Texture2D>();
    private static BerneoxFilmPlayer player;
    private static BerneoxFilmScript script;
    private static Stage stage;
    private static MediaEncoder encoder;
    private static Texture2D picture;
    private static bool isHooked, isOver;
    private static int filmed, passed, waited;
    private static double began, beaten;
    private static float loud;

    [MenuItem("BERNEOX/Grabar el video")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Output);
        PutAside();
        PlayerPrefs.SetInt("berneox.picture.chosen", (int)PictureDetail.Full);
        // The first time that something is seen, whoever watches waits for its colours instead of seeing it without them.
        ShaderUtil.allowAsyncCompilation = false;
        PlayModeWindow.SetCustomRenderingResolution(922, 1998, "BERNEOX");
        EditorSceneManager.OpenScene(EditorBuildSettings.scenes.First(s => s.enabled).path);
        Application.logMessageReceived += Listen;
        EditorApplication.update += Watch;
        EditorApplication.isPlaying = true;
    }

    private static void Listen(string text, string trace, LogType type)
    {
        if (type == LogType.Log || type == LogType.Warning || trace.Contains("UnityEditor.Search")) return;
        Say("ERROR " + text + "\n" + trace);
    }

    private static void Say(string text)
    {
        Said.AppendLine($"{filmed / (float)Rate,6:0.0} s  {text}");
        File.WriteAllText(Output + "guion.txt", Said.ToString());
    }

    private static void Watch()
    {
        if (isOver) { Finish(); return; }
        if (!EditorApplication.isPlaying || isHooked) return;
        isHooked = true;
        UnityEngine.Time.captureFramerate = Rate;
        Time.FilmStep = 1f / Rate;
        Time.Film = UnityEngine.Time.unscaledTime;
        // After everything has moved and the pages have been laid out, and before the next frame.
        PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
        for (int i = 0; i < loop.subSystemList.Length; i++)
            if (loop.subSystemList[i].type == typeof(PostLateUpdate))
                loop.subSystemList[i].subSystemList = loop.subSystemList[i].subSystemList.Append(new PlayerLoopSystem { type = typeof(BerneoxFilm), updateDelegate = Frame }).ToArray();
        PlayerLoop.SetPlayerLoop(loop);
    }

    private static void Frame()
    {
        if (isOver || !EditorApplication.isPlaying) return;
        try
        {
            if (stage == null)
            {
                if (Camera.main == null) return;
                stage = new Stage();
                stage.Prepare();
            }
            if (player == null)
            {
                Time.Film += 1.0 / Rate;
                if (++waited < 4) return;
                Begin();
            }
            stage.Draw(passed++);
            Keep();
            Time.Film += 1.0 / Rate;
            double now = EditorApplication.timeSinceStartup;
            script.Beat(Mathf.Clamp((float)(now - beaten), BerneoxFilmScript.Frame, 1f));
            beaten = now;
            if (player.Step()) return;
            stage.Cut();
            while (stage.Level > 0f) { stage.Draw(1); Keep(); }
            Say("el guion ha llegado al final");
        }
        catch (Exception error)
        {
            Say("SE DETIENE: " + error);
        }
        isOver = true;
    }

    private static void Begin()
    {
        string[] words = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(words, "-partes");
        string parts = at >= 0 && at + 1 < words.Length ? words[at + 1] : BerneoxFilmScript.Everything;
        began = beaten = EditorApplication.timeSinceStartup;
        string seen = stage.Try();
        script = new BerneoxFilmScript(stage);
        player = new BerneoxFilmPlayer(script.Play(parts));
        AudioRenderer.Start();
        var track = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 2 * Rate, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
        {
            frameRate = new MediaRational(Rate), width = Width, height = Height, targetBitRate = 9000000
        };
        var sound = new AudioTrackAttributes { sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = 2, language = "es" };
        encoder = new MediaEncoder(Output + (at >= 0 ? "BERNEOX-" + parts.Split(',')[0] : "BERNEOX") + ".mp4", track, sound);
        picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        Say("se graban: " + parts + ", con " + SystemInfo.graphicsDeviceName + "; " + seen);
    }

    /// <summary>The sound has to be taken in every frame, even when it is not kept: it is what makes it go on.</summary>
    private static void Keep()
    {
        int count = AudioRenderer.GetSampleCountForCaptureFrame();
        using (var sound = new NativeArray<float>(count * 2, Allocator.TempJob))
        {
            AudioRenderer.Render(sound);
            if (!stage.IsKept) return;
            NativeArray<float> samples = sound;
            for (int i = 0; i < count; i++)
            {
                float level = Mathf.Lerp(stage.LevelBefore, stage.Level, i / (float)count);
                samples[i * 2] *= level;
                samples[i * 2 + 1] *= level;
                loud = Mathf.Max(loud, Mathf.Abs(samples[i * 2]));
            }
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = stage.Film;
            picture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            if (filmed % ThumbEvery == ThumbEvery / 2) KeepThumb();
            RenderTexture.active = before;
            encoder.AddFrame(picture);
            encoder.AddSamples(samples);
        }
        filmed++;
    }

    // ---- Small pictures, to look at the whole film at once -----------------------------------

    private static void KeepThumb()
    {
        RenderTexture small = RenderTexture.GetTemporary(480, 270, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(stage.Film, small);
        RenderTexture.active = small;
        Texture2D thumb = new Texture2D(480, 270, TextureFormat.RGB24, false);
        thumb.ReadPixels(new Rect(0f, 0f, 480f, 270f), 0, 0);
        Thumbs.Add(thumb);
        RenderTexture.ReleaseTemporary(small);
        if (Thumbs.Count % 20 == 0) KeepSheet(Thumbs.Count / 20 - 1);
    }

    private static void KeepSheet(int index)
    {
        Texture2D[] some = Thumbs.Skip(index * 20).Take(20).ToArray();
        if (some.Length == 0) return;
        Texture2D sheet = new Texture2D(4 * 480, 5 * 270, TextureFormat.RGB24, false);
        for (int i = 0; i < some.Length; i++) sheet.SetPixels32(i % 4 * 480, (4 - i / 4) * 270, 480, 270, some[i].GetPixels32());
        File.WriteAllBytes(Output + "hoja_" + (index + 1) + ".png", sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
    }

    private static void Finish()
    {
        EditorApplication.update -= Watch;
        Application.logMessageReceived -= Listen;
        encoder?.Dispose();
        AudioRenderer.Stop();
        if (Thumbs.Count > 0) KeepSheet((Thumbs.Count - 1) / 20);
        BringBack();
        Say($"{filmed} imágenes en {(EditorApplication.timeSinceStartup - began) / 60.0:0.0} minutos, el sonido llega a {loud:0.00}");
        if (Application.isBatchMode) EditorApplication.Exit(Said.ToString().Contains("SE DETIENE") ? 1 : 0);
        else EditorApplication.isPlaying = false;
    }

    // ---- What was saved ----------------------------------------------------------------------

    [Serializable] private sealed class Saved { public List<Entry> entries = new List<Entry>(); }
    [Serializable] private sealed class Entry { public string key, text; public int number; public float share; public int kind; }

    /// <summary>Every name that the app keeps something under, as its scripts write them.</summary>
    private static IEnumerable<string> Keys() => Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories)
        .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\"(berneox\\.[a-zA-Z.]+)\"").Cast<Match>()).Select(m => m.Groups[1].Value).Distinct();

    private static void PutAside()
    {
        // The last time did not get to the end: what is saved now is of the film.
        if (File.Exists(Aside)) BringBack();
        const string Nothing = "\u0001";
        Saved saved = new Saved();
        foreach (string key in Keys().Where(PlayerPrefs.HasKey))
        {
            Entry entry = new Entry { key = key, text = PlayerPrefs.GetString(key, Nothing) };
            if (entry.text == Nothing) entry.kind = PlayerPrefs.GetInt(key, int.MinValue) != int.MinValue ? 1 : 2;
            if (entry.kind == 1) entry.number = PlayerPrefs.GetInt(key);
            if (entry.kind == 2) entry.share = PlayerPrefs.GetFloat(key);
            saved.entries.Add(entry);
        }
        File.WriteAllText(Aside, JsonUtility.ToJson(saved));
        foreach (string key in Keys()) PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }

    private static void BringBack()
    {
        Saved saved = JsonUtility.FromJson<Saved>(File.ReadAllText(Aside));
        foreach (string key in Keys()) PlayerPrefs.DeleteKey(key);
        foreach (Entry entry in saved.entries)
            if (entry.kind == 0) PlayerPrefs.SetString(entry.key, entry.text);
            else if (entry.kind == 1) PlayerPrefs.SetInt(entry.key, entry.number);
            else PlayerPrefs.SetFloat(entry.key, entry.share);
        PlayerPrefs.Save();
        File.Delete(Aside);
    }

    // ---- The phone and what surrounds it -----------------------------------------------------

    private sealed class Stage : BerneoxFilmStage
    {
        private static readonly FieldInfo Pace = typeof(FramePace).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static),
            Scenery = typeof(FramePace).GetField("hasScenery", BindingFlags.NonPublic | BindingFlags.Instance);

        public RenderTexture Film { get; }
        public float Level { get; private set; }
        public float LevelBefore { get; private set; }
        public bool IsKept { get; private set; }

        private readonly Camera pages, outside;
        private readonly RawImage glass;
        private readonly RawImage around;
        private readonly Image shade;
        private readonly Text title, line, foot;
        private readonly Texture2D standing, lying;
        private readonly RawImage[] rings = new RawImage[8];
        private readonly Dictionary<int, PointerEventData> fingers = new Dictionary<int, PointerEventData>();
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private RenderTexture phone;
        private Rect place;
        private bool isLying, isRolling;
        // The pages go over the picture of the game in the same turn, or in one of their own when that does not work.
        private bool isStacked = true;
        private int spoken;

        public override Vector2 Size => new Vector2(phone.width, phone.height);

        public Stage()
        {
            Film = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            pages = NewCamera("Film Pages", 1 << Interface);
            pages.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
            // One that is off is left out of what the camera of the game draws. And when it is asked to draw by hand, Unity
            // only brings the canvases of the camera that is asked, and not the ones of those that go over it.
            pages.enabled = true;
            RenderPipelineManager.beginCameraRendering += (context, camera) => { if (camera == pages && isStacked) ScriptableRenderContext.EmitGeometryForCamera(camera); };
            outside = NewCamera("Film Camera", 1 << Layer);
            outside.clearFlags = CameraClearFlags.SolidColor;
            outside.backgroundColor = Color.black;
            outside.targetTexture = Film;
            outside.orthographicSize = Height * 0.5f;
            outside.transform.position = new Vector3(20000f, 0f, -100f);

            GameObject host = new GameObject("Film", typeof(RectTransform), typeof(Canvas)) { layer = Layer };
            Object.DontDestroyOnLoad(host);
            Canvas canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = outside;
            canvas.planeDistance = 100f;
            glass = NewPicture(host.transform, "Glass", null);
            shade = BerneoxUi.CreateImage(host.transform, "Shade", null, Color.black);
            shade.raycastTarget = false;
            for (int i = 0; i < rings.Length; i++) rings[i] = NewPicture(host.transform, "Finger", Ring());
            around = NewPicture(host.transform, "Around", null);
            Put(around.rectTransform, new Rect(0f, 0f, Width, Height));
            title = NewText(host.transform, 76, BerneoxPalette.Mist, UiWeight.Display);
            line = NewText(host.transform, 38, BerneoxPalette.Dim, UiWeight.Regular);
            foot = NewText(host.transform, 26, BerneoxPalette.Dim.WithAlpha(0.6f), UiWeight.Regular);
            foot.text = "La app de verdad, grabada dentro de Unity en una computadora";
            standing = Surround(new Rect(1190f, 34f, 467f, 1012f));
            lying = Surround(new Rect(80f, 48f, 1760f, 792f));
            Turn(false);
        }

        private static Camera NewCamera(string name, int layers)
        {
            Camera camera = new GameObject(name).AddComponent<Camera>();
            Object.DontDestroyOnLoad(camera.gameObject);
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 400f;
            camera.cullingMask = layers;
            UniversalAdditionalCameraData extra = camera.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = false;
            extra.renderShadows = false;
            return camera;
        }

        private static RawImage NewPicture(Transform parent, string name, Texture shown)
        {
            RawImage image = BerneoxUi.CreateRect(parent, name).gameObject.AddComponent<RawImage>();
            image.texture = shown;
            image.raycastTarget = false;
            return image;
        }

        private static Text NewText(Transform parent, int size, Color color, UiWeight weight)
        {
            Text text = BerneoxUi.CreateText(parent, "Words", string.Empty, size, color, TextAnchor.UpperLeft, weight);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>From the corner below and to the left.</summary>
        private static void Put(RectTransform rect, Rect at)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = at.position;
            rect.sizeDelta = at.size;
        }

        /// <summary>The night around the phone, its edge, and a hole with round corners through which its picture is seen.</summary>
        private static Texture2D Surround(Rect hole)
        {
            const float Corner = 40f, Body = 12f;
            Color night = BerneoxPalette.Night, warm = Color.Lerp(BerneoxPalette.Night, BerneoxPalette.Flame, 0.2f), edge = BerneoxPalette.Hex(0x0B0908), rim = BerneoxPalette.Selected;
            var pixels = new Color32[Width * Height];
            Vector2 middle = hole.center, half = hole.size * 0.5f;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    Vector2 from = new Vector2(Mathf.Abs(x + 0.5f - middle.x), Mathf.Abs(y + 0.5f - middle.y)) - half + new Vector2(Corner, Corner);
                    float away = new Vector2(Mathf.Max(from.x, 0f), Mathf.Max(from.y, 0f)).magnitude + Mathf.Min(Mathf.Max(from.x, from.y), 0f) - Corner;
                    float glow = Mathf.Exp(-Mathf.Max(0f, away - Body) / 210f);
                    Color color = Color.Lerp(night, warm, glow);
                    color = Color.Lerp(color, rim, Mathf.Clamp01(Body + 2f - away));
                    color = Color.Lerp(color, edge, Mathf.Clamp01(Body - away));
                    // A little noise, so that so slow a change of colour does not end up in bands.
                    float grain = (Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.547f, 1f) - 0.5f) / 170f;
                    color.r += grain; color.g += grain; color.b += grain;
                    color.a = Mathf.Clamp01(away + 0.5f);
                    pixels[y * Width + x] = color;
                }
            return NewTexture(Width, Height, pixels);
        }

        private static Texture2D Ring()
        {
            const int Side = 96;
            var pixels = new Color32[Side * Side];
            for (int i = 0; i < pixels.Length; i++)
            {
                float away = new Vector2(i % Side + 0.5f - Side * 0.5f, i / Side + 0.5f - Side * 0.5f).magnitude;
                float line = Mathf.Clamp01(3f - Mathf.Abs(away - 42f)), inside = Mathf.Clamp01(43f - away) * 0.32f;
                pixels[i] = new Color(1f, 0.94f, 0.8f, Mathf.Max(line * 0.95f, inside));
            }
            return NewTexture(Side, Side, pixels);
        }

        private static Texture2D NewTexture(int width, int height, Color32[] pixels)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        // ---- What the script asks for ----

        public override void Turn(bool lie)
        {
            if (phone != null && lie == isLying) return;
            isLying = lie;
            foreach (int finger in fingers.Keys.ToArray()) Lift(finger);
            RenderTexture before = phone;
            phone = lie ? new RenderTexture(1760, 792, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : new RenderTexture(922, 1998, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            phone.filterMode = FilterMode.Bilinear;
            PlayModeWindow.SetCustomRenderingResolution((uint)phone.width, (uint)phone.height, "BERNEOX");
            if (Camera.main != null) Camera.main.targetTexture = phone;
            pages.targetTexture = phone;
            pages.orthographicSize = phone.height * 0.5f;
            pages.transform.position = new Vector3(phone.width * 0.5f, phone.height * 0.5f, -100f);
            place = lie ? new Rect(80f, 48f, 1760f, 792f) : new Rect(1190f, 34f, 467f, 1012f);
            glass.texture = phone;
            Put(glass.rectTransform, place);
            Put(shade.rectTransform, place);
            around.texture = lie ? lying : standing;
            title.fontSize = lie ? 60 : 84;
            line.fontSize = lie ? 34 : 42;
            Put(title.rectTransform, lie ? new Rect(96f, 938f, 1728f, 90f) : new Rect(130f, 560f, 920f, 200f));
            Put(line.rectTransform, lie ? new Rect(96f, 876f, 1728f, 56f) : new Rect(130f, 390f, 860f, 150f));
            Put(foot.rectTransform, lie ? new Rect(1000f, 966f, 840f, 40f) : new Rect(130f, 48f, 960f, 40f));
            title.alignment = TextAnchor.LowerLeft;
            foot.alignment = lie ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
            line.alignment = TextAnchor.UpperLeft;
            if (before != null) before.Release();
        }

        public override void Roll(string says, string more)
        {
            if (!isRolling) Level = LevelBefore = 0f;
            isRolling = true;
            title.text = says;
            line.text = more;
            spoken = 0;
            Say(says + ": " + more);
        }

        public override void Cut() => isRolling = false;
        public override void Note(string text) => Say("    " + text);
        public override bool IsDown(int finger) => fingers.ContainsKey(finger);
        public override Vector2 Middle(RectTransform control) => control.TransformPoint(control.rect.center);

        public override string Press(int finger, Vector2 at)
        {
            if (fingers.ContainsKey(finger)) Lift(finger);
            PointerEventData data = new PointerEventData(EventSystem.current) { pointerId = finger, position = at, pressPosition = at, button = PointerEventData.InputButton.Left, eligibleForClick = true, useDragThreshold = true, clickCount = 1 };
            fingers[finger] = data;
            RaycastResult hit = Hit(data);
            data.pointerCurrentRaycast = data.pointerPressRaycast = hit;
            if (hit.gameObject == null) return null;
            data.pointerEnter = hit.gameObject;
            data.rawPointerPress = hit.gameObject;
            data.pointerPress = ExecuteEvents.ExecuteHierarchy(hit.gameObject, data, ExecuteEvents.pointerDownHandler) ?? ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);
            data.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject);
            if (data.pointerDrag != null) ExecuteEvents.Execute(data.pointerDrag, data, ExecuteEvents.initializePotentialDrag);
            return hit.gameObject.name;
        }

        private RaycastResult Hit(PointerEventData data)
        {
            hits.Clear();
            if (EventSystem.current != null) EventSystem.current.RaycastAll(data, hits);
            return hits.Count > 0 ? hits[0] : default;
        }

        public override void Move(int finger, Vector2 at)
        {
            PointerEventData data = fingers[finger];
            data.delta = at - data.position;
            data.position = at;
            data.pointerCurrentRaycast = Hit(data);
            if (data.pointerDrag == null || data.delta == Vector2.zero) return;
            if (!data.dragging && (!data.useDragThreshold || (at - data.pressPosition).sqrMagnitude >= 100f))
            {
                ExecuteEvents.Execute(data.pointerDrag, data, ExecuteEvents.beginDragHandler);
                data.dragging = true;
                if (data.pointerPress != null && data.pointerPress != data.pointerDrag)
                {
                    ExecuteEvents.Execute(data.pointerPress, data, ExecuteEvents.pointerUpHandler);
                    data.pointerPress = null;
                    data.eligibleForClick = false;
                }
            }
            if (data.dragging) ExecuteEvents.Execute(data.pointerDrag, data, ExecuteEvents.dragHandler);
        }

        public override void Lift(int finger)
        {
            if (!fingers.TryGetValue(finger, out PointerEventData data)) return;
            fingers.Remove(finger);
            data.delta = Vector2.zero;
            GameObject over = Hit(data).gameObject;
            if (data.pointerPress != null) ExecuteEvents.Execute(data.pointerPress, data, ExecuteEvents.pointerUpHandler);
            GameObject click = data.rawPointerPress == null ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(data.rawPointerPress);
            if (data.eligibleForClick && click != null && over != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(over) == click) ExecuteEvents.Execute(click, data, ExecuteEvents.pointerClickHandler);
            if (data.dragging && data.pointerDrag != null) ExecuteEvents.Execute(data.pointerDrag, data, ExecuteEvents.endDragHandler);
        }

        public override void Send(DuelCall call, Action<DuelAnswer> answer)
        {
            UnityWebRequest request = new UnityWebRequest(BerneoxWallet.Keys.duels, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(call))) { contentType = "application/json" },
                downloadHandler = new DownloadHandlerBuffer(), timeout = 15, redirectLimit = 0
            };
            if (!string.IsNullOrEmpty(BerneoxWallet.Keys.duelsKey)) request.SetRequestHeader("apikey", BerneoxWallet.Keys.duelsKey);
            request.SendWebRequest().completed += _ =>
            {
                bool heard = request.result == UnityWebRequest.Result.Success || request.result == UnityWebRequest.Result.ProtocolError;
                if (request.result != UnityWebRequest.Result.Success) Say("    la sala contesta " + request.responseCode + " " + request.error);
                DuelAnswer said = null;
                try { if (heard) said = JsonUtility.FromJson<DuelAnswer>(request.downloadHandler.text); } catch (ArgumentException) { }
                request.Dispose();
                answer(said);
            };
        }

        // ---- Every frame ----

        public void Draw(int frame)
        {
            LevelBefore = Level;
            Level = Mathf.MoveTowards(Level, isRolling ? 1f : 0f, 1f / Fades);
            IsKept = isRolling || LevelBefore > 0f;
            Arrange();
            // While it goes dark the last picture stays: by then the script is already preparing the next one.
            if (isRolling || !IsKept && frame % 6 == 0) DrawPhone();
            if (!IsKept) return;
            shade.color = new Color(0f, 0f, 0f, 1f - Level);
            float words = Mathf.Clamp01(++spoken / 9f);
            title.color = BerneoxPalette.Mist.WithAlpha(words);
            line.color = BerneoxPalette.Dim.WithAlpha(words);
            int used = 0;
            if (isRolling)
                foreach (PointerEventData data in fingers.Values)
                {
                    if (used >= rings.Length) break;
                    float side = isLying ? 92f : 58f;
                    Vector2 at = place.position + Vector2.Scale(data.position, new Vector2(place.width / phone.width, place.height / phone.height));
                    rings[used].enabled = true;
                    Put(rings[used++].rectTransform, new Rect(at.x - side * 0.5f, at.y - side * 0.5f, side, side));
                }
            for (; used < rings.Length; used++) rings[used].enabled = false;
            Canvas.ForceUpdateCanvases();
            outside.Render();
        }

        /// <summary>Without a window, the pages are painted by a camera whose metres are the pixels of the phone.</summary>
        private void Arrange()
        {
            bool isNew = false;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (canvas.gameObject.layer == Layer) continue;
                if (canvas.gameObject.layer != Interface) canvas.gameObject.layer = Interface;
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = pages;
                canvas.planeDistance = 100f;
                isNew = true;
            }
            if (isNew) Canvas.ForceUpdateCanvases();
            Camera eye = Camera.main;
            if (eye != null)
            {
                if (eye.targetTexture != phone) eye.targetTexture = phone;
                UniversalAdditionalCameraData extra = eye.GetUniversalAdditionalCameraData();
                if (isStacked && !extra.cameraStack.Contains(pages)) extra.cameraStack.Add(pages);
                PictureLook.Dress(eye);
            }
            // It would think that this phone does not keep up, and take away what makes it pretty.
            object pace = Pace.GetValue(null);
            if (pace != null) Scenery.SetValue(pace, false);
        }

        private void DrawPhone()
        {
            Camera eye = Camera.main;
            if (eye == null) return;
            foreach (Camera other in Camera.allCameras) if (other != eye && other.targetTexture != null && other.targetTexture != phone) other.Render();
            int layers = eye.cullingMask;
            eye.cullingMask = layers & ~(1 << Interface | 1 << Layer);
            eye.Render();
            eye.cullingMask = layers;
            if (!isStacked) pages.Render();
        }

        private RectTransform sheet;

        /// <summary>A page that covers half of the phone in white, to see it with <see cref="Try"/> some frames later.</summary>
        public void Prepare()
        {
            sheet = BerneoxUi.CreateCanvas("Film Test", new Vector2(1080f, 1920f), 30000, false);
            Image white = BerneoxUi.CreateImage(sheet, "White", null, Color.white);
            white.rectTransform.anchorMin = Vector2.zero;
            white.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            white.rectTransform.offsetMin = white.rectTransform.offsetMax = Vector2.zero;
            Arrange();
        }

        /// <summary>It has to be seen, and what is beside it too. Better to know it now than after filming everything.</summary>
        public string Try()
        {
            Camera eye = Camera.main;
            CameraClearFlags flags = eye.clearFlags;
            Color back = eye.backgroundColor;
            int layers = eye.cullingMask;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0f, 0.5f, 0f);
            eye.cullingMask = 0;
            string said = null;
            foreach (bool over in new[] { true, false })
            {
                isStacked = over;
                if (!over)
                {
                    eye.GetUniversalAdditionalCameraData().cameraStack.Remove(pages);
                    pages.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Base;
                    pages.clearFlags = CameraClearFlags.Nothing;
                    pages.enabled = false;
                }
                Arrange();
                DrawPhone();
                Color32 page = Look(phone.width / 4), beside = Look(phone.width * 3 / 4);
                said += (over ? "los menús encima: " : ", aparte: ") + page + " " + beside;
                if (page.r > 200 && beside.g > 40 && beside.r < 90) { said += " bien"; break; }
                if (!over) throw new InvalidOperationException("Los menús no se ven: " + said);
            }
            eye.clearFlags = flags;
            eye.backgroundColor = back;
            eye.cullingMask = layers;
            Object.DestroyImmediate(sheet.gameObject);
            return said;
        }

        private Color32 Look(int x)
        {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = phone;
            Texture2D dot = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            dot.ReadPixels(new Rect(x, phone.height / 2, 1f, 1f), 0, 0);
            RenderTexture.active = before;
            Color32 color = dot.GetPixels32()[0];
            Object.DestroyImmediate(dot);
            return color;
        }
    }
}
#endif
