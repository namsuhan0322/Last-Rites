// [역할] 용 기 모으기 경고의 화면 가장자리 진홍(화면 UI): 남은 시간만큼 가장자리에서 안쪽으로 차오르고, 2Hz 로 약하게 맥박하며,
//        약점을 부숴 취소되면 흐려지고, 폭발 순간에는 화면 전체가 0.15초 번쩍한다.
// [이유] 맵 전체를 덮는 폭발이라 바닥 범위 표시가 맞지 않아 화면 가장자리로 알림(사용자 질문 6 "A로 하자", E6).
//        화면 UI 라 후처리 · 맵 색감을 받지 않고, HUD 캔버스보다 아래 정렬 순서로 그려 체력바 · 스킬 칸은 가리지 않음.
// [근거] 이펙트 밝기·색 맞추기 명세 3.5 · 계획 부분 4a. 식은 BreathChargeRules.EdgeDistance · Reach · EdgeBand 와 한 줄씩 같음
//        (엔진 밖 테스트로 확인, 원본 시안 compose_s5.py). 값은 BreathChargeWarning 이 재질 복사본에 넣음. 색은 선형.
Shader "Last-Rites/UI/EdgeWarning"
{
    Properties
    {
        [PerRendererData] _MainTex("(UI 가 넣는 그림 — 쓰지 않음)", 2D) = "white" {}
        _EW_Color("진홍 (선형)", Color) = (0.70, 0.05, 0.10, 1)
        _EW_Progress("차오름 0~1", Range(0, 1)) = 0
        _EW_Pulse("맥박 0.7~1", Range(0, 1)) = 1
        _EW_Fade("흐려짐 1 → 0 (취소)", Range(0, 1)) = 1
        _EW_Boom("폭발 번쩍 0~1", Range(0, 1)) = 0
        _EW_MaxAlpha("최대 불투명도", Range(0, 1)) = 0.55
        _EW_Soft("부드러운 폭", Range(0.01, 0.6)) = 0.22
        _EW_ReachStart("0초 경계", Float) = 1.18
        _EW_ReachK("차오름당 경계 이동", Float) = 0.63
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "EdgeWarning"
            HLSLPROGRAM
            #pragma vertex EW_Vert
            #pragma fragment EW_Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _EW_Color;
            half _EW_Progress, _EW_Pulse, _EW_Fade, _EW_Boom, _EW_MaxAlpha, _EW_Soft, _EW_ReachStart, _EW_ReachK;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings EW_Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 EW_Frag(Varyings i) : SV_Target
            {
                // 가장자리 거리: 가운데 0 · 가장자리 가운데 0.707 · 모서리 1 (BreathChargeRules.EdgeDistance)
                float2 d = abs(i.uv - 0.5) * 2.0;
                float edge = sqrt((d.x * d.x + d.y * d.y) * 0.5);
                // 경계 1.18 → 0.55 바깥이 진홍, 부드러운 폭 0.22, 1.5 제곱(BreathChargeRules.Reach · EdgeBand)
                float reach = _EW_ReachStart - _EW_ReachK * saturate(_EW_Progress);
                float band = pow(saturate((edge - (reach - _EW_Soft)) / _EW_Soft), 1.5);
                float a = band * _EW_Pulse * _EW_Fade * _EW_MaxAlpha;
                a = max(a, _EW_Boom * _EW_MaxAlpha);   // 폭발 순간: 화면 전체(시안 0.9 × 0.55)
                return half4(_EW_Color.rgb, a * i.color.a);
            }
            ENDHLSL
        }
    }
}
