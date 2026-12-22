// Sparks, smoke, dust, fireflies, petals and marks on the ground, all in one draw call.
// The colour already carries its opacity: alpha 0 adds light and alpha 1 covers what is behind.
Shader "BERNEOX/Spark"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;      // xy: from -1 to 1 across the quad, z: 0 soft disc, 1 leaf, 2 ring
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz));
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float away = length(input.uv.xy);
                half disc = (half)saturate(1.0 - away);
                disc = disc * disc * (3.0h - 2.0h * disc);
                half leaf = (half)saturate((1.0 - abs(input.uv.x) - input.uv.y * input.uv.y) * 6.0);
                half ring = (half)(saturate((1.0 - away) * 14.0) * saturate((away - 0.80) * 14.0) + saturate((1.0 - away) * 20.0) * 0.22);
                half shape = input.uv.z < 0.5 ? disc : input.uv.z < 1.5 ? leaf : ring;
                return input.color * shape;
            }
            ENDHLSL
        }
    }
}
