/// <summary>
/// [역할] 빌드 용량 규칙 테스트: TextureBudgetRule(보이는 크기 → 최대 크기, 줄인 해상도, 4의 배수, 예상 바이트).
/// [근거] 빌드 용량 명세 2.2·3.2, 결정 S6·S11 / 기대값은 2026-10-20 빌드 리포트 값
/// </summary>
public static class BuildSizeRuleTests
{
    public static void Register()
    {
        T.Add("최대 크기: 못 잼(0)·작은 칸(83)·512 → 512 (최소값)", () =>
        {
            T.Equal(512, TextureBudgetRule.MaxSizeForDisplay(0f), "0");
            T.Equal(512, TextureBudgetRule.MaxSizeForDisplay(83f), "83");
            T.Equal(512, TextureBudgetRule.MaxSizeForDisplay(512f), "512");
        });
        T.Add("최대 크기: 513·838·1024 → 1024", () =>
        {
            T.Equal(1024, TextureBudgetRule.MaxSizeForDisplay(513f), "513");
            T.Equal(1024, TextureBudgetRule.MaxSizeForDisplay(838f), "838 (실행 중에 넣는 칸)");
            T.Equal(1024, TextureBudgetRule.MaxSizeForDisplay(1024f), "1024");
        });
        T.Add("최대 크기: 2096·3371 → 2048 (위로 막힘)", () =>
        {
            T.Equal(2048, TextureBudgetRule.MaxSizeForDisplay(2096f), "2096");
            T.Equal(2048, TextureBudgetRule.MaxSizeForDisplay(3371f), "3371");
        });
        T.Add("줄인 해상도: crystal bag 3056×3184 @2048 → 1966×2048 (지금 빌드), @1024 → 983×1024", () =>
        {
            var now = TextureBudgetRule.ResizedSize(3056, 3184, 2048);
            T.Equal(1966, now.Width, "지금 가로");
            T.Equal(2048, now.Height, "지금 세로");
            var after = TextureBudgetRule.ResizedSize(3056, 3184, 1024);
            T.Equal(983, after.Width, "바뀐 뒤 가로");
            T.Equal(1024, after.Height, "바뀐 뒤 세로");
        });
        T.Add("줄인 해상도: 아이템 이미지 2816×1536 @2048 → 2048×1117, @1024 → 1024×559", () =>
        {
            var now = TextureBudgetRule.ResizedSize(2816, 1536, 2048);
            T.Equal(2048, now.Width, "지금 가로");
            T.Equal(1117, now.Height, "지금 세로");
            var after = TextureBudgetRule.ResizedSize(2816, 1536, 1024);
            T.Equal(1024, after.Width, "바뀐 뒤 가로");
            T.Equal(559, after.Height, "바뀐 뒤 세로");
        });
        T.Add("줄인 해상도: 최대보다 작으면 그대로 (키우지 않음)", () =>
        {
            var r = TextureBudgetRule.ResizedSize(1000, 800, 2048);
            T.Equal(1000, r.Width, "가로");
            T.Equal(800, r.Height, "세로");
        });
        T.Add("4의 배수: 1966×2048·1024×559 압축 못 함, 2048×2048 압축 가능", () =>
        {
            T.False(TextureBudgetRule.IsBlockCompressible(1966, 2048), "1966×2048");
            T.False(TextureBudgetRule.IsBlockCompressible(1024, 559), "1024×559");
            T.True(TextureBudgetRule.IsBlockCompressible(2048, 2048), "2048×2048");
        });
        T.Add("픽셀당 바이트: 압축+4의 배수 1, 압축 못 함 4, HDR 압축 없음 8", () =>
        {
            T.Near(1f, TextureBudgetRule.BytesPerPixel(true, 2048, 2048, false), 0.0001f, "압축");
            T.Near(4f, TextureBudgetRule.BytesPerPixel(true, 1966, 2048, false), 0.0001f, "4의 배수 아님");
            T.Near(4f, TextureBudgetRule.BytesPerPixel(false, 2048, 2048, false), 0.0001f, "압축 꺼짐");
            T.Near(8f, TextureBudgetRule.BytesPerPixel(false, 2048, 2048, true), 0.0001f, "HDR 압축 없음");
            T.Near(1f, TextureBudgetRule.BytesPerPixel(true, 2048, 2048, true), 0.0001f, "HDR 압축");
        });
        T.Add("예상 바이트: 로비 라이트맵 2048² HDR 압축 없음 + 밉맵 = 42.7MiB (빌드 리포트)", () =>
        {
            long b = TextureBudgetRule.EstimateBytes(2048, 2048, 8f, true);
            T.Near(42.67f, b / 1048576f, 0.01f, "MiB");
        });
        T.Add("예상 바이트: crystal bag 1966×2048 RGBA32 = 15.4MiB (빌드 리포트)", () =>
        {
            long b = TextureBudgetRule.EstimateBytes(1966, 2048, 4f, false);
            T.Near(15.36f, b / 1048576f, 0.01f, "MiB");
        });
    }
}
