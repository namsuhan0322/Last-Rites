using System;
using System.Linq;

/// <summary>
/// [역할] 이펙트 밝기·색 맞추기 규칙 테스트: 겉모습 값 · 맵별 진홍 · 시간 · 모양 값 · 셰이더와 같은 모양 식 · 노이즈.
/// [근거] 이펙트 밝기·색 맞추기 명세 E4·E9·E10, 3.2·3.3·3.4. 노이즈 기준값은 telegraph_proto.py(파이썬)로 계산.
/// </summary>
public static class EffectLookRulesTests
{
    const EffectLookRules.Shape C = EffectLookRules.Shape.Circle, S = EffectLookRules.Shape.Sector,
                                R = EffectLookRules.Shape.Rect, Tri = EffectLookRules.Shape.Triangle;

    public static void Register()
    {
        T.Add("이펙트: 겉모습 값이 명세 3.2·시안(1 유닛 ≈ 18px)과 같음", () =>
        {
            T.Near(0.45f, EffectLookRules.OuterK, 1e-6f, "바깥 비율");
            T.Near(0.06f, EffectLookRules.RingAlpha, 1e-6f, "동심원");
            T.Near(2.2f, EffectLookRules.RimIntensity, 1e-6f, "테두리 세기");
            T.Near(4.5f / 18f, EffectLookRules.RimWidth, 1e-6f, "테두리 두께 = 4.5px");
            T.Near(3f / 18f, EffectLookRules.FrontWidth, 0.01f, "앞선 두께 = 3px");
            T.Near(4f / 18f, EffectLookRules.Rough, 0.01f, "흔들림 = 4px");
            T.Near(55f / 18f, EffectLookRules.NoiseScale, 0.1f, "무늬 = 55px");
            T.Near(1f, EffectLookRules.RimColor.R, 1e-6f, "테두리 R");
            T.Near(0.28f, EffectLookRules.RimColor.G, 1e-6f, "테두리 G");
            T.True(EffectLookRules.RenderQueue > 2500 && EffectLookRules.RenderQueue < 3000, "투명 줄 안, 공격 이펙트(3000)보다 먼저");
        });
        T.Add("이펙트: 맵별 진홍 — 명세 표 값, 표에 없는 씬은 탑 값", () =>
        {
            var t1 = EffectLookRules.FillFor("Thema1Scene");
            T.Near(0.80f, t1.Color.R, 1e-6f, "Thema1 R"); T.Near(0.275f, t1.Color.G, 1e-6f, "Thema1 G"); T.Near(0.72f, t1.Alpha, 1e-6f, "Thema1 불투명도");
            var t2 = EffectLookRules.FillFor("Thema2Scene");
            T.Near(0.025f, t2.Color.G, 1e-6f, "Thema2 G"); T.Near(0f, t2.Color.B, 1e-6f, "Thema2 B"); T.Near(0.82f, t2.Alpha, 1e-6f, "Thema2 불투명도");
            var br = EffectLookRules.FillFor("BossRushScene"); var tw = EffectLookRules.FillFor("TowerScene");
            T.Near(tw.Color.B, br.Color.B, 1e-6f, "보스 러시 = 탑");
            var other = EffectLookRules.FillFor("EffectLookTest");
            T.Near(tw.Color.G, other.Color.G, 1e-6f, "표에 없는 씬 = 탑 값");
            T.Near(tw.Alpha, EffectLookRules.FillFor(null).Alpha, 1e-6f, "씬 이름 없음 = 탑 값");
            T.Equal(4, EffectLookRules.MapFills.Count, "맵 4개");
        });
        T.Add("이펙트: 시간 — 차오름·나타남·번쩍·끝", () =>
        {
            T.Near(0f, EffectLookRules.Progress(-1f, 2f), 1e-6f, "시작 전 0");
            T.Near(0.5f, EffectLookRules.Progress(1f, 2f), 1e-6f, "절반");
            T.Near(1f, EffectLookRules.Progress(3f, 2f), 1e-6f, "넘으면 1");
            T.Near(1f, EffectLookRules.Progress(0f, 0f), 1e-6f, "시간 0 = 바로 다 참");
            T.Near(0.5f, EffectLookRules.FadeInAlpha(0.05f), 1e-6f, "0.05초 = 절반");
            T.Near(1f, EffectLookRules.FadeInAlpha(1f), 1e-6f, "나타남 끝");
            T.Near(0f, EffectLookRules.FlashAmount(-0.1f), 1e-6f, "다 차기 전 번쩍 없음");
            T.Near(1f, EffectLookRules.FlashAmount(0f), 1e-6f, "다 찬 순간 1");
            T.Near(0.5f, EffectLookRules.FlashAmount(0.06f), 1e-6f, "0.06초 = 절반");
            T.False(EffectLookRules.IsDone(0.1f), "0.1초엔 아직");
            T.True(EffectLookRules.IsDone(0.12f), "0.12초면 끝");
        });
        T.Add("이펙트: 모양 값 — 부채꼴 절반 각도 · 도넛 구멍 · 띠 절반 폭", () =>
        {
            T.Near(30f, EffectLookRules.SectorHalfAngle(60f), 1e-6f, "할퀴기 60°");
            T.Near(60f, EffectLookRules.SectorHalfAngle(120f), 1e-6f, "꼬리 120°");
            T.Near(1f / 3f, EffectLookRules.HoleRatio(12f, 4f), 1e-6f, "독 장판 12 · 4");
            T.Near(0f, EffectLookRules.HoleRatio(0f, 4f), 1e-6f, "바깥 0 = 구멍 없음");
            T.Near(0.95f, EffectLookRules.HoleRatio(4f, 9f), 1e-6f, "구멍이 바깥보다 크면 0.95 로 막음");
            T.Near(4.25f / 2f / 19.1f, EffectLookRules.HalfWidthRatio(4.25f, 19.1f), 1e-6f, "브레스 띠");
            T.Near(0.25f, EffectLookRules.HalfWidthRatio(6f, 12f), 1e-6f, "날개 삼각 12 × 6");
        });
        T.Add("이펙트: 모양 식 — 원·도넛 안/밖", () =>
        {
            T.Near(-5f, EffectLookRules.SignedDistance(C, 0f, 0f, 5f, 0f, 0f), 1e-5f, "가운데 = −반지름");
            T.Near(0f, EffectLookRules.SignedDistance(C, 5f, 0f, 5f, 0f, 0f), 1e-5f, "가장자리 0");
            T.Near(1f, EffectLookRules.SignedDistance(C, 0f, 6f, 5f, 0f, 0f), 1e-5f, "밖 1");
            float hole = EffectLookRules.HoleRatio(12f, 4f);
            T.True(EffectLookRules.SignedDistance(C, 0f, 0f, 12f, 0f, hole) > 0f, "도넛 가운데(안전) = 밖");
            T.True(EffectLookRules.SignedDistance(C, 3.9f, 0f, 12f, 0f, hole) > 0f, "안전 반지름 4 안 = 밖");
            T.True(EffectLookRules.SignedDistance(C, 8f, 0f, 12f, 0f, hole) < 0f, "도넛 띠 = 안");
        });
        T.Add("이펙트: 모양 식 — 부채꼴·사각·삼각", () =>
        {
            T.True(EffectLookRules.SignedDistance(S, 0f, 5f, 8f, 30f, 0f) < 0f, "부채꼴 정면 = 안");
            T.True(EffectLookRules.SignedDistance(S, 4f, 4f, 8f, 30f, 0f) > 0f, "45°(절반 30°) = 밖");
            T.True(EffectLookRules.SignedDistance(S, 0f, -3f, 8f, 30f, 0f) > 0f, "뒤쪽 = 밖");
            float hw = EffectLookRules.HalfWidthRatio(4.25f, 19.1f);
            T.True(EffectLookRules.SignedDistance(R, 0f, 10f, 19.1f, hw, 0f) < 0f, "띠 가운데 = 안");
            T.True(EffectLookRules.SignedDistance(R, 3f, 10f, 19.1f, hw, 0f) > 0f, "띠 폭 밖");
            T.True(EffectLookRules.SignedDistance(R, 0f, -1f, 19.1f, hw, 0f) > 0f, "보스 뒤 = 밖");
            T.True(EffectLookRules.SignedDistance(R, 0f, 20f, 19.1f, hw, 0f) > 0f, "길이 밖");
            T.True(EffectLookRules.SignedDistance(Tri, 0f, 1f, 12f, 0.25f, 0f) < 0f, "삼각 꼭짓점 근처 가운데 = 안");
            T.True(EffectLookRules.SignedDistance(Tri, 2f, 1f, 12f, 0.25f, 0f) > 0f, "꼭짓점 근처 옆 = 밖");
            T.True(EffectLookRules.SignedDistance(Tri, 2.5f, 11f, 12f, 0.25f, 0f) < 0f, "먼 끝은 넓음 = 안");
        });
        T.Add("이펙트: 차오름 좌표 — 원은 가운데(구멍)에서 바깥, 띠는 보스 쪽에서 먼 쪽", () =>
        {
            T.Near(0f, EffectLookRules.ChargeCoord(C, 0f, 0f, 5f, 0f), 1e-6f, "원 가운데 0");
            T.Near(1f, EffectLookRules.ChargeCoord(C, 3f, 4f, 5f, 0f), 1e-6f, "원 가장자리 1");
            float hole = 1f / 3f;
            T.Near(0f, EffectLookRules.ChargeCoord(C, 4f, 0f, 12f, hole), 1e-5f, "도넛 구멍 가장자리 0");
            T.Near(1f, EffectLookRules.ChargeCoord(C, 0f, 12f, 12f, hole), 1e-5f, "도넛 바깥 1");
            T.Near(0.5f, EffectLookRules.ChargeCoord(R, 1f, 9.55f, 19.1f, 0f), 1e-5f, "띠 중간 0.5");
            T.Near(1f, EffectLookRules.ChargeCoord(Tri, 0f, 1f, 0f, 0f), 1e-6f, "크기 0 = 1");
        });
        T.Add("이펙트: 거친 가장자리 노이즈 — 파이썬 시안(telegraph_proto.py)과 같은 값", () =>
        {
            T.Near(0.1338440209f, EffectLookRules.EdgeNoise(0f, 0f), 1e-5f, "(0, 0)");
            T.Near(-0.5080547989f, EffectLookRules.EdgeNoise(1.5f, -2.25f), 1e-5f, "(1.5, −2.25)");
            T.Near(0.1743632466f, EffectLookRules.EdgeNoise(0.333f, 4.0f), 1e-4f, "(0.333, 4)");
            T.Near(0.2290731203f, EffectLookRules.EdgeNoise(-3.7f, 0.9f), 1e-4f, "(−3.7, 0.9)");
            float lo = 9f, hi = -9f;
            for (int i = 0; i < 400; i++) { float v = EffectLookRules.EdgeNoise(i * 0.37f, i * -0.21f); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            T.True(lo >= -1.0001f && hi <= 1.0001f, "−1 ~ 1 안");
        });
    }
}
