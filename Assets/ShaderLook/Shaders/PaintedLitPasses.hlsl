// [역할] Painted Lit 의 앞쪽(빛) 패스 정점·픽셀 함수와 메타(라이트맵 굽기) 패스 픽셀 함수.
// [이유] 빛 계산은 PaintedLitLighting.hlsl, 그림자·깊이·노멀 패스는 URP 파일을 그대로 쓰고
//        여기에는 이 셰이더만의 정점 출력·발광·안개만 둔다.
// [근거] 셰이더 통일 명세 3.2 (패스 구성), L14 (피격 속성)
#ifndef PAINTED_LIT_PASSES_INCLUDED
#define PAINTED_LIT_PASSES_INCLUDED

#if defined(PAINTED_FORWARD)
#include "PaintedLitLighting.hlsl"

struct Attributes
{
    float4 positionOS       : POSITION;
    float3 normalOS         : NORMAL;
    float4 tangentOS        : TANGENT;
    float2 texcoord         : TEXCOORD0;
    float2 staticLightmapUV : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS       : SV_POSITION;
    float4 uv               : TEXCOORD0;   // xy = _BaseMap_ST 적용, zw = 원래 UV0(RGB 얼굴 영역·붓 자국)
    float3 positionWS       : TEXCOORD1;
    half3  normalWS         : TEXCOORD2;
    half4  tangentWS        : TEXCOORD3;
    float2 staticLightmapUV : TEXCOORD4;
    half   fogFactor        : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings PaintedVertex(Attributes input)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    VertexPositionInputs vp = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs vn = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    o.positionCS = vp.positionCS;
    o.positionWS = vp.positionWS;
    o.normalWS = vn.normalWS;
    real sign = input.tangentOS.w * GetOddNegativeScale();
    o.tangentWS = half4(vn.tangentWS, sign);
    o.uv = float4(TRANSFORM_TEX(input.texcoord, _BaseMap), input.texcoord);
    o.staticLightmapUV = input.staticLightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
    o.fogFactor = ComputeFogFactor(vp.positionCS.z);
    return o;
}

half4 PaintedFragment(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    PaintedSurface s = PL_Surface(i.uv.xy, i.uv.zw);
#if defined(_ALPHATEST_ON)
    clip(s.alpha - _Cutoff);
#endif
    half3 vertexN = normalize(i.normalWS);
    half3 n = vertexN;
#if defined(_NORMALMAP)
    half3 nTS = SampleNormal(i.uv.xy, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
    half3 bitangent = i.tangentWS.w * cross(vertexN, i.tangentWS.xyz);
    n = normalize(TransformTangentToWorld(nTS, half3x3(i.tangentWS.xyz, bitangent, vertexN)));
#endif
    PaintedLightInput li;
    li.positionWS = i.positionWS;
    li.normalWS = n;
    li.vertexNormalWS = vertexN;
    li.viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    li.uv0 = i.uv.zw;
    li.staticLightmapUV = i.staticLightmapUV;
    li.positionCS = i.positionCS;
    half3 color = PaintedLighting(s, li);

    // 발광은 빛 계산(램프) 뒤에 더함 → 눈·불씨가 그림자 색에 묻히지 않음(명세 3.2-9)
    half3 emission = 0;
#if defined(_EMISSION)
    half3 e = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv.xy).rgb * _EmissionColor.rgb;
    #if defined(_COLOR_ADJUST)
        e = PL_HueNormalized(e, _Emission_Hue) * _EmissionPower;   // Malbers 발광 식
    #endif
    emission += e;
#endif
    // 피격(L14): Piloto = 바탕 × _BaseColorTint × _Self_Ilumination_Intensity, Malbers = _HitFlashColor × _HitFlashAmount
    emission += s.albedo * _Self_Ilumination_Intensity + _HitFlashColor.rgb * _HitFlashAmount;
    // 기 모으기 경고(EffectLook E12): 보스가 붉게 빛남 — 테두리 쪽이 더(0.35 + 0.65 × 테두리, BreathChargeRules). 기본 0 이라 다른 재질은 그대로
    half warnRim = 1 - saturate(dot(li.vertexNormalWS, li.viewDirWS));
    emission += _WarnColor.rgb * _WarnAmount * (0.35 + 0.65 * warnRim);
    color += emission;
    color = MixFog(color, i.fogFactor);
    return half4(color, 1);
}
#endif // PAINTED_FORWARD

#if defined(PAINTED_META)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"

half4 PaintedFragmentMeta(Varyings input) : SV_Target
{
    PaintedSurface s = PL_Surface(input.uv, input.uv);
    MetaInput meta = (MetaInput)0;
    meta.Albedo = s.albedo;
    half3 e = 0;
#if defined(_EMISSION)
    e = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
#endif
    meta.Emission = e;
    return UniversalFragmentMeta(input, meta);
}
#endif // PAINTED_META

#endif
