/// <summary>
/// [역할] 일시정지 · 클리어 · 메인 메뉴 · 로딩 화면 규칙 테스트: ScreenLookRule (글 · 칸 자리 · 겹침 · 화면 안 · 차례 · 클리어 위 작은 줄 · 정렬).
/// [근거] game-pipeline 결정 L3-2 (새 배치 B) · L3-3 (클리어 글) · L3-4 (자리 숫자 = 시안 B) · L3-10 (일시정지 정렬 A — 테스트 후 추가) ·
///        L4-3 (메인 메뉴 · 로딩 시안 B — 글만 · 가운데 한 축) · L4-4 (메인 버튼 글) · L4-5 (메인 · 로딩 자리 숫자) ·
///        L5-4 (설정 글) · L5-5 (로비 판 아래 키 표시) · L5-6 (로비 팝업 표시) · L5-7 (강화 확률 칸)
/// </summary>
public static class ScreenLookRuleTests
{
    // 가로 1920 고정 · 세로는 화면비 따라 (16:9 = 1080 · 16:10 = 1200 · 21:9 = 1920 × 9 ÷ 21 ≈ 822.857)
    private static readonly float[] Heights = { 1080f, 1200f, 1920f * 9f / 21f };

    private static HudLayoutRule.Rect P(HudLayoutRule.Box box, HudLayoutRule.Rect parent) => HudLayoutRule.Place(box, parent);

    /// 사각형을 좌우 x · 위아래 y 만큼 넓힘 (고른 칸 빛)
    private static HudLayoutRule.Rect Grow(HudLayoutRule.Rect r, float x, float y) => new HudLayoutRule.Rect(r.XMin - x, r.YMin - y, r.XMax + x, r.YMax + y);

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
            var lineAtTitle = new HudLayoutRule.Box("PauseLine", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 225f, 520f, 36f);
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
        T.Add("S4 일시정지(L3-10): 버튼 판 넷 — 66 판 · 84 간격 · 묶음 안 · 자리 숫자", () =>
        {
            var g = ScreenLookRule.PauseButtons(4);
            T.Near(-42f, g.Y, 0.001f, "버튼 묶음 가운데 y (윗변 117 · 높이 318)");
            T.Near(318f, g.H, 0.001f, "버튼 묶음 높이 = 4 x 66 + 3 x 18");
            T.Near(520f, g.W, 0.001f, "버튼 묶음 너비");
            T.Near(84f, ScreenLookRule.PauseButtonPitch, 0.001f, "판 가운데 사이 84");
            var three = ScreenLookRule.PauseButtons(3);
            T.Near(117f, three.Y + three.H / 2f, 0.001f, "판 셋이어도 윗변 117 그대로");
            T.Near(234f, three.H, 0.001f, "판 셋 높이 = 3 x 66 + 2 x 18");
            var main = ScreenLookRule.PauseMain(1080f);
            var group = P(g, main);
            float[] centers = { 84f, 0f, -84f, -168f };
            for (int i = 0; i < 4; i++)
            {
                var b = ScreenLookRule.PauseButton(i);
                T.Near(centers[i], b.Y, 0.001f, $"판 {i} 가운데 y");
                T.Near(66f, b.H, 0.001f, $"판 {i} 높이");
                T.True(HudLayoutRule.Inside(P(b, main), group), $"판 {i} 이 묶음 안");
            }
            // 화면 사각형 숫자 (16:9) — 제목 660 ~ 1260 · 725 ~ 805, 안내 275 ~ 315
            var title = P(ScreenLookRule.PauseTitleBox, main);
            T.Near(660f, title.XMin, 0.001f, "제목 XMin"); T.Near(1260f, title.XMax, 0.001f, "제목 XMax");
            T.Near(725f, title.YMin, 0.001f, "제목 YMin"); T.Near(805f, title.YMax, 0.001f, "제목 YMax");
            var hint = P(ScreenLookRule.PauseHintBox, main);
            T.Near(275f, hint.YMin, 0.001f, "안내 YMin"); T.Near(315f, hint.YMax, 0.001f, "안내 YMax");
        });
        T.Add("S8 일시정지 정렬(L3-10): 선 · 판 넷의 양 끝이 같은 세로 줄 · 판 사이 18 · 무리 간격 24 (제목–선 8)", () =>
        {
            foreach (float h in Heights)
            {
                var main = ScreenLookRule.PauseMain(h);
                var line = P(ScreenLookRule.PauseLine, main);
                var title = P(ScreenLookRule.PauseTitleBox, main);
                var group = P(ScreenLookRule.PauseButtons(4), main);
                var hint = P(ScreenLookRule.PauseHintBox, main);
                for (int i = 0; i < 4; i++)
                {
                    var b = P(ScreenLookRule.PauseButton(i), main);
                    T.Near(line.XMin, b.XMin, 0.001f, $"세로 {h} 판 {i} 왼쪽 끝 = 선 왼쪽 끝");
                    T.Near(line.XMax, b.XMax, 0.001f, $"세로 {h} 판 {i} 오른쪽 끝 = 선 오른쪽 끝");
                    if (i < 3)
                    {
                        var next = P(ScreenLookRule.PauseButton(i + 1), main);
                        T.Near(ScreenLookRule.PauseButtonGap, b.YMin - next.YMax, 0.001f, $"세로 {h} 판 {i} 과 {i + 1} 사이 18");
                    }
                }
                T.Near(ScreenLookRule.PauseTitleLineGap, title.YMin - line.YMax, 0.001f, $"세로 {h} 제목–선 8");
                T.Near(ScreenLookRule.PauseGroupGap, line.YMin - group.YMax, 0.001f, $"세로 {h} 선–버튼 24");
                T.Near(ScreenLookRule.PauseGroupGap, group.YMin - hint.YMax, 0.001f, $"세로 {h} 버튼–안내 24");
                T.Near((title.XMin + title.XMax) / 2f, (line.XMin + line.XMax) / 2f, 0.001f, $"세로 {h} 제목 · 선 가로 가운데 같음");
            }
            T.Near(24f, ScreenLookRule.PauseGroupGap, 0.001f, "무리 간격 24");
            T.Near(8f, ScreenLookRule.PauseTitleLineGap, 0.001f, "제목–선 8");
            T.Near(18f, ScreenLookRule.PauseButtonGap, 0.001f, "판 사이 18");
            // 대조 — 처음 판의 선 (너비 440) 은 판 (520) 과 양 끝이 다름 (끝 검사가 늘 참이어도 통과하지 않게)
            var m = ScreenLookRule.PauseMain(1080f);
            var oldLine = P(new HudLayoutRule.Box("OldLine", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 142f, 440f, 36f), m);
            T.False(System.Math.Abs(oldLine.XMin - P(ScreenLookRule.PauseButton(0), m).XMin) < 0.001f, "너비 440 선은 판 왼쪽 끝과 다름");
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
        T.Add("S9 메인 메뉴(L4-5): 버튼 셋 — 한 세로 줄 · 가운데 사이 84 (칸 사이 18) · 로고 아래 · 고른 칸 빛까지 화면 안 · 금장식 선은 빛 안", () =>
        {
            foreach (float h in Heights)
            {
                var canvas = HudLayoutRule.Canvas(h);   // Main 은 캔버스 가운데 100 x 100 — 가운데 기준 칸은 캔버스 가운데와 같은 자리
                float mid = h / 2f;
                for (int i = 0; i < 3; i++)
                {
                    var b = P(ScreenLookRule.MenuButton(i), canvas);
                    T.Near(780f, b.XMin, 0.001f, $"세로 {h} 버튼 {i} 왼쪽 끝 780 (가운데 축 · 너비 360)");
                    T.Near(1140f, b.XMax, 0.001f, $"세로 {h} 버튼 {i} 오른쪽 끝 1140");
                    T.Near(66f, b.YMax - b.YMin, 0.001f, $"세로 {h} 버튼 {i} 높이 66");
                    var glow = Grow(b, ScreenLookRule.MenuGlowPadX, ScreenLookRule.MenuGlowPadY);
                    T.Near(420f, glow.XMax - glow.XMin, 0.001f, $"세로 {h} 버튼 {i} 빛 너비 420");
                    T.Near(100f, glow.YMax - glow.YMin, 0.001f, $"세로 {h} 버튼 {i} 빛 높이 100");
                    T.True(HudLayoutRule.Inside(glow, canvas), $"세로 {h} 버튼 {i} 고른 칸 빛 화면 밖");
                    T.True(glow.YMax <= mid + ScreenLookRule.MenuLogoBottom, $"세로 {h} 버튼 {i} 빛이 로고 아래 끝보다 아래");
                    var line = P(ScreenLookRule.MenuLine, b);
                    T.True(HudLayoutRule.Inside(line, glow), $"세로 {h} 버튼 {i} 금장식 선이 빛 안");
                    if (i < 2)
                    {
                        var next = P(ScreenLookRule.MenuButton(i + 1), canvas);
                        T.Near(84f, (b.YMin + b.YMax) / 2f - (next.YMin + next.YMax) / 2f, 0.001f, $"세로 {h} 버튼 {i} 과 {i + 1} 가운데 사이 84");
                        T.Near(18f, b.YMin - next.YMax, 0.001f, $"세로 {h} 버튼 {i} 과 {i + 1} 칸 사이 18");
                        T.False(HudLayoutRule.Overlaps(line, next), $"세로 {h} 버튼 {i} 금장식 선이 다음 버튼과 겹침");
                    }
                }
            }
            T.Near(-186f, ScreenLookRule.MenuButton(0).Y, 0.001f, "시작하기 y");
            T.Near(-270f, ScreenLookRule.MenuButton(1).Y, 0.001f, "설정 y (묶음 가운데)");
            T.Near(-354f, ScreenLookRule.MenuButton(2).Y, 0.001f, "나가기 y");
            // 대조 — 묶음 가운데를 -300 에 두면 21:9 (세로 약 823) 에서 나가기 (-384) 빛이 화면 밖 (그래서 -270)
            float wide = 1920f * 9f / 21f;
            var low = new HudLayoutRule.Box("Low", 0.5f, 0.5f, 0.5f, 0.5f, 0f, -384f, ScreenLookRule.MenuButtonWidth, ScreenLookRule.MenuButtonHeight);
            var lowGlow = Grow(P(low, HudLayoutRule.Canvas(wide)), ScreenLookRule.MenuGlowPadX, ScreenLookRule.MenuGlowPadY);
            T.False(HudLayoutRule.Inside(lowGlow, HudLayoutRule.Canvas(wide)), "-384 의 나가기 빛은 21:9 화면 밖");
        });
        T.Add("S10 로딩(L4-5): 그림 → 팁 → 막대 → % 차례 · 간격 30 / 50 / 14 · 한 세로 축 · 팁 양 끝 = 막대 양 끝 · 화면 안", () =>
        {
            foreach (float h in Heights)
            {
                var canvas = HudLayoutRule.Canvas(h);
                var img = P(ScreenLookRule.LoadImage, canvas);
                var tip = P(ScreenLookRule.LoadTip, canvas);
                var bar = P(ScreenLookRule.LoadBar, canvas);
                var pct = P(ScreenLookRule.LoadPercent, canvas);
                T.Near(30f, img.YMin - tip.YMax, 0.001f, $"세로 {h} 그림–팁 30");
                T.Near(50f, tip.YMin - bar.YMax, 0.001f, $"세로 {h} 팁–막대 50");
                T.Near(14f, bar.YMin - pct.YMax, 0.001f, $"세로 {h} 막대–% 14");
                T.Near(410f, bar.XMin, 0.001f, $"세로 {h} 막대 왼쪽 끝 410 (너비 1100)");
                T.Near(1510f, bar.XMax, 0.001f, $"세로 {h} 막대 오른쪽 끝 1510");
                var pairs = HudLayoutRule.OverlapPairs(ScreenLookRule.LoadBoxes, canvas);
                T.Equal(0, pairs.Count, $"세로 {h} 겹침: {string.Join(", ", pairs)}");
                foreach (var box in ScreenLookRule.LoadBoxes)
                {
                    var r = P(box, canvas);
                    T.Near(960f, (r.XMin + r.XMax) / 2f, 0.001f, $"세로 {h} · {box.Id} 가로 가운데 (한 세로 축)");
                    T.True(HudLayoutRule.Inside(r, canvas), $"세로 {h} · {box.Id} 화면 밖");
                }
                T.Near(bar.XMin, tip.XMin, 0.001f, $"세로 {h} 팁 왼쪽 끝 = 막대 왼쪽 끝");
                T.Near(bar.XMax, tip.XMax, 0.001f, $"세로 {h} 팁 오른쪽 끝 = 막대 오른쪽 끝");
                T.Near(h / 2f, (img.YMax + pct.YMin) / 2f, 0.001f, $"세로 {h} 쌓은 무리 (그림 위 ~ % 아래) 가 캔버스 세로 가운데");
            }
            var ids = string.Join(",", System.Linq.Enumerable.Select(ScreenLookRule.LoadBoxes, b => b.Id));
            T.Equal("LoadImage,LoadTip,LoadBar,LoadPercent", ids, "로딩 칸 넷이 위에서 아래 차례로 한 번씩");
            // 대조 — 옛 팁 칸 (가운데에서 오른쪽 17 · 너비 970) 은 가로 가운데 · 양 끝이 막대와 다르고,
            //        시안 그대로의 그림 상자 (640 x 480 · 가운데 위 190) 는 21:9 에서 화면 밖 (그래서 높이 440 · 가운데 위 134)
            var c = HudLayoutRule.Canvas(1080f);
            var oldTip = P(new HudLayoutRule.Box("OldTip", 0.5f, 0.5f, 0.5f, 0.5f, 17f, -218f, 970.1204f, 50f), c);
            T.False(System.Math.Abs((oldTip.XMin + oldTip.XMax) / 2f - 960f) < 0.001f, "옛 팁 칸은 가운데 축에서 17 벗어남");
            T.False(System.Math.Abs(oldTip.XMin - P(ScreenLookRule.LoadBar, c).XMin) < 0.001f, "옛 팁 칸 왼쪽 끝은 막대와 다름");
            float wide = 1920f * 9f / 21f;
            var mockImg = new HudLayoutRule.Box("MockImage", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 190f, 640f, 480f);
            T.False(HudLayoutRule.Inside(P(mockImg, HudLayoutRule.Canvas(wide)), HudLayoutRule.Canvas(wide)), "시안 그림 상자 (위 190 · 높이 480) 는 21:9 화면 밖");
        });
        T.Add("S11 메인 메뉴 글(L4-4): 버튼 글 셋 차례 · 글꼴 확인 글에 들어 있음", () =>
        {
            T.Equal("시작하기,설정,나가기", string.Join(",", ScreenLookRule.MenuLabels), "버튼 글 (GameStart · Setting · Quit 차례)");
            foreach (string s in ScreenLookRule.MenuLabels)
                T.True(ScreenLookRule.RequiredText.Contains(s), $"글꼴 확인 글에 \"{s}\"");
        });
        T.Add("S12 설정 글(L5-4): 제목 · 탭 셋 · 키 줄 12 (서로 다름 · Q W E 번호) · 그래픽 값 개수 그대로 · 영어 없음 · 글꼴 확인 글에 들어 있음", () =>
        {
            T.Equal("설정", ScreenLookRule.SettingTitle, "제목");
            T.Equal("그래픽,조작 키,사운드", string.Join(",", ScreenLookRule.SettingTabLabels), "탭 (GamePlay · Key Bindings · Audio 차례)");
            T.Equal(12, ScreenLookRule.KeyRowLabels.Length, "키 줄 12 (ESC · Q · W · E · R · V · F1 · 왼쪽 · 오른쪽 클릭 · Space · Save · Reset)");
            T.Equal(12, System.Linq.Enumerable.Count(System.Linq.Enumerable.Distinct(ScreenLookRule.KeyRowLabels)), "키 줄 글이 서로 다름 (옛 \"스킬 키\" 다섯 · \"무기 스킬\" 셋처럼 겹치지 않음)");
            T.Equal("무기 스킬 1,무기 스킬 2,무기 스킬 3", string.Join(",", ScreenLookRule.KeyRowLabels, 1, 3), "Q · W · E 줄");
            T.Equal("특수 기술,궁극기", string.Join(",", ScreenLookRule.KeyRowLabels, 4, 2), "R · V 줄");
            T.Equal(3, ScreenLookRule.DisplayModeLabels.Length, "디스플레이 값 3 (저장 번호 0 · 1 · 2 그대로)");
            T.Equal(2, ScreenLookRule.MotionBlurLabels.Length, "모션블러 값 2 (저장 번호 0 · 1 그대로)");
            T.Equal("전체 화면,켜기", ScreenLookRule.DisplayModeLabels[0] + "," + ScreenLookRule.MotionBlurLabels[0], "번호 0 = 옛 Full Screen · ON");
            var all = new System.Collections.Generic.List<string> { ScreenLookRule.SettingTitle, ScreenLookRule.HintConfirm, ScreenLookRule.HintBack, ScreenLookRule.HintClose };
            all.AddRange(ScreenLookRule.SettingTabLabels);
            all.AddRange(ScreenLookRule.KeyRowLabels);
            all.AddRange(ScreenLookRule.DisplayModeLabels);
            all.AddRange(ScreenLookRule.MotionBlurLabels);
            foreach (string s in all)
                T.False(System.Text.RegularExpressions.Regex.IsMatch(s, "[A-Za-z]"), $"\"{s}\" 에 영어 없음");
            foreach (string s in new[] { ScreenLookRule.SettingTitle, ScreenLookRule.HintConfirm, ScreenLookRule.HintBack, ScreenLookRule.HintClose })
                T.True(ScreenLookRule.RequiredBoldText.Contains(s), $"굵은 글꼴 확인 글에 \"{s}\"");
            foreach (string s in ScreenLookRule.SettingTabLabels)
                T.True(ScreenLookRule.RequiredBoldText.Contains(s), $"굵은 글꼴 확인 글에 탭 \"{s}\"");
            T.True(ScreenLookRule.RequiredBoldText.StartsWith(ScreenLookRule.RequiredText), "메뉴 5 굵은 확인 글 = 메뉴 3 · 4 확인 글 + L5 글");
            T.False(ScreenLookRule.RequiredText.Contains(ScreenLookRule.HintBack), "메뉴 3 · 4 확인 글 (RequiredText) 은 옛 것 그대로 — L5 글 (뒤로가기의 \"뒤\") 이 없음");
            foreach (string s in ScreenLookRule.KeyRowLabels)
            {
                T.True(ScreenLookRule.RequiredBoldText.Contains(s), $"굵은 글꼴 확인 글에 키 이름 \"{s}\" (설명 칸 제목)");
                T.True(ScreenLookRule.RequiredRegularText.Contains(s), $"보통 글꼴 확인 글에 키 줄 \"{s}\"");
            }
            foreach (string s in System.Linq.Enumerable.Concat(ScreenLookRule.DisplayModeLabels, ScreenLookRule.MotionBlurLabels))
                T.True(ScreenLookRule.RequiredRegularText.Contains(s), $"보통 글꼴 확인 글에 값 \"{s}\"");
        });
        T.Add("S13 로비 판 아래 줄(L5-5): 오른쪽 끝 [Esc] 뒤로가기 → 74 → [Enter] 확인 · 그림 → 16 → 글 · 그림 비율 · 줄 안 · 판 안 · 16:9 · 16:10 화면 안", () =>
        {
            T.Near(92f, ScreenLookRule.HintTextWidth(ScreenLookRule.HintConfirm), 0.001f, "확인 글 너비 92 (HeirofLightBold.ttf 46 으로 잼)");
            T.Near(184f, ScreenLookRule.HintTextWidth(ScreenLookRule.HintBack), 0.001f, "뒤로가기 글 너비 184");
            T.Near(92f, ScreenLookRule.HintTextWidth(ScreenLookRule.HintClose), 0.001f, "닫기 글 너비 92");
            T.True(System.Math.Abs(ScreenLookRule.HintEnterIconWidth / ScreenLookRule.HintIconHeight / (299f / 126f) - 1f) < 0.01f, "Enter 그림 비율 (Enter_1.png 299 x 126 — 상대 1% 안)");
            T.True(System.Math.Abs(ScreenLookRule.HintEscIconWidth / ScreenLookRule.HintIconHeight / (129f / 126f) - 1f) < 0.01f, "Esc 그림 비율 (Esc.png 129 x 126 — 상대 1% 안)");
            var panel = new HudLayoutRule.Rect(0f, 0f, 3840f, 2160f);   // 판 단위 (판 3840 x 2160 · 배율 0.5 — 화면 1920 x 1080)
            var bar = P(ScreenLookRule.HintBar, panel);
            var back = P(ScreenLookRule.HintBackBox, bar);
            var confirm = P(ScreenLookRule.HintConfirmBox, bar);
            T.True(HudLayoutRule.Inside(bar, panel), "줄이 판 안");
            T.Near(bar.XMax, back.XMax, 0.001f, "뒤로가기 표시 오른쪽 끝 = 줄 오른쪽 끝");
            T.Near(74f, back.XMin - confirm.XMax, 0.001f, "확인 표시 → 뒤로가기 표시 74");
            T.True(HudLayoutRule.Inside(back, bar) && HudLayoutRule.Inside(confirm, bar), "두 표시가 줄 안");
            foreach (var (hint, icon, label) in new[] { (back, ScreenLookRule.HintEscIconWidth, ScreenLookRule.HintBack), (confirm, ScreenLookRule.HintEnterIconWidth, ScreenLookRule.HintConfirm) })
            {
                var i = P(ScreenLookRule.HintIcon(icon), hint);
                var t = P(ScreenLookRule.HintText(icon, label), hint);
                T.Near(hint.XMin, i.XMin, 0.001f, $"{label} 그림 왼쪽 끝 = 표시 왼쪽 끝");
                T.Near(16f, t.XMin - i.XMax, 0.001f, $"{label} 그림 → 글 16");
                T.Near(hint.XMax, t.XMax, 0.001f, $"{label} 글 오른쪽 끝 = 표시 오른쪽 끝");
                T.True(HudLayoutRule.Inside(i, hint) && HudLayoutRule.Inside(t, hint), $"{label} 그림 · 글이 표시 안");
                T.Near((hint.YMin + hint.YMax) / 2f, (i.YMin + i.YMax) / 2f, 0.001f, $"{label} 그림 세로 가운데 = 글 세로 가운데 (한 줄)");
                T.Near((i.YMin + i.YMax) / 2f, (t.YMin + t.YMax) / 2f, 0.001f, $"{label} 그림 · 글 세로 가운데 같음");
            }
            foreach (float h in new[] { 1080f, 1200f })   // 가로 맞춤 캔버스 — 판은 가운데 1920 x 1080 (21:9 는 판 위 탭 · 아래 줄이 화면 밖 — 판 배치 그대로 둔 미룬 항목 L5-10)
            {
                var canvas = HudLayoutRule.Canvas(h);
                float y0 = h / 2f - 540f;   // 판 아래 끝 (화면 단위 — 판 왼쪽 끝은 화면 왼쪽 끝 0)
                var onScreen = new HudLayoutRule.Rect(bar.XMin * 0.5f, y0 + bar.YMin * 0.5f, bar.XMax * 0.5f, y0 + bar.YMax * 0.5f);
                T.True(HudLayoutRule.Inside(onScreen, canvas), $"세로 {h} 줄이 화면 안");
            }
            // 대조 — 옛 씬 표시: Enter 그림 (299 x 126 · 배율 0.587) 이 칸 왼쪽 -53.5 에서 시작해 표시 칸 밖으로 나감 (그래서 그림 칸 = 표시 왼쪽 끝 0)
            var oldConfirm = P(new HudLayoutRule.Box("OldConfirm", 0f, 0.5f, 0f, 0.5f, 459f, 0f, 329.3f, 130f), bar);
            var oldIcon = P(new HudLayoutRule.Box("OldIcon", 0f, 0.5f, 0f, 0.5f, -53.5f, 0f, 299f * 0.58722097f, 126f * 0.58722097f), oldConfirm);
            T.False(HudLayoutRule.Inside(oldIcon, oldConfirm), "옛 Enter 그림은 표시 칸 밖");
        });
        T.Add("S14 로비 팝업 표시(L5-6): [Esc] 닫기 하나 · 팝업 가운데 축 · 확인 · 아니오 버튼 아래 · 팝업 판 안", () =>
        {
            var main = new HudLayoutRule.Rect(-982.5f, -624.5f, 982.5f, 624.5f);   // 팝업 Main 1965 x 1249 (가운데 0)
            float bgBottom = 624.5f - 1249f * 0.878769f;                               // Image_PopUp_Bg (위 기준 · 세로 배율 0.879) 아래 끝 −473.1
            // 버튼 아래 끝 — 팝업 넷 (가공 · AI 해금 · 속성 부여 · 탑) 은 Bottom · Bottom (1) (가운데 −230 · 높이 106), 강화 결과는 Bottom 하나 (씬 덮어쓰기 가운데 −269.9).
            // 판 · Main · 배경 · Border 는 다섯 모두 같음 (메인이 LobbyCanvas · LobbyScene 에서 확인)
            float[] buttonsBottoms = { -230f - 53f, -269.9f - 53f };
            var raw = P(ScreenLookRule.PopupHintBar, main);
            float cx = (raw.XMin + raw.XMax) / 2f, cy = (raw.YMin + raw.YMax) / 2f, s = ScreenLookRule.PopupHintScale;
            var bar = new HudLayoutRule.Rect(cx + (raw.XMin - cx) * s, cy + (raw.YMin - cy) * s, cx + (raw.XMax - cx) * s, cy + (raw.YMax - cy) * s);   // 가운데 피벗 배율
            T.Near(0.62f, ScreenLookRule.PopupHintScale, 0.0001f, "표시 칸 배율 0.62");
            T.Near(-463.2f, raw.YMin, 0.001f, "배율 전 아래 끝 −463.2");
            T.Near(-333.2f, raw.YMax, 0.001f, "배율 전 위 끝 −333.2");
            T.Near(80.6f, bar.YMax - bar.YMin, 0.001f, "배율 뒤 높이 80.6 (130 x 0.62 — 표시가 사라지지 않음)");
            T.Near(0f, cx, 0.001f, "표시가 팝업 가로 가운데 (확인 · 아니오 묶음 · 돌아가기 버튼과 같은 축)");
            foreach (float b in buttonsBottoms)
                T.True(bar.YMax < b, $"표시가 버튼 (아래 끝 {b}) 아래");
            T.True(bar.YMax < -624.5f + 269f, "표시가 버튼 아래 줄 (Border — Main 아래에서 269) 아래");
            T.True(bar.YMin > bgBottom, "표시가 팝업 판 안 (아래 끝 위)");
            var close = P(ScreenLookRule.PopupHintClose, raw);
            T.Near(raw.XMin, close.XMin, 0.001f, "닫기 표시가 칸을 가득 (왼쪽)");
            T.Near(raw.XMax, close.XMax, 0.001f, "닫기 표시가 칸을 가득 (오른쪽)");
            T.Near(raw.YMin, close.YMin, 0.001f, "닫기 표시가 칸을 가득 (아래 — 배율 전 −463.2)");
            T.Near(raw.YMax, close.YMax, 0.001f, "닫기 표시가 칸을 가득 (위 — 배율 전 −333.2)");
            T.Near(210f, raw.XMax - raw.XMin, 0.001f, "칸 너비 210 (Esc 그림 102 + 16 + 닫기 글 92 — 숫자 그대로)");
            T.Near(ScreenLookRule.HintWidth(ScreenLookRule.HintEscIconWidth, ScreenLookRule.HintClose), raw.XMax - raw.XMin, 0.001f, "칸 너비 = Esc 그림 + 16 + 닫기 글");
        });
        T.Add("S15 강화 확률 칸(L5-7): 화살표 축 가운데 · 가장 긴 글보다 넓음 · 양쪽 무기 틀 · 화살표와 겹치지 않음 · Side 안", () =>
        {
            var side = new HudLayoutRule.Rect(-1763.5f, -846.55f, 1763.5f, 846.55f);    // Side 3527 x 1693.1 (가운데 0)
            var box = P(ScreenLookRule.EnhanceChance, side);
            var current = new HudLayoutRule.Rect(-1320.5f, 320.19f - 327.75f, -665f, 320.19f + 327.75f);   // Current Weapon (왼쪽 443 · 230 x 2.85)
            var next = new HudLayoutRule.Rect(695.5f, 320.19f - 327.75f, 1351f, 320.19f + 327.75f);        // Next Level Weapon (왼쪽 2459)
            var arrow = new HudLayoutRule.Rect(-183f, 315f - 173f, 183f, 315f + 173f);                     // Arrow Image (가운데 0, 315 · 366 x 346)
            T.Near(0f, (box.XMin + box.XMax) / 2f, 0.001f, "칸 가로 가운데 = 화살표 축 0");
            T.True(box.XMax - box.XMin >= 947f, "칸 너비가 가장 긴 실행 중 글 (\"강화 확률 : 100% (기운: 100%)\" — ttf 67 로 947) 이상");
            T.False(HudLayoutRule.Overlaps(box, current), "왼쪽 무기 틀과 겹치지 않음");
            T.False(HudLayoutRule.Overlaps(box, next), "오른쪽 무기 틀과 겹치지 않음");
            T.False(HudLayoutRule.Overlaps(box, arrow), "화살표와 겹치지 않음");
            T.True(box.YMin > arrow.YMax, "칸이 화살표 위");
            T.True(HudLayoutRule.Inside(box, side), "Side 안");
            // 대조 — 옛 칸 (200 x 50 · 가운데에서 왼쪽 184) 은 글 오른쪽 여백 −381.9973 으로 글 영역이 x −284 ~ 297.9973 (너비 581.9973 · 가운데 약 7) —
            //        가장 짧은 글 ("최대 레벨 도달" 430) 은 들어가지만 가장 긴 글 (947) 은 넘쳐 줄이 접힘
            var old = P(new HudLayoutRule.Box("OldChance", 0.5f, 1f, 0.5f, 1f, -184f, -161f, 200f, 50f), side);
            float oldTextMax = old.XMax + 381.9973f;
            T.Near(581.9973f, oldTextMax - old.XMin, 0.001f, "옛 글 영역 너비 (칸 200 + 오른쪽 여백 381.9973)");
            T.True(430f <= oldTextMax - old.XMin && oldTextMax - old.XMin < 947f, "옛 글 영역은 가장 짧은 글은 들고 가장 긴 글은 넘침");
            T.Near(6.99865f, (old.XMin + oldTextMax) / 2f, 0.001f, "옛 글 영역 가운데 약 7 (화살표 축에서 7 벗어남)");
        });
    }
}
