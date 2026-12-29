using Berneox.Survival;
using UnityEngine;

/// <summary>
/// The day goes by over the forest as slowly as a real one feels, whatever happens below: a golden evening, a red one, a
/// night with its clear hour and its darkest one, a pink dawn, a grey morning and a noon when the sun gets through. The
/// sun and the moon cross the sky and the shadows turn with them. What a horde brings is fog, at any hour. It also moves
/// the wind.
/// </summary>
public sealed class ForestSky : MonoBehaviour
{
    private const float BossSeconds = 12f;
    /// <summary>The fog rolls in a little before the horde, and takes longer to go than to come.</summary>
    private const float FogAhead = 14f, FogComes = 16f, FogGoes = 26f;
    private const float GloomMost = 0.88f, BossByDay = 0.72f;
    // Degrees over the horizon at its highest, and the lowest that a shadow may come from.
    private const float SunHeight = 58f, MoonHeight = 31f, Lowest = 9f;
    // Where they come from and where they go, turning over the forest.
    private const float SunFrom = -78f, SunTo = 46f, MoonFrom = -186f, MoonTo = -118f;

    private static readonly ForestMood Dawn = new ForestMood
    {
        Sun = Rgb(0xFFBE96), SunPower = 0.98f, SunPitch = 18f, SunYaw = -58f,
        AmbientSky = Rgb(0x747A9C), AmbientSide = Rgb(0x7A666E), AmbientGround = Rgb(0x3A342E),
        Top = Rgb(0x4A5F8C), Middle = Rgb(0xA08AA4), Horizon = Rgb(0xEFAF90), Cloud = Rgb(0xC08E94), Clouds = 0.8f, Halo = 0.8f, SunSize = 0.032f, Stars = 0.05f,
        Fog = Rgb(0xA5929C), FogStart = 7f, FogLength = 46f, FogMost = 0.985f, SunFog = Rgb(0xF0B08C), SunFogAmount = 0.9f,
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
    // The only hour when the sun gets through: it is short, and it makes the rest darker.
    private static readonly ForestMood Noon = new ForestMood
    {
        Sun = Rgb(0xFFEFCB), SunPower = 1.32f, SunPitch = 58f, SunYaw = -16f,
        AmbientSky = Rgb(0x8398A6), AmbientSide = Rgb(0x6C7863), AmbientGround = Rgb(0x3A3A2A),
        Top = Rgb(0x3F6F98), Middle = Rgb(0x7FA6B6), Horizon = Rgb(0xC3CDB6), Cloud = Rgb(0xC9CFC8), Clouds = 0.62f, Halo = 0.55f, SunSize = 0.022f,
        Fog = Rgb(0x92A39A), FogStart = 11f, FogLength = 48f, FogMost = 0.96f, SunFog = Rgb(0xD8D2A8), SunFogAmount = 0.55f,
        FarHills = Rgb(0x6E8A92), NearHills = Rgb(0x4C6460), Wind = 0.6f,
        Wither = Rgb(0xECE4C4).WithAlpha(0.55f), MistHeight = 1.2f, Mist = 0.35f, MistStart = 11f, Edges = 0.3f
    };
    private static readonly ForestMood Golden = new ForestMood
    {
        Sun = Rgb(0xFFA85C), SunPower = 1.16f, SunPitch = 24f, SunYaw = 24f,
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
    // Between the sun and the moon there is a while with neither of them, when everything is blue.
    private static readonly ForestMood BlueHour = new ForestMood
    {
        Sun = Rgb(0x6A7CB8), SunPower = 0.3f, SunPitch = 9f, SunYaw = 40f,
        AmbientSky = Rgb(0x35406A), AmbientSide = Rgb(0x2E3350), AmbientGround = Rgb(0x171824),
        Top = Rgb(0x070B1E), Middle = Rgb(0x1E2A54), Horizon = Rgb(0x5C4A72), Cloud = Rgb(0x2A2C4C), Clouds = 0.85f, Halo = 0.4f, SunSize = 0.02f, Stars = 0.35f,
        Fog = Rgb(0x252C46), FogStart = 5.5f, FogLength = 36f, FogMost = 0.985f, SunFog = Rgb(0x4E4C78), SunFogAmount = 0.5f,
        FarHills = Rgb(0x2C3054), NearHills = Rgb(0x181A30), Night = 0.78f, Wind = 1.1f,
        Wither = Rgb(0xCBD0E0).WithAlpha(0.68f), MistHeight = 2.2f, Mist = 0.78f, MistStart = 4.7f, Edges = 0.64f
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
    // The fog that comes with a horde while there is light: it takes the colours away and hides who comes.
    private static readonly ForestMood Gloom = new ForestMood
    {
        Sun = Rgb(0xA9B0AC), SunPower = 0.42f, SunPitch = 40f, SunYaw = -34f,
        AmbientSky = Rgb(0x50595E), AmbientSide = Rgb(0x454B48), AmbientGround = Rgb(0x23231F),
        Top = Rgb(0x23292E), Middle = Rgb(0x434B4D), Horizon = Rgb(0x5F6764), Cloud = Rgb(0x2C3236), Clouds = 1f, Halo = 0.1f, SunSize = 0.014f,
        Fog = Rgb(0x4C5553), FogStart = 5.5f, FogLength = 33f, FogMost = 0.99f, SunFog = Rgb(0x5E6661), SunFogAmount = 0.4f,
        FarHills = Rgb(0x434C4C), NearHills = Rgb(0x343C3A), Night = 0.3f, Wind = 1.3f,
        Wither = Rgb(0xD0D2C8).WithAlpha(0.8f), MistHeight = 2.4f, Mist = 0.84f, MistStart = 4.5f, Edges = 0.64f
    };
    private static readonly ForestMood BossNight = new ForestMood
    {
        Sun = Rgb(0xA8E0A8), SunPower = 0.62f, SunPitch = 24f, SunYaw = -152f,
        AmbientSky = Rgb(0x28423C), AmbientSide = Rgb(0x22342E), AmbientGround = Rgb(0x111814),
        Top = Rgb(0x020605), Middle = Rgb(0x0A1C16), Horizon = Rgb(0x2C5038), Cloud = Rgb(0x142A22), Clouds = 0.95f, Halo = 0.85f, SunSize = 0.14f, Stars = 0.1f,
        Fog = Rgb(0x15281F), FogStart = 5f, FogLength = 30f, FogMost = 0.99f, SunFog = Rgb(0x4F8A62), SunFogAmount = 0.85f,
        FarHills = Rgb(0x2E5540), NearHills = Rgb(0x26472F), Night = 1f, Wind = 1.7f,
        Wither = Rgb(0xC4D8C4).WithAlpha(0.62f), MistHeight = 2.4f, Mist = 0.86f, MistStart = 4.5f, Edges = 0.76f
    };

    // The night has a story of its own: the moon gets through, and before the dawn comes the darkest hour.
    private static readonly ForestMood Moonlit = NightWith(0.78f, 0.95f, 6f, 37f, 0.6f, 0.62f), Darkest = NightWith(0.44f, 0.45f, 4f, 26f, 0.08f, 0.8f);

    /// <summary>The look of each hour. In between, one turns into the next.</summary>
    private static readonly float[] Hours = { 0f, 3.6f, 4.7f, 5.5f, 6.6f, 9f, 12.6f, 15.4f, 17.7f, 19.3f, 20.15f, 21f, 24f };
    private static readonly ForestMood[] Moods = { Moonlit, Darkest, Horde, BlueHour, Dawn, Day, Noon, Day, Golden, Dusk, BlueHour, Horde, Moonlit };

    private Light sun;
    private Material sky;
    private Camera view;
    private float bossShare, fogShare;
    private float gustPhase;

    /// <summary>0 by day, 1 at night, and a little when the fog of a horde covers the day.</summary>
    public static float Night { get; private set; }
    /// <summary>Where the light of the sun, or of the moon, goes. Shadows fall that way.</summary>
    public static Vector3 LightWay { get; private set; } = Vector3.down;
    /// <summary>What time it is in the forest, as it is seen. See <see cref="ForestDay"/>.</summary>
    public static float Clock { get; private set; } = ForestDay.FirstHour;
    public static Color High { get; private set; }
    public static Color Low { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        Night = 0f;
        LightWay = Vector3.down;
        Clock = ForestDay.FirstHour;
    }

    private void Start()
    {
        foreach (Light item in FindObjectsByType<Light>())
            if (item.type == LightType.Directional) sun = item;
        if (sun != null) sun.shadows = PictureLook.Shadows;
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
        float hours = Clock = ForestDay.Hours(session.ElapsedSeconds) + session.HoursAhead;
        bool horde = cycle.Phase == HordePhase.Horde;
        fogShare = Mathf.MoveTowards(fogShare, horde || cycle.TimeToNextHorde <= FogAhead ? 1f : 0f, Time.deltaTime / (horde ? FogComes : FogGoes));
        // The guardian of the forest brings its own light.
        bossShare = Mathf.MoveTowards(bossShare, horde && HordePlan.HasBoss(cycle.Round) ? 1f : 0f, Time.deltaTime / BossSeconds);

        ForestMood now = At(ForestDay.HourOf(hours));
        float light = 1f - now.Night, sunSize = now.SunSize;
        now = ForestMood.Blend(now, Gloom, Smooth(fogShare) * GloomMost * light);
        if (bossShare > 0f)
        {
            now = ForestMood.Blend(now, BossNight, Smooth(bossShare) * Mathf.Lerp(1f, BossByDay, light));
            // The sun does not grow into a moon.
            now.SunSize = Mathf.Lerp(now.SunSize, sunSize, light);
        }

        bool isSun = ForestDay.IsSun(hours);
        float way = ForestDay.WayOf(hours), height = Mathf.Sin(way * Mathf.PI);
        float pitch = Mathf.Max(Lowest, height * (isSun ? SunHeight : MoonHeight));
        Quaternion angles = Quaternion.Euler(pitch, isSun ? Mathf.Lerp(SunFrom, SunTo, way) : Mathf.Lerp(MoonFrom, MoonTo, way), 0f);
        Show(now, now.SunPower * ForestDay.Glow(hours), now.Sun, angles, session.Player.transform.position);
    }

    private static float Smooth(float share) => share * share * (3f - 2f * share);

    private static ForestMood At(float hour)
    {
        int next = 1;
        while (next < Hours.Length - 1 && hour > Hours[next]) next++;
        return ForestMood.Blend(Moods[next - 1], Moods[next], Mathf.InverseLerp(Hours[next - 1], Hours[next], hour));
    }

    private void Show(ForestMood mood, float power, Color light, Quaternion angles, Vector3 feet)
    {
        Night = mood.Night;
        High = mood.Top;
        Low = mood.Horizon;
        LightWay = angles * Vector3.forward;
        mood.Light(sun, power, light, angles, feet);
        gustPhase = mood.Blow(gustPhase);
        if (sky != null) mood.Paint(sky, power, light);
        else if (view != null) view.backgroundColor = mood.Fog;
    }

    /// <summary>A night like the others, with more or less moon and more or less fog.</summary>
    private static ForestMood NightWith(float power, float halo, float fogStart, float fogLength, float stars, float edges)
    {
        ForestMood night = Horde;
        night.SunPower = power;
        night.Halo = halo;
        night.FogStart = fogStart;
        night.FogLength = fogLength;
        night.Stars = stars;
        night.Edges = edges;
        return night;
    }

    private static Color Rgb(int value) => BerneoxPalette.Hex(value);
}
