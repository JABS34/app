// The few things of the Universal Render Pipeline that the shaders of BERNEOX use, with the same shape and no real
// content. It lets a compiler read them without Unity: see check.py.
#define CBUFFER_START(name) cbuffer name {
#define CBUFFER_END };
#define TEXTURE2D(name) Texture2D name
#define SAMPLER(name) SamplerState name
#define SAMPLE_TEXTURE2D(name, state, uv) name.Sample(state, uv)
#define SAMPLE_TEXTURE2D_LOD(name, state, uv, lod) name.SampleLevel(state, uv, lod)
#define TRANSFORM_TEX(uv, name) ((uv) * name##_ST.xy + name##_ST.zw)
#define UNITY_VERTEX_INPUT_INSTANCE_ID uint instanceID : SV_InstanceID;
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_SETUP_INSTANCE_ID(input)
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output)
#define UNITY_LOOP [loop]
#define UNITY_REVERSED_Z 1
#define UNITY_NEAR_CLIP_VALUE 1.0
#define URP_FP_DIRECTIONAL_LIGHTS_COUNT 1u
#define MAX_VISIBLE_LIGHTS 32u
#define LIGHT_LOOP_BEGIN(count) for (uint lightIndex = 0u; lightIndex < count; lightIndex++) {
#define LIGHT_LOOP_END }
#define UnityObjectToClipPos(v) TransformObjectToHClip(v.xyz)

cbuffer UnityStub
{
    float4x4 stub_ObjectToWorld, stub_WorldToClip;
    float3 _WorldSpaceCameraPos;
    float4 _ScreenParams, _ProjectionParams, _Time, _ZBufferParams;
    float4 _MainLightPosition;
    half4 _MainLightColor;
};

struct Light { half3 direction; half3 color; float distanceAttenuation; half shadowAttenuation; uint layerMask; };
struct InputData { float3 positionWS; float4 positionCS; float3 normalWS; half3 viewDirectionWS; float4 shadowCoord; float2 normalizedScreenSpaceUV; };

float3 TransformObjectToWorld(float3 p) { return mul(stub_ObjectToWorld, float4(p, 1.0)).xyz; }
float3 TransformObjectToWorldDir(float3 d) { return mul((float3x3)stub_ObjectToWorld, d); }
float3 TransformObjectToWorldNormal(float3 n) { return mul((float3x3)stub_ObjectToWorld, n); }
float4 TransformWorldToHClip(float3 p) { return mul(stub_WorldToClip, float4(p, 1.0)); }
float4 TransformObjectToHClip(float3 p) { return TransformWorldToHClip(TransformObjectToWorld(p)); }
float3 ApplyShadowBias(float3 p, float3 n, float3 way) { return p + n * 0.01 + way * 0.01; }
float4 TransformWorldToShadowCoord(float3 p) { return float4(p, 1.0); }
float2 GetNormalizedScreenSpaceUV(float4 p) { return p.xy / _ScreenParams.xy; }
half3 SampleSH(half3 n) { return n * 0.5h + 0.5h; }
Light GetMainLight() { Light l; l.direction = (half3)_MainLightPosition.xyz; l.color = _MainLightColor.rgb; l.distanceAttenuation = 1.0; l.shadowAttenuation = 1.0h; l.layerMask = 1u; return l; }
Light GetMainLight(float4 shadowCoord, float3 p, half4 mask) { Light l = GetMainLight(); l.shadowAttenuation = (half)shadowCoord.x * mask.x; return l; }
Light GetAdditionalLight(uint i, float3 p) { Light l = GetMainLight(); l.distanceAttenuation = 1.0 / (1.0 + dot(p, p) + i); return l; }
uint GetAdditionalLightsCount() { return 4u; }
