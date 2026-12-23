using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The hour of the forest follows the round: a grey day to gather, a red evening that warns, a
/// night of fog and a huge moon for the horde, and a dawn without colour for whoever survives it. It also moves the wind.
/// </summary>
public sealed class ForestSky : MonoBehaviour
{
    private const float DuskSeconds = 26f;
    private const float NightfallSeconds = 5f;
    private const float DaybreakSeconds = 7f;

    // Nobody has seen the sun in this forest for years: by day there is only a grey light that comes from nowhere.
    private static readonly ForestMood Dawn = new ForestMood
    {
        Sun = Rgb(0xD9BFB2), SunPower = 0.78f, SunPitch = 18f, SunYaw = -58f,
        AmbientSky = Rgb(0x6E7690), AmbientSide = Rgb(0x6C6670), AmbientGround = Rgb(0x383630),
        Top = Rgb(0x4B566E), Middle = Rgb(0x84869A), Horizon = Rgb(0xC0A59C), Cloud = Rgb(0x8B8794), Clouds = 0.95f, Halo = 0.5f, SunSize = 0.026f,
        Fog = Rgb(0x97929C), FogStart = 7f, FogLength = 44f, FogMost = 0.985f, SunFog = Rgb(0xC9AC9E), SunFogAmount = 0.7f,
        FarHills = Rgb(0x7D7C8C), NearHills = Rgb(0x62657A), Wind = 0.4f,
        Wither = Rgb(0xE6DCC8).WithAlpha(0.84f), MistHeight = 2.6f, Mist = 0.8f, MistStart = 5f, Edges = 0.42f
    };
    private static readonly ForestMood Day = new ForestMood
    {
        Sun = Rgb(0xC9D2C6), SunPower = 0.8f, SunPitch = 47f, SunYaw = -34f,
        AmbientSky = Rgb(0x68757B), AmbientSide = Rgb(0x5A6158), AmbientGround = Rgb(0x302F27),
        Top = Rgb(0x3C474E), Middle = Rgb(0x667171), Horizon = Rgb(0x8E9488), Cloud = Rgb(0x4C5458), Clouds = 1f, Halo = 0.2f, SunSize = 0.016f,
        Fog = Rgb(0x737C76), FogStart = 8f, FogLength = 46f, FogMost = 0.98f, SunFog = Rgb(0x8F9384), SunFogAmount = 0.4f,
        FarHills = Rgb(0x606B6A), NearHills = Rgb(0x4A5552), Wind = 0.75f,
        Wither = Rgb(0xE4DCC6).WithAlpha(0.86f), MistHeight = 1.8f, Mist = 0.7f, MistStart = 7f, Edges = 0.5f
    };
    private static readonly ForestMood Golden = new ForestMood
    {
        Sun = Rgb(0xE09A5E), SunPower = 1.02f, SunPitch = 24f, SunYaw = 24f,
        AmbientSky = Rgb(0x676A82), AmbientSide = Rgb(0x72604E), AmbientGround = Rgb(0x3A2D22),
        Top = Rgb(0x39425E), Middle = Rgb(0x8C6C66), Horizon = Rgb(0xCB7F4A), Cloud = Rgb(0x6A5454), Clouds = 0.95f, Halo = 0.8f, SunSize = 0.032f,
        Fog = Rgb(0x836A58), FogStart = 9f, FogLength = 50f, FogMost = 0.98f, SunFog = Rgb(0xCF8C54), SunFogAmount = 0.95f,
        FarHills = Rgb(0x6E5A62), NearHills = Rgb(0x423A40), Wind = 0.8f,
        Wither = Rgb(0xE8D8BC).WithAlpha(0.8f), MistHeight = 1.9f, Mist = 0.66f, MistStart = 7f, Edges = 0.44f
    };
    private static readonly ForestMood Dusk = new ForestMood
    {
        Sun = Rgb(0xD8452E), SunPower = 0.6f, SunPitch = 9f, SunYaw = 34f,
        AmbientSky = Rgb(0x3E3C5A), AmbientSide = Rgb(0x4E343C), AmbientGround = Rgb(0x231A1E),
        Top = Rgb(0x0D0D20), Middle = Rgb(0x43223A), Horizon = Rgb(0xC0381F), Cloud = Rgb(0x5E2830), Clouds = 0.95f, Halo = 0.95f, SunSize = 0.044f, Stars = 0.1f,
        Fog = Rgb(0x38252F), FogStart = 6f, FogLength = 40f, FogMost = 0.985f, SunFog = Rgb(0xC24A2C), SunFogAmount = 0.95f,
        FarHills = Rgb(0x36202E), NearHills = Rgb(0x1A121C), Night = 0.5f, Wind = 1f,
        Wither = Rgb(0xD8CCC0).WithAlpha(0.75f), MistHeight = 2.1f, Mist = 0.74f, MistStart = 5f, Edges = 0.58f
    };
    private static readonly ForestMood Horde = new ForestMood
    {
        Sun = Rgb(0xB4C8E8), SunPower = 0.62f, SunPitch = 24f, SunYaw = -152f,
        AmbientSky = Rgb(0x2E3850), AmbientSide = Rgb(0x23283A), AmbientGround = Rgb(0x13131A),
        Top = Rgb(0x020308), Middle = Rgb(0x0C121E), Horizon = Rgb(0x2C3A4C), Cloud = Rgb(0x161E2C), Clouds = 0.9f, Halo = 0.72f, SunSize = 0.12f, Stars = 0.25f,
        Fog = Rgb(0x18202C), FogStart = 5f, FogLength = 31f, FogMost = 0.99f, SunFog = Rgb(0x53668A), SunFogAmount = 0.8f,
        FarHills = Rgb(0x2C3A52), NearHills = Rgb(0x222E44), Night = 1f, Wind = 1.35f,
        Wither = Rgb(0xC8D2E0).WithAlpha(0.62f), MistHeight = 2.2f, Mist = 0.8f, MistStart = 4.5f, Edges = 0.72f
    };
    // The guardian of the forest brings its own light.
    private static readonly ForestMood BossNight = new ForestMood
    {
        Sun = Rgb(0xA8E0A8), SunPower = 0.62f, SunPitch = 24f, SunYaw = -152f,
        AmbientSky = Rgb(0x28423C), AmbientSide = Rgb(0x22342E), AmbientGround = Rgb(0x111814),
        Top = Rgb(0x020605), Middle = Rgb(0x0A1C16), Horizon = Rgb(0x2C5038), Cloud = Rgb(0x142A22), Clouds = 0.95f, Halo = 0.85f, SunSize = 0.14f, Stars = 0.1f,
        Fog = Rgb(0x15281F), FogStart = 5f, FogLength = 30f, FogMost = 0.99f, SunFog = Rgb(0x4F8A62), SunFogAmount = 0.85f,
        FarHills = Rgb(0x2E5540), NearHills = Rgb(0x26472F), Night = 1f, Wind = 1.7f,
        Wither = Rgb(0xC4D8C4).WithAlpha(0.62f), MistHeight = 2.4f, Mist = 0.86f, MistStart = 4.5f, Edges = 0.76f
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
        // The first round begins when the morning has already gone.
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
