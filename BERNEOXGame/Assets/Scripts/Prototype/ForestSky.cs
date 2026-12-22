using Berneox.Survival;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The hour of the forest follows the round: a clear day to gather, a golden evening that warns, a
/// violet night for the horde and a new dawn for whoever survives it. It also moves the wind.
/// </summary>
public sealed class ForestSky : MonoBehaviour
{
    private const float DuskSeconds = 26f;
    private const float NightfallSeconds = 5f;
    private const float DaybreakSeconds = 7f;

    private static readonly int WindId = Shader.PropertyToID("_BerneoxWind"), FeetId = Shader.PropertyToID("_BerneoxFeet");
    private static readonly int FogId = Shader.PropertyToID("_BerneoxFog"), FogColorId = Shader.PropertyToID("_BerneoxFogColor");
    private static readonly int SunFogId = Shader.PropertyToID("_BerneoxSunFog"), SunWayId = Shader.PropertyToID("_BerneoxSunWay");
    private static readonly int TopId = Shader.PropertyToID("_Top"), MiddleId = Shader.PropertyToID("_Middle"), HorizonId = Shader.PropertyToID("_Horizon");
    private static readonly int SunId = Shader.PropertyToID("_Sun"), SunSizeId = Shader.PropertyToID("_SunSize"), HaloId = Shader.PropertyToID("_Halo");
    private static readonly int StarsId = Shader.PropertyToID("_Stars"), CloudsId = Shader.PropertyToID("_Clouds"), CloudColorId = Shader.PropertyToID("_CloudColor");
    private static readonly int FarHillsId = Shader.PropertyToID("_FarHills"), NearHillsId = Shader.PropertyToID("_NearHills");

    private static readonly Mood Dawn = new Mood
    {
        Sun = Rgb(0xFFC9A0), SunPower = 1.05f, SunPitch = 20f, SunYaw = -58f,
        AmbientSky = Rgb(0x8E9CC4), AmbientSide = Rgb(0xA58E9C), AmbientGround = Rgb(0x55503F),
        Top = Rgb(0x5F7FC4), Middle = Rgb(0xC3B4D6), Horizon = Rgb(0xFFCFA8), Cloud = Rgb(0xFFE3D2), Clouds = 0.6f, Halo = 0.75f, SunSize = 0.026f,
        Fog = Rgb(0xCDBCC8), FogStart = 14f, FogLength = 74f, FogMost = 0.96f, SunFog = Rgb(0xFFD6AC), SunFogAmount = 0.9f,
        FarHills = Rgb(0xA9A3C4), NearHills = Rgb(0x6E7F92), Wind = 0.55f
    };
    private static readonly Mood Day = new Mood
    {
        Sun = Rgb(0xFFF0D0), SunPower = 1.5f, SunPitch = 47f, SunYaw = -34f,
        AmbientSky = Rgb(0x9DBBE0), AmbientSide = Rgb(0x93A58C), AmbientGround = Rgb(0x5C5A3C),
        Top = Rgb(0x3F78C9), Middle = Rgb(0x93C0E4), Horizon = Rgb(0xE6EFD8), Cloud = Rgb(0xFFFDF6), Clouds = 0.55f, Halo = 0.45f, SunSize = 0.02f,
        Fog = Rgb(0xB9D3D4), FogStart = 20f, FogLength = 88f, FogMost = 0.92f, SunFog = Rgb(0xF8F0C8), SunFogAmount = 0.6f,
        FarHills = Rgb(0x8FAFC4), NearHills = Rgb(0x5C8478), Wind = 0.7f
    };
    private static readonly Mood Golden = new Mood
    {
        Sun = Rgb(0xFFB765), SunPower = 1.45f, SunPitch = 24f, SunYaw = 24f,
        AmbientSky = Rgb(0x8C93C0), AmbientSide = Rgb(0xA98768), AmbientGround = Rgb(0x5A4630),
        Top = Rgb(0x4C64A8), Middle = Rgb(0xD9A58E), Horizon = Rgb(0xFFC26E), Cloud = Rgb(0xFFD2A0), Clouds = 0.65f, Halo = 0.9f, SunSize = 0.03f,
        Fog = Rgb(0xD0A98A), FogStart = 16f, FogLength = 78f, FogMost = 0.94f, SunFog = Rgb(0xFFC97C), SunFogAmount = 1f,
        FarHills = Rgb(0xA88796), NearHills = Rgb(0x6C5F68), Wind = 0.85f
    };
    private static readonly Mood Dusk = new Mood
    {
        Sun = Rgb(0xFF7E5C), SunPower = 0.75f, SunPitch = 11f, SunYaw = 34f,
        AmbientSky = Rgb(0x6A68A8), AmbientSide = Rgb(0x7F5F80), AmbientGround = Rgb(0x3E3440),
        Top = Rgb(0x2C2E68), Middle = Rgb(0x8A5590), Horizon = Rgb(0xF27F62), Cloud = Rgb(0xC87894), Clouds = 0.7f, Halo = 0.95f, SunSize = 0.034f, Stars = 0.25f,
        Fog = Rgb(0x7E5F88), FogStart = 13f, FogLength = 64f, FogMost = 0.95f, SunFog = Rgb(0xFF9068), SunFogAmount = 0.9f,
        FarHills = Rgb(0x6B4F80), NearHills = Rgb(0x3E3458), Night = 0.45f, Wind = 1f
    };
    private static readonly Mood Horde = new Mood
    {
        Sun = Rgb(0xA9B6FF), SunPower = 0.95f, SunPitch = 44f, SunYaw = -152f,
        AmbientSky = Rgb(0x5A5FA8), AmbientSide = Rgb(0x4C4478), AmbientGround = Rgb(0x2C2840),
        Top = Rgb(0x0F0F36), Middle = Rgb(0x2D2660), Horizon = Rgb(0x6E3A72), Cloud = Rgb(0x5A4A8C), Clouds = 0.6f, Halo = 0.6f, SunSize = 0.034f, Stars = 1f,
        Fog = Rgb(0x3C2D5E), FogStart = 11f, FogLength = 52f, FogMost = 0.95f, SunFog = Rgb(0x8C6BC8), SunFogAmount = 0.7f,
        FarHills = Rgb(0x2F2656), NearHills = Rgb(0x1D1A3C), Night = 1f, Wind = 1.25f
    };
    // The guardian of the forest brings its own light.
    private static readonly Mood BossNight = new Mood
    {
        Sun = Rgb(0xA6E8C0), SunPower = 0.9f, SunPitch = 40f, SunYaw = -152f,
        AmbientSky = Rgb(0x4C6E94), AmbientSide = Rgb(0x44606C), AmbientGround = Rgb(0x26342E),
        Top = Rgb(0x0A1830), Middle = Rgb(0x1E3E56), Horizon = Rgb(0x4E8468), Cloud = Rgb(0x4C7C80), Clouds = 0.75f, Halo = 0.75f, SunSize = 0.04f, Stars = 0.7f,
        Fog = Rgb(0x2A4650), FogStart = 11f, FogLength = 52f, FogMost = 0.95f, SunFog = Rgb(0x74C89C), SunFogAmount = 0.8f,
        FarHills = Rgb(0x213C4C), NearHills = Rgb(0x14262E), Night = 1f, Wind = 1.6f
    };

    private Light sun;
    private Material sky;
    private Camera view;
    private float nightfall;
    private float bossShare;
    private float gustPhase;

    /// <summary>0 by day and 1 during a horde.</summary>
    public static float Night { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetNight() => Night = 0f;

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
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        Apply();
    }

    private void OnDestroy()
    {
        // Other screens share these shaders and must not inherit the night.
        Shader.SetGlobalVector(WindId, Vector4.zero);
        Shader.SetGlobalVector(FogId, Vector4.zero);
        Shader.SetGlobalVector(FeetId, Vector4.zero);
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

        Mood day = horde ? Dusk : Hour(cycle);
        Mood night = Mood.Blend(Horde, BossNight, bossShare);
        Mood now = Mood.Blend(day, night, nightfall);
        // The sun sets before the moon rises: its light goes out in between, so shadows never sweep the ground.
        Mood source = nightfall < 0.5f ? day : night;
        float power = source.SunPower * Mathf.Abs(nightfall * 2f - 1f);
        Quaternion angles = Quaternion.Euler(source.SunPitch, source.SunYaw, 0f);
        Show(now, power, source.Sun, angles, session.Player.transform.position);
    }

    private static Mood Hour(HordeCycle cycle)
    {
        float left = cycle.TimeToNextHorde, length = cycle.PhaseDuration, passed = 1f - left / length;
        if (left < DuskSeconds) return Mood.Blend(Dusk, Golden, left / DuskSeconds);
        // The first round begins when the morning is already clear.
        if (cycle.Round > 0 && passed < 0.22f) return Mood.Blend(Dawn, Day, passed / 0.22f);
        if (passed < 0.5f) return Day;
        float golden = 1f - DuskSeconds / length;
        return Mood.Blend(Day, Golden, Mathf.InverseLerp(0.5f, golden, passed));
    }

    private void Show(Mood mood, float power, Color light, Quaternion angles, Vector3 feet)
    {
        Night = mood.Night;
        if (sun != null)
        {
            sun.transform.rotation = angles;
            sun.color = light;
            sun.intensity = power;
        }
        RenderSettings.ambientSkyColor = mood.AmbientSky;
        RenderSettings.ambientEquatorColor = mood.AmbientSide;
        RenderSettings.ambientGroundColor = mood.AmbientGround;
        RenderSettings.fogColor = mood.Fog;
        RenderSettings.fogStartDistance = mood.FogStart;
        RenderSettings.fogEndDistance = mood.FogStart + mood.FogLength;
        if (view != null && sky == null) view.backgroundColor = mood.Fog;

        Shader.SetGlobalVector(FogId, new Vector4(mood.FogStart, 1f / mood.FogLength, mood.FogMost, mood.Night));
        // Vectors arrive as they are, so the change to linear light is made here.
        Shader.SetGlobalVector(FogColorId, mood.Fog.linear);
        Color sunFog = mood.SunFog.linear;
        sunFog.a = mood.SunFogAmount;
        Shader.SetGlobalVector(SunFogId, sunFog);
        Shader.SetGlobalVector(SunWayId, angles * Vector3.back);
        Shader.SetGlobalVector(FeetId, new Vector4(feet.x, 0f, feet.z, 1f));

        bool still = BerneoxPreferences.ReducedMotion;
        gustPhase += Time.deltaTime * (0.9f + mood.Wind * 0.5f);
        float heading = 0.7f + Mathf.Sin(gustPhase * 0.05f) * 0.5f, strength = still ? 0f : mood.Wind;
        Shader.SetGlobalVector(WindId, new Vector4(Mathf.Cos(heading) * strength, Mathf.Sin(heading) * strength, gustPhase, still ? 0f : 0.6f + mood.Wind * 0.5f));

        if (sky == null) return;
        sky.SetColor(TopId, mood.Top);
        sky.SetColor(MiddleId, mood.Middle);
        sky.SetColor(HorizonId, mood.Horizon);
        sky.SetColor(SunId, light);
        sky.SetFloat(SunSizeId, mood.SunSize);
        sky.SetFloat(HaloId, mood.Halo * Mathf.Clamp01(power * 2f));
        sky.SetFloat(StarsId, mood.Stars);
        sky.SetFloat(CloudsId, mood.Clouds);
        sky.SetColor(CloudColorId, mood.Cloud);
        sky.SetColor(FarHillsId, mood.FarHills);
        sky.SetColor(NearHillsId, mood.NearHills);
    }

    private static Color Rgb(int value) => BerneoxPalette.Hex(value);

    /// <summary>Everything that gives an hour its look.</summary>
    private struct Mood
    {
        public Color Sun, AmbientSky, AmbientSide, AmbientGround, Top, Middle, Horizon, Cloud, Fog, SunFog, FarHills, NearHills;
        public float SunPower, SunPitch, SunYaw, SunSize, Clouds, Halo, Stars, FogStart, FogLength, FogMost, SunFogAmount, Night, Wind;

        public static Mood Blend(in Mood a, in Mood b, float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return new Mood
            {
                Sun = Color.Lerp(a.Sun, b.Sun, t), AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t), AmbientSide = Color.Lerp(a.AmbientSide, b.AmbientSide, t),
                AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t), Top = Color.Lerp(a.Top, b.Top, t), Middle = Color.Lerp(a.Middle, b.Middle, t),
                Horizon = Color.Lerp(a.Horizon, b.Horizon, t), Cloud = Color.Lerp(a.Cloud, b.Cloud, t), Fog = Color.Lerp(a.Fog, b.Fog, t),
                SunFog = Color.Lerp(a.SunFog, b.SunFog, t), FarHills = Color.Lerp(a.FarHills, b.FarHills, t), NearHills = Color.Lerp(a.NearHills, b.NearHills, t),
                SunPower = Mathf.Lerp(a.SunPower, b.SunPower, t), SunPitch = Mathf.Lerp(a.SunPitch, b.SunPitch, t), SunYaw = Mathf.LerpAngle(a.SunYaw, b.SunYaw, t),
                SunSize = Mathf.Lerp(a.SunSize, b.SunSize, t), Clouds = Mathf.Lerp(a.Clouds, b.Clouds, t), Halo = Mathf.Lerp(a.Halo, b.Halo, t),
                Stars = Mathf.Lerp(a.Stars, b.Stars, t), FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t), FogLength = Mathf.Lerp(a.FogLength, b.FogLength, t),
                FogMost = Mathf.Lerp(a.FogMost, b.FogMost, t), SunFogAmount = Mathf.Lerp(a.SunFogAmount, b.SunFogAmount, t), Night = Mathf.Lerp(a.Night, b.Night, t), Wind = Mathf.Lerp(a.Wind, b.Wind, t)
            };
        }
    }
}
