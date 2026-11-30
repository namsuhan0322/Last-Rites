using System.Collections.Generic;

/// <summary>
/// [역할] SkillUseRule(스킬 사용 판정)과 SkillCooldowns(타이머) 테스트.
/// [근거] 명세 3.2, 이상한 동작 Q1·Q5 (쿨타임 중에도 스킬 정보 기록)
/// </summary>
public static class SkillRuleTests
{
    public static void Register()
    {
        // ── SkillUseRule ── 지금 PlayerController.TryUseSkill / TryUse_RSkill 의 검사 순서
        T.Add("스킬판정: 공통 딜레이가 남으면 거절, 기록 안 함", () =>
        {
            var r = SkillUseRule.Evaluate(true, 0.1f, 100f, 10, true);
            T.Equal(SkillUseResult.BlockedByGlobalDelay, r, "결과");
            T.False(SkillUseRule.RecordsSkillInfo(r), "기록");
        });
        T.Add("스킬판정: 공통 딜레이가 정확히 0이면 통과 (> 0 검사)", () =>
            T.Equal(SkillUseResult.Ready, SkillUseRule.Evaluate(true, 0f, 100f, 10, true), "결과"));
        T.Add("스킬판정: R은 공통 딜레이를 보지 않음", () =>
            T.Equal(SkillUseResult.Ready, SkillUseRule.Evaluate(false, 0.3f, 100f, 10, true), "결과"));
        T.Add("스킬판정: 스태미나 9 < 비용 10 → 거절, 기록 안 함", () =>
        {
            var r = SkillUseRule.Evaluate(true, 0f, 9f, 10, true);
            T.Equal(SkillUseResult.NotEnoughStamina, r, "결과");
            T.False(SkillUseRule.RecordsSkillInfo(r), "기록");
        });
        T.Add("스킬판정: 스태미나 = 비용이면 통과", () =>
            T.Equal(SkillUseResult.Ready, SkillUseRule.Evaluate(true, 0f, 10f, 10, true), "결과"));
        T.Add("스킬판정: 쿨타임 중 → 실패, 기록 안 함 (Q1·Q5 고침)", () =>
        {
            var r = SkillUseRule.Evaluate(true, 0f, 100f, 10, false);
            T.Equal(SkillUseResult.OnCooldown, r, "결과");
            T.False(SkillUseRule.RecordsSkillInfo(r), "기록");
        });
        T.Add("스킬판정: 공통 딜레이와 스태미나가 둘 다 문제면 공통 딜레이가 먼저", () =>
            T.Equal(SkillUseResult.BlockedByGlobalDelay, SkillUseRule.Evaluate(true, 0.2f, 0f, 10, false), "결과"));
        T.Add("스킬판정: 스태미나와 쿨타임이 둘 다 문제면 스태미나가 먼저", () =>
            T.Equal(SkillUseResult.NotEnoughStamina, SkillUseRule.Evaluate(true, 0f, 0f, 10, false), "결과"));
        T.Add("스킬판정: 사용 가능이면 기록함", () =>
            T.True(SkillUseRule.RecordsSkillInfo(SkillUseResult.Ready), "기록"));
        T.Add("반올림: RuleMath는 짝수 쪽 (2.5→2, 3.5→4)", () =>
        {
            T.Equal(2, RuleMath.RoundToInt(2.5f), "2.5");
            T.Equal(4, RuleMath.RoundToInt(3.5f), "3.5");
            T.Equal(3, RuleMath.RoundToInt(2.6f), "2.6");
        });

        // ── SkillCooldowns ──
        T.Add("쿨타임: 시작하면 남은 시간이 차고 사용 불가", () =>
        {
            var c = new SkillCooldowns();
            c.Start(SkillSlot.Q, 6f);
            T.Equal(6f, c.Get(SkillSlot.Q), "Q 남은 시간");
            T.False(c.IsReady(SkillSlot.Q), "Q 사용 가능");
            T.True(c.IsReady(SkillSlot.W), "W 사용 가능");
        });
        T.Add("쿨타임: 다 줄면 끝남 알림 한 번, 사용 가능", () =>
        {
            var c = new SkillCooldowns();
            var done = new List<SkillSlot>();
            c.Start(SkillSlot.Q, 6f);
            c.TickSkills(6f, done.Add);
            T.Equal(1, done.Count, "알림 수");
            T.True(c.IsReady(SkillSlot.Q), "Q 사용 가능");
        });
        T.Add("쿨타임: 0보다 클 때만 줄어 0 아래로 살짝 내려가고, 그다음엔 그대로", () =>
        {
            var c = new SkillCooldowns();
            var done = new List<SkillSlot>();
            c.Start(SkillSlot.W, 0.1f);
            c.TickSkills(0.25f, done.Add);
            T.Near(-0.15f, c.Get(SkillSlot.W), 0.0001f, "첫 감소 후");
            c.TickSkills(0.25f, done.Add);
            T.Near(-0.15f, c.Get(SkillSlot.W), 0.0001f, "두 번째 후 (그대로)");
            T.Equal(1, done.Count, "알림 수");
        });
        T.Add("쿨타임: 끝남 알림 순서는 Q→W→E→R→V", () =>
        {
            var c = new SkillCooldowns();
            var done = new List<SkillSlot>();
            foreach (SkillSlot s in new[] { SkillSlot.V, SkillSlot.R, SkillSlot.E, SkillSlot.W, SkillSlot.Q }) c.Start(s, 1f);
            c.TickSkills(1f, done.Add);
            T.Equal("Q,W,E,R,V", string.Join(",", done), "순서");
        });
        T.Add("쿨타임: 정확히 0이면 사용 가능, 0.0001이면 불가", () =>
        {
            var c = new SkillCooldowns();
            T.True(c.IsReady(SkillSlot.E), "0");
            c.Start(SkillSlot.E, 0.0001f);
            T.False(c.IsReady(SkillSlot.E), "0.0001");
        });
        T.Add("쿨타임: 회피·공통·회피후 딜레이 감소 (0보다 클 때만)", () =>
        {
            var c = new SkillCooldowns();
            c.StartDash(7f);
            c.GlobalSkill = 0.4f;
            c.TickGeneral(0.5f);
            T.Near(6.5f, c.Dash, 0.0001f, "회피");
            T.Near(-0.1f, c.GlobalSkill, 0.0001f, "공통 (0 아래로)");
            T.Equal(0f, c.PostRollAttack, "회피후 (0이면 그대로)");
        });
        T.Add("쿨타임: 무기 교체(ResetSkills)는 스킬 5칸만 0, 회피·공통은 그대로", () =>
        {
            var c = new SkillCooldowns();
            foreach (SkillSlot s in new[] { SkillSlot.Q, SkillSlot.W, SkillSlot.E, SkillSlot.R, SkillSlot.V }) c.Start(s, 5f);
            c.StartDash(7f);
            c.GlobalSkill = 0.4f;
            c.ResetSkills();
            T.True(c.IsReady(SkillSlot.Q) && c.IsReady(SkillSlot.W) && c.IsReady(SkillSlot.E) && c.IsReady(SkillSlot.R) && c.IsReady(SkillSlot.V), "스킬 5칸");
            T.Equal(7f, c.Dash, "회피");
            T.Equal(0.4f, c.GlobalSkill, "공통");
        });
        T.Add("쿨타임: 부활(ResetAll)은 스킬·회피·공통·회피후 모두 0", () =>
        {
            var c = new SkillCooldowns();
            c.Start(SkillSlot.V, 100f);
            c.StartDash(7f);
            c.GlobalSkill = 0.4f;
            c.PostRollAttack = 0.3f;
            c.ResetAll();
            T.Equal(0f, c.Get(SkillSlot.V), "V");
            T.Equal(0f, c.Dash, "회피");
            T.Equal(0f, c.GlobalSkill, "공통");
            T.Equal(0f, c.PostRollAttack, "회피후");
        });
    }
}
