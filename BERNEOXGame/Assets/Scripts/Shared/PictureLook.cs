using System;
using Berneox.Device;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Turns the detail of the picture on and off, for every game at once. What costs little is a number that the shaders
/// read; what draws the scene more than once belongs to a level of quality of its own.
/// </summary>
public static class PictureLook
{
    private const string FineLevel = "Mobile Fine", PlainLevel = "Mobile";

    private static readonly int FineId = Shader.PropertyToID("_BerneoxFine");
    private static PictureDetail? detail;
    private static float mirror, water;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        detail = null;
        mirror = water = 0f;
    }

    /// <summary>What the parts of this phone promise.</summary>
    public static PictureDetail Promised => PictureLevel.For(SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsShaderLevel);

    public static PictureDetail Detail => detail ?? (detail = PictureLevel.Begin(BerneoxPreferences.Picture, BerneoxPreferences.PictureLearned, Promised)).Value;

    /// <summary>How the shadow of the sun ends: with a soft edge only when there is time for it.</summary>
    public static LightShadows Shadows => Detail == PictureDetail.Full ? LightShadows.Soft : LightShadows.Hard;

    /// <summary>Call when a scene begins, and when the player changes the setting.</summary>
    public static void Begin()
    {
        detail = null;
        mirror = water = 0f;
        Apply();
    }

    /// <summary>The glow around what shines is the only thing that is done over the finished picture, so the camera has to know.</summary>
    public static void Dress(Camera lens) => lens.GetUniversalAdditionalCameraData().renderPostProcessing = Detail == PictureDetail.Full;

    /// <summary>The phone does not keep up. Returns false when there is nothing left to take away.</summary>
    public static bool StepDown(Camera lens)
    {
        PictureDetail? less = PictureLevel.Lower(Detail);
        // Whoever has chosen it wants it like that; then only the size of the picture gives way.
        if (!less.HasValue || BerneoxPreferences.Picture.HasValue) return false;
        BerneoxPreferences.PictureLearned = less;
        detail = less;
        Apply();
        Dress(lens);
        return true;
    }

    /// <summary>How much of the mirror is seen. <see cref="PlanarMirror"/> says it.</summary>
    public static void ShowMirror(float amount)
    {
        if (Mathf.Abs(mirror - amount) < 0.001f) return;
        mirror = amount;
        Tell();
    }

    /// <summary>The net of light that the waves throw on the bottom, from 0 to 1, for whoever is under the water.</summary>
    public static void ShowWaves(float amount)
    {
        if (Mathf.Abs(water - amount) < 0.001f) return;
        water = amount;
        Tell();
    }

    private static void Apply()
    {
        int level = Array.IndexOf(QualitySettings.names, Detail == PictureDetail.Full ? FineLevel : PlainLevel);
        // In the editor, with another platform, there may be none of them.
        if (level >= 0 && QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, false);
        Tell();
    }

    private static void Tell()
    {
        float some = Detail >= PictureDetail.Medium ? 1f : 0f;
        Shader.SetGlobalVector(FineId, new Vector4(some, some, Detail == PictureDetail.Full ? mirror : 0f, some * water));
    }
}
