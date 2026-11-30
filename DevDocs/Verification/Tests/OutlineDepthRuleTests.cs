using LineworkLite.FreeOutline;

/// <summary>
/// [역할] 아웃라인 깊이 길 고르기 규칙 테스트: OutlineDepthRule.Choose(색 MSAA 샘플 수, 깊이 MSAA 샘플 수).
/// [근거] game-pipeline 결정 L1-21 (테스트 후 추가 — 유니티 6000.6 로비 아웃라인 렌더 그래프 오류)
/// </summary>
public static class OutlineDepthRuleTests
{
    public static void Register()
    {
        T.Add("D1 아웃라인 깊이(L1-21): 색 4 · 깊이 4 → 카메라 깊이 그대로", () =>
        {
            T.Equal(OutlineDepthPath.CameraDepth, OutlineDepthRule.Choose(4, 4), "같은 MSAA");
        });
        T.Add("D2 아웃라인 깊이(L1-21): 색 1 · 깊이 1 → 카메라 깊이 그대로", () =>
        {
            T.Equal(OutlineDepthPath.CameraDepth, OutlineDepthRule.Choose(1, 1), "둘 다 MSAA 없음");
        });
        T.Add("D3 아웃라인 깊이(L1-21): 색 1 · 깊이 4 → MSAA 없는 깊이로 복사", () =>
        {
            T.Equal(OutlineDepthPath.CopyWithoutMsaa, OutlineDepthRule.Choose(1, 4), "로비(피사계 심도) 오류 조합");
        });
        T.Add("D4 아웃라인 깊이(L1-21): 색 0 · 깊이 4 → MSAA 없는 깊이로 복사", () =>
        {
            T.Equal(OutlineDepthPath.CopyWithoutMsaa, OutlineDepthRule.Choose(0, 4), "0 도 MSAA 없음");
        });
        T.Add("D5 아웃라인 깊이(L1-21): 색 0 · 깊이 1 → 카메라 깊이 그대로", () =>
        {
            T.Equal(OutlineDepthPath.CameraDepth, OutlineDepthRule.Choose(0, 1), "0 과 1 은 같음");
        });
        T.Add("D6 아웃라인 깊이(L1-21): 색 4 · 깊이 1 → 건너뜀", () =>
        {
            T.Equal(OutlineDepthPath.Skip, OutlineDepthRule.Choose(4, 1), "깊이만 MSAA 없음");
        });
        T.Add("D7 아웃라인 깊이(L1-21): 색 2 · 깊이 4 → 건너뜀", () =>
        {
            T.Equal(OutlineDepthPath.Skip, OutlineDepthRule.Choose(2, 4), "서로 다른 MSAA");
        });
    }
}
