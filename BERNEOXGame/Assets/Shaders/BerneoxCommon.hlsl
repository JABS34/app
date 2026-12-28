#ifndef BERNEOX_COMMON_INCLUDED
#define BERNEOX_COMMON_INCLUDED

// Values shared by the whole forest. ForestSky writes them once per frame. Before that they are
// zero, which means no wind, no fog and lamps at their resting brightness.
float4 _BerneoxWind;      // xy: direction by strength, z: phase, w: how much the leaves tremble
float4 _BerneoxFeet;      // xyz: where the survivor stands, w: 1 while grass bends away
float4 _BerneoxFog;       // x: start, y: 1 / length, z: most it can cover, w: night, from 0 to 1
half4 _BerneoxFogColor;
half4 _BerneoxSunFog;     // rgb: colour of the haze towards the sun, a: how strong it is
float4 _BerneoxSunWay;    // xyz: towards the sun or the moon
half4 _BerneoxWither;     // rgb: what the leaves turn into, a: how much of the forest has withered
float4 _BerneoxMist;      // x: how high the mist rises, y: how thick it is, z: metres to where it begins, w: how dark the edges of the picture are
// How much detail this phone can draw. PictureLook writes it; zero is the plainest picture.
float4 _BerneoxFine;      // x: relief, cracks and shine of each material, y: light through leaves and skin, z: how much of the mirror is seen, w: net of light under the water
float4 _BerneoxMirrorAt;  // y: height of the still surface that the mirror was drawn for

/// Takes the life out of a colour. First out of what is green, so that skin, cloth and fire are still told apart.
half3 BerneoxWithered(half3 paint)
{
    half plain = dot(paint, half3(0.30h, 0.59h, 0.11h));
    half green = saturate((paint.g - max(paint.r, paint.b)) * 4.0h / max(paint.g, 0.04h));
    return lerp(paint, plain * _BerneoxWither.rgb, _BerneoxWither.a * lerp(0.32h, 1.0h, green));
}

/// The last step of film: the ACES curve, so that what is very bright closes little by little instead of burning into a
/// flat stain, and lights turn white at their heart. The real curve crushes the dark, where this forest lives, so what is
/// under a tenth stays as it was.
half3 BerneoxFilm(half3 color)
{
    half3 u = min(color, 24.0h) * 0.8h;
    half3 film = u * (2.51h * u + 0.03h) / (u * (2.43h * u + 0.59h) + 0.14h);
    return lerp(film, color, 1.0h / (1.0h + color * color * 60.0h));
}

/// The net of light that waves gather on the bottom and on the shore: where two folds of the surface meet, it shines.
half BerneoxCaustics(float2 at, float phase)
{
    float2 p = at * 1.5 + float2(sin(at.y * 0.83 + phase * 0.31), sin(at.x * 0.71 - phase * 0.27)) * 0.9;
    float one = 1.0 - abs(sin(p.x * 1.7 + phase * 0.62 + sin(p.y * 1.9 - phase * 0.41) * 1.3));
    float two = 1.0 - abs(sin(p.y * 1.5 - phase * 0.53 + sin(p.x * 2.1 + phase * 0.37) * 1.2));
    one *= one; two *= two;
    return (half)saturate(one * one * 0.55 + two * two * 0.55 + one * two * 1.6);
}

/// The corners of the picture go dark, as when somebody carries the only light.
half3 BerneoxEdges(half3 color, float4 positionCS)
{
    float2 from = GetNormalizedScreenSpaceUV(positionCS) - 0.5;
    return BerneoxFilm(color * (half)(1.0 - _BerneoxMist.w * saturate(dot(from, from) * 2.6 - 0.3)));
}

/// Moves a vertex with the wind. data.r is how many metres it may travel and data.b how much it trembles.
float3 BerneoxSway(float3 positionWS, half4 data)
{
    float reach = data.r;
    if (reach <= 0.0005) return positionWS;
    float phase = _BerneoxWind.z;
    // Whole crowns move together and the gust crosses the forest.
    float place = dot(positionWS.xz, float2(0.21, 0.17));
    float gust = sin(phase + place) * 0.6 + sin(phase * 0.43 + place * 0.37) * 0.4;
    float2 strength = _BerneoxWind.xy;
    positionWS.xz += strength * reach * (0.55 + gust);
    float flutter = sin(phase * 5.3 + positionWS.x * 3.1 + positionWS.z * 2.3 + positionWS.y * 2.7);
    positionWS.y += flutter * data.b * _BerneoxWind.w * 0.05;
    positionWS.x += flutter * data.b * _BerneoxWind.w * 0.03;

    // Low plants open where somebody walks.
    float2 away = positionWS.xz - _BerneoxFeet.xz;
    float close = saturate(1.0 - dot(away, away) * 1.2) * saturate(1.0 - (positionWS.y - _BerneoxFeet.y) * 0.8) * _BerneoxFeet.w;
    positionWS.xz += away * close * min(reach * 6.0, 1.0);
    positionWS.y -= close * min(reach * 2.0, 0.16);
    return positionWS;
}

/// rgb: colour of the haze there, a: how much of it covers what is behind.
half4 BerneoxHazeAt(float3 positionWS)
{
    float3 offset = positionWS - _WorldSpaceCameraPos.xyz;
    float apart = length(offset);
    half amount = (half)min(saturate((apart - _BerneoxFog.x) * _BerneoxFog.y), _BerneoxFog.z);
    // Squared, so the haze arrives softly and still closes the horizon.
    amount *= amount * (3.0h - 2.0h * amount);
    // Mist that lies on the ground and drifts with the wind.
    float low = saturate(1.0 - positionWS.y / max(_BerneoxMist.x, 0.01));
    float drift = sin(positionWS.x * 0.27 + positionWS.z * 0.11 + _BerneoxWind.z * 0.23) + sin(positionWS.z * 0.31 - positionWS.x * 0.13 - _BerneoxWind.z * 0.17);
    half mist = (half)(low * low * saturate((apart - _BerneoxMist.z) * 0.09) * _BerneoxMist.y * (0.72 + 0.14 * drift));
    amount = 1.0h - (1.0h - amount) * (1.0h - mist);
    half towards = (half)saturate(dot(offset / max(apart, 0.01), _BerneoxSunWay.xyz));
    half3 haze = lerp(_BerneoxFogColor.rgb, _BerneoxSunFog.rgb, towards * towards * towards * _BerneoxSunFog.a);
    return half4(haze, amount);
}

half3 BerneoxHaze(half3 color, float3 positionWS)
{
    half4 haze = BerneoxHazeAt(positionWS);
    return lerp(color, haze.rgb, haze.a);
}

#endif
