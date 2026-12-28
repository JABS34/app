// Declarations, written for this check, of the few engine functions that the BERNEOX shaders call.
// They only let a compiler read our code: the pictures and the real behaviour come from Unity.
#define FRONT_FACE_TYPE bool
#define FRONT_FACE_SEMANTIC SV_IsFrontFace
#define IS_FRONT_VFACE(face, front, back) ((face) ? (front) : (back))
#define TEXTURE2D(name) Texture2D<half4> name
#define SAMPLER(name) SamplerState name
#define SAMPLE_TEXTURE2D(name, state, uv) name.Sample(state, uv)
#define TRANSFORM_TEX(uv, name) ((uv) * name##_ST.xy + name##_ST.zw)
#define CBUFFER_START(name) cbuffer name {
#define CBUFFER_END }
#define UNITY_VERTEX_INPUT_INSTANCE_ID uint instanceID : SV_InstanceID;
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_SETUP_INSTANCE_ID(input)
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output)
#define UNITY_REVERSED_Z 1
#define UNITY_NEAR_CLIP_VALUE 1.0
#define UNITY_LOOP [loop]
#define UNITY_BRANCH [branch]
#define MAX_VISIBLE_LIGHTS 32
#define URP_FP_DIRECTIONAL_LIGHTS_COUNT 2u

cbuffer Stub { float4x4 stubObject; float4x4 stubCamera; float3 _WorldSpaceCameraPos; int stubLights; half4 stubColor; }

struct Light { half3 direction; half3 color; float distanceAttenuation; half shadowAttenuation; uint layerMask; };
struct InputData { float3 positionWS; float4 positionCS; half3 normalWS; half3 viewDirectionWS; float4 shadowCoord; half fogCoord; float2 normalizedScreenSpaceUV; };

float3 SafeNormalize(float3 way) { return way * rsqrt(max(1.175494351e-38, dot(way, way))); }
float3 TransformObjectToWorld(float3 positionOS) { return mul(stubObject, float4(positionOS, 1)).xyz; }
float3 TransformObjectToWorldNormal(float3 normalOS) { return normalize(mul((float3x3)stubObject, normalOS)); }
float4 TransformWorldToHClip(float3 positionWS) { return mul(stubCamera, float4(positionWS, 1)); }
float4 TransformWorldToShadowCoord(float3 positionWS) { return float4(positionWS, 1); }
float3 ApplyShadowBias(float3 positionWS, float3 normalWS, float3 lightDirection) { return positionWS + normalWS * 0.01 + lightDirection * 0.01; }
half3 SampleSH(half3 normalWS) { return stubColor.rgb * normalWS.y; }
Light GetMainLight();
Light GetMainLight(float4 shadowCoord, float3 positionWS, half4 shadowMask) { Light light = (Light)0; light.color = stubColor.rgb; light.shadowAttenuation = (half)shadowCoord.x; return light; }
int GetAdditionalLightsCount() { return stubLights; }
Light GetAdditionalLight(uint i, float3 positionWS) { Light light = (Light)0; light.color = stubColor.rgb * (half)i; return light; }
float2 GetNormalizedScreenSpaceUV(float4 positionCS) { return positionCS.xy; }

#ifdef _CLUSTER_LIGHT_LOOP
#define USE_CLUSTER_LIGHT_LOOP 1
// The real macro reads `inputData` to find the lights of this part of the screen.
#define LIGHT_LOOP_BEGIN(count) { uint lightIndex = (uint)(inputData.normalizedScreenSpaceUV.x + inputData.positionWS.x); while (lightIndex < 4) { lightIndex++;
#define LIGHT_LOOP_END } }
#else
#define USE_CLUSTER_LIGHT_LOOP 0
#define LIGHT_LOOP_BEGIN(count) for (uint lightIndex = 0u; lightIndex < count; ++lightIndex) {
#define LIGHT_LOOP_END }
#endif
