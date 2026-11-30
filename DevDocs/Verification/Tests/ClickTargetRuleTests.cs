/// <summary>
/// [역할] 클릭 목적지 규칙 테스트: ClickTargetRule(닿은 곳 중 걸을 수 있는 가장 가까운 곳).
/// [근거] 로비 이동 막힘 명세 2.3·3.1·3.5, 결정 N3·N4
/// </summary>
public static class ClickTargetRuleTests
{
    public static void Register()
    {
        T.Add("클릭: 처음 닿은 곳이 걸을 수 있으면 그곳 (지금 동작과 같음)", () =>
        {
            T.Equal(0, ClickTargetRule.PickFirstWalkable(new[] { 5f, 9f }, new[] { true, true }), "번호");
        });
        T.Add("클릭: 벽(가까움, 못 걸음) 다음 바닥(멂, 걸음)이면 바닥 (문제 2)", () =>
        {
            T.Equal(1, ClickTargetRule.PickFirstWalkable(new[] { 5f, 12f }, new[] { false, true }), "번호");
        });
        T.Add("클릭: 순서가 섞여 있어도 가장 가까운 걸을 수 있는 곳", () =>
        {
            T.Equal(2, ClickTargetRule.PickFirstWalkable(new[] { 20f, 3f, 8f, 6f }, new[] { true, false, true, false }), "번호");
        });
        T.Add("클릭: 모두 못 걸으면 -1 (지금처럼 이동 없음)", () =>
        {
            T.Equal(-1, ClickTargetRule.PickFirstWalkable(new[] { 4f, 7f }, new[] { false, false }), "번호");
        });
        T.Add("클릭: 닿은 곳이 없으면 -1", () =>
        {
            T.Equal(-1, ClickTargetRule.PickFirstWalkable(new float[0], new bool[0]), "번호");
        });
        T.Add("클릭: 거리가 같으면 앞 번호", () =>
        {
            T.Equal(0, ClickTargetRule.PickFirstWalkable(new[] { 7f, 7f }, new[] { true, true }), "번호");
        });
    }
}
