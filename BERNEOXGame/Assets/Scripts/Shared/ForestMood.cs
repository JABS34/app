using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Everything that gives an hour of the forest its look, and how it reaches the lights and the shaders.
/// The run and the start screen share it.
/// </summary>
public struct ForestMood
{
    private static readonly int WindId = Shader.PropertyToID("_BerneoxWind"), FeetId = Shader.PropertyToID("_BerneoxFeet");
    private static readonly int FogId = Shader.PropertyToID("_BerneoxFog"), FogColorId = Shader.PropertyToID("_BerneoxFogColor");
    private static readonly int SunFogId = Shader.PropertyToID("_BerneoxSunFog"), SunWayId = Shader.PropertyToID("_BerneoxSunWay");
    private static readonly int WitherId = Shader.PropertyToID("_BerneoxWither"), MistId = Shader.PropertyToID("_BerneoxMist");
    private static readonly int TopId = Shader.PropertyToID("_Top"), MiddleId = Shader.PropertyToID("_Middle"), HorizonId = Shader.PropertyToID("_Horizon");
    private static readonly int SunId = Shader.PropertyToID("_Sun"), SunSizeId = Shader.PropertyToID("_SunSize"), HaloId = Shader.PropertyToID("_Halo");
    private static readonly int StarsId = Shader.PropertyToID("_Stars"), CloudsId = Shader.PropertyToID("_Clouds"), CloudColorId = Shader.PropertyToID("_CloudColor");
    private static readonly int FarHillsId = Shader.PropertyToID("_FarHills"), NearHillsId = Shader.PropertyToID("_NearHills");

    /// <summary>What the leaves turn into when they lose their life. Its alpha is how much; without it they keep their colours.</summary>
    public Color Wither;
    public Color Sun, AmbientSky, AmbientSide, AmbientGround, Top, Middle, Horizon, Cloud, Fog, SunFog, FarHills, NearHills;
    public float SunPower, SunPitch, SunYaw, SunSize, Clouds, Halo, Stars, FogStart, FogLength, FogMost, SunFogAmount, Night, Wind;
    /// <summary>The mist on the ground: metres up, how thick, and metres to where it begins. Then, how dark the edges of the picture are.</summary>
    public float MistHeight, Mist, MistStart, Edges;

    public static ForestMood Blend(in ForestMood a, in ForestMood b, float t)
    {
        t = Mathf.Clamp01(t);
        if (t <= 0f) return a;
        if (t >= 1f) return b;
        return new ForestMood
        {
            Wither = Color.Lerp(a.Wither, b.Wither, t), MistHeight = Mathf.Lerp(a.MistHeight, b.MistHeight, t), Mist = Mathf.Lerp(a.Mist, b.Mist, t),
            MistStart = Mathf.Lerp(a.MistStart, b.MistStart, t), Edges = Mathf.Lerp(a.Edges, b.Edges, t),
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

    /// <summary>Puts the light and the haze of this hour in the scene.</summary>
    /// <param name="feet">Where somebody walks, to open the grass.</param>
    public void Light(Light sun, float power, Color light, Quaternion angles, Vector3 feet)
    {
        if (sun != null)
        {
            sun.transform.rotation = angles;
            sun.color = light;
            sun.intensity = power;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = AmbientSky;
        RenderSettings.ambientEquatorColor = AmbientSide;
        RenderSettings.ambientGroundColor = AmbientGround;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Fog;
        RenderSettings.fogStartDistance = FogStart;
        RenderSettings.fogEndDistance = FogStart + FogLength;

        Shader.SetGlobalVector(FogId, new Vector4(FogStart, 1f / FogLength, FogMost, Night));
        // Vectors arrive as they are, so the change to linear light is made here.
        Shader.SetGlobalVector(FogColorId, Fog.linear);
        Color sunFog = SunFog.linear;
        sunFog.a = SunFogAmount;
        Shader.SetGlobalVector(SunFogId, sunFog);
        Shader.SetGlobalVector(SunWayId, angles * Vector3.back);
        Shader.SetGlobalVector(WitherId, Wither);
        Shader.SetGlobalVector(MistId, new Vector4(MistHeight, Mist, MistStart, Edges));
        Shader.SetGlobalVector(FeetId, new Vector4(feet.x, 0f, feet.z, 1f));
    }

    /// <summary>Moves the wind on and returns its new phase.</summary>
    public float Blow(float phase)
    {
        bool still = BerneoxPreferences.ReducedMotion;
        phase += Time.deltaTime * (0.9f + Wind * 0.5f);
        float heading = 0.7f + Mathf.Sin(phase * 0.05f) * 0.5f, strength = still ? 0f : Wind;
        Shader.SetGlobalVector(WindId, new Vector4(Mathf.Cos(heading) * strength, Mathf.Sin(heading) * strength, phase, still ? 0f : 0.6f + Wind * 0.5f));
        return phase;
    }

    public void Paint(Material sky, float power, Color light)
    {
        sky.SetColor(TopId, Top);
        sky.SetColor(MiddleId, Middle);
        sky.SetColor(HorizonId, Horizon);
        sky.SetColor(SunId, light);
        sky.SetFloat(SunSizeId, SunSize);
        sky.SetFloat(HaloId, Halo * Mathf.Clamp01(power * 2f));
        sky.SetFloat(StarsId, Stars);
        sky.SetFloat(CloudsId, Clouds);
        sky.SetColor(CloudColorId, Cloud);
        sky.SetColor(FarHillsId, FarHills);
        sky.SetColor(NearHillsId, NearHills);
    }

    /// <summary>Other screens share these shaders and must not inherit the night.</summary>
    public static void Clear()
    {
        Shader.SetGlobalVector(WindId, Vector4.zero);
        Shader.SetGlobalVector(FogId, Vector4.zero);
        Shader.SetGlobalVector(FeetId, Vector4.zero);
        Shader.SetGlobalVector(WitherId, Vector4.zero);
        Shader.SetGlobalVector(MistId, Vector4.zero);
    }
}
