using Berneox.Device;
using UnityEngine;

/// <summary>Settings shared by every BERNEOX screen. They are stored only on this device.</summary>
public static class BerneoxPreferences
{
    public const float SlowestCamera = 0.3f, FastestCamera = 3f;

    private const string CameraSensitivityKey = "berneox.camera.sensitivity", PictureKey = "berneox.picture.chosen", LearnedKey = "berneox.picture.learned", MovesKey = "berneox.survival.moves";

    // Read once: some of them are looked at every frame.
    private static readonly Switch Dark = new Switch("berneox.theme.dark", true);
    private static readonly Switch Still = new Switch("berneox.motion.reduced", false);
    private static readonly Switch Large = new Switch("berneox.text.large", false);
    private static readonly Switch Sounds = new Switch("berneox.sound.effects", true);
    private static readonly Switch Loops = new Switch("berneox.sound.music", true);
    private static readonly Switch Eyes = new Switch("berneox.camera.firstperson", false);
    private static readonly Switch Views = new Switch("berneox.camera.views", false);
    private static float? camera;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget()
    {
        foreach (Switch each in new[] { Dark, Still, Large, Sounds, Loops, Eyes, Views }) each.Forget();
        camera = null;
    }

    public static bool DarkTheme { get => Dark.Value; set => Dark.Value = value; }
    public static bool ReducedMotion { get => Still.Value; set => Still.Value = value; }
    /// <summary>Bigger letters where there is something to read, such as in Trivia and in the legal texts.</summary>
    public static bool LargeText { get => Large.Value; set => Large.Value = value; }
    public static bool Effects { get => Sounds.Value; set => Sounds.Value = value; }
    /// <summary>Music and the sounds of the surroundings.</summary>
    public static bool Music { get => Loops.Value; set => Loops.Value = value; }

    /// <summary>Zombie Survival through the eyes of the survivor instead of from behind.</summary>
    public static bool FirstPerson { get => Eyes.Value; set => Eyes.Value = value; }
    /// <summary>The player already knows that there are two ways of seeing the forest: it is said only once.</summary>
    public static bool KnowsViews { get => Views.Value; set => Views.Value = value; }

    /// <summary>Movements of Zombie Survival that the player has used or has been told about, one bit each.</summary>
    public static int KnownMoves
    {
        get => PlayerPrefs.GetInt(MovesKey, 0);
        set
        {
            PlayerPrefs.SetInt(MovesKey, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>How much detail the player wants, or null to let the phone decide.</summary>
    public static PictureDetail? Picture { get => ReadDetail(PictureKey); set => KeepDetail(PictureKey, value); }
    /// <summary>The most that this phone was able to draw without falling behind, or null when it has always kept up.</summary>
    public static PictureDetail? PictureLearned { get => ReadDetail(LearnedKey); set => KeepDetail(LearnedKey, value); }

    private static PictureDetail? ReadDetail(string key) => PictureLevel.Read(PlayerPrefs.GetInt(key, -1));

    private static void KeepDetail(string key, PictureDetail? value)
    {
        PlayerPrefs.SetInt(key, value.HasValue ? (int)value.Value : -1);
        PlayerPrefs.Save();
    }

    /// <summary>1 is the default speed; the settings offer 0.6, 1 and 1.5.</summary>
    public static float CameraSensitivity
    {
        get
        {
            if (camera.HasValue) return camera.Value;
            float stored = PlayerPrefs.GetFloat(CameraSensitivityKey, 1f);
            // A damaged value would leave the camera stuck or spinning.
            camera = float.IsNaN(stored) ? 1f : Mathf.Clamp(stored, SlowestCamera, FastestCamera);
            return camera.Value;
        }
        set
        {
            camera = Mathf.Clamp(value, SlowestCamera, FastestCamera);
            PlayerPrefs.SetFloat(CameraSensitivityKey, camera.Value);
            PlayerPrefs.Save();
        }
    }

    private sealed class Switch
    {
        private readonly string key;
        private readonly bool initial;
        private bool? known;

        public Switch(string key, bool initial)
        {
            this.key = key;
            this.initial = initial;
        }

        public bool Value
        {
            get
            {
                if (!known.HasValue) known = PlayerPrefs.GetInt(key, initial ? 1 : 0) != 0;
                return known.Value;
            }
            set
            {
                known = value;
                PlayerPrefs.SetInt(key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public void Forget() => known = null;
    }
}
