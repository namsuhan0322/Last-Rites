// [역할] 유화풍 빛 계산: 붓 자국으로 흔든 밝기 → 3색 램프(그림자 색 → 경계 색 → 흰색) × 빛 색,
//        추가 광원·환경광·라이트맵·칠한 하이라이트·흰 테두리.
// [이유] 팩마다 다른 PBR 빛 대신 한 가지 화풍으로 통일하려고(질문 1-2 C).
// [근거] 셰이더 통일 명세 L11·L12, 3.2 (램프 식은 ShaderLookRules.Ramp 와 같음 — 테스트로 확인)
#ifndef PAINTED_LIT_LIGHTING_INCLUDED
#define PAINTED_LIT_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half3 PL_Ramp(half v)
{
    float4 r = SL_Ramp();
    half3 white = half3(1, 1, 1);
    if (v <= r.y) return lerp(SL_Shadow(), SL_Mid(), smoothstep(r.x, r.y, v));
    return lerp(SL_Mid(), white, smoothstep(r.y, r.z, v));
}

// 붓 자국 무늬(-0.5 ~ 0.5) × 세기. 메시 UV 기준이라 애니메이션 중 미끄러지지 않음(L12)
half PL_Brush(float2 uv0)
{
    half b = SAMPLE_TEXTURE2D(_SL_BrushTex, sampler_SL_BrushTex, uv0 * _BrushScale).r;
    if (_SL_Ready < 0.5) b = 0.5;   // 무늬가 아직 없으면 흔들지 않음
    return (b - 0.5) * SL_Ramp().w;
}

struct PaintedLightInput
{
    float3 positionWS;
    half3  normalWS;       // 노멀맵 적용
    half3  vertexNormalWS; // 테두리용(노멀맵 없이)
    half3  viewDirWS;
    float2 uv0;
    float2 staticLightmapUV;
    float4 positionCS;
};

half3 PaintedLighting(PaintedSurface s, PaintedLightInput li)
{
    half brush = PL_Brush(li.uv0);
    float2 ssuv = GetNormalizedScreenSpaceUV(li.positionCS);
    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(ssuv);

#if defined(SHADOWS_SHADOWMASK) && defined(LIGHTMAP_ON)
    half4 shadowMask = SAMPLE_SHADOWMASK(li.staticLightmapUV);
#elif !defined(LIGHTMAP_ON)
    half4 shadowMask = unity_ProbesOcclusion;
#else
    half4 shadowMask = half4(1, 1, 1, 1);
#endif

    // 주 광원(달빛·해)
    float4 shadowCoord = TransformWorldToShadowCoord(li.positionWS);
    Light mainLight = GetMainLight(shadowCoord, li.positionWS, shadowMask);
    half ndl = saturate(dot(li.normalWS, mainLight.direction));
    half v = ndl * mainLight.shadowAttenuation * ao.directAmbientOcclusion + brush;
    half3 light = PL_Ramp(saturate(v)) * mainLight.color * mainLight.distanceAttenuation;

    // 칠한 하이라이트: 매끈한 곳만, 계단처럼 끊음
    half3 h = SafeNormalize(mainLight.direction + li.viewDirWS);
    half specPow = exp2(10 * s.smoothness + 1);
    half spec = smoothstep(0.45, 0.55, pow(saturate(dot(li.normalWS, h)), specPow)) * s.smoothness * mainLight.shadowAttenuation;
    half3 highlight = spec * SL_Params().w * lerp(half3(1, 1, 1), s.albedo, s.metallic) * mainLight.color;

    // 추가 광원(촛불 점광) — 같은 램프 × 거리 감쇠 × 빛 색
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;          // 광원 반복 매크로가 쓰는 값
    inputData.positionWS = li.positionWS;
    inputData.normalizedScreenSpaceUV = ssuv;
    uint lightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lightCount)
        Light l = GetAdditionalLight(lightIndex, li.positionWS, shadowMask);
        half lv = saturate(dot(li.normalWS, l.direction)) * l.shadowAttenuation + brush;
        light += PL_Ramp(saturate(lv)) * l.color * l.distanceAttenuation;
    LIGHT_LOOP_END
#endif

    // 환경광 / 라이트맵
#if defined(LIGHTMAP_ON)
    // 구운 빛도 같은 화풍: 어두운 곳일수록 그림자 색 쪽으로(명세 3.2-6)
    half3 baked = SampleLightmap(li.staticLightmapUV, li.normalWS);
    half bl = Luminance(baked);
    light += baked * PL_Ramp(saturate(bl * 2 + brush)) * s.occlusion * ao.indirectAmbientOcclusion;
#else
    light += SampleSH(li.normalWS) * SL_Params().z * s.occlusion * ao.indirectAmbientOcclusion;
#endif

    // 흰 테두리(캐릭터만 _RimOn = 1)
    half fres = 1 - saturate(dot(li.vertexNormalWS, li.viewDirWS));
    half3 rim = smoothstep(SL_Params().x, SL_Params().y, fres) * _RimOn * SL_Rim();

    return s.albedo * light + highlight + rim;
}

#endif
