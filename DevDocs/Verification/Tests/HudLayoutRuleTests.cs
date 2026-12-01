/// <summary>
/// [역할] 전투 HUD 배치 규칙 테스트: HudLayoutRule (칸 자리 · 겹침 · 화면 안 · 키 글자) · BossNameRule (적 데이터 이름 → 보스 이름).
/// [근거] game-pipeline 결정 L2-1 (전투 HUD 새 배치 B) · L2-4 (자리 숫자 = 시안 B) · L2-5 (보스 이름)
/// </summary>
public static class HudLayoutRuleTests
{
    // 가로 1920 고정 · 세로는 화면비 따라 (16:9 = 1080 · 16:10 = 1200 · 21:9 = 1920 × 9 ÷ 21 ≈ 822.857)
    private static readonly float[] Heights = { 1080f, 1200f, 1920f * 9f / 21f };

    public static void Register()
    {
        T.Add("H1 HUD 배치(L2-4): 플레이어 HUD 칸 10개는 서로 겹치지 않음 — 16:9 · 16:10 · 21:9", () =>
        {
            var ids = string.Join(",", System.Linq.Enumerable.Select(HudLayoutRule.PlayerBoxes, b => b.Id));
            T.Equal("Portrait,Hp,Stamina,SkillQ,SkillW,SkillE,SkillR,SkillV,Roll,Potion", ids, "플레이어 칸 10개가 한 번씩");
            // 대조 — 같은 자리 두 칸은 정확히 한 쌍 "A/B", 오른쪽으로 10 옮겨 변만 닿으면 0쌍 (겹침 검사가 늘 0 을 돌려줘도 통과하지 않게)
            var a = new HudLayoutRule.Box("A", 0f, 0f, 0f, 0f, 0f, 0f, 10f, 10f);
            var bSame = new HudLayoutRule.Box("B", 0f, 0f, 0f, 0f, 0f, 0f, 10f, 10f);
            var bTouch = new HudLayoutRule.Box("B", 0f, 0f, 0f, 0f, 10f, 0f, 10f, 10f);
            var hit = HudLayoutRule.OverlapPairs(new[] { a, bSame }, HudLayoutRule.Canvas(1080f));
            T.Equal(1, hit.Count, "같은 자리 두 칸은 한 쌍");
            T.Equal("A/B", hit.Count == 1 ? hit[0] : "", "겹친 쌍 이름");
            T.Equal(0, HudLayoutRule.OverlapPairs(new[] { a, bTouch }, HudLayoutRule.Canvas(1080f)).Count, "변만 닿으면 겹침 아님");
            foreach (float h in Heights)
            {
                var pairs = HudLayoutRule.OverlapPairs(HudLayoutRule.PlayerBoxes, HudLayoutRule.Canvas(h));
                T.Equal(0, pairs.Count, $"세로 {h} 겹침: {string.Join(", ", pairs)}");
            }
        });
        T.Add("H2 HUD 배치(L2-4): 플레이어 칸 · 키 글자 판 · 보스바 · 타이머는 모두 화면 안", () =>
        {
            var slotIds = string.Join(",", System.Linq.Enumerable.Select(HudLayoutRule.SlotBoxes, b => b.Id));
            T.Equal("SkillQ,SkillW,SkillE,SkillR,SkillV,Roll,Potion", slotIds, "키 판이 붙는 칸 7개가 한 번씩");
            foreach (float h in Heights)
            {
                var canvas = HudLayoutRule.Canvas(h);
                // 캔버스가 정말 그 화면비인지 (가로 1920 · 세로 h) — Canvas(h) 가 h 를 무시해도 통과하지 않게 (관문 2)
                T.Near(0f, canvas.XMin, 0.001f, $"세로 {h} 캔버스 XMin");
                T.Near(0f, canvas.YMin, 0.001f, $"세로 {h} 캔버스 YMin");
                T.Near(1920f, canvas.XMax, 0.001f, $"세로 {h} 캔버스 XMax");
                T.Near(h, canvas.YMax, 0.001f, $"세로 {h} 캔버스 YMax");
                // 대조 — 경계를 1 벗어난 사각형은 화면 밖 (왼쪽 · 오른쪽 · 아래 · 위)
                T.False(HudLayoutRule.Inside(new HudLayoutRule.Rect(-1f, 0f, 9f, 10f), canvas), $"세로 {h} 왼쪽 1 벗어남");
                T.False(HudLayoutRule.Inside(new HudLayoutRule.Rect(1911f, 0f, 1921f, 10f), canvas), $"세로 {h} 오른쪽 1 벗어남");
                T.False(HudLayoutRule.Inside(new HudLayoutRule.Rect(0f, -1f, 10f, 9f), canvas), $"세로 {h} 아래 1 벗어남");
                T.False(HudLayoutRule.Inside(new HudLayoutRule.Rect(0f, h - 9f, 10f, h + 1f), canvas), $"세로 {h} 위 1 벗어남");
                foreach (var box in HudLayoutRule.PlayerBoxes)
                    T.True(HudLayoutRule.Inside(HudLayoutRule.Place(box, canvas), canvas), $"세로 {h} · {box.Id} 화면 밖");
                foreach (var slot in HudLayoutRule.SlotBoxes)
                    T.True(HudLayoutRule.Inside(HudLayoutRule.KeyBadge(slot, canvas), canvas), $"세로 {h} · {slot.Id} 키 판 화면 밖");
                T.True(HudLayoutRule.Inside(HudLayoutRule.Place(HudLayoutRule.BossRoot, canvas), canvas), $"세로 {h} · 보스바 화면 밖");
                T.True(HudLayoutRule.Inside(HudLayoutRule.Place(HudLayoutRule.Timer, canvas), canvas), $"세로 {h} · 타이머 화면 밖");
            }
        });
        T.Add("H3 HUD 배치(L2-4): 키 글자 판은 다른 칸 · 다른 키 판과 겹치지 않음 (자기 칸만 걸침)", () =>
        {
            var canvas = HudLayoutRule.Canvas(1080f);
            foreach (var slot in HudLayoutRule.SlotBoxes)
            {
                var badge = HudLayoutRule.KeyBadge(slot, canvas);
                var own = HudLayoutRule.Place(slot, canvas);
                T.Near(6f, badge.YMax - own.YMin, 0.001f, $"{slot.Id} 키 판이 자기 칸 아래로 6 걸침");
                T.Near((own.XMin + own.XMax) / 2f, (badge.XMin + badge.XMax) / 2f, 0.001f, $"{slot.Id} 키 판이 자기 칸 가로 가운데");   // 옆으로 벗어나지 않게 (관문 2)
                T.Near(slot.Id == "Roll" ? 64f : 34f, badge.XMax - badge.XMin, 0.001f, $"{slot.Id} 키 판 너비 (Space 64 · 한 글자 34)");
                T.Near(22f, badge.YMax - badge.YMin, 0.001f, $"{slot.Id} 키 판 높이 22 (위 6 은 칸에 걸치고 16 은 아래로)");
                foreach (var other in HudLayoutRule.PlayerBoxes)
                {
                    if (other.Id == slot.Id) continue;
                    T.False(HudLayoutRule.Overlaps(badge, HudLayoutRule.Place(other, canvas)), $"{slot.Id} 키 판 ↔ {other.Id}");
                }
                foreach (var otherSlot in HudLayoutRule.SlotBoxes)
                {
                    if (otherSlot.Id == slot.Id) continue;
                    T.False(HudLayoutRule.Overlaps(badge, HudLayoutRule.KeyBadge(otherSlot, canvas)), $"{slot.Id} 키 판 ↔ {otherSlot.Id} 키 판");
                }
            }
        });
        T.Add("H4 HUD 배치(L2-4): 보스바 · 타이머는 위쪽, 플레이어 HUD 는 아래쪽 — 21:9 에서도 서로 겹치지 않음", () =>
        {
            foreach (float h in Heights)
            {
                var canvas = HudLayoutRule.Canvas(h);
                var boss = HudLayoutRule.Place(HudLayoutRule.BossRoot, canvas);
                var timer = HudLayoutRule.Place(HudLayoutRule.Timer, canvas);
                T.False(HudLayoutRule.Overlaps(boss, timer), $"세로 {h} 보스바 ↔ 타이머");
                foreach (var box in HudLayoutRule.PlayerBoxes)
                {
                    var p = HudLayoutRule.Place(box, canvas);
                    T.False(HudLayoutRule.Overlaps(boss, p), $"세로 {h} 보스바 ↔ {box.Id}");
                    T.False(HudLayoutRule.Overlaps(timer, p), $"세로 {h} 타이머 ↔ {box.Id}");
                    T.True(boss.YMin >= p.YMax && timer.YMin >= p.YMax, $"세로 {h} 보스바 · 타이머가 {box.Id} 보다 위");
                    T.True(p.YMax <= h / 2f, $"세로 {h} {box.Id} 는 화면 아래 절반");
                }
                T.True(boss.YMin >= h / 2f && timer.YMin >= h / 2f, $"세로 {h} 보스바 · 타이머는 화면 위 절반");
            }
        });
        T.Add("H5 HUD 배치(L2-1): 스킬 줄은 Q W E R V 순서로 왼쪽에서 오른쪽, V 가 가장 크고, 그 오른쪽에 회피 · 물약", () =>
        {
            var canvas = HudLayoutRule.Canvas(1080f);
            var order = new[] { HudLayoutRule.SkillQ, HudLayoutRule.SkillW, HudLayoutRule.SkillE, HudLayoutRule.SkillR, HudLayoutRule.SkillV, HudLayoutRule.Roll, HudLayoutRule.Potion };
            for (int i = 1; i < order.Length; i++)
                T.True(HudLayoutRule.Place(order[i - 1], canvas).XMax <= HudLayoutRule.Place(order[i], canvas).XMin, $"{order[i - 1].Id} 다음이 {order[i].Id}");
            foreach (var s in new[] { HudLayoutRule.SkillQ, HudLayoutRule.SkillW, HudLayoutRule.SkillE, HudLayoutRule.SkillR })
                T.True(HudLayoutRule.SkillV.W > s.W && HudLayoutRule.SkillV.H > s.H, $"V 가 {s.Id} 보다 큼");
        });
        T.Add("H6 HUD 배치(L2-1): HP · 스태미나 막대는 초상 틀 오른쪽, HP 가 스태미나 위 · 더 굵음", () =>
        {
            var canvas = HudLayoutRule.Canvas(1080f);
            var portrait = HudLayoutRule.Place(HudLayoutRule.Portrait, canvas);
            var hp = HudLayoutRule.Place(HudLayoutRule.Hp, canvas);
            var st = HudLayoutRule.Place(HudLayoutRule.Stamina, canvas);
            T.True(portrait.XMax <= hp.XMin && portrait.XMax <= st.XMin, "막대가 초상 틀 오른쪽");
            T.True(st.YMax <= hp.YMin, "HP 가 스태미나 위");
            T.True(HudLayoutRule.Hp.H > HudLayoutRule.Stamina.H, "HP 가 더 굵음");
        });
        T.Add("H7 HUD 키 글자(L2-1): Q W E R V · 회피 Space · 물약 1 (PlayerInputReader 고정 키) · 모르는 칸은 빈 글", () =>
        {
            T.Equal("Q", HudLayoutRule.KeyLabel("SkillQ"), "Q");
            T.Equal("W", HudLayoutRule.KeyLabel("SkillW"), "W");
            T.Equal("E", HudLayoutRule.KeyLabel("SkillE"), "E");
            T.Equal("R", HudLayoutRule.KeyLabel("SkillR"), "R");
            T.Equal("V", HudLayoutRule.KeyLabel("SkillV"), "V");
            T.Equal("Space", HudLayoutRule.KeyLabel("Roll"), "회피");
            T.Equal("1", HudLayoutRule.KeyLabel("Potion"), "물약");
            T.Equal("", HudLayoutRule.KeyLabel("Hp"), "모르는 칸");
        });
        T.Add("H8 HUD 키 판 너비(L2-4): 한 글자 34 · Space 는 64 (14 + 10 × 5)", () =>
        {
            T.Near(34f, HudLayoutRule.KeyBadgeWidth("Q"), 0.001f, "한 글자");
            T.Near(64f, HudLayoutRule.KeyBadgeWidth("Space"), 0.001f, "Space");
        });
        T.Add("H9 HUD 자리 계산(L2-4): 기준점 (0.5, 0) · 피벗 (0.5, 0.5) · 위치 (-206, 90) · 84 칸 → x 712~796 · y 48~132", () =>
        {
            var r = HudLayoutRule.Place(HudLayoutRule.SkillQ, HudLayoutRule.Canvas(1080f));
            T.Near(712f, r.XMin, 0.001f, "XMin"); T.Near(796f, r.XMax, 0.001f, "XMax");
            T.Near(48f, r.YMin, 0.001f, "YMin"); T.Near(132f, r.YMax, 0.001f, "YMax");
        });
        T.Add("H10 HUD 배치(L2-4): 보스바 안 칸 (이름 · 막대 · 장식 · 아이콘) 은 보스 뿌리 안, 아이콘은 막대 왼쪽 (겹치지 않음) · 이름은 막대 위", () =>
        {
            var root = HudLayoutRule.Place(HudLayoutRule.BossRoot, HudLayoutRule.Canvas(1080f));
            foreach (var box in new[] { HudLayoutRule.BossName, HudLayoutRule.BossBar, HudLayoutRule.BossOrnament, HudLayoutRule.BossIcon })   // 메뉴가 배치하는 네 칸을 직접
                T.True(HudLayoutRule.Inside(HudLayoutRule.Place(box, root), root), $"{box.Id} 가 보스 뿌리 밖");
            var bar = HudLayoutRule.Place(HudLayoutRule.BossBar, root);
            var icon = HudLayoutRule.Place(HudLayoutRule.BossIcon, root);
            var name = HudLayoutRule.Place(HudLayoutRule.BossName, root);
            T.True(icon.XMax <= bar.XMin, "아이콘이 막대 왼쪽");
            T.False(HudLayoutRule.Overlaps(icon, bar), "아이콘 ↔ 막대");
            T.True(name.YMin >= bar.YMax, "이름이 막대 위");
        });
        T.Add("H11 보스 숫자(L2 ①-2): 현재 HP · \"/\" · 최대 HP 는 막대 안에서 왼쪽부터 차례로 붙음 (사이 2) · 최대 HP 칸은 60 이상", () =>
        {
            var bar = HudLayoutRule.Place(HudLayoutRule.BossBar, HudLayoutRule.Place(HudLayoutRule.BossRoot, HudLayoutRule.Canvas(1080f)));
            var cur = HudLayoutRule.Place(HudLayoutRule.BossCurrent, bar);
            var div = HudLayoutRule.Place(HudLayoutRule.BossDivider, bar);
            var max = HudLayoutRule.Place(HudLayoutRule.BossMax, bar);
            foreach (var r in new[] { cur, div, max })
                T.True(HudLayoutRule.Inside(r, bar), "숫자 칸이 막대 안");
            T.Near(2f, div.XMin - cur.XMax, 0.001f, "현재 HP 와 \"/\" 사이");
            T.Near(2f, max.XMin - div.XMax, 0.001f, "\"/\" 와 최대 HP 사이 (처음 판은 70 남짓 벌어짐)");
            T.True(max.XMax - max.XMin >= 60f, "최대 HP 칸이 \"999,999\" 를 담음");
        });
        T.Add("B1 보스 이름(L2-5): Thema1Boss · BR_Thema1Boss → 늑대의 왕, DragonBoss · BR_DragonBoss → 빙결의 용", () =>
        {
            T.Equal("늑대의 왕", BossNameRule.DisplayName("Thema1Boss"), "테마1");
            T.Equal("늑대의 왕", BossNameRule.DisplayName("BR_Thema1Boss"), "보스 러시 늑대");
            T.Equal("빙결의 용", BossNameRule.DisplayName("DragonBoss"), "테마2");
            T.Equal("빙결의 용", BossNameRule.DisplayName("BR_DragonBoss"), "보스 러시 용");
        });
        T.Add("B2 보스 이름(L2-5): 모르는 보스 · 빈 이름 · null 은 빈 글 (이름판을 끔)", () =>
        {
            T.Equal("", BossNameRule.DisplayName("TutorialBoss"), "튜토리얼 보스");
            T.Equal("", BossNameRule.DisplayName("BlackSpiderBoss"), "거미");
            T.Equal("", BossNameRule.DisplayName(""), "빈 이름");
            T.Equal("", BossNameRule.DisplayName(null), "null");
        });
    }
}
