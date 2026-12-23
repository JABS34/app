using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The hour of the forest follows the round: a clear day to gather, a red evening that warns, a
/// night of fog for the horde and a new dawn for whoever survives it. It also moves the wind.
/// </summary>
public sealed class ForestSky : MonoBehaviour
{
    private const float DuskSeconds = 26f;
    private const float NightfallSeconds = 5f;
    private const float DaybreakSeconds = 7f;

    private static readonly ForestMood Dawn = new ForestMood
    {
        Sun = Rgb(0xFFC9A0), SunPower = 1.05f, SunPitch = 20f, SunYaw = -58f,
        AmbientSky = Rgb(0x8E9CC4), AmbientSide = Rgb(0xA58E9C), AmbientGround = Rgb(0x55503F),
        Top = Rgb(0x5F7FC4), Middle = Rgb(0xC3B4D6), Horizon = Rgb(0xFFCFA8), Cloud = Rgb(0xFFE3D2), Clouds = 0.6f, Halo = 0.75f, SunSize = 0.026f,
        Fog = Rgb(0xCDBCC8), FogStart = 14f, FogLength = 74f, FogMost = 0.96f, SunFog = Rgb(0xFFD6AC), SunFogAmount = 0.9f,
        FarHills = Rgb(0xA9A3C4), NearHills = Rgb(0x6E7F92), Wind = 0.55f
    };
    private static readonly ForestMood Day = new ForestMood
    {
        Sun = Rgb(0xFFF0D0), SunPower = 1.5f, SunPitch = 47f, SunYaw = -34f,
        AmbientSky = Rgb(0x9DBBE0), AmbientSide = Rgb(0x93A58C), AmbientGround = Rgb(0x5C5A3C),
        Top = Rgb(0x3F78C9), Middle = Rgb(0x93C0E4), Horizon = Rgb(0xE6EFD8), Cloud = Rgb(0xFFFDF6), Clouds = 0.55f, Halo = 0.45f, SunSize = 0.02f,
        Fog = Rgb(0xB9D3D4), FogStart = 20f, FogLength = 88f, FogMost = 0.92f, SunFog = Rgb(0xF8F0C8), SunFogAmount = 0.6f,
        FarHills = Rgb(0x8FAFC4), NearHills = Rgb(0x5C8478), Wind = 0.7f
    };
    private static readonly ForestMood Golden = new ForestMood
    {
        Sun = Rgb(0xFFB765), SunPower = 1.45f, SunPitch = 24f, SunYaw = 24f,
        AmbientSky = Rgb(0x8C93C0), AmbientSide = Rgb(0xA98768), AmbientGround = Rgb(0x5A4630),
        Top = Rgb(0x4C64A8), Middle = Rgb(0xD9A58E), Horizon = Rgb(0xFFC26E), Cloud = Rgb(0xFFD2A0), Clouds = 0.65f, Halo = 0.9f, SunSize = 0.03f,
        Fog = Rgb(0xD0A98A), FogStart = 16f, FogLength = 78f, FogMost = 0.94f, SunFog = Rgb(0xFFC97C), SunFogAmount = 1f,
        FarHills = Rgb(0xA88796), NearHills = Rgb(0x6C5F68), Wind = 0.85f
    };
    private static readonly ForestMood Dusk = new ForestMood
    {
        Sun = Rgb(0xE8603E), SunPower = 0.62f, SunPitch = 9f, SunYaw = 34f,
        AmbientSky = Rgb(0x4C4A70), AmbientSide = Rgb(0x5E4048), AmbientGround = Rgb(0x2C2226),
        Top = Rgb(0x14142E), Middle = Rgb(0x55304A), Horizon = Rgb(0xD8562F), Cloud = Rgb(0x8A3F46), Clouds = 0.8f, Halo = 0.95f, SunSize = 0.036f, Stars = 0.2f,
        Fog = Rgb(0x4A3440), FogStart = 9f, FogLength = 48f, FogMost = 0.97f, SunFog = Rgb(0xE06A3C), SunFogAmount = 0.9f,
        FarHills = Rgb(0x4A3040), NearHills = Rgb(0x261C28), Night = 0.5f, Wind = 1f
    };
    private static readonly ForestMood Horde = new ForestMood
    {
        Sun = Rgb(0x9DB4E6), SunPower = 0.6f, SunPitch = 34f, SunYaw = -152f,
        AmbientSky = Rgb(0x343D5C), AmbientSide = Rgb(0x2A2E44), AmbientGround = Rgb(0x191820),
        Top = Rgb(0x04050B), Middle = Rgb(0x141B2C), Horizon = Rgb(0x38435C), Cloud = Rgb(0x1E2636), Clouds = 0.85f, Halo = 0.55f, SunSize = 0.044f, Stars = 0.35f,
        Fog = Rgb(0x212838), FogStart = 6f, FogLength = 34f, FogMost = 0.985f, SunFog = Rgb(0x5A6A8E), SunFogAmount = 0.75f,
        FarHills = Rgb(0x262E42), NearHills = Rgb(0x1A2030), Night = 1f, Wind = 1.35f
    };
    // The guardian of the forest brings its own light.
    private static readonly ForestMood BossNight = new ForestMood
    {
        Sun = Rgb(0x9AD8A8), SunPower = 0.62f, SunPitch = 32f, SunYaw = -152f,
        AmbientSky = Rgb(0x2E4844), AmbientSide = Rgb(0x283A34), AmbientGround = Rgb(0x161E1A),
        Top = Rgb(0x030807), Middle = Rgb(0x10241E), Horizon = Rgb(0x34583F), Cloud = Rgb(0x1C342C), Clouds = 0.9f, Halo = 0.7f, SunSize = 0.05f, Stars = 0.2f,
        Fog = Rgb(0x1C302A), FogStart = 6f, FogLength = 32f, FogMost = 0.985f, SunFog = Rgb(0x57906C), SunFogAmount = 0.8f,
        FarHills = Rgb(0x223A30), NearHills = Rgb(0x162620), Night = 1f, Wind = 1.7f
    };

    private Light sun;
    private Material sky;
    private Camera view;
    private float nightfall;
    private float bossShare;
    private float gustPhase;

    /// <summary>0 by day and 1 during a horde.</summary>
    public static float Night { get; private set; }
    /// <summary>Where the light of the sun, or of the moon, goes. Shadows fall that way.</summary>
    public static Vector3 LightWay { get; private set; } = Vector3.down;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Night = 0f;
        LightWay = Vector3.down;
    }

    private void Start()
    {
        foreach (Light item in FindObjectsByType<Light>())
            if (item.type == LightType.Directional) sun = item;
        view = Camera.main;
        Material paint = BerneoxModels.GetMaterial("Sky");
        if (paint != null)
        {
            sky = new Material(paint);
            RenderSettings.skybox = sky;
        }
        if (view != null)
        {
            view.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            view.farClipPlane = 150f;
        }
        Apply();
    }

    private void OnDestroy()
    {
        ForestMood.Clear();
        Night = 0f;
        if (sky != null) Destroy(sky);
    }

    private void LateUpdate() => Apply();

    private void Apply()
    {
        SurvivalSession session = SurvivalSession.Current;
        if (session == null || session.Horde == null) return;
        HordeCycle cycle = session.Horde.Cycle;
        bool horde = cycle.Phase == HordePhase.Horde;
        nightfall = Mathf.MoveTowards(nightfall, horde ? 1f : 0f, Time.deltaTime / (horde ? NightfallSeconds : DaybreakSeconds));
        bossShare = Mathf.MoveTowards(bossShare, horde && HordePlan.HasBoss(cycle.Round) ? 1f : 0f, Time.deltaTime / NightfallSeconds);

        ForestMood day = horde ? Dusk : Hour(cycle);
        ForestMood night = ForestMood.Blend(Horde, BossNight, bossShare);
        ForestMood now = ForestMood.Blend(day, night, nightfall);
        // The sun sets before the moon rises: its light goes out in between, so shadows never sweep the ground.
        ForestMood source = nightfall < 0.5f ? day : night;
        float power = source.SunPower * Mathf.Abs(nightfall * 2f - 1f);
        Quaternion angles = Quaternion.Euler(source.SunPitch, source.SunYaw, 0f);
        Show(now, power, source.Sun, angles, session.Player.transform.position);
    }

    private static ForestMood Hour(HordeCycle cycle)
    {
        float left = cycle.TimeToNextHorde, length = cycle.PhaseDuration, passed = 1f - left / length;
        if (left < DuskSeconds) return ForestMood.Blend(Dusk, Golden, left / DuskSeconds);
        // The first round begins when the morning is already clear.
        if (cycle.Round > 0 && passed < 0.22f) return ForestMood.Blend(Dawn, Day, passed / 0.22f);
        if (passed < 0.5f) return Day;
        float golden = 1f - DuskSeconds / length;
        return ForestMood.Blend(Day, Golden, Mathf.InverseLerp(0.5f, golden, passed));
    }

    private void Show(ForestMood mood, float power, Color light, Quaternion angles, Vector3 feet)
    {
        Night = mood.Night;
        LightWay = angles * Vector3.forward;
        mood.Light(sun, power, light, angles, feet);
        gustPhase = mood.Blow(gustPhase);
        if (sky != null) mood.Paint(sky, power, light);
        else if (view != null) view.backgroundColor = mood.Fog;
    }

    private static Color Rgb(int value) => BerneoxPalette.Hex(value);
}
