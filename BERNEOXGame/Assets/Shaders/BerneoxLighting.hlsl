#ifndef BERNEOX_LIGHTING_INCLUDED
#define BERNEOX_LIGHTING_INCLUDED

// Painted look: a soft step between light and shadow, coloured ambient light and no shine.

half BerneoxRamp(half3 normalWS, float3 way, half wrap)
{
    half facing = (half)dot(normalWS, way);
    half open = saturate((facing + wrap) / (1.0h + wrap));
    return lerp(open, smoothstep(0.12h, 0.62h, open), 0.55h);
}

/// <param name="shadowed">0 for what does not take the shadow of the sun: the hands of the first person, inside the one of their own body.</param>
half3 BerneoxLight(float3 positionWS, half3 normalWS, float4 positionCS, half occlusion, half wrap, half shadowed)
{
    half3 light = SampleSH(normalWS) * occlusion;
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, half4(1, 1, 1, 1));
    light += sun.color * (BerneoxRamp(normalWS, sun.direction, wrap) * lerp(1.0h, (half)sun.shadowAttenuation, shadowed) * lerp(0.55h, 1.0h, occlusion));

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
    return BerneoxLight(positionWS, normalWS, positionCS, occlusion, wrap, 1.0h);
}

#endif
