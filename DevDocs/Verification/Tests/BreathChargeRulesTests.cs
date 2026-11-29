using System;

/// <summary>
/// [역할] 기 모으기 경고 규칙 테스트: 화면 가장자리 진홍(차오름 · 맥박 · 부드러움) · 보스 빛남 양 · 취소 흐려짐 · 폭발 번쩍 · 색 값.
/// [근거] 이펙트 밝기·색 맞추기 명세 E6 · E12 · 3.5, 계획 부분 4a. 기대값은 설계 시안 compose_s5.py(s5_breathcharge.png)의 식과 같은 값.
/// </summary>
public static class BreathChargeRulesTests
{
    public static void Register()
    {
        T.Add("기 모으기: 색 · 세기 값 = 명세 3.5 · 시안", () =>
        {
            T.Near(0.70f, BreathChargeRules.EdgeColor.R, 1e-6f, "가장자리 R"); T.Near(0.05f, BreathChargeRules.EdgeColor.G, 1e-6f, "가장자리 G"); T.Near(0.10f, BreathChargeRules.EdgeColor.B, 1e-6f, "가장자리 B");
            T.Near(0.55f, BreathChargeRules.EdgeMaxAlpha, 1e-6f, "가장자리 최대");
            T.Near(0.22f, BreathChargeRules.EdgeSoft, 1e-6f, "부드러움");
            T.Near(0.45f, BreathChargeRules.EdgeReach, 1e-6f, "가운데 쪽 45%");
            T.Near(0.9f, BreathChargeRules.GlowColor.R, 1e-6f, "빛남 R"); T.Near(0.08f, BreathChargeRules.GlowColor.G, 1e-6f, "빛남 G");
            T.Near(0.3f, BreathChargeRules.CancelFade, 1e-6f, "취소 0.3초"); T.Near(0.15f, BreathChargeRules.BoomFlash, 1e-6f, "폭발 번쩍 0.15초");
            T.True(BreathChargeRules.RingColor.R > BreathChargeRules.RingColor.B, "약점 고리는 금빛(위험 진홍과 다른 뜻)");
        });
        T.Add("기 모으기: 가장자리 — 0초엔 안 보이고 다 차면 가운데 쪽까지, 가운데는 늘 비어 있음", () =>
        {
            float mid = BreathChargeRules.EdgeDistance(0f, 0.5f);           // 화면 왼쪽 가장자리 가운데
            T.Near((float)Math.Sqrt(0.5), mid, 1e-4f, "가장자리 가운데 거리 0.707");
            T.Near(0f, BreathChargeRules.EdgeDistance(0.5f, 0.5f), 1e-6f, "화면 가운데 0");
            T.Near(0f, BreathChargeRules.EdgeBand(mid, 0f), 1e-6f, "0초: 가장자리 가운데도 안 보임");
            T.Near(1f, BreathChargeRules.EdgeBand(mid, 1f), 1e-6f, "다 참: 가장자리 가득");
            T.Near(0f, BreathChargeRules.EdgeBand(0.30f, 1f), 1e-6f, "다 차도 가운데 쪽(거리 0.33 안)은 비어 있음");
            T.True(BreathChargeRules.EdgeBand(mid, 0.5f) > 0f && BreathChargeRules.EdgeBand(mid, 0.5f) < 1f, "절반: 가장자리 가운데가 차오르는 중");
            T.Near(1.18f, BreathChargeRules.Reach(0f), 1e-6f, "0초 경계 = 화면 밖 1.18");
            T.Near(1.18f - 0.63f, BreathChargeRules.Reach(1f), 1e-6f, "다 참 경계 0.55");
        });
        T.Add("기 모으기: 맥박 2Hz · 보스 빛남 0.35 → 1 · 취소 흐려짐 · 폭발 번쩍", () =>
        {
            T.Near(1f, BreathChargeRules.Pulse(0f), 1e-5f, "맥박 최대");
            T.Near(0.70f, BreathChargeRules.Pulse(0.25f), 1e-5f, "맥박 최소(2Hz 반 주기 0.25초)");
            T.Near(1f, BreathChargeRules.Pulse(0.5f), 1e-5f, "한 주기 0.5초");
            T.Near(0.35f, BreathChargeRules.GlowAmount(0f, 0f), 1e-5f, "빛남 시작 0.35");
            T.Near(1f, BreathChargeRules.GlowAmount(1f, 0f), 1e-5f, "빛남 끝 1");
            T.Near(1f, BreathChargeRules.FadeOut(0f), 1e-6f, "취소 순간"); T.Near(0.5f, BreathChargeRules.FadeOut(0.15f), 1e-5f, "취소 절반");
            T.Near(0f, BreathChargeRules.FadeOut(0.3f), 1e-6f, "취소 끝");
            T.Near(0.9f, BreathChargeRules.BoomAmount(0f), 1e-6f, "폭발 순간 0.9"); T.Near(0f, BreathChargeRules.BoomAmount(0.15f), 1e-6f, "0.15초 뒤 0");
            T.Near(0f, BreathChargeRules.BoomAmount(-0.1f), 1e-6f, "폭발 전 0");
        });
    }
}
