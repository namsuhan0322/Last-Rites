/// <summary>
/// [역할] 투명 벽 장애물 대상 규칙 테스트: ObstacleTargetRule.IsUpright(서 있는 상자 / 기울어진 경사로).
/// [근거] 로비 이동 막힘 명세 3.3, 결정 N11
/// </summary>
public static class ObstacleTargetRuleTests
{
    private const float MaxTilt = 10f;   // LobbyWallObstacleTool.MaxWallTiltDegrees와 같음

    public static void Register()
    {
        T.Add("상자: 서 있는 상자(y축으로만 돈 투명 벽 포함) {90,0,90} → 서 있음", () =>
        {
            T.True(ObstacleTargetRule.IsUpright(new[] { 90f, 0f, 90f }, MaxTilt), "서 있음");
        });
        T.Add("상자: 옆으로 누운 상자 {0,90,90}·뒤집힌 상자 {90,180,90} → 서 있음 (어느 축이 서도 같은 모양)", () =>
        {
            T.True(ObstacleTargetRule.IsUpright(new[] { 0f, 90f, 90f }, MaxTilt), "누움");
            T.True(ObstacleTargetRule.IsUpright(new[] { 90f, 180f, 90f }, MaxTilt), "뒤집힘");
        });
        T.Add("상자: 45° 경사로 {45,45,90} → 서 있지 않음 (계단 Cube)", () =>
        {
            T.False(ObstacleTargetRule.IsUpright(new[] { 45f, 45f, 90f }, MaxTilt), "경사로");
        });
        T.Add("상자: 경계 — 10° 기울면 서 있음, 10.5°면 아님", () =>
        {
            T.True(ObstacleTargetRule.IsUpright(new[] { 80f, 10f, 90f }, MaxTilt), "10°");
            T.False(ObstacleTargetRule.IsUpright(new[] { 79.5f, 10.5f, 90f }, MaxTilt), "10.5°");
        });
    }
}
