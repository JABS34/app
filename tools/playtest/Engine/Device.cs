namespace UnityEngine
{
    public struct FrameTiming { public double gpuFrameTime; }
    public static class FrameTimingManager
    {
        /// <summary>Milliseconds that the graphics chip of this phone needs for a picture. The simulator goes in steps of a thirtieth, and that is not its fault.</summary>
        public static double Drawing { get; set; } = 6;
        public static void CaptureFrameTimings() { }
        public static uint GetLatestTimings(uint count, FrameTiming[] timings) { timings[0].gpuFrameTime = Drawing; return 1; }
    }
    public static class ScalableBufferManager
    {
        public static float widthScaleFactor { get; private set; } = 1f;
        public static float heightScaleFactor { get; private set; } = 1f;
        public static void ResizeBuffers(float width, float height) { widthScaleFactor = width; heightScaleFactor = height; }
    }
}
namespace UnityEngine.Rendering
{
    public static class OnDemandRendering { public static int renderFrameInterval { get; set; } = 1; }
    public struct ScriptableRenderContext { }
    public static class RenderPipelineManager
    {
#pragma warning disable 67 // The simulator does not draw, so nobody is ever told.
        public static event System.Action<ScriptableRenderContext, Camera> beginCameraRendering;
#pragma warning restore 67
    }
}
namespace UnityEngine
{
    /// <summary>A phone in the middle, unless PLAYTEST_PHONE asks for a "plain" or a "fine" one. A session can change it too.</summary>
    public static class SystemInfo
    {
        private static readonly string Phone = System.Environment.GetEnvironmentVariable("PLAYTEST_PHONE");
        public static int systemMemorySize { get; set; } = Phone == "fine" ? 7400 : Phone == "plain" ? 1900 : 3700;
        public static int processorCount { get; set; } = 8;
        public static int graphicsShaderLevel { get; set; } = 45;
    }
    public static class QualitySettings
    {
        private static int level;
        public static string[] names { get; } = { "Mobile", "PC", "Mobile Fine" };
        public static int GetQualityLevel() => level;
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) => level = index;
    }
    public class RenderTexture : Texture
    {
        public RenderTexture(int width, int height, int depth) { }
        public void Release() { }
    }
}
namespace UnityEngine.Rendering.Universal
{
    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public bool renderShadows { get; set; } = true;
        public bool renderPostProcessing { get; set; }
    }
    public static class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) =>
            camera.TryGetComponent(out UniversalAdditionalCameraData data) ? data : camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
    }
}
