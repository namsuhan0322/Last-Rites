using System;
using System.Linq;

/// <summary>
/// [역할] 이펙트 크기 재기 계산 테스트(부분 5a): 방향 칸 · 파티클을 둘레 모양에 더하기(원점을 덮는 파티클 포함) · 둘레 모양 → 둘레 · 앞 끝 · 옆 폭 ·
///        경계 상자 → 축 반지름 · 앞 · 뒤 · 옆 · 모서리 · 두 방법 차이.
///        부분 5b: 맞추는 식(가운데 원 · 손에서 나오는 부채꼴 · 못 하면 옛 배율 · 삼각형 앞 끝) · 재기 값 표(쓰임 17 · 공격 15).
/// [근거] 이펙트 밝기·색 맞추기 명세 E30 · E31 · E33 · 3.10, 계획 부분 5a · 5b. 각도 = 정면 0° · 오른쪽 +(범위 표시와 같음).
/// </summary>
public static class EffectFitRulesTests
{
    public static void Register()
    {
        T.Add("이펙트 재기: 방향 칸 — 정면 0 · 오른쪽 9 · 뒤 18 · 왼쪽 27 · 정면 바로 왼쪽 35", () =>
        {
            T.Equal(36, EffectFitRules.PolarBins, "10° 칸 36개");
            T.Equal(0, EffectFitRules.Bin(0f, 1f), "정면"); T.Equal(9, EffectFitRules.Bin(1f, 0f), "오른쪽 90°");
            T.Equal(18, EffectFitRules.Bin(0f, -1f), "뒤 180°"); T.Equal(27, EffectFitRules.Bin(-1f, 0f), "왼쪽 270°");
            T.Equal(35, EffectFitRules.Bin(-0.001f, 1f), "정면에서 왼쪽으로 조금 = 마지막 칸");
            T.Equal(3, EffectFitRules.Bin(0.7f, 1f), "오른쪽 앞 35° = 칸 3(30~40°)");
        });
        T.Add("이펙트 재기: 파티클을 둘레 모양에 — 그 방향 칸은 거리 + 반지름, 원점을 덮으면 모든 칸", () =>
        {
            var b = EffectFitRules.NewPolar();
            EffectFitRules.PolarAdd(b, 0f, 5f, 1f);                       // 정면 5 · 반지름 1
            T.Near(6f, b[0], 1e-5f, "정면 칸 6");
            T.Equal(35, b.Count(v => v == 0f), "다른 칸은 그대로 0");
            EffectFitRules.PolarAdd(b, 0f, 3f, 0.5f);                     // 더 가까운 파티클은 칸을 줄이지 않음
            T.Near(6f, b[0], 1e-5f, "큰 값 그대로");
            var c = EffectFitRules.NewPolar();
            EffectFitRules.PolarAdd(c, 0.5f, 0f, 2f);                     // 원점 근처 큰 빛: 거리 0.5 · 반지름 2 → 모든 칸 ≥ 1.5, 오른쪽 칸 2.5
            T.True(c.All(v => v >= 1.5f - 1e-5f), "모든 칸이 적어도 1.5");
            T.Near(2.5f, c[9], 1e-5f, "오른쪽 칸 2.5");
            var m = EffectFitRules.NewPolar(); EffectFitRules.PolarMerge(m, b); EffectFitRules.PolarMerge(m, c);
            T.Near(6f, m[0], 1e-5f, "합치면 정면 6"); T.Near(2.5f, m[9], 1e-5f, "합치면 오른쪽 2.5"); T.Near(1.5f, m[18], 1e-5f, "합치면 뒤 1.5");
        });
        T.Add("이펙트 재기: 둘레 모양 → 둘레 · 앞 끝 · 옆 폭", () =>
        {
            var one = EffectFitRules.NewPolar(); EffectFitRules.PolarAdd(one, 0f, 5f, 1f);
            var p = EffectFitRules.PolarMetrics(one);
            T.Near(6f, p.radius, 1e-5f, "둘레 6");
            T.Near(6f * (float)Math.Cos(5 * Math.PI / 180), p.front, 1e-4f, "앞 끝 = 6 × cos 5°(칸 가운데)");
            T.Near(6f * (float)Math.Sin(5 * Math.PI / 180), p.side, 1e-4f, "옆 폭 = 6 × sin 5°");
            var ring = EffectFitRules.NewPolar();
            for (int i = 0; i < 36; i++) { double a = (i * 10 + 5) * Math.PI / 180; EffectFitRules.PolarAdd(ring, (float)(4 * Math.Sin(a)), (float)(4 * Math.Cos(a)), 0.5f); }
            var q = EffectFitRules.PolarMetrics(ring);
            T.Near(4.5f, q.radius, 1e-4f, "고리(반지름 4 · 파티클 0.5) 둘레 4.5");
            T.Near(4.5f * (float)Math.Cos(5 * Math.PI / 180), q.front, 1e-4f, "고리 앞 끝"); T.Near(q.front, q.side, 1e-4f, "고리는 앞 = 옆");
            var none = EffectFitRules.PolarMetrics(EffectFitRules.NewPolar());
            T.Near(0f, none.radius, 1e-6f, "빈 모양 0");
        });
        T.Add("이펙트 재기: 경계 상자 → 축 반지름 · 앞 · 뒤 · 옆 · 모서리, 두 방법 차이", () =>
        {
            var c = EffectFitRules.BoxMetrics(-3f, -3f, 3f, 3f);          // 가운데 둔 둥근 이펙트
            T.Near(3f, c.axisRadius, 1e-5f, "축 반지름 3"); T.Near(3f, c.front, 1e-5f, "앞 3"); T.Near(3f, c.back, 1e-5f, "뒤 3");
            T.Near(3f, c.side, 1e-5f, "옆 3"); T.Near(4.2426f, c.corner, 1e-3f, "모서리 3√2(둥근 것은 넓게 잡힘)");
            var o = EffectFitRules.BoxMetrics(-1f, 2f, 1.5f, 6f);         // 앞으로 치우친 할퀴기
            T.Near(6f, o.axisRadius, 1e-5f, "축 반지름 = 앞 6"); T.Near(6f, o.front, 1e-5f, "앞 6"); T.Near(0f, o.back, 1e-5f, "원점 뒤로는 안 나감");
            T.Near(1.5f, o.side, 1e-5f, "옆 = 좌우 중 큰 1.5"); T.Near((float)Math.Sqrt(1.5 * 1.5 + 36), o.corner, 1e-4f, "모서리");
            T.False(EffectFitRules.FarApart(3f, 4.2f), "1.4 배는 차이 작음");
            T.True(EffectFitRules.FarApart(2f, 3.1f), "1.55 배는 차이 큼");
            T.True(EffectFitRules.FarApart(0f, 1f), "한 방법으로만 잡힘");
            T.False(EffectFitRules.FarApart(0f, 0f), "둘 다 없음");
        });
        // ── 부분 5b: 맞추는 식 ──
        T.Add("이펙트 맞추기: 가운데 둔 원 — 배율 = 범위 ÷ 이펙트 반지름", () =>
        {
            var ring = Enumerable.Repeat(2f, 36).ToArray();
            T.Near(4f, EffectFitRules.FitRadius(ring, 0f, 0f, 8f), 1e-4f, "반지름 2 → 범위 8 이면 ×4");
            T.Near(8f, EffectFitRules.FarthestAt(ring, 0f, 0f, 4f), 1e-4f, "×4 의 가장 먼 끝 = 8");
            T.Near(0.5f, EffectFitRules.FitRadius(ring, 0f, 0f, 1f), 1e-4f, "범위가 더 작으면 줄어듦(×0.5)");
        });
        T.Add("이펙트 맞추기: 손에서 나오는 부채꼴 — 나오는 자리만큼 덜 키움", () =>
        {
            var front = EffectFitRules.NewPolar(); front[0] = 3f; front[35] = 3f;   // 정면 쪽으로만 3
            float k = EffectFitRules.FitRadius(front, 0f, 2f, 8f);                 // 보스 앞 2 에서 나옴, 부채꼴 끝 8
            T.Near(8f, EffectFitRules.FarthestAt(front, 0f, 2f, k), 1e-3f, "맞춘 배율의 가장 먼 끝 = 8");
            T.True(k > 1.95f && k < 2.05f, "약 (8 − 2) ÷ 3 = 2 (칸 가운데 5° 만큼 조금 다름) — " + k);
            float side = EffectFitRules.FitRadius(front, 1.5f, 0f, 8f);            // 옆으로 1.5 비켜 나오면
            T.Near(8f, EffectFitRules.FarthestAt(front, 1.5f, 0f, side), 1e-3f, "옆으로 비켜도 가장 먼 끝 = 8");
        });
        T.Add("이펙트 맞추기: 못 하면 −1 → 옛 배율, 공격별 배율 곱하기 · 범위 안으로", () =>
        {
            var ring = Enumerable.Repeat(2f, 36).ToArray();
            T.Near(-1f, EffectFitRules.FitRadius(ring, 0f, 9f, 8f), 1e-6f, "나오는 자리가 범위 밖");
            T.Near(-1f, EffectFitRules.FitRadius(EffectFitRules.NewPolar(), 0f, 0f, 8f), 1e-6f, "잰 값이 비어 있음");
            T.Near(-1f, EffectFitRules.FitRadius(ring, 0f, 0f, 0f), 1e-6f, "범위 0");
            T.Near(2.8f, EffectFitRules.Final(-1f, 1.5f, 2.8f), 1e-6f, "못 맞추면 옛 배율 그대로");
            T.Near(3f, EffectFitRules.Final(2f, 1.5f, 2.8f), 1e-6f, "맞춘 2 × 공격별 1.5 = 3");
            T.Near(0.3f, EffectFitRules.ClampCorrection(0.1f, 0.3f, 3f), 1e-6f, "아래 끝"); T.Near(3f, EffectFitRules.ClampCorrection(5f, 0.3f, 3f), 1e-6f, "위 끝");
        });
        T.Add("이펙트 맞추기: 삼각형은 앞 끝 — (길이 − 나오는 자리 앞 거리) ÷ 이펙트 앞 끝", () =>
        {
            var path = EffectFitRules.NewPolar(); path[0] = 10.5f;
            float fr = EffectFitRules.PolarMetrics(path).front;
            T.Near((12f - 1f) / fr, EffectFitRules.FitFront(path, 1f, 12f), 1e-5f, "앞 1 에서 나와 길이 12");
            T.Near(-1f, EffectFitRules.FitFront(path, 12f, 12f), 1e-6f, "나오는 자리가 이미 끝");
            T.Near(-1f, EffectFitRules.FitFront(EffectFitRules.NewPolar(), 0f, 12f), 1e-6f, "앞 끝이 없음");
        });
        T.Add("이펙트 맞추기: 재기 값 표 — 쓰임 17 · 공격 15 · 둘레 모양 36칸 · 공격별 배율 시작 1", () =>
        {
            int uses = Enum.GetValues(typeof(FitUse)).Length, attacks = Enum.GetValues(typeof(FitAttack)).Length;
            T.Equal(17, uses, "쓰임 17가지"); T.Equal(15, attacks, "공격 15가지(명세 E31)");
            T.Equal(attacks, EffectFitMeasured.AttackNames.Length, "공격 이름 15개"); T.Equal(attacks, EffectFitMeasured.Correction.Length, "공격별 배율 15개");
            T.Equal(attacks, EffectFitMeasured.AttackNames.Distinct().Count(), "공격 이름이 서로 다름");
            T.True(EffectFitMeasured.Correction.All(c => c >= EffectFitMeasured.CorrectionMin && c <= EffectFitMeasured.CorrectionMax), "공격별 배율이 슬라이더 범위 안");
            foreach (FitUse u in Enum.GetValues(typeof(FitUse)))
            {
                var p = EffectFitMeasured.Polar(u);
                T.Equal(36, p.Length, u + " 36칸");
                T.True(p.All(v => v >= 0f) && p.Max() > 0f, u + " 값이 있음");
            }
            T.Equal(uses, EffectFitMeasured.UseNames.Length, "쓰임 설명 17개");
        });
        T.Add("이펙트 맞추기: 눈으로 맞춘 공격별 배율(체크리스트 5b 1차 숫자 출력) — 늑대왕 할퀴기 1.47 · 2단 콤보 1 1.72 · 2단 콤보 2 1.52, 나머지 1", () =>
        {
            T.Near(1.47f, EffectFitMeasured.Correction[(int)FitAttack.WolfClaw], 1e-6f, "할퀴기");
            T.Near(1.72f, EffectFitMeasured.Correction[(int)FitAttack.WolfCombo1], 1e-6f, "2단 콤보 1");
            T.Near(1.52f, EffectFitMeasured.Correction[(int)FitAttack.WolfCombo2], 1e-6f, "2단 콤보 2");
            int ones = EffectFitMeasured.Correction.Count(c => Math.Abs(c - 1f) < 1e-6f);
            T.Equal(12, ones, "나머지 12가지는 시작값 1(용은 아직 맞추지 않음)");
        });
    }
}
