using UnityEngine;

/// <summary>Settings shared by every BERNEOX screen. They are stored only on this device.</summary>
public static class BerneoxPreferences
{
    private const string DarkThemeKey = "berneox.theme.dark";
    private const string ReducedMotionKey = "berneox.motion.reduced";
    private const string CameraSensitivityKey = "berneox.camera.sensitivity";

    public static bool DarkTheme
    {
        get => PlayerPrefs.GetInt(DarkThemeKey, 1) != 0;
        set => Save(DarkThemeKey, value ? 1 : 0);
    }

    public static bool ReducedMotion
    {
        get => PlayerPrefs.GetInt(ReducedMotionKey, 0) != 0;
        set => Save(ReducedMotionKey, value ? 1 : 0);
    }

    /// <summary>1 is the default speed; the settings offer 0.6, 1 and 1.5.</summary>
    public static float CameraSensitivity
    {
        get => PlayerPrefs.GetFloat(CameraSensitivityKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(CameraSensitivityKey, value);
            PlayerPrefs.Save();
        }
    }

    private static void Save(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }
}
