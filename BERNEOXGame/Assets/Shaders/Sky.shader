// Painted sky: three colours, sun or moon, stars, slow clouds and two rows of distant hills.
Shader "BERNEOX/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.24, 0.42, 0.74, 1)
        _Middle ("Middle", Color) = (0.62, 0.74, 0.86, 1)
        _Horizon ("Horizon", Color) = (0.93, 0.86, 0.74, 1)
        _Sun ("Sun or moon", Color) = (1, 0.94, 0.78, 1)
        _SunSize ("Size of the disc", Range(0.001, 0.1)) = 0.02
        _Halo ("Halo", Range(0, 1)) = 0.5
        _Stars ("Stars", Range(0, 1)) = 0
        _Clouds ("Clouds", Range(0, 1)) = 0.5
        _CloudColor ("Cloud colour", Color) = (1, 0.98, 0.95, 1)
        _Aurora ("Lights of the north", Range(0, 1)) = 0
        _FarHills ("Far hills", Color) = (0.52, 0.62, 0.74, 1)
        _NearHills ("Near hills", Color) = (0.33, 0.45, 0.47, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BerneoxCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Middle;
                half4 _Horizon;
                half4 _Sun;
                half4 _CloudColor;
                half4 _FarHills;
                half4 _NearHills;
                half _SunSize;
                half _Halo;
                half _Stars;
                half _Clouds;
                half _Aurora;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 way : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz));
                output.way = input.positionOS.xyz;
                return output;
            }

            float Random(float2 cell)
            {
                return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
            }

            float Noise(float2 at)
            {
                float2 cell = floor(at);
                float2 within = at - cell;
                within = within * within * (3.0 - 2.0 * within);
                float low = lerp(Random(cell), Random(cell + float2(1, 0)), within.x);
                float high = lerp(Random(cell + float2(0, 1)), Random(cell + float2(1, 1)), within.x);
                return lerp(low, high, within.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 way = normalize(input.way);
                float height = way.y;
                half3 color = lerp(_Horizon.rgb, _Middle.rgb, (half)smoothstep(0.0, 0.22, height));
                color = lerp(color, _Top.rgb, (half)smoothstep(0.14, 0.75, height));

                // Stars live in a grid laid over the dome.
                float2 dome = way.xz / (1.0 + max(height, 0.0)) * 42.0;
                float2 cell = floor(dome);
                float chance = Random(cell);
                float2 heart = 0.2 + 0.6 * float2(Random(cell + 7.1), Random(cell + 3.7));
                float star = saturate(1.0 - length(dome - cell - heart) * 9.0) * step(0.72, chance);
                color += (half)(star * chance * smoothstep(0.05, 0.35, height)) * _Stars;

                float facing = dot(way, _BerneoxSunWay.xyz);
                half disc = (half)smoothstep(1.0 - _SunSize * 0.055, 1.0 - _SunSize * 0.045, facing);
                half halo = (half)(pow(saturate(facing), 24.0) * 0.45 + pow(saturate(facing), 5.0) * 0.16) * _Halo;
                color += _Sun.rgb * halo;
                // At night it is a moon, and it has its dark seas.
                half seas = (half)(smoothstep(0.42, 0.68, Noise(way.xz * 34.0 + way.y * 21.0)) * _BerneoxFog.w);
                color = lerp(color, _Sun.rgb * (1.5h - 0.62h * seas), disc);

                float2 drift = way.xz / max(height + 0.12, 0.05) * 1.1 + _BerneoxWind.z * 0.006;
                float puff = Noise(drift) * 0.62 + Noise(drift * 2.3 + 5.0) * 0.38;
                half cloud = (half)(smoothstep(0.52, 0.80, puff) * smoothstep(0.03, 0.20, height)) * _Clouds;
                color = lerp(color, _CloudColor.rgb + _Sun.rgb * halo * 0.6h, cloud * 0.8h);

                // A curtain of light that folds slowly over the north, green below and violet above.
                if (_Aurora > 0.0h && way.z > 0.0)
                {
                    float sway = _BerneoxWind.z, across = way.x / max(way.z, 0.2);
                    float low = 0.075 + 0.03 * sin(across * 4.0 + sway * 0.21) + 0.012 * sin(across * 11.0 - sway * 0.4);
                    float folds = Noise(float2((across * 5.0 + sin(across * 7.0 + sway * 0.35) * 0.5) * 3.0 + sway * 0.12, height * 3.0));
                    half curtain = (half)(smoothstep(low, low + 0.03, height) * (1.0 - smoothstep(low + 0.04, low + 0.30, height)) * (0.45 + 0.55 * folds));
                    color += lerp(half3(0.10h, 0.95h, 0.52h), half3(0.55h, 0.22h, 0.95h), (half)smoothstep(0.0, 0.17, height - low)) * (curtain * _Aurora * 0.75h);
                }

                // Distant hills, and in front of them the tips of an endless forest.
                float angle = atan2(way.x, way.z);
                float farLine = 0.055 + sin(angle * 3.0 + 0.6) * 0.022 + sin(angle * 7.0 + 2.1) * 0.012 + sin(angle * 17.0) * 0.004;
                color = lerp(color, lerp(_Horizon.rgb, _FarHills.rgb, 0.75h), 1.0h - (half)smoothstep(farLine - 0.003, farLine + 0.003, height));
                float saw = abs(frac(angle * 27.0) - 0.5) * 2.0;
                float tip = abs(frac(angle * 43.0 + 0.3) - 0.5) * 2.0;
                float nearLine = 0.012 + sin(angle * 5.0 + 1.0) * 0.010 + (1.0 - saw) * 0.012 + (1.0 - tip) * 0.008;
                color = lerp(color, _NearHills.rgb, 1.0h - (half)smoothstep(nearLine - 0.002, nearLine + 0.002, height));
                color = lerp(color, _BerneoxFogColor.rgb, 1.0h - (half)smoothstep(-0.03, 0.03, height));
                return half4(BerneoxEdges(color, input.positionCS), 1.0h);
            }
            ENDHLSL
        }
    }
}
