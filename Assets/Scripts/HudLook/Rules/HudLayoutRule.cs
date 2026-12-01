using System;
using System.Collections.Generic;

/// <summary>
/// [역할] 전투 HUD 배치 규칙(엔진 없음): 칸마다 자리(기준점 · 피벗 · 위치 · 크기 — 유니티 RectTransform 과 같은 뜻)를 표로 두고,
///        캔버스 크기에서 화면 사각형을 구하고, 두 칸이 겹치는지 · 화면 안인지 · 키 글자를 정한다.
/// [이유] 에디터 메뉴(HudLookPrefabTool)가 이 표대로 프리팹을 고치고, 같은 표를 엔진 밖 테스트가 검사한다 —
///        숫자를 한 곳에 모아 "겹침 0 · 화면 안"을 화면비마다 확인한다.
/// [근거] game-pipeline 결정 L2-1 (전투 HUD 새 배치 B — 사용자 "B로 하자") · L2-4 (자리 숫자 = 시안 B, Claude 제안)
/// </summary>
public static class HudLayoutRule
{
    /// 기준 캔버스 (CanvasScaler 1920 x 1080 · 가로 맞춤 — 가로는 늘 1920, 세로는 화면비 따라 바뀜)
    public const float CanvasWidth = 1920f;
    public const float CanvasHeight = 1080f;

    /// 칸 하나의 자리 — 부모 사각형 안의 기준점(AnchorX · AnchorY, 0~1) · 피벗(0~1) · 위치(X · Y) · 크기(W · H)
    public readonly struct Box
    {
        public readonly string Id;
        public readonly float AnchorX, AnchorY, PivotX, PivotY, X, Y, W, H;

        public Box(string id, float anchorX, float anchorY, float pivotX, float pivotY, float x, float y, float w, float h)
        {
            Id = id; AnchorX = anchorX; AnchorY = anchorY; PivotX = pivotX; PivotY = pivotY; X = x; Y = y; W = w; H = h;
        }
    }

    /// 화면 사각형 (왼쪽 아래 기준 — 유니티 UI 와 같은 방향)
    public readonly struct Rect
    {
        public readonly float XMin, YMin, XMax, YMax;
        public Rect(float xMin, float yMin, float xMax, float yMax) { XMin = xMin; YMin = yMin; XMax = xMax; YMax = yMax; }
    }

    // ── 플레이어 HUD (PlayerState 프리팹 — 뿌리는 화면 전체로 늘림, HudLayoutFit) ──
    // 왼쪽 아래: 초상 틀 + HP · 스태미나 / 가운데 아래: 스킬 Q W E R + V(크게) / 그 오른쪽: 구르기 · 물약 (시안 B, L2-4)
    public static readonly Box Portrait = new Box("Portrait", 0f, 0f, 0f, 0f, 28f, 68f, 160f, 150f);
    public static readonly Box Hp = new Box("Hp", 0f, 0f, 0f, 0f, 196f, 150f, 430f, 30f);
    public static readonly Box Stamina = new Box("Stamina", 0f, 0f, 0f, 0f, 196f, 118f, 330f, 16f);
    public static readonly Box SkillQ = new Box("SkillQ", 0.5f, 0f, 0.5f, 0.5f, -206f, 90f, 84f, 84f);
    public static readonly Box SkillW = new Box("SkillW", 0.5f, 0f, 0.5f, 0.5f, -108f, 90f, 84f, 84f);
    public static readonly Box SkillE = new Box("SkillE", 0.5f, 0f, 0.5f, 0.5f, -10f, 90f, 84f, 84f);
    public static readonly Box SkillR = new Box("SkillR", 0.5f, 0f, 0.5f, 0.5f, 88f, 90f, 84f, 84f);
    public static readonly Box SkillV = new Box("SkillV", 0.5f, 0f, 0.5f, 0.5f, 202f, 100f, 104f, 104f);
    public static readonly Box Roll = new Box("Roll", 0.5f, 0f, 0.5f, 0.5f, 324f, 80f, 66f, 66f);
    public static readonly Box Potion = new Box("Potion", 0.5f, 0f, 0.5f, 0.5f, 404f, 80f, 66f, 66f);

    public static readonly Box[] PlayerBoxes = { Portrait, Hp, Stamina, SkillQ, SkillW, SkillE, SkillR, SkillV, Roll, Potion };
    public static readonly Box[] SlotBoxes = { SkillQ, SkillW, SkillE, SkillR, SkillV, Roll, Potion };

    // 키 글자 판 — 칸 아래 가운데에 걸침 (칸 기준점 (0.5, 0) · 피벗 (0.5, 1) · 위로 6 겹침), 높이 22 · 너비는 글자 수 따라
    public const float KeyBadgeHeight = 22f;
    public const float KeyBadgeOverlap = 6f;

    // ── 보스 체력바 (Enemy_HpBar 프리팹 — 뿌리는 위 가운데, HudLayoutFit) ──
    public static readonly Box BossRoot = new Box("BossRoot", 0.5f, 1f, 0.5f, 1f, 0f, -24f, 1000f, 90f);
    // 아래 넷은 BossRoot 사각형 안의 자리
    public static readonly Box BossName = new Box("BossName", 0.5f, 1f, 0.5f, 1f, 0f, 0f, 600f, 32f);
    public static readonly Box BossBar = new Box("BossBar", 0.5f, 1f, 0.5f, 1f, 0f, -40f, 820f, 26f);
    public static readonly Box BossOrnament = new Box("BossOrnament", 0.5f, 1f, 0.5f, 0.5f, 0f, -53f, 150f, 44f);
    // 보스 아이콘 — 지금 씬들이 보스바의 "Image" 칸에 넣는 그림 (Thema1 · Thema2 Boss Icon) 을 막대 왼쪽 끝에 그대로 둠
    public static readonly Box BossIcon = new Box("BossIcon", 0.5f, 1f, 0.5f, 0.5f, -455f, -53f, 72f, 72f);
    public static readonly Box[] BossBoxes = { BossName, BossBar, BossOrnament, BossIcon };
    // 보스 숫자 세 칸 — BossBar 사각형 안 (기준점 오른쪽 가운데): 현재 HP 오른쪽 맞춤 · "/" 가운데 · 최대 HP 왼쪽 맞춤 — "8285 / 9000" 으로 붙여 읽힘
    // (처음 판은 최대 HP 를 110 칸 오른쪽 끝 -10 에 오른쪽 맞춤으로 붙여 "/" 와 사이가 70 남짓 벌어졌다 — L2 ①-2, 테스트 후 추가)
    public static readonly Box BossCurrent = new Box("BossCurrent", 1f, 0.5f, 1f, 0.5f, -86f, 0f, 110f, 26f);
    public static readonly Box BossDivider = new Box("BossDivider", 1f, 0.5f, 0.5f, 0.5f, -78f, 0f, 12f, 26f);
    public static readonly Box BossMax = new Box("BossMax", 1f, 0.5f, 0f, 0.5f, -70f, 0f, 64f, 26f);

    // ── 보스 러시 타이머 (보스 러시 씬의 오른쪽 위 상자) ──
    public static readonly Box Timer = new Box("Timer", 1f, 1f, 1f, 1f, -30f, -30f, 230f, 62f);

    /// 키 글자 — PlayerInputReader 의 고정 키 (스킬 Q W E R V · 회피 Space · 물약 1)
    public static string KeyLabel(string slotId)
    {
        switch (slotId)
        {
            case "SkillQ": return "Q";
            case "SkillW": return "W";
            case "SkillE": return "E";
            case "SkillR": return "R";
            case "SkillV": return "V";
            case "Roll": return "Space";
            case "Potion": return "1";
            default: return "";
        }
    }

    /// 키 글자 판 너비 — 한 글자 34 · 그보다 길면 14 + 글자마다 10 (시안 B)
    public static float KeyBadgeWidth(string label) => Math.Max(34f, 14f + 10f * (label ?? "").Length);

    /// 부모 사각형 안에서 칸의 화면 사각형
    public static Rect Place(Box box, Rect parent)
    {
        float ax = parent.XMin + box.AnchorX * (parent.XMax - parent.XMin);
        float ay = parent.YMin + box.AnchorY * (parent.YMax - parent.YMin);
        float xMin = ax + box.X - box.PivotX * box.W;
        float yMin = ay + box.Y - box.PivotY * box.H;
        return new Rect(xMin, yMin, xMin + box.W, yMin + box.H);
    }

    /// 캔버스 전체 사각형 (가로 1920 고정 · 세로는 화면비 따라)
    public static Rect Canvas(float canvasHeight) => new Rect(0f, 0f, CanvasWidth, canvasHeight);

    /// 칸의 키 글자 판 사각형 (칸 아래 가운데)
    public static Rect KeyBadge(Box slot, Rect parent)
    {
        Rect s = Place(slot, parent);
        float w = KeyBadgeWidth(KeyLabel(slot.Id));
        float cx = (s.XMin + s.XMax) / 2f;
        float top = s.YMin + KeyBadgeOverlap;
        return new Rect(cx - w / 2f, top - KeyBadgeHeight, cx + w / 2f, top);
    }

    /// 두 사각형이 겹치는지 (변이 닿기만 하면 겹침 아님)
    public static bool Overlaps(Rect a, Rect b) => a.XMin < b.XMax && b.XMin < a.XMax && a.YMin < b.YMax && b.YMin < a.YMax;

    /// 사각형이 바깥 사각형 안에 있는지
    public static bool Inside(Rect r, Rect outer) => r.XMin >= outer.XMin && r.YMin >= outer.YMin && r.XMax <= outer.XMax && r.YMax <= outer.YMax;

    /// 표의 칸끼리 겹치는 쌍 — "Id1/Id2" (없으면 빈 목록)
    public static List<string> OverlapPairs(Box[] boxes, Rect parent)
    {
        var pairs = new List<string>();
        for (int i = 0; i < boxes.Length; i++)
            for (int j = i + 1; j < boxes.Length; j++)
                if (Overlaps(Place(boxes[i], parent), Place(boxes[j], parent)))
                    pairs.Add(boxes[i].Id + "/" + boxes[j].Id);
        return pairs;
    }
}
