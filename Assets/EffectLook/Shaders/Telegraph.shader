// [역할] 보스 공격 범위 표시(예고) 셰이더: 바닥에 눕힌 사각판 위에 모양(원·도넛·부채꼴·사각/띠·삼각)을 계산해
//        옅은 진홍 면 + 차오르는 안쪽 면 + 빛나는 테두리 + 거친 가장자리 + 동심원 + 다 차면 번쩍 을 그린다.
// [이유] 사용자 결정 — 레퍼런스(로스트아크)식 범위 표시(E2), 예고는 범위 표시가 맡고 안쪽이 차오름(E3), 모두 진홍·안전 지대는 구멍(E4).
//        그림 파일 없이 숫자 몇 개로 20여 가지 범위 표시를 한 모습으로 묶으려고(접근법 1, E7).
// [근거] 이펙트 밝기·색 맞추기 명세 3.2. 식은 EffectLookRules.SignedDistance · ChargeCoord · EdgeNoise 와 한 줄씩 같고
//        (엔진 밖 테스트로 확인), 원본은 DevDocs/Tools/effect-look/telegraph_proto.py. 값은 Telegraph.cs 가 MaterialPropertyBlock 으로 넣는다.
//        좌표: _TG_Origin(보스 쪽 기준점) · _TG_Forward(바닥 앞 방향 xz) 기준 바닥 국소 좌표(유닛), 앞 = +ly.
Shader "Last-Rites/Telegraph"
{
    Properties
    {
        _TG_Shape("모양 (0 원 · 1 부채꼴 · 2 사각 · 3 삼각)", Float) = 0
        _TG_Size("크기 (반지름 또는 길이)", Float) = 2
        _TG_Param("부채꼴 절반 각도 / 절반 폭 비율", Float) = 30
        _TG_Hole("구멍 비율 (도넛)", Float) = 0
        _TG_Progress("차오름 0~1", Range(0, 1)) = 0.5
        _TG_Alpha("전체 불투명도 (나타남·끄기)", Range(0, 1)) = 1
        _TG_Flash("번쩍 0~1", Range(0, 1)) = 0
        _TG_Fill("면 색 (선형) · a = 불투명도", Vector) = (0.522, 0.044, 0.062, 0.72)
        _TG_Rim("테두리 색 (선형 × 세기)", Vector) = (2.2, 0.141, 0.236, 0)
        _TG_Look("바깥 비율 · 동심원 · 동심원 간격 · 앞선 밝기", Vector) = (0.45, 0.06, 0.2, 0.35)
        _TG_Widths("테두리 두께 · 앞선 두께 · 흔들림 · 가장자리 부드러움", Vector) = (0.25, 0.17, 0.22, 0.07)
        _TG_NoiseScale("거친 가장자리 무늬 크기", Float) = 3
        _TG_Origin("기준점 (월드)", Vector) = (0, 0, 0, 0)
        _TG_Forward("앞 방향 (월드 xz)", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        // 공격 이펙트(3000)보다 먼저 = 밑에 깔림(EffectLookRules.RenderQueue 2950)
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Telegraph"
            Tags { "LightMode" = "UniversalForward" }
            // 면(알파)과 테두리(더하기)를 한 번에: 미리 곱한 알파
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex TG_Vert
            #pragma fragment TG_Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _TG_Shape, _TG_Size, _TG_Param, _TG_Hole, _TG_Progress, _TG_Alpha, _TG_Flash, _TG_NoiseScale;
                float4 _TG_Fill, _TG_Rim, _TG_Look, _TG_Widths, _TG_Origin, _TG_Forward;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings TG_Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            // EffectLookRules.EdgeNoise 와 같은 식
            float TG_Noise(float x, float y)
            {
                return sin(x * 7.1 + y * 3.3) * 0.5 + sin(x * 13.7 - y * 9.1 + 1.7) * 0.3 + sin(-x * 23.3 + y * 17.9 + 4.1) * 0.2;
            }

            // EffectLookRules.SignedDistance 와 같은 식(안 = 음수, 유닛)
            float TG_SignedDistance(float shape, float lx, float ly, float size, float param, float hole)
            {
                float d = sqrt(lx * lx + ly * ly);
                if (shape < 0.5)
                {
                    float sd = d - size;
                    if (hole > 0) sd = max(sd, hole * size - d);
                    return sd;
                }
                if (shape < 1.5)
                {
                    float ang = abs(degrees(atan2(lx, ly)));
                    return max(d - size, radians(ang - param) * max(d, 0.2 * size));
                }
                if (shape < 2.5)
                    return max(abs(lx) - param * size, max(-ly, ly - size));
                return max(max(-ly, ly - size), (abs(lx) - ly * param) / sqrt(1 + param * param));
            }

            // EffectLookRules.ChargeCoord 와 같은 식(0~1)
            float TG_Charge(float shape, float lx, float ly, float size, float hole)
            {
                if (size <= 0) return 1;
                if (shape < 1.5)
                {
                    float d = sqrt(lx * lx + ly * ly) / size;
                    return hole >= 1 ? 1 : (d - hole) / (1 - hole);
                }
                return ly / size;
            }

            half4 TG_Frag(Varyings input) : SV_Target
            {
                // 바닥 국소 좌표: 앞 = +ly, 오른쪽 = +lx
                float2 f = normalize(_TG_Forward.xy + float2(0, 1e-5));
                float2 rel = input.positionWS.xz - _TG_Origin.xz;
                float lx = rel.x * f.y - rel.y * f.x;
                float ly = dot(rel, f);

                float rimW = _TG_Widths.x, frontW = _TG_Widths.y, rough = _TG_Widths.z, soft = _TG_Widths.w;
                float sd = TG_SignedDistance(_TG_Shape, lx, ly, _TG_Size, _TG_Param, _TG_Hole);
                sd += TG_Noise(lx / _TG_NoiseScale, ly / _TG_NoiseScale) * rough;      // 거친 가장자리
                float inside = saturate(-sd / soft);
                float rim = pow(saturate(1 - abs(sd + rimW * 0.5) / (rimW * 0.5)), 0.7) * step(abs(sd), rimW * 1.5);

                float c = TG_Charge(_TG_Shape, lx, ly, _TG_Size, _TG_Hole);
                float charged = saturate((_TG_Progress - c) * _TG_Size / soft) * inside;   // 차오른 안쪽(경계 부드럽게)
                float front = saturate(1 - abs((c - _TG_Progress) * _TG_Size) / frontW) * inside * step(_TG_Progress, 0.9999);
                float rings = step(0.47, abs(frac(c / _TG_Look.z) - 0.5)) * inside * _TG_Look.y;

                float fa = _TG_Fill.a;
                float alpha = inside * fa * _TG_Look.x + charged * fa * (1 - _TG_Look.x) + rings;
                alpha = saturate(alpha + _TG_Flash * inside * (1 - alpha)) * _TG_Alpha;

                float3 color = _TG_Fill.rgb * alpha
                             + (_TG_Rim.rgb * rim * (1 + _TG_Flash) + _TG_Rim.rgb * front * _TG_Look.w) * _TG_Alpha;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
