// Floor of the forest. The map painted by ForestGround says what covers each place:
// red is trodden earth, green fallen leaves, blue shade, and alpha how fresh the grass is.
Shader "BERNEOX/Ground"
{
    Properties
    {
        [NoScaleOffset] _MapTex ("What covers the ground", 2D) = "black" {}
        [NoScaleOffset] _GrainTex ("Grain: grass, earth, leaves", 2D) = "gray" {}
        _MapSize ("Metres across the map", Float) = 160
        _GrainSize ("Metres across the grain", Float) = 6
        _GrassDark ("Grass, dark", Color) = (0.10, 0.19, 0.07, 1)
        _GrassLight ("Grass, light", Color) = (0.30, 0.44, 0.13, 1)
        _GrassDry ("Grass, dry", Color) = (0.50, 0.46, 0.17, 1)
        _EarthDark ("Earth, dark", Color) = (0.22, 0.14, 0.08, 1)
        _EarthLight ("Earth, light", Color) = (0.55, 0.39, 0.24, 1)
        _LeafDark ("Leaves, dark", Color) = (0.16, 0.12, 0.06, 1)
        _LeafLight ("Leaves, light", Color) = (0.47, 0.28, 0.10, 1)
        _Relief ("Relief of the grain", Range(0, 2)) = 0.9
        _Damp ("Shine of damp earth", Range(0, 2)) = 0.8
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "BerneoxCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _GrassDark;
            half4 _GrassLight;
            half4 _GrassDry;
            half4 _EarthDark;
            half4 _EarthLight;
            half4 _LeafDark;
            half4 _LeafLight;
            float _MapSize;
            float _GrainSize;
            half _Relief;
            half _Damp;
        CBUFFER_END

        TEXTURE2D(_MapTex);
        SAMPLER(sampler_MapTex);
        TEXTURE2D(_GrainTex);
        SAMPLER(sampler_GrainTex);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = (half3)TransformObjectToWorldNormal(input.normalOS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "BerneoxLighting.hlsl"

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 spot = input.positionWS.xz;
                half4 map = SAMPLE_TEXTURE2D(_MapTex, sampler_MapTex, spot / _MapSize + 0.5);
                half3 grain = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, spot / _GrainSize).rgb;
                // A second, larger reading hides that the grain repeats.
                half3 wide = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, spot.yx / (_GrainSize * 3.7)).rgb;

                half3 fresh = lerp(_GrassDark.rgb, _GrassLight.rgb, saturate(grain.r * 0.75h + wide.r * 0.35h));
                half3 dry = lerp(_GrassDark.rgb, _GrassDry.rgb, grain.r);
                half3 color = lerp(dry, fresh, saturate(map.a + (wide.g - 0.5h) * 0.5h));
                half3 leaves = lerp(_LeafDark.rgb, _LeafLight.rgb, grain.b);
                // The grain decides who wins at an edge, so the borders look worn and not blurred.
                half litter = smoothstep(0.35h, 0.75h, map.g + (grain.b - 0.5h) * 0.7h);
                color = lerp(color, leaves, litter);
                half3 earth = lerp(_EarthDark.rgb, _EarthLight.rgb, saturate(grain.g * 0.8h + wide.g * 0.25h));
                half path = smoothstep(0.38h, 0.62h, map.r + (grain.r - 0.5h) * 0.45h);
                // Rain washes the steepest slopes down to the earth.
                path = max(path, 0.8h * (1.0h - smoothstep(0.84h, 0.93h, normalize(input.normalWS).y + (grain.r - 0.5h) * 0.08h)));
                color = lerp(color, earth, path);

                color = BerneoxWithered(color);
                half open = 1.0h - map.b * 0.62h;
                half3 normalWS = normalize(input.normalWS);
                // Relief: what is a little nearer to the light tells whether this blade, leaf or pebble faces it.
                half3 kind = half3((1.0h - litter) * (1.0h - path), path, litter * (1.0h - path));
                half3 ahead = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, (spot + _BerneoxSunWay.xz * 0.045) / _GrainSize).rgb;
                half relief = clamp(dot(grain - ahead, kind) * _Relief, -0.35h, 0.45h);
                half3 light = BerneoxLight(input.positionWS, normalWS, input.positionCS, open, 0.05h) * (1.0h + relief);
                color *= light;
                // Damp earth shines towards the sun or the moon, and more where the mist has settled. Grass never does.
                half3 middle = normalize((half3)normalize(_WorldSpaceCameraPos.xyz - input.positionWS) + (half3)_BerneoxSunWay.xyz);
                half shine = saturate(dot(normalize(normalWS + half3(relief, 0.0h, -relief) * 0.35h), middle));
                shine *= shine; shine *= shine; shine *= shine; shine *= shine;
                color += GetMainLight().color * (shine * shine * (path * 0.7h + litter * 0.2h) * saturate(grain.g * 1.6h - 0.3h) * _Damp * (half)_BerneoxMist.y * saturate(light.g * 1.6h));
                return half4(BerneoxEdges(BerneoxHaze(color, input.positionWS), input.positionCS), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment DepthFragment

            half4 DepthFragment(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment NormalsFragment

            half4 NormalsFragment(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
