// [역할] Painted Lit 셰이더의 속성 묶음(CBUFFER)과 전역 스타일 값, 팩별 색 계산 함수.
// [이유] 모든 패스(빛·그림자·깊이·노멀·메타)가 같은 CBUFFER 를 써야 SRP Batcher 가 묶을 수 있고,
//        URP 의 그림자·깊이 패스 파일이 쓰는 _BaseMap·_BaseColor·_Cutoff 를 여기서 함께 정의하려고.
// [근거] 셰이더 통일 명세 L11·L14·L15, 3.2·3.3 (팩 그래프 계산은 명세 2.3)
#ifndef PAINTED_LIT_INPUT_INCLUDED
#define PAINTED_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"   // _BaseMap·_BumpMap·_EmissionMap·Alpha()

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
    half _BumpScale;
    half _MaskLayout;          // 0 없음 · 1 URP(R 금속, A 매끈함) · 2 Piloto ORM · 3 Malbers RMA
    half _Smoothness;
    half _Metallic;
    half _OcclusionStrength;
    half4 _EmissionColor;
    half _EmissionPower;
    half _Emission_Hue;
    half _PaintSaturation;
    half _BrushScale;
    half _RimOn;
    // RGB 색 바꾸기 (RGBRecolor 그래프와 같은 이름)
    half4 _Color1; half4 _Color2; half4 _Color3;
    half4 _EyeWhiteColor; half4 _CorneaColor; half4 _LipColor; half4 _FlashColor;
    half _R_Smoothness; half _G_Smoothness; half _B_Smoothness;
    half _R_Metallic; half _G_Metallic; half _B_Metallic;
    // 색 조정 묶음 (Malbers 그래프와 같은 이름)
    half4 _Tint; half4 _Soft_Light_Tint; half _Hue; half _Saturation; half _Soft_Mult;
    // 피격 (HitFlashEffect 가 MaterialPropertyBlock 으로 씀 — 이름을 바꾸면 안 됨, L14)
    half4 _BaseColorTint; half _Self_Ilumination_Intensity;
    half4 _HitFlashColor; half _HitFlashAmount;
    // 기 모으기 경고(EffectLook E12) — BreathChargeWarning 이 MaterialPropertyBlock 으로 씀(피격과 따로 움직임)
    half4 _WarnColor; half _WarnAmount;
    // 키워드 토글(재질 창 표시용)
    half _AlphaClip; half _NormalMapOn; half _EmissionOn; half _RgbRecolor; half _ColorAdjust; half _Cull;
CBUFFER_END

TEXTURE2D(_MaskMap);      SAMPLER(sampler_MaskMap);

// ── 전역 스타일 (ShaderLookStyle → ShaderLookGlobals 가 Shader.SetGlobal* 로 넣음, L11) ──
TEXTURE2D(_SL_BrushTex);  SAMPLER(sampler_SL_BrushTex);
half4 _SL_ShadowColor;    // 그림자 색
half4 _SL_MidColor;       // 경계 색
half4 _SL_RimColor;       // 흰 테두리 색
float4 _SL_Ramp;          // x·y·z 램프 위치, w 붓 자국 세기
float4 _SL_Params;        // x 테두리 시작, y 테두리 끝, z 환경광 세기, w 하이라이트 세기
float _SL_Ready;          // 전역 값이 들어왔으면 1 — 아니면 아래 기본값(새까매지지 않게)

// 기본값 = 명세 3.2 (색은 sRGB 값을 선형으로 바꾼 것: (0.52,0.46,0.60) → (0.233,0.180,0.319), (0.80,0.64,0.62) → (0.604,0.367,0.342))
#define SL_DEFAULT_SHADOW half3(0.233, 0.180, 0.319)
#define SL_DEFAULT_MID    half3(0.604, 0.367, 0.342)
#define SL_DEFAULT_RIM    half3(1.0, 0.890, 0.701)
#define SL_DEFAULT_RAMP   float4(0.05, 0.22, 0.50, 0.35)
#define SL_DEFAULT_PARAMS float4(0.80, 0.93, 1.0, 0.3)

half3 SL_Shadow() { return _SL_Ready > 0.5 ? _SL_ShadowColor.rgb : SL_DEFAULT_SHADOW; }
half3 SL_Mid()    { return _SL_Ready > 0.5 ? _SL_MidColor.rgb : SL_DEFAULT_MID; }
half3 SL_Rim()    { return _SL_Ready > 0.5 ? _SL_RimColor.rgb : SL_DEFAULT_RIM; }
float4 SL_Ramp()  { return _SL_Ready > 0.5 ? _SL_Ramp : SL_DEFAULT_RAMP; }
float4 SL_Params(){ return _SL_Ready > 0.5 ? _SL_Params : SL_DEFAULT_PARAMS; }

// ── 셰이더 그래프 노드와 같은 식 (Unity Shader Graph 문서의 생성 코드) ──
half3 PL_HueNormalized(half3 In, half Offset)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 P = lerp(float4(In.bg, K.wz), float4(In.gb, K.xy), step(In.b, In.g));
    float4 Q = lerp(float4(P.xyw, In.r), float4(In.r, P.yzx), step(P.x, In.r));
    float D = Q.x - min(Q.w, Q.y);
    float E = 1e-10;
    float V = (D == 0) ? Q.x : (Q.x + E);
    float3 hsv = float3(abs(Q.z + (Q.w - Q.y) / (6.0 * D + E)), D / (Q.x + E), V);
    float hue = hsv.x + Offset;
    hsv.x = (hue < 0) ? hue + 1 : (hue > 1) ? hue - 1 : hue;
    float4 K2 = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 P2 = abs(frac(hsv.xxx + K2.xyz) * 6.0 - K2.www);
    return hsv.z * lerp(K2.xxx, saturate(P2 - K2.xxx), hsv.y);
}

half3 PL_Saturation(half3 In, half Sat)
{
    half luma = dot(In, half3(0.2126729, 0.7151522, 0.0721750));
    return luma.xxx + Sat.xxx * (In - luma.xxx);
}

half3 PL_SoftLight(half3 Base, half3 Blend, half Opacity)
{
    half3 r1 = 2.0 * Base * Blend + Base * Base * (1.0 - 2.0 * Blend);
    half3 r2 = sqrt(Base) * (2.0 * Blend - 1.0) + 2.0 * Base * (1.0 - Blend);
    half3 zeroOrOne = step(0.5, Blend);
    half3 o = r2 * zeroOrOne + (1 - zeroOrOne) * r1;
    return lerp(Base, o, Opacity);
}

float PL_Rectangle(float2 UV, float Width, float Height)
{
    float2 d = abs(UV * 2 - 1) - float2(Width, Height);
    d = 1 - d / fwidth(d);
    return saturate(min(d.x, d.y));
}

struct PaintedSurface
{
    half3 albedo;
    half  alpha;
    half  smoothness;
    half  metallic;
    half  occlusion;
};

// 팩별 바탕색·매끈함·금속·가림 (명세 2.3 의 그래프 식 그대로)
PaintedSurface PL_Surface(float2 uv, float2 uv0)
{
    PaintedSurface s;
    half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
    s.alpha = t.a * _BaseColor.a;
    s.smoothness = _Smoothness; s.metallic = _Metallic; s.occlusion = 1;
#if defined(_RGB_RECOLOR)
    // RGBRecolor: 얼굴 사각형 안은 알파×텍스처로 입술·눈 색, 밖은 R·G·B 를 색 1·2·3 으로
    float face = PL_Rectangle(uv0 + float2(-0.25, 0.125), 0.49, 0.24);
    float eyeBand = PL_Rectangle(uv0 + float2(-0.25, 0.068), 0.49, 0.025) + PL_Rectangle(uv0 + float2(-0.25, 0.175), 0.49, 0.025);
    float4 body = t * (1 - face);
    float4 F = t.a * (t * face);
    float4 nonEye = F * (1 - eyeBand);
    float4 eye = F * eyeBand;
    float3 c = _Color1.rgb * body.r + _Color2.rgb * body.g + _Color3.rgb * body.b
             + _LipColor.rgb * nonEye.r + _Color2.rgb * nonEye.g + _EyeWhiteColor.rgb * eye.r
             + _EyeWhiteColor.rgb * eye.r + eye.g + _CorneaColor.rgb * eye.b;   // 그래프에 흰자가 두 번 더해짐 — 그대로 따름
    s.albedo = lerp(c, _FlashColor.rgb, _FlashColor.a);
    s.smoothness = body.r * _R_Smoothness + body.g * _G_Smoothness + body.b * _B_Smoothness;
    s.metallic = body.r * _R_Metallic + body.g * _G_Metallic + body.b * _B_Metallic;
    s.alpha = t.a;
#else
    s.albedo = t.rgb * _BaseColor.rgb;
    #if defined(_COLOR_ADJUST)
        // Malbers: clamp(_Tint × clamp(SoftLight(Saturation(Hue(알베도)))))
        half3 a = PL_HueNormalized(s.albedo, _Hue);
        a = PL_Saturation(a, _Saturation);
        a = PL_SoftLight(a, _Soft_Light_Tint.rgb, _Soft_Mult);
        s.albedo = saturate(_Tint.rgb * saturate(a));
    #endif
    half4 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
    if (_MaskLayout > 2.5)      { s.smoothness = (1 - m.r) * _Smoothness; s.metallic = m.g * _Metallic; s.occlusion = lerp(1, m.b, _OcclusionStrength); }
    else if (_MaskLayout > 1.5) { s.smoothness = saturate(1 - m.g) * _Smoothness; s.metallic = m.b * _Metallic; s.occlusion = abs(_OcclusionStrength * m.r); }
    else if (_MaskLayout > 0.5) { s.metallic = m.r; s.smoothness = m.a * _Smoothness; }
#endif
    // 유화풍 채도(재질별, 기본 1.25) → 피격 색(Piloto: 바탕 × _BaseColorTint)
    half luma = dot(s.albedo, half3(0.2126, 0.7152, 0.0722));
    s.albedo = max(0, luma + (s.albedo - luma) * _PaintSaturation);
    s.albedo *= _BaseColorTint.rgb;
    return s;
}

#endif
