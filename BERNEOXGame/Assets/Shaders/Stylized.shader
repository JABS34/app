// Everything modelled for the forest: characters, structures, trees and plants.
// Vertex colours are data, not paint: red is how far the wind moves the point, in metres,
// green is how much light reaches it, and blue how much it trembles.
Shader "BERNEOX/Stylized"
{
    Properties
    {
        [MainTexture] _BaseMap ("Atlas", 2D) = "white" {}
        [NoScaleOffset] _GlowMap ("Glow", 2D) = "black" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _GlowStrength ("Glow strength", Range(0, 6)) = 2.2
        _Wrap ("Light around edges", Range(0, 1)) = 0.2
        _Rim ("Rim light", Range(0, 1)) = 0
        _Shadowed ("Takes the shadow of the sun", Range(0, 1)) = 1
        _Flash ("Flash (alpha is the amount)", Color) = (1, 1, 1, 0)
        _Dye ("Dye (alpha: 0 only what is violet, 1 everything)", Color) = (1, 1, 1, 0)
        [Toggle(_DYED)] _Dyed ("Dyed", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "BerneoxCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _Flash;
            half4 _Dye;
            half _GlowStrength;
            half _Wrap;
            half _Rim;
            half _Shadowed;
            half _Cull;
            half _Dyed;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_GlowMap);
        SAMPLER(sampler_GlowMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 data : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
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
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ _DYED
            #include "BerneoxLighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half light : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = BerneoxSway(TransformObjectToWorld(input.positionOS.xyz), input.data);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = (half3)TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.light = input.data.g;
                return output;
            }

            #if defined(_DYED)
            /// Another colour, with the same folds. Of everything that the survivor wears only the jacket is violet.
            half3 Dyed(half3 paint)
            {
                half most = max(paint.b, 0.02h), shade = dot(paint, half3(0.30h, 0.59h, 0.11h));
                half violet = saturate((paint.b - max(paint.r, paint.g)) * 3.0h / most) * saturate((paint.r - paint.g) * 16.0h / most);
                // A flame stays pale where it is hottest.
                half3 cloth = _Dye.rgb * (shade * 5.2h), fire = lerp(_Dye.rgb * (shade * 1.6h), 1.0h, saturate(shade * 1.5h - 0.75h));
                return lerp(paint, lerp(cloth, fire, _Dye.a), max(violet, _Dye.a));
            }
            #endif

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                paint = BerneoxWithered(paint);
                #if defined(_DYED)
                paint = Dyed(paint);
                #endif
                half3 light = BerneoxLight(input.positionWS, normalWS, input.positionCS, input.light, _Wrap, _Shadowed);
                half3 color = paint * light;

                half3 view = (half3)normalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                half edge = 1.0h - saturate(dot(normalWS, view));
                color += edge * edge * edge * _Rim * (light * 0.6h + 0.12h);

                // Windows and lanterns wake up at night.
                half3 glow = SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, input.uv).rgb;
                #if defined(_DYED)
                glow = lerp(glow, Dyed(glow), _Dye.a);
                #endif
                glow *= _GlowStrength * lerp(0.45h, 1.0h, (half)_BerneoxFog.w);
                color = lerp(color + glow, _Flash.rgb, _Flash.a);
                // Eyes and windows are the last thing that the haze hides.
                half4 haze = BerneoxHazeAt(input.positionWS);
                color = lerp(color, haze.rgb, haze.a) + glow * (haze.a * 0.55h * (half)_BerneoxFog.w);
                return half4(BerneoxEdges(color, input.positionCS), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing

            float3 _LightDirection;

            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = BerneoxSway(TransformObjectToWorld(input.positionOS.xyz), input.data);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return positionCS;
            }

            half4 ShadowFragment() : SV_Target
            {
                return 0;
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
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            float4 DepthVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(BerneoxSway(TransformObjectToWorld(input.positionOS.xyz), input.data));
            }

            half4 DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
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
            #pragma vertex NormalsVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings NormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformWorldToHClip(BerneoxSway(TransformObjectToWorld(input.positionOS.xyz), input.data));
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 NormalsFragment(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
