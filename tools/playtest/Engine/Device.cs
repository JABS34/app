namespace UnityEngine
{
    public struct FrameTiming { public double gpuFrameTime; }
    public static class FrameTimingManager
    {
        public static void CaptureFrameTimings() { }
        public static uint GetLatestTimings(uint count, FrameTiming[] timings) => 0;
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
}
