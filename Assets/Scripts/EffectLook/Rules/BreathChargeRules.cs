using System;

/// <summary>
/// [역할] 용 기 모으기 경고의 숫자와 계산(엔진 참조 없음): 화면 가장자리 진홍이 남은 시간만큼 안쪽으로 차오르는 식 · 2Hz 맥박 ·
///        보스 붉게 빛남 양(0.35 → 1) · 약점을 부숴 취소되면 0.3초에 걸쳐 흐려짐 · 폭발 순간 화면 전체 0.15초 번쩍 · 색.
/// [이유] 셰이더(EdgeWarning) · 부품(BreathChargeWarning)이 같은 식을 쓰고, 엔진 밖에서 테스트하려고(작업 규칙 8장).
/// [근거] 이펙트 밝기·색 맞추기 명세 E6 · E12 · 3.5(설계 섹션 5, 시안 s5_breathcharge.png · compose_s5.py 와 같은 식). 값은 시작값 —
///        조절 창(G)에서 Play 중에 바꿔 보고 정한 숫자를 여기로 옮김.
/// </summary>
public static class BreathChargeRules
{
    // ── 화면 가장자리 진홍(화면 UI — 후처리 · 맵 색감을 받지 않음, HUD 아래) ──
    public static readonly EffectLookRules.Rgb EdgeColor = new EffectLookRules.Rgb(0.70f, 0.05f, 0.10f);   // 선형 색
    public const float EdgeMaxAlpha = 0.55f;
    public const float EdgeSoft = 0.22f;     // 가장자리 띠의 부드러운 폭(가장자리 거리 단위)
    public const float EdgeReach = 0.45f;    // 다 차면 가운데 쪽 45% 까지
    public const float ReachStart = 1.18f;   // 0초에는 경계가 화면 밖(가장자리 가운데 거리 0.707 · 모서리 1.0)
    public const float ReachExtra = 0.18f;   // 시안 첫 판이 0초부터 덮여 고친 값(경계 = 1.18 − 0.63 × 차오름)

    // ── 맥박 ──
    public const float PulseHz = 2f, PulseMin = 0.85f, PulseAmp = 0.15f;

    // ── 보스 붉게 빛남(Painted Lit _WarnColor · _WarnAmount, 셰이더에서 테두리 쪽이 더: 0.35 + 0.65 × 테두리) ──
    public static readonly EffectLookRules.Rgb GlowColor = new EffectLookRules.Rgb(0.9f, 0.08f, 0.12f);
    public const float GlowIntensity = 1f;   // HDR 배율(시작값)
    public const float GlowStart = 0.35f;

    // ── 끝 ──
    public const float CancelFade = 0.3f;    // 약점을 부숨 → 0.3초에 걸쳐 사라짐
    public const float BoomFlash = 0.15f;    // 못 부숨 → 화면 전체 진홍 번쩍
    public const float BoomAlpha = 0.9f;

    // ── 날개 약점 강조(금빛 = 공격할 곳, 위험 진홍과 다른 뜻) ──
    public static readonly EffectLookRules.Rgb RingColor = new EffectLookRules.Rgb(1f, 230f / 255f, 120f / 255f);
    public static readonly EffectLookRules.Rgb LabelColor = new EffectLookRules.Rgb(1f, 235f / 255f, 150f / 255f);
    public const float RingPulse = 0.12f;    // 고리 크기 맥박 비율(시안 24 + 3 × 맥박)
    public const string Label = "약점";

    private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

    /// 맥박: 0.85 + 0.15 × cos(2π × 2Hz × t) — 0.70 ~ 1.00
    public static float Pulse(float t) => PulseMin + PulseAmp * (float)Math.Cos(2.0 * Math.PI * PulseHz * t);

    /// 화면 위치(u, v ∈ 0~1)의 가장자리 거리: 가운데 0 · 가장자리 가운데 0.707 · 모서리 1
    public static float EdgeDistance(float u, float v)
    {
        float x = Math.Abs(u - 0.5f) * 2f, y = Math.Abs(v - 0.5f) * 2f;
        return (float)Math.Sqrt((x * x + y * y) * 0.5f);
    }

    /// 경계(이 거리보다 바깥이 진홍): 1.18 → 0.55
    public static float Reach(float progress) => ReachStart - (EdgeReach + ReachExtra) * Clamp01(progress);

    /// 가장자리 띠 세기 0~1 (맥박 · 흐려짐 · 최대 불투명도는 곱하기 전)
    public static float EdgeBand(float edge, float progress)
    {
        float b = Clamp01((edge - (Reach(progress) - EdgeSoft)) / EdgeSoft);
        return (float)Math.Pow(b, 1.5);
    }

    /// 보스 빛남 양: (0.35 + 0.65 × 차오름) × 맥박
    public static float GlowAmount(float progress, float t) => (GlowStart + (1f - GlowStart) * Clamp01(progress)) * Pulse(t);

    /// 취소 뒤 흐려짐 1 → 0 (0.3초)
    public static float FadeOut(float sinceCancel) => Clamp01(1f - sinceCancel / CancelFade);

    /// 폭발 번쩍 0.9 → 0 (0.15초). 폭발 전(음수)은 0
    public static float BoomAmount(float sinceBoom) => sinceBoom < 0f || sinceBoom >= BoomFlash ? 0f : BoomAlpha * (1f - sinceBoom / BoomFlash);
}
