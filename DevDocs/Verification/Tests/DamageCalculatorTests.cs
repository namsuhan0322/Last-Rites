/// <summary>
/// [역할] PlayerDamageCalculator 테스트. 기대값은 1단계 동작 기준 기록의 예상값 표(실제 게임에서 확인됨)와 같다.
/// [근거] 명세 3.2, 검증 기록 '코드상 예상값', 이상한 동작 Q2·Q6
/// </summary>
public static class DamageCalculatorTests
{
    // 대검(10) 에셋 값: Combo_1 15, Combo_2 24, Combo_3 38, Q_Dmg 30 / 기본 공격력 0
    private static int GreatSword(AttackHitKind kind, int skillDamage = 0)
        => PlayerDamageCalculator.WeaponHit(0, 15, kind, 15, 24, 38, skillDamage);

    public static void Register()
    {
        T.Add("데미지: 대검 1/2/3타 = 30/39/56 (기준 표)", () =>
        {
            T.Equal(30, GreatSword(AttackHitKind.Combo1), "1타");
            T.Equal(39, GreatSword(AttackHitKind.Combo2), "2타");
            T.Equal(56, GreatSword(AttackHitKind.Combo3), "3타");
        });
        T.Add("데미지: 3타 1.2배 소수점 — 마법사 21.6→22, 창 33.4→33 (기준 표)", () =>
        {
            T.Equal(22, PlayerDamageCalculator.WeaponHit(0, 8, AttackHitKind.Combo3, 8, 8, 12, 0), "마법사");
            T.Equal(33, PlayerDamageCalculator.WeaponHit(0, 12, AttackHitKind.Combo3, 12, 13, 19, 0), "창");
        });
        T.Add("데미지: 기본 공격력도 더함 — (10+20)×1.2+15 = 51", () =>
            T.Equal(51, PlayerDamageCalculator.WeaponHit(10, 20, AttackHitKind.Combo3, 20, 20, 15, 0), "3타"));
        T.Add("데미지: 히트박스형 스킬 = (기본+무기)×2+스킬뎀 — 대검 Q 60 (기준 표 왼쪽)", () =>
            T.Equal(60, GreatSword(AttackHitKind.Skill, 30), "Q"));
        T.Add("데미지: 그 밖의 상태 = (기본+무기)×1", () =>
            T.Equal(15, GreatSword(AttackHitKind.Other), "Other"));
        T.Add("데미지: 1타는 Combo_1이 두 번 들어감 (Q2, 유지)", () =>
            T.Equal(15 * 2, GreatSword(AttackHitKind.Combo1), "1타"));
        T.Add("데미지: 강화로 무기 공격력 20(+5)이면 1타 35", () =>
            T.Equal(35, PlayerDamageCalculator.WeaponHit(0, 20, AttackHitKind.Combo1, 15, 24, 38, 0), "1타"));
        T.Add("데미지: 대검 R 버프 ×R값 — 켜짐 30→60, 꺼짐 30", () =>
        {
            T.Equal(60, PlayerDamageCalculator.ApplyGreatSwordBuff(30, true, 2f), "켜짐");
            T.Equal(30, PlayerDamageCalculator.ApplyGreatSwordBuff(30, false, 2f), "꺼짐");
        });
        T.Add("데미지: 대검 버프 반올림은 짝수 쪽 — 23×1.5=34.5→34, 25×1.5=37.5→38", () =>
        {
            T.Equal(34, PlayerDamageCalculator.ApplyGreatSwordBuff(23, true, 1.5f), "34.5");
            T.Equal(38, PlayerDamageCalculator.ApplyGreatSwordBuff(25, true, 1.5f), "37.5");
        });
        T.Add("데미지: 생성형 스킬은 스킬뎀만 (Q6, 유지) — 250, 버프 중 500", () =>
        {
            T.Equal(250, PlayerDamageCalculator.SpawnedSkill(250, false, 2f), "버프 없음");
            T.Equal(500, PlayerDamageCalculator.SpawnedSkill(250, true, 2f), "버프 중");
        });
        T.Add("데미지: 창 버프 투사체 = 절반, 짝수 쪽 반올림 — 33→16, 39→20", () =>
        {
            T.Equal(16, PlayerDamageCalculator.SpearProjectile(33), "16.5");
            T.Equal(20, PlayerDamageCalculator.SpearProjectile(39), "19.5");
        });
    }
}
