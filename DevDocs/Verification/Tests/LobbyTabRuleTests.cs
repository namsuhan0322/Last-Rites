/// <summary>
/// [역할] 로비 탭 규칙 테스트: LobbyTabRule(팝업별 묶음, 첫 번째 사용 가능 탭, 탭 모습, 막 열림).
/// [근거] 로비 UI 팝업 명세 2.1~2.3·3.1·3.7, 결정 P3~P5
/// </summary>
public static class LobbyTabRuleTests
{
    // 로비 TabManager 탭 11개가 속한 팝업(패널의 부모) — 명세 2.1 표 순서
    private static readonly object Shop = new object();
    private static readonly object Blacksmith = new object();
    private static readonly object Map = new object();
    private static readonly object Setting = new object();

    private static object[] LobbyKeys() =>
        new[] { Shop, Shop, Blacksmith, Blacksmith, Blacksmith, Map, Map, Map, Setting, Setting, Setting };

    // 가공을 사용 가능으로 바꾼 뒤(결정 P3): AI 해금(1)·속성 부여(4)만 준비 중
    private static bool[] LobbyUsable() =>
        new[] { true, false, true, true, false, true, true, true, true, true, true };

    public static void Register()
    {
        T.Add("묶음: 같은 키는 같은 번호, 처음 나온 순서대로 0·1·2", () =>
        {
            object a = new object(), b = new object(), c = new object();
            int[] g = LobbyTabRule.AssignGroups(new[] { b, a, b, c, a });
            T.Equal("0,1,0,2,1", string.Join(",", g), "묶음 번호");
        });
        T.Add("묶음: 키가 없는(null) 탭은 각자 혼자 한 묶음", () =>
        {
            object a = new object();
            int[] g = LobbyTabRule.AssignGroups(new object[] { null, a, null, a });
            T.Equal("0,1,2,1", string.Join(",", g), "묶음 번호");
        });
        T.Add("로비 배치: 탭 11개 → 상점 0, 정비대 1, 맵 이동 2, 설정 3", () =>
        {
            int[] g = LobbyTabRule.AssignGroups(LobbyKeys());
            T.Equal("0,0,1,1,1,2,2,2,3,3,3", string.Join(",", g), "묶음 번호");
        });
        T.Add("첫 사용 가능 탭: 상점(가공 켬) 0, 정비대 2, 맵 이동 5, 설정 8", () =>
        {
            int[] g = LobbyTabRule.AssignGroups(LobbyKeys());
            bool[] u = LobbyUsable();
            T.Equal(0, LobbyTabRule.FirstUsable(g, u, 0), "상점");
            T.Equal(2, LobbyTabRule.FirstUsable(g, u, 1), "정비대");
            T.Equal(5, LobbyTabRule.FirstUsable(g, u, 2), "맵 이동");
            T.Equal(8, LobbyTabRule.FirstUsable(g, u, 3), "설정");
        });
        T.Add("첫 사용 가능 탭: 사용 가능 탭이 없는 묶음은 -1 (예전 상점: 가공·AI 해금 모두 준비 중)", () =>
        {
            int[] g = LobbyTabRule.AssignGroups(LobbyKeys());
            bool[] u = LobbyUsable();
            u[0] = false;
            T.Equal(-1, LobbyTabRule.FirstUsable(g, u, 0), "상점");
        });
        T.Add("문제 2: 정비대에서 강화(3)를 고르면 상점·맵 이동·설정 탭은 손대지 않음", () =>
        {
            int[] g = LobbyTabRule.AssignGroups(LobbyKeys());
            bool[] u = LobbyUsable();
            foreach (int i in new[] { 0, 1, 5, 6, 7, 8, 9, 10 })
            {
                T.Equal(LobbyTabRule.TabLook.Untouched, LobbyTabRule.Decide(g, u, 1, 3, i), $"탭 {i}");
            }
        });
        T.Add("같은 팝업: 강화(3) 선택, 무기 교체(2) 선택 안 됨, 속성 부여(4) 준비 중, 고른 탭 없음(-1)이면 모두 선택 안 됨", () =>
        {
            int[] g = LobbyTabRule.AssignGroups(LobbyKeys());
            bool[] u = LobbyUsable();
            T.Equal(LobbyTabRule.TabLook.Selected, LobbyTabRule.Decide(g, u, 1, 3, 3), "강화");
            T.Equal(LobbyTabRule.TabLook.Unselected, LobbyTabRule.Decide(g, u, 1, 3, 2), "무기 교체");
            T.Equal(LobbyTabRule.TabLook.Disabled, LobbyTabRule.Decide(g, u, 1, 3, 4), "속성 부여");
            T.Equal(LobbyTabRule.TabLook.Unselected, LobbyTabRule.Decide(g, u, 1, -1, 2), "고른 탭 없음");
        });
        T.Add("막 열림: 닫힘 → 열림일 때만 참", () =>
        {
            T.True(LobbyTabRule.JustOpened(false, true), "닫힘 → 열림");
            T.False(LobbyTabRule.JustOpened(true, true), "열림 유지");
            T.False(LobbyTabRule.JustOpened(true, false), "열림 → 닫힘");
            T.False(LobbyTabRule.JustOpened(false, false), "닫힘 유지");
        });
    }
}
