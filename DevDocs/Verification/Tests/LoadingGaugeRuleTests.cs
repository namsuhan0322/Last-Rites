/// <summary>
/// [역할] 로딩 게이지 규칙 테스트: LoadingGaugeRule(진행도 → 게이지, 연출, 내려가지 않기, 가득 참).
/// [근거] 로딩 게이지 명세 2.2·3.1, 결정 L1~L3
/// </summary>
public static class LoadingGaugeRuleTests
{
    public static void Register()
    {
        T.Add("게이지: 로딩 끝(진행도 0.9)은 0.9 — 연출 시작점과 같음 (예전 0.99 버그)", () =>
        {
            T.Near(0.9f, LoadingGaugeRule.FromLoad(0.9f, 0f), 0.0001f, "로딩 끝");
        });
        T.Add("게이지: 진행도 0·0.45는 그대로, 0.9를 넘어도 0.9", () =>
        {
            T.Near(0f, LoadingGaugeRule.FromLoad(0f, 0f), 0.0001f, "0");
            T.Near(0.45f, LoadingGaugeRule.FromLoad(0.45f, 0f), 0.0001f, "0.45");
            T.Near(0.9f, LoadingGaugeRule.FromLoad(1f, 0f), 0.0001f, "1 → 0.9");
        });
        T.Add("게이지: 지금 값보다 작아지지 않음 (지금 0.5, 진행도 0.3 → 0.5)", () =>
        {
            T.Near(0.5f, LoadingGaugeRule.FromLoad(0.3f, 0.5f), 0.0001f, "내려가지 않음");
        });
        T.Add("연출: 0.9에서 1초 0.95, 2초 1.0, 1을 넘지 않음", () =>
        {
            T.Near(0.95f, LoadingGaugeRule.Creep(0.9f, 1f), 0.0001f, "1초");
            T.Near(1f, LoadingGaugeRule.Creep(0.9f, 2f), 0.0001f, "2초");
            T.Near(1f, LoadingGaugeRule.Creep(0.98f, 1f), 0.0001f, "넘지 않음");
        });
        T.Add("버그 장면: 진행도 0.1 → 0.5 → 0.89 → 0.9, 이어서 1/60초 연출 → 한 번도 안 내려가고 끝은 1 (약 2초)", () =>
        {
            float gauge = 0f;
            float prev = 0f;
            foreach (float p in new[] { 0.1f, 0.5f, 0.89f, 0.9f })
            {
                gauge = LoadingGaugeRule.FromLoad(p, gauge);
                T.True(gauge >= prev, $"로딩 진행도 {p}에서 내려감 ({prev} → {gauge})");
                prev = gauge;
            }
            int frames = 0;
            while (!LoadingGaugeRule.IsFull(gauge) && frames < 10000)
            {
                gauge = LoadingGaugeRule.Creep(gauge, 1f / 60f);
                T.True(gauge >= prev, $"연출 {frames}프레임에서 내려감 ({prev} → {gauge})");
                prev = gauge;
                frames++;
            }
            T.Near(1f, gauge, 0.0001f, "끝");
            T.True(frames >= 115 && frames <= 125, $"연출 프레임 수 {frames} (약 120 = 2초)");
        });
        T.Add("가득 참: 0.999는 아님, 1은 맞음", () =>
        {
            T.False(LoadingGaugeRule.IsFull(0.999f), "0.999");
            T.True(LoadingGaugeRule.IsFull(1f), "1");
        });
    }
}
