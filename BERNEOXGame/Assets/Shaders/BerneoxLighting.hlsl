#ifndef BERNEOX_LIGHTING_INCLUDED
#define BERNEOX_LIGHTING_INCLUDED

// Painted look: a soft step between light and shadow and coloured ambient light. Phones that can, add relief and shine.

half BerneoxRamp(half3 normalWS, float3 way, half wrap)
{
    half facing = (half)dot(normalWS, way);
    half open = saturate((facing + wrap) / (1.0h + wrap));
    return lerp(open, smoothstep(0.12h, 0.62h, open), 0.55h);
}

/// <param name="shadowed">0 for what does not take the shadow of the sun: the hands of the first person, inside the one of their own body.</param>
/// <param name="lit">How much of the sun arrives here, for what shines.</param>
half3 BerneoxLight(float3 positionWS, half3 normalWS, float4 positionCS, half occlusion, half wrap, half shadowed, out half lit)
{
    half3 light = SampleSH(normalWS) * occlusion;
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, half4(1, 1, 1, 1));
    lit = lerp(1.0h, (half)sun.shadowAttenuation, shadowed);
    light += sun.color * (BerneoxRamp(normalWS, sun.direction, wrap) * lit * lerp(0.55h, 1.0h, occlusion));

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    #if USE_CLUSTER_LIGHT_LOOP
    UNITY_LOOP for (uint extra = 0; extra < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); extra++)
    {
        Light other = GetAdditionalLight(extra, positionWS);
        light += other.color * (BerneoxRamp(normalWS, other.direction, wrap) * other.distanceAttenuation);
    }
    #endif
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light lamp = GetAdditionalLight(lightIndex, positionWS);
        light += lamp.color * (BerneoxRamp(normalWS, lamp.direction, 0.45h) * lamp.distanceAttenuation);
    LIGHT_LOOP_END
#endif
    return light;
}

half3 BerneoxLight(float3 positionWS, half3 normalWS, float4 positionCS, half occlusion, half wrap)
{
    half lit;
    return BerneoxLight(positionWS, normalWS, positionCS, occlusion, wrap, 1.0h, lit);
}

/// Turns a normal with the slope of a relief that is painted in the texture. The way of the texture over the surface comes
/// from the picture itself, so models do not have to carry it.
half3 BerneoxRelief(half3 normalWS, float3 positionWS, float2 uv, half2 slope)
{
    float3 px = ddx(positionWS), py = ddy(positionWS);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(py, normalWS), b = cross(normalWS, px);
    float3 along = a * ux.x + b * uy.x, across = a * ux.y + b * uy.y;
    float most = max(dot(along, along), dot(across, across));
    // Seen from behind, or in a picture that is drawn upside down, right and left change places.
    float side = dot(cross(px, py), normalWS) < 0.0 ? -1.0 : 1.0;
    return (half3)normalize(normalWS + (along * slope.x + across * slope.y) * (side * rsqrt(max(most, 1e-20))));
}

/// What a surface gives back: a small light of the sun or the moon, and at a low angle the colour of the haze around.
/// <param name="shine">0 for cloth and dry earth, 1 for glass.</param>
half3 BerneoxShine(half3 normalWS, half3 view, half shine, Light sun, half shadow)
{
    half power = exp2(1.0h + shine * 8.0h);
    half3 middle = (half3)SafeNormalize(view + (half3)sun.direction);
    half glint = pow(saturate(dot(normalWS, middle)), power) * shine * shine * (0.25h + shine * 1.6h) * step(0.0h, (half)dot(normalWS, (half3)sun.direction));
    half edge = 1.0h - saturate(dot(normalWS, view));
    edge *= edge;
    return sun.color * (glint * shadow) + _BerneoxFogColor.rgb * (edge * edge * shine * shine * 0.6h);
}

/// Light that comes in through the back of something thin and leaves by the side that is seen: a leaf, an ear, wax.
half3 BerneoxThrough(half3 normalWS, half3 view, Light sun, half amount)
{
    half behind = saturate(dot(view, -(half3)SafeNormalize((half3)sun.direction + normalWS * 0.35h)));
    return sun.color * (behind * behind * behind * amount);
}

TEXTURE2D(_BerneoxMirror);
SAMPLER(sampler_BerneoxMirror);

/// The world upside down, as still water or a wet street shows it: see PlanarMirror. The slope of the surface breaks it.
half3 BerneoxMirrored(float4 positionCS, half2 slope)
{
    float2 at = GetNormalizedScreenSpaceUV(positionCS);
    return SAMPLE_TEXTURE2D(_BerneoxMirror, sampler_BerneoxMirror, float2(at.x + slope.x * 0.06, 1.0 - at.y + abs(slope.y) * 0.05)).rgb;
}

#endif
