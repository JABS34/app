// Still water of the pond, painted and opaque so it costs little on a phone.
// Vertex colours: red is how close the shore is.
Shader "BERNEOX/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.05, 0.20, 0.27, 1)
        _Shallow ("Near the shore", Color) = (0.24, 0.52, 0.47, 1)
        _Foam ("Foam", Color) = (0.86, 0.95, 0.92, 1)
        _Mirror ("How much sky it shows", Range(0, 1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            // The road of the piano goes in under the sea, and from there its surface is a ceiling of light.
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BerneoxCommon.hlsl"
            #include "BerneoxLighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Shallow;
                half4 _Foam;
                half _Mirror;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 data : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half2 kind : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.kind = input.data.rg;
                return output;
            }

            half4 Fragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 spot = input.positionWS.xz;
                float phase = _BerneoxWind.z;
                // From below, or through a wall of water, it is only light. The sea also comes up as a slope, so its height would not tell.
                half through = IS_FRONT_VFACE(face, input.kind.y, 1.0h), shore = input.kind.x;
                half3 inside = 0.0h;
                UNITY_BRANCH
                if (through > 0.0h)
                {
                    half net = BerneoxCaustics(float2(spot.x + input.positionWS.y * 1.3, spot.y) * 0.45, phase);
                    inside = lerp(_Shallow.rgb, _BerneoxSunFog.rgb, 0.45h) * (0.75h + net * 0.9h);
                    if (through >= 1.0h) return half4(BerneoxEdges(BerneoxHaze(inside, input.positionWS), input.positionCS), 1.0h);
                }
                float2 slope;
                slope.x = cos(spot.x * 1.7 + phase * 0.9) + cos(spot.x * 2.9 + spot.y * 2.1 - phase * 1.3) * 0.7;
                slope.y = cos(spot.y * 1.9 - phase * 0.8) + cos(spot.y * 3.1 - spot.x * 1.7 + phase * 1.1) * 0.7;
                half3 normalWS = (half3)normalize(float3(slope.x * 0.045, 1.0, slope.y * 0.045));
                half3 view = (half3)normalize(_WorldSpaceCameraPos.xyz - input.positionWS);

                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1, 1, 1, 1));
                half3 light = SampleSH(normalWS) + sun.color * saturate(dot(normalWS, sun.direction)) * sun.shadowAttenuation;
                half3 color = lerp(_Deep.rgb, _Shallow.rgb, shore * shore) * light;

                // Where it is shallow the bottom is seen, with the net of light that the waves throw on it.
                color += _Shallow.rgb * sun.color * (BerneoxCaustics(spot + (float2)view.xz * 0.6, phase) * shore * (half)_BerneoxFine.y * sun.shadowAttenuation * 0.8h);

                half grazing = 1.0h - saturate(dot(normalWS, view));
                half3 above = _BerneoxFogColor.rgb;
                UNITY_BRANCH
                if (_BerneoxFine.z > 0.0) above = lerp(above, BerneoxMirrored(input.positionCS, (half2)slope * 0.5h), (half)_BerneoxFine.z);
                // From above water lets one see through it, and from the side it is a mirror.
                half seen = lerp(grazing * grazing * _Mirror, 0.06h + 0.86h * grazing * grazing * grazing, (half)saturate(_BerneoxFine.z));
                color = lerp(color, above, seen);
                half3 middle = normalize(view + (half3)sun.direction);
                half spark = pow(saturate(dot(normalWS, middle)), 180.0h);
                color += sun.color * spark * sun.shadowAttenuation * 1.4h;

                // Two rings of foam that breathe against the shore.
                float ring = sin(shore * 26.0 - phase * 0.9 + sin(spot.x * 1.3) + sin(spot.y * 1.1));
                color = lerp(color, inside, through);
                half foam = (half)(smoothstep(0.80, 0.95, shore + ring * 0.06) * 0.75);
                color = lerp(color, _Foam.rgb * light, foam);
                return half4(BerneoxEdges(BerneoxHaze(color, input.positionWS), input.positionCS), 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
