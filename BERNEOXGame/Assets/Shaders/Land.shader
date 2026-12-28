// The ground under the road of the piano: one surface from the city to the stars. PianoGround decides the colour of each
// point, so a landscape turns into the next one without an edge, and this adds what is too small for a mesh: the grain, the
// waves that the wind leaves in the sand and the shine of what is wet.
// Vertex colours: rgb is the ground and alpha how wet it is. The first texture place says how much it waves (x) and whether
// its grain is that of grass (1) or that of earth (0).
Shader "BERNEOX/Land"
{
    Properties
    {
        [NoScaleOffset] _GrainTex ("Grain: grass, earth, leaves", 2D) = "gray" {}
        _GrainSize ("Metres across the grain", Float) = 5
        _Relief ("Relief of the grain", Range(0, 2)) = 0.9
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
            float _GrainSize;
            half _Relief;
        CBUFFER_END

        TEXTURE2D(_GrainTex);
        SAMPLER(sampler_GrainTex);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 paint : COLOR;
            float2 kind : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half4 paint : TEXCOORD2;
            half2 kind : TEXCOORD3;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = (half3)TransformObjectToWorldNormal(input.normalOS);
            output.paint = input.paint;
            output.kind = (half2)input.kind;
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
            #include "BerneoxLighting.hlsl"

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 spot = input.positionWS.xz;
                half3 grain = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, spot / _GrainSize).rgb;
                // A second, larger reading hides that the grain repeats.
                half wide = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, spot.yx / (_GrainSize * 4.3)).g;
                half fine = lerp(grain.g, grain.r, input.kind.y);
                half3 color = input.paint.rgb * lerp(0.7h, 1.22h, saturate(fine * 0.65h + wide * 0.45h));
                half3 normalWS = normalize(input.normalWS);
                float3 away = _WorldSpaceCameraPos.xyz - input.positionWS;
                half apart = (half)length(away), relief = 0.0h, lit;
                half3 view = (half3)(away / max(apart, 0.01h));

                UNITY_BRANCH
                if (_BerneoxFine.x > 0.0)
                {
                    // Relief: what is a little nearer to the light tells whether this blade or pebble faces it.
                    half3 ahead = SAMPLE_TEXTURE2D(_GrainTex, sampler_GrainTex, (spot + _BerneoxSunWay.xz * 0.045) / _GrainSize).rgb;
                    relief = clamp((fine - lerp(ahead.g, ahead.r, input.kind.y)) * _Relief, -0.35h, 0.45h);
                    // The waves of the wind, crooked and never two alike. Far away they would only flicker.
                    half near = saturate(1.0h - apart / 44.0h) * input.kind.x;
                    float wave = spot.y * 5.4 + spot.x * 1.3 + wide * 8.0 + sin(spot.x * 0.9 + spot.y * 0.3) * 1.4;
                    normalWS = normalize(normalWS + half3(0.1h, 0.0h, 0.42h) * ((half)cos(wave) * near));
                    color *= 1.0h + (half)sin(wave) * near * 0.07h;
                }

                half3 light = BerneoxLight(input.positionWS, normalWS, input.positionCS, 1.0h, 0.05h, 1.0h, lit) * (1.0h + relief);
                // Wet earth is darker, and shines.
                half wet = input.paint.a;
                color *= light * (1.0h - wet * 0.3h);
                UNITY_BRANCH
                if (_BerneoxFine.x + _BerneoxFine.w > 0.0)
                {
                    half3 soft = normalize(normalWS + half3(relief, 0.0h, -relief) * 0.3h);
                    color += BerneoxShine(soft, view, wet * 0.8h, GetMainLight(), lit);
                    color += input.paint.rgb * (half3(0.75h, 1.0h, 0.95h) * (BerneoxCaustics(spot, _BerneoxWind.z) * (half)_BerneoxFine.w * saturate(normalWS.y)));
                }
                // The puddles of a wet street show the world upside down.
                UNITY_BRANCH
                if (_BerneoxFine.z > 0.0 && abs(input.positionWS.y - _BerneoxMirrorAt.y) < 0.12)
                {
                    half edge = 1.0h - saturate(view.y), puddle = smoothstep(0.42h, 0.6h, wide) * wet;
                    color = lerp(color, BerneoxMirrored(input.positionCS, half2(relief, relief) * 0.6h), puddle * (0.2h + 0.6h * edge * edge) * (half)_BerneoxFine.z);
                }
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
