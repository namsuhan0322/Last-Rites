using System;
using System.Linq;

/// <summary>
/// [역할] 이펙트 밝기 규칙 테스트: 할퀴기 배율 · 슬라이더 범위 · 곱할 색 칸 · 재질 4개 → 복사본 이름 · 늑대왕 칸 4개 · 곱하기(빨강 · 초록 · 파랑만).
/// [근거] 이펙트 밝기·색 맞추기 명세 E21 · E23 · E24 · 3.6, 계획 부분 4b. 칸 이름은 WolfBoss 의 공개 칸, 원본 색은 재질 파일 값(조사 2026-11-15).
/// </summary>
public static class EffectBrightRulesTests
{
    public static void Register()
    {
        T.Add("이펙트 밝기: 할퀴기 배율 3 · 슬라이더 1~5 · 곱할 색 칸 셋 · 재질 4개", () =>
        {
            T.Near(3f, EffectBrightRules.ClawBrightness, 1e-6f, "할퀴기 배율 시작값 3(E21)");
            T.Near(1f, EffectBrightRules.ClawMin, 1e-6f, "슬라이더 최소 1 = 옛 모습"); T.Near(5f, EffectBrightRules.ClawMax, 1e-6f, "슬라이더 최대 5");
            T.Equal("_WhiteColor,_MidColor,_LastColor", string.Join(",", EffectBrightRules.ColorProps), "곱할 칸 = 밝은 · 중간 · 어두운 색");
            T.Equal(4, EffectBrightRules.Materials.Length, "할퀴기 재질 4개");
            T.True(EffectBrightRules.Materials.All(m => m.StartsWith("Werewolf_", StringComparison.Ordinal)), "모두 Werewolf_ 재질");
        });
        T.Add("이펙트 밝기: 이름 — 복사본은 _Bright, 늑대왕 칸 4개 · 복사본 4개는 서로 다름", () =>
        {
            T.Equal("Werewolf_Slash_Bright", EffectBrightRules.BrightName("Werewolf_Slash"), "재질 복사본 이름");
            T.True(EffectBrightRules.IsBright("Werewolf_Splash_Bright"), "복사본은 _Bright 로 끝남");
            T.False(EffectBrightRules.IsBright("Werewolf_Splash"), "원본은 아님(조절 창이 원본을 절대 안 바꾸게)");
            T.False(EffectBrightRules.IsBright(null), "이름 없음");
            var c = EffectBrightRules.ClawPrefabs;
            T.Equal("clawDdongVFXPrefab,clawVFXPrefab,rightleftVFXPrefab,updownVFXPrefab", string.Join(",", c.Select(x => x.field).OrderBy(x => x, StringComparer.Ordinal)), "WolfBoss 할퀴기 칸 4개");
            T.Equal(4, c.Select(x => x.copy).Distinct().Count(), "복사본 프리팹 이름 4개가 서로 다름");
            T.True(c.All(x => EffectBrightRules.IsBright(x.copy)), "복사본 프리팹도 _Bright 로 끝남");
            T.True(c.All(x => x.source.EndsWith(".prefab", StringComparison.Ordinal)), "원본은 프리팹 경로");
        });
        T.Add("이펙트 밝기: 곱하기는 빨강 · 초록 · 파랑만, 1/배율이면 원래대로", () =>
        {
            var mid = (r: 1f, g: 0.1667f, b: 0f, a: 0.5f);    // 선형 중간 색 예(감마 (1, 0.445, 0)) · 투명도는 일부러 0.5
            var s = EffectBrightRules.Scale(mid, 3f);
            T.Near(3f, s.r, 1e-6f, "빨강 ×3"); T.Near(0.5001f, s.g, 1e-6f, "초록 ×3"); T.Near(0f, s.b, 1e-6f, "파랑 0 그대로");
            T.Near(0.5f, s.a, 1e-6f, "투명도 칸 그대로");
            var back = EffectBrightRules.Scale(s, 1f / 3f);
            T.Near(mid.r, back.r, 1e-6f, "되돌림 빨강"); T.Near(mid.g, back.g, 1e-6f, "되돌림 초록");
            var one = EffectBrightRules.Scale(mid, EffectBrightRules.ClawMin);
            T.Near(mid.g, one.g, 1e-6f, "배율 1 = 옛 모습 그대로");
        });
    }
}
