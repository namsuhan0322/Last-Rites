/// <summary>
/// [역할] CombatTimer · WizardShieldCounter · PotionPouch 테스트.
/// [근거] 명세 3.2, 이상한 동작 Q4 (0 데미지도 보호막 소모, 부활해도 유지)
/// </summary>
public static class CombatShieldPotionTests
{
    public static void Register()
    {
        // ── CombatTimer ──
        T.Add("전투: 적을 보면 ON, 타이머 = CombatCooldown", () =>
        {
            var c = new CombatTimer();
            c.Update(true, 5f, 0.016f);
            T.True(c.InCombat, "ON");
            T.Equal(5f, c.Remaining, "타이머");
        });
        T.Add("전투: 못 본 지 4.9초 → 아직 ON", () =>
        {
            var c = new CombatTimer();
            c.Update(true, 5f, 0.016f);
            c.Update(false, 5f, 4.9f);
            T.True(c.InCombat, "ON");
        });
        T.Add("전투: 타이머가 0 이하가 된 그 프레임은 ON, 다음 프레임에 OFF", () =>
        {
            var c = new CombatTimer();
            c.Update(true, 5f, 0.016f);
            c.Update(false, 5f, 5f);
            T.True(c.InCombat, "0이 된 프레임");
            c.Update(false, 5f, 0.016f);
            T.False(c.InCombat, "다음 프레임");
        });
        T.Add("전투: 튜토리얼 잠금(ForceOff) → 즉시 OFF, 타이머 0", () =>
        {
            var c = new CombatTimer();
            c.Update(true, 5f, 0.016f);
            c.ForceOff();
            T.False(c.InCombat, "OFF");
            T.Equal(0f, c.Remaining, "타이머");
        });
        T.Add("전투: 부활(TurnOffKeepTimer) → OFF만, 타이머 유지, 적이 안 보이면 다시 켜지지 않음", () =>
        {
            var c = new CombatTimer();
            c.Update(true, 5f, 0.016f);
            c.TurnOffKeepTimer();
            T.False(c.InCombat, "OFF");
            T.Equal(5f, c.Remaining, "타이머 유지");
            c.Update(false, 5f, 1f);
            T.False(c.InCombat, "여전히 OFF");
            T.Equal(4f, c.Remaining, "타이머는 계속 줄어듦");
        });

        // ── WizardShieldCounter ──
        T.Add("보호막: 처음엔 꺼져 있어 막지 못함", () =>
        {
            var s = new WizardShieldCounter();
            T.False(s.TryConsumeHit(), "막음");
            T.Equal(0, s.RemainingHits, "남은 횟수");
        });
        T.Add("보호막: 3회 → 막을 때마다 2,1,0. 0이 돼도 Break 전까지는 켜져 있음", () =>
        {
            var s = new WizardShieldCounter();
            s.Activate(3);
            T.True(s.TryConsumeHit(), "1회");
            T.Equal(2, s.RemainingHits, "1회 후");
            s.TryConsumeHit();
            s.TryConsumeHit();
            T.Equal(0, s.RemainingHits, "3회 후");
            T.True(s.IsActive, "Break 전");
        });
        T.Add("보호막: Break → 꺼지고 더 못 막음, 남은 횟수는 그대로", () =>
        {
            var s = new WizardShieldCounter();
            s.Activate(3);
            s.TryConsumeHit(); s.TryConsumeHit(); s.TryConsumeHit();
            s.Break();
            T.False(s.IsActive, "꺼짐");
            T.False(s.TryConsumeHit(), "막음");
            T.Equal(0, s.RemainingHits, "남은 횟수");
        });
        T.Add("보호막: 다시 켜면 최대 횟수로", () =>
        {
            var s = new WizardShieldCounter();
            s.Activate(3);
            s.TryConsumeHit();
            s.Activate(3);
            T.Equal(3, s.RemainingHits, "남은 횟수");
        });

        // ── PotionPouch ──
        T.Add("포션: 사용 조건 — 데이터·개수·HP·쿨 중 하나라도 걸리면 불가", () =>
        {
            var p = new PotionPouch();
            p.Refill(10);
            T.True(p.CanUse(true, false), "모두 통과");
            T.False(p.CanUse(false, false), "데이터 없음");
            T.False(p.CanUse(true, true), "HP 가득");
            p.StartCooldown(2f);
            T.False(p.CanUse(true, false), "쿨 중");
            var empty = new PotionPouch();
            T.False(empty.CanUse(true, false), "개수 0");
        });
        T.Add("포션: 회복량 = round(최대HP × %/100) — 100·30%=30, 120·25%=30, 90·50%=45", () =>
        {
            T.Equal(30, PotionPouch.HealAmount(100, 30), "100·30");
            T.Equal(30, PotionPouch.HealAmount(120, 25), "120·25");
            T.Equal(45, PotionPouch.HealAmount(90, 50), "90·50");
        });
        T.Add("포션: 하나 쓰고 쿨 시작 → 개수 9, 쿨 2", () =>
        {
            var p = new PotionPouch();
            p.Refill(10);
            p.TakeOne();
            p.StartCooldown(2f);
            T.Equal(9, p.Count, "개수");
            T.Equal(2f, p.CooldownRemaining, "쿨");
        });
        T.Add("포션: 쿨이 끝난 그 순간에만 Tick이 true", () =>
        {
            var p = new PotionPouch();
            p.StartCooldown(2f);
            T.False(p.Tick(1f), "1초");
            T.True(p.Tick(1f), "2초 (끝남)");
            T.False(p.Tick(1f), "그 뒤");
        });
        T.Add("포션: 부활 — 다시 채우고 쿨 0", () =>
        {
            var p = new PotionPouch();
            p.Refill(10);
            p.TakeOne();
            p.StartCooldown(2f);
            p.Refill(10);
            p.ResetCooldown();
            T.Equal(10, p.Count, "개수");
            T.Equal(0f, p.CooldownRemaining, "쿨");
        });
    }
}
