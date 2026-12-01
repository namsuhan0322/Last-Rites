/// <summary>
/// [역할] 일시정지 · 클리어 화면 규칙 테스트: ScreenLookRule (글 · 칸 자리 · 겹침 · 화면 안 · 차례 · 클리어 위 작은 줄).
/// [근거] game-pipeline 결정 L3-2 (새 배치 B) · L3-3 (클리어 글) · L3-4 (자리 숫자 = 시안 B)
/// </summary>
public static class ScreenLookRuleTests
{
    // 가로 1920 고정 · 세로는 화면비 따라 (16:9 = 1080 · 16:10 = 1200 · 21:9 = 1920 × 9 ÷ 21 ≈ 822.857)
    private static readonly float[] Heights = { 1080f, 1200f, 1920f * 9f / 21f };

    private static HudLayoutRule.Rect P(HudLayoutRule.Box box, HudLayoutRule.Rect parent) => HudLayoutRule.Place(box, parent);

    public static void Register()
    {
        T.Add("S1 일시정지(L3-4): 제목 → 장식 선 → 버튼 묶음 → 안내 차례로 위에서 아래 · 서로 겹치지 않음", () =>
        {
            foreach (float h in Heights)
            {
                var main = ScreenLookRule.PauseMain(h);
                var title = P(ScreenLookRule.PauseTitleBox, main);
                var line = P(ScreenLookRule.PauseLine, main);
                var buttons = P(ScreenLookRule.PauseButtons(4), main);
                var hint = P(ScreenLookRule.PauseHintBox, main);
                T.True(title.YMin >= line.YMax, $"세로 {h} 제목이 장식 선 위");
                T.True(line.YMin >= buttons.YMax, $"세로 {h} 장식 선이 버튼 묶음 위");
                T.True(buttons.YMin >= hint.YMax, $"세로 {h} 버튼 묶음이 안내 위");
                var boxes = new[] { ScreenLookRule.PauseTitleBox, ScreenLookRule.PauseLine, ScreenLookRule.PauseButtons(4), ScreenLookRule.PauseHintBox };
                var pairs = HudLayoutRule.OverlapPairs(boxes, main);
                T.Equal(0, pairs.Count, $"세로 {h} 겹침: {string.Join(", ", pairs)}");
            }
            // 대조 — 장식 선을 제목 자리에 두면 한 쌍이 겹치고 "제목이 선 위" 가 거짓 (차례 검사가 늘 참이어도 통과하지 않게)
            var m = ScreenLookRule.PauseMain(1080f);
            var lineAtTitle = new HudLayoutRule.Box("PauseLine", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 210f, 440f, 36f);
            T.Equal(1, HudLayoutRule.OverlapPairs(new[] { ScreenLookRule.PauseTitleBox, lineAtTitle }, m).Count, "제목 자리의 선은 한 쌍");
            T.False(P(ScreenLookRule.PauseTitleBox, m).YMin >= P(lineAtTitle, m).YMax, "제목 자리의 선은 제목 아래가 아님");
        });
        T.Add("S2 일시정지(L3-4): Main 은 캔버스 가운데 1920 x 1080 · 모든 칸이 화면 안 (16:9 · 16:10 · 21:9)", () =>
        {
            foreach (float h in Heights)
            {
                var main = ScreenLookRule.PauseMain(h);
                T.Near(0f, main.XMin, 0.001f, $"세로 {h} Main XMin");
                T.Near(1920f, main.XMax, 0.001f, $"세로 {h} Main XMax");
                T.Near((h - 1080f) / 2f, main.YMin, 0.001f, $"세로 {h} Main YMin (가운데)");
                T.Near((h + 1080f) / 2f, main.YMax, 0.001f, $"세로 {h} Main YMax (가운데)");
                var canvas = HudLayoutRule.Canvas(h);
                foreach (var box in new[] { ScreenLookRule.PauseTitleBox, ScreenLookRule.PauseLine, ScreenLookRule.PauseButtons(4), ScreenLookRule.PauseHintBox })
                    T.True(HudLayoutRule.Inside(P(box, main), canvas), $"세로 {h} · {box.Id} 화면 밖");
                for (int i = 0; i < 4; i++)
                {
                    var b = ScreenLookRule.PauseButton(i);
                    var glow = P(b, main);
                    glow = new HudLayoutRule.Rect(glow.XMin - ScreenLookRule.PauseGlowPadX, glow.YMin - ScreenLookRule.PauseGlowPadY,
                                                  glow.XMax + ScreenLookRule.PauseGlowPadX, glow.YMax + ScreenLookRule.PauseGlowPadY);
                    T.True(HudLayoutRule.Inside(glow, canvas), $"세로 {h} · 버튼 {i} 고른 칸 빛 화면 밖");
                }
            }
            // 대조 — 21:9 (세로 약 823) 에서 Main 위쪽 끝 (1080 의 윗변) 에 놓인 칸은 화면 밖
            float wide = 1920f * 9f / 21f;
            var top = new HudLayoutRule.Box("Top", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 520f, 100f, 40f);
            T.False(HudLayoutRule.Inside(P(top, ScreenLookRule.PauseMain(wide)), HudLayoutRule.Canvas(wide)), "21:9 에서 Main 윗변 근처 칸은 화면 밖");
        });
        T.Add("S3 일시정지(L3-4): 어둡게 칸이 화면 전체를 덮음 (16:9 · 16:10 · 21:9 · 4:3)", () =>
        {
            foreach (float h in new[] { 1080f, 1200f, 1920f * 9f / 21f, 1440f })
            {
                var dim = P(ScreenLookRule.PauseDim, ScreenLookRule.PauseMain(h));
                T.True(HudLayoutRule.Inside(HudLayoutRule.Canvas(h), dim), $"세로 {h} 어둡게 칸이 화면을 다 덮음");
            }
            // 대조 — 지금 프리팹처럼 1920 x 1080 만 덮으면 16:10 (세로 1200) 에서 위아래가 남음
            var old = new HudLayoutRule.Box("OldDim", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 1920f, 1080f);
            T.False(HudLayoutRule.Inside(HudLayoutRule.Canvas(1200f), P(old, ScreenLookRule.PauseMain(1200f))), "1920 x 1080 은 16:10 을 다 못 덮음");
        });
        T.Add("S4 일시정지(L3-4): 버튼 칸 넷 — 84 간격 · 묶음 안 · 서로 맞닿음 · 자리 숫자", () =>
        {
            var g = ScreenLookRule.PauseButtons(4);
            T.Near(-74f, g.Y, 0.001f, "버튼 묶음 가운데 y (윗변 94 · 높이 336)");
            T.Near(336f, g.H, 0.001f, "버튼 묶음 높이 = 4 x 84");
            T.Near(520f, g.W, 0.001f, "버튼 묶음 너비");
            var three = ScreenLookRule.PauseButtons(3);
            T.Near(94f, three.Y + three.H / 2f, 0.001f, "버튼 셋이어도 윗변 94 그대로");
            var main = ScreenLookRule.PauseMain(1080f);
            var group = P(g, main);
            float[] centers = { 52f, -32f, -116f, -200f };
            for (int i = 0; i < 4; i++)
            {
                var b = ScreenLookRule.PauseButton(i);
                T.Near(centers[i], b.Y, 0.001f, $"버튼 {i} 가운데 y");
                var r = P(b, main);
                T.True(HudLayoutRule.Inside(r, group), $"버튼 {i} 이 묶음 안");
                if (i < 3)
                {
                    var next = P(ScreenLookRule.PauseButton(i + 1), main);
                    T.Near(r.YMin, next.YMax, 0.001f, $"버튼 {i} 아랫변 = 버튼 {i + 1} 윗변 (간격 0)");
                }
            }
            // 화면 사각형 숫자 (16:9) — 제목 660 ~ 1260 · 705 ~ 795, 안내 660 ~ 1260 · 200 ~ 240
            var title = P(ScreenLookRule.PauseTitleBox, main);
            T.Near(660f, title.XMin, 0.001f, "제목 XMin"); T.Near(1260f, title.XMax, 0.001f, "제목 XMax");
            T.Near(705f, title.YMin, 0.001f, "제목 YMin"); T.Near(795f, title.YMax, 0.001f, "제목 YMax");
            var hint = P(ScreenLookRule.PauseHintBox, main);
            T.Near(200f, hint.YMin, 0.001f, "안내 YMin"); T.Near(240f, hint.YMax, 0.001f, "안내 YMax");
        });
        T.Add("S5 클리어 배너(L3-4): 위 작은 줄 → 클리어 → 장식 선 차례 · 겹침 0 · 배너 안 · 화면 안", () =>
        {
            var root = P(ScreenLookRule.ClearRoot, HudLayoutRule.Canvas(1080f));
            var pairs = HudLayoutRule.OverlapPairs(ScreenLookRule.ClearBoxes, root);
            T.Equal(0, pairs.Count, $"겹침: {string.Join(", ", pairs)}");
            var ids = string.Join(",", System.Linq.Enumerable.Select(ScreenLookRule.ClearBoxes, b => b.Id));
            T.Equal("ClearSubtitle,ClearTitle,ClearLine", ids, "배너 칸 셋이 한 번씩");
            var sub = P(ScreenLookRule.ClearSubtitleBox, root);
            var title = P(ScreenLookRule.ClearTitleBox, root);
            var line = P(ScreenLookRule.ClearLine, root);
            T.True(sub.YMin >= title.YMax, "위 작은 줄이 클리어 위");
            T.True(title.YMin >= line.YMax, "클리어가 장식 선 위");
            foreach (var box in ScreenLookRule.ClearBoxes)
                T.True(HudLayoutRule.Inside(P(box, root), root), $"{box.Id} 배너 밖");
            foreach (float h in Heights)
            {
                var canvas = HudLayoutRule.Canvas(h);
                T.True(HudLayoutRule.Inside(P(ScreenLookRule.ClearRoot, canvas), canvas), $"세로 {h} 배너 화면 밖");
            }
        });
        T.Add("S6 클리어 위 작은 줄(L3-3): 보스 러시 = \"보스 러시\" · 테마 보스 = 보스 이름 · 모르면 \"\"", () =>
        {
            T.Equal("보스 러시", ScreenLookRule.ClearSubtitle(true, "Thema1Boss"), "보스 러시는 보스와 상관없이");
            T.Equal("보스 러시", ScreenLookRule.ClearSubtitle(true, null), "보스 러시 · 보스 없음");
            T.Equal("늑대의 왕", ScreenLookRule.ClearSubtitle(false, "Thema1Boss"), "테마1");
            T.Equal("빙결의 용", ScreenLookRule.ClearSubtitle(false, "DragonBoss"), "테마2");
            T.Equal("빙결의 용", ScreenLookRule.ClearSubtitle(false, "BR_DragonBoss"), "BR_ 머리");
            T.Equal("", ScreenLookRule.ClearSubtitle(false, "TutorialBoss"), "모르는 보스");
            T.Equal("", ScreenLookRule.ClearSubtitle(false, null), "보스 없음");
        });
        T.Add("S7 글(L3-3 · L3-4): 제목 · 안내 · 클리어 글과 글꼴에 있어야 할 글 (클리어의 \"어\" 포함)", () =>
        {
            T.Equal("클리어", ScreenLookRule.ClearTitle, "클리어 글");
            T.Equal("일시정지", ScreenLookRule.PauseTitle, "일시정지 제목");
            T.Equal("Esc  돌아가기", ScreenLookRule.PauseHint, "일시정지 안내");
            foreach (string s in new[] { ScreenLookRule.PauseTitle, ScreenLookRule.PauseHint, ScreenLookRule.ClearTitle, ScreenLookRule.BossRushSubtitle, BossNameRule.WolfKing, BossNameRule.FrostDragon })
                T.True(ScreenLookRule.RequiredText.Contains(s), $"글꼴 확인 글에 \"{s}\"");
            T.True(ScreenLookRule.RequiredText.IndexOf('어') >= 0, "\"어\" (지금 글꼴에 없는 글자) 가 확인 글에 있음");
        });
    }
}
