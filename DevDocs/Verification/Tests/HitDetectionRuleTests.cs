/// <summary>
/// [역할] 공격 판정 규칙 테스트: BladeLayout(칼날 계산), SwingHitRegistry(한 번 휘두르기 판정).
/// [근거] 공격 판정 명세 3.2·3.3, 결정 H2·H6·H8
/// </summary>
public static class HitDetectionRuleTests
{
    public static void Register()
    {
        // ── BladeLayout ── 대검 박스 0.6666185 × 0.13720734 × 2.6682477, 중심 z 1.0216016 (프리팹 값)
        T.Add("칼날: 대검 박스 → z축, 반지름 0.333, 점 8개", () =>
        {
            var b = BladeLayout.FromBox(0.6666185f, 0.13720734f, 2.6682477f, 0f, 0f, 1.0216016f);
            T.Equal(2, b.Axis, "축");
            T.Near(0.33330925f, b.Radius, 0.0001f, "반지름");
            T.Equal(8, b.Points.Length, "점 개수");
        });
        T.Add("칼날: 대검 첫·끝 점은 박스 끝에서 반지름만큼 안쪽, 간격은 반지름 이하", () =>
        {
            var b = BladeLayout.FromBox(0.6666185f, 0.13720734f, 2.6682477f, 0f, 0f, 1.0216016f);
            float half = 2.6682477f * 0.5f;
            T.Near(1.0216016f - half + b.Radius, b.Points[0].Z, 0.0001f, "첫 점");
            T.Near(1.0216016f + half - b.Radius, b.Points[b.Points.Length - 1].Z, 0.0001f, "끝 점");
            for (int i = 1; i < b.Points.Length; i++)
                T.True(b.Points[i].Z - b.Points[i - 1].Z <= b.Radius + 0.0001f, $"간격 {i}");
            T.Near(0f, b.Points[3].X, 0.0001f, "x는 중심 그대로");
        });
        T.Add("칼날: 창 박스 → y축, 반지름 0.280, 점 4개", () =>
        {
            var b = BladeLayout.FromBox(0.5607549f, 1.3646027f, 0.13646105f, -0.015905658f, 1.3627821f, 0.00023722954f);
            T.Equal(1, b.Axis, "축");
            T.Near(0.28037745f, b.Radius, 0.0001f, "반지름");
            T.Equal(4, b.Points.Length, "점 개수");
            T.Near(-0.015905658f, b.Points[0].X, 0.0001f, "x는 중심 그대로");
        });
        T.Add("칼날: 길이가 반지름 두 배보다 짧으면 가운데 점 하나", () =>
        {
            var b = BladeLayout.FromBox(0.5f, 0.5f, 0.4f, 1f, 2f, 3f);
            T.Equal(1, b.Points.Length, "점 개수");
            T.Near(1f, b.Points[0].X, 0.0001f, "x");
            T.Near(3f, b.Points[0].Z, 0.0001f, "z");
        });
        T.Add("칼날: 가장 긴 축이 둘이면 앞 축(x → y → z)", () =>
            T.Equal(1, BladeLayout.FromBox(0.2f, 2f, 2f, 0f, 0f, 0f).Axis, "축"));

        // ── SwingHitRegistry ── 몸통·일반 적 ID 1·2, 약점 ID 10·11(주인 1)
        T.Add("휘두르기: 같은 적 두 번 → 맞힘, 건너뜀", () =>
        {
            var r = new SwingHitRegistry();
            T.Equal(SwingHitResult.Hit, r.Register(1, 1, false), "1번째");
            T.Equal(SwingHitResult.Skip, r.Register(1, 1, false), "2번째");
        });
        T.Add("휘두르기: 몸통 먼저 → 약점은 약점만 맞힘 (보스로 안 넘김)", () =>
        {
            var r = new SwingHitRegistry();
            T.Equal(SwingHitResult.Hit, r.Register(1, 1, false), "몸통");
            T.Equal(SwingHitResult.HitWithoutForward, r.Register(10, 1, true), "약점");
        });
        T.Add("휘두르기: 약점 먼저 → 몸통은 건너뜀 (보스는 약점 경유로 이미 받음)", () =>
        {
            var r = new SwingHitRegistry();
            T.Equal(SwingHitResult.Hit, r.Register(10, 1, true), "약점");
            T.Equal(SwingHitResult.Skip, r.Register(1, 1, false), "몸통");
        });
        T.Add("휘두르기: 같은 보스의 약점 둘 → 첫째 맞힘, 둘째 약점만", () =>
        {
            var r = new SwingHitRegistry();
            T.Equal(SwingHitResult.Hit, r.Register(10, 1, true), "약점 10");
            T.Equal(SwingHitResult.HitWithoutForward, r.Register(11, 1, true), "약점 11");
        });
        T.Add("휘두르기: 같은 약점 다시 → 건너뜀", () =>
        {
            var r = new SwingHitRegistry();
            r.Register(10, 1, true);
            T.Equal(SwingHitResult.Skip, r.Register(10, 1, true), "다시");
        });
        T.Add("휘두르기: 주인 없는 약점(ID = 자기) → 일반 적처럼", () =>
        {
            var r = new SwingHitRegistry();
            T.Equal(SwingHitResult.Hit, r.Register(10, 10, true), "1번째");
            T.Equal(SwingHitResult.Skip, r.Register(10, 10, true), "2번째");
        });
        T.Add("휘두르기: 서로 다른 적 둘 → 둘 다 맞힘", () =>
        {
            var r = new SwingHitRegistry();
            T.Equal(SwingHitResult.Hit, r.Register(1, 1, false), "적 1");
            T.Equal(SwingHitResult.Hit, r.Register(2, 2, false), "적 2");
        });
        T.Add("휘두르기: 새로 휘두르면 다시 맞힘", () =>
        {
            var r = new SwingHitRegistry();
            r.Register(1, 1, false);
            r.Register(10, 1, true);
            r.BeginSwing();
            T.Equal(SwingHitResult.Hit, r.Register(1, 1, false), "몸통");
            T.Equal(SwingHitResult.HitWithoutForward, r.Register(10, 1, true), "약점");
        });
        // [L1] 유니티 6000.6 EntityId 의 64비트 대상 번호: 아래 32비트가 같아도 다른 적 (결정 L1-18)
        T.Add("E4 휘두르기(L1-18): 아래 32비트가 같은 다른 적 둘 → 둘 다 맞힘", () =>
        {
            var r = new SwingHitRegistry();
            T.Equal(SwingHitResult.Hit, r.Register(4294967296UL, 4294967296UL, false), "적 1");
            T.Equal(SwingHitResult.Hit, r.Register(8589934592UL, 8589934592UL, false), "적 2");
        });
        T.Add("E5 휘두르기(L1-18): 64비트 번호의 적 둘을 맞힌 뒤 첫째를 다시 → 건너뜀", () =>
        {
            var r = new SwingHitRegistry();
            r.Register(4294967296UL, 4294967296UL, false);
            r.Register(8589934592UL, 8589934592UL, false);
            T.Equal(SwingHitResult.Skip, r.Register(4294967296UL, 4294967296UL, false), "적 1 다시");
        });
    }
}
