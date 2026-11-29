using System.Collections.Generic;

/// <summary>
/// [역할] 조작감 규칙 테스트: ActionInputBuffer(선입력), CancelPointRule(타격 끝 시점), ActionChainRule(이번 프레임 판단).
/// [근거] 조작감 명세 3.2·3.3, 결정 C3·C4·C5·C7·C9
/// </summary>
public static class ResponsivenessRuleTests
{
    public static void Register()
    {
        // ── ActionInputBuffer ──
        T.Add("선입력: 처음엔 비어 있음", () =>
            T.Equal(BufferedActionKind.None, new ActionInputBuffer().Kind, "종류"));
        T.Add("선입력: 새 입력이 덮어씀 (W 다음 Q → Q)", () =>
        {
            var b = new ActionInputBuffer();
            b.PushSkill(SkillSlot.W);
            b.PushSkill(SkillSlot.Q);
            T.Equal(BufferedActionKind.Skill, b.Kind, "종류");
            T.Equal(SkillSlot.Q, b.Slot, "칸");
        });
        T.Add("선입력: 비우기", () =>
        {
            var b = new ActionInputBuffer();
            b.PushDodge();
            b.Clear();
            T.Equal(BufferedActionKind.None, b.Kind, "종류");
        });
        T.Add("선입력: 평타일 때만 비우기 (스킬은 남김)", () =>
        {
            var b = new ActionInputBuffer();
            b.PushAttack();
            b.ClearIfAttack();
            T.Equal(BufferedActionKind.None, b.Kind, "평타 → 비움");
            b.PushSkill(SkillSlot.E);
            b.ClearIfAttack();
            T.Equal(BufferedActionKind.Skill, b.Kind, "스킬 → 그대로");
        });
        T.Add("선입력 모으기: 평타+W+회피 한 프레임 → 회피 (회피 > 스킬 > 평타)", () =>
        {
            var b = new ActionInputBuffer();
            b.Collect(true, s => s == SkillSlot.W, true, false);
            T.Equal(BufferedActionKind.Dodge, b.Kind, "종류");
        });
        T.Add("선입력 모으기: 평타+W → W", () =>
        {
            var b = new ActionInputBuffer();
            b.Collect(true, s => s == SkillSlot.W, false, false);
            T.Equal(BufferedActionKind.Skill, b.Kind, "종류");
            T.Equal(SkillSlot.W, b.Slot, "칸");
        });
        T.Add("선입력 모으기: Q와 V 동시 → Q (Q > W > E > R > V)", () =>
        {
            var b = new ActionInputBuffer();
            b.Collect(false, s => s == SkillSlot.Q || s == SkillSlot.V, false, false);
            T.Equal(SkillSlot.Q, b.Slot, "칸");
        });
        T.Add("선입력 모으기: 튜토리얼 스킬 잠금이면 스킬은 안 모음 (평타+W → 평타)", () =>
        {
            var b = new ActionInputBuffer();
            b.Collect(true, s => s == SkillSlot.W, false, true);
            T.Equal(BufferedActionKind.Attack, b.Kind, "종류");
        });
        T.Add("선입력 모으기: 아무것도 안 누르면 이전 선입력 유지", () =>
        {
            var b = new ActionInputBuffer();
            b.PushSkill(SkillSlot.E);
            b.Collect(false, s => false, false, false);
            T.Equal(BufferedActionKind.Skill, b.Kind, "종류");
            T.Equal(SkillSlot.E, b.Slot, "칸");
        });

        // ── CancelPointRule ── 마지막 끄기 → 없으면 마지막 타격·생성 → 없으면 기본값
        T.Add("타격 끝: 끄기 이벤트가 여럿이면 가장 늦은 것 (대검 E: 0.51, 0.68 → 0.68)", () =>
        {
            var ev = new List<(string Name, float Time)>
            {
                ("EnableWeaponCollider", 0.35f), ("DisableWeaponCollider", 0.51f),
                ("EnableWeaponCollider", 0.60f), ("DisableWeaponCollider", 0.68f),
                ("PlayWeaponSwingSound", 0.90f)
            };
            T.Near(0.68f, CancelPointRule.HitEnd(ev, 0.55f), 0.0001f, "시점");
        });
        T.Add("타격 끝: 끄기 없이 타격만 있으면 마지막 타격 (마법사 평타)", () =>
        {
            var ev = new List<(string Name, float Time)> { ("EnableWeaponCollider", 0.2f), ("EnableWeaponCollider", 0.45f) };
            T.Near(0.45f, CancelPointRule.HitEnd(ev, 0.95f), 0.0001f, "시점");
        });
        T.Add("타격 끝: 생성 이벤트만 있으면 그 시점 (창 V 엑스칼리버 0.23)", () =>
        {
            var ev = new List<(string Name, float Time)> { ("UseExcaliburSkill", 0.23f) };
            T.Near(0.23f, CancelPointRule.HitEnd(ev, 0.55f), 0.0001f, "시점");
        });
        T.Add("타격 끝: 마법사 스킬 생성 이벤트도 타격으로 봄", () =>
        {
            var ev = new List<(string Name, float Time)> { ("FireWizardSkill_W", 0.3f) };
            T.Near(0.3f, CancelPointRule.HitEnd(ev, 0.55f), 0.0001f, "시점");
        });
        T.Add("타격 끝: 관계없는 이벤트만 있으면 기본값 (R 버프)", () =>
        {
            var ev = new List<(string Name, float Time)> { ("PlayWeaponSwingSound", 0.1f), ("EnableActionEffect", 0.2f) };
            T.Near(0.55f, CancelPointRule.HitEnd(ev, 0.55f), 0.0001f, "시점");
        });
        T.Add("타격 끝: 빈 목록이면 기본값", () =>
            T.Near(0.95f, CancelPointRule.HitEnd(new List<(string Name, float Time)>(), 0.95f), 0.0001f, "시점"));
        T.Add("타격 끝: 끄기가 있으면 더 늦은 타격보다 끄기가 먼저", () =>
        {
            var ev = new List<(string Name, float Time)> { ("DisableWeaponCollider", 0.4f), ("EnableWeaponCollider", 0.7f) };
            T.Near(0.4f, CancelPointRule.HitEnd(ev, 0.55f), 0.0001f, "시점");
        });

        // ── ActionChainRule ── 스킬 상태: 스킬·회피 0.4부터, 평타는 타격 끝(예: 0.38)부터 / 평타 상태: 스킬·회피 언제든(0)
        T.Add("연결: 스킬 30%, 선입력 W → 아직 (40% 전)", () =>
            T.Equal(ChainDecision.None, ActionChainRule.Decide(0.3f, 0.4f, 0.38f, BufferedActionKind.Skill, false), "판단"));
        T.Add("연결: 스킬 40%, 선입력 W → 실행", () =>
            T.Equal(ChainDecision.RunBuffered, ActionChainRule.Decide(0.4f, 0.4f, 0.38f, BufferedActionKind.Skill, false), "판단"));
        T.Add("연결: 스킬 39%, 선입력 회피 → 아직 / 40% → 실행", () =>
        {
            T.Equal(ChainDecision.None, ActionChainRule.Decide(0.39f, 0.4f, 0.38f, BufferedActionKind.Dodge, false), "39%");
            T.Equal(ChainDecision.RunBuffered, ActionChainRule.Decide(0.4f, 0.4f, 0.38f, BufferedActionKind.Dodge, false), "40%");
        });
        T.Add("연결: 타격 끝(38%) 지나도 선입력 W가 있으면 평타로 안 감 (누른 것 우선, C7②)", () =>
            T.Equal(ChainDecision.None, ActionChainRule.Decide(0.39f, 0.4f, 0.38f, BufferedActionKind.Skill, true), "판단"));
        T.Add("연결: 스킬 타격 끝 전, 좌클릭 누르고 있음 → 아직", () =>
            T.Equal(ChainDecision.None, ActionChainRule.Decide(0.6f, 0.4f, 0.68f, BufferedActionKind.None, true), "판단"));
        T.Add("연결: 스킬 타격 끝 지남, 좌클릭 누르고 있음 → 평타", () =>
            T.Equal(ChainDecision.StartAttack, ActionChainRule.Decide(0.68f, 0.4f, 0.68f, BufferedActionKind.None, true), "판단"));
        T.Add("연결: 스킬 타격 끝 지남, 평타 선입력 → 평타", () =>
            T.Equal(ChainDecision.StartAttack, ActionChainRule.Decide(0.7f, 0.4f, 0.68f, BufferedActionKind.Attack, false), "판단"));
        T.Add("연결: 평타 상태 시작 직후, 선입력 회피 → 실행 (평타 중 스킬·회피는 언제든)", () =>
            T.Equal(ChainDecision.RunBuffered, ActionChainRule.Decide(0f, 0f, 0.67f, BufferedActionKind.Dodge, false), "판단"));
        T.Add("연결: 평타 타격 끝 지남, 입력 없음 → 없음", () =>
            T.Equal(ChainDecision.None, ActionChainRule.Decide(0.8f, 0f, 0.67f, BufferedActionKind.None, false), "판단"));
    }
}
