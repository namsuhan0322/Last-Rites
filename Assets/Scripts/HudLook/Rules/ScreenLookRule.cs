/// <summary>
/// [역할] 일시정지 · 클리어 · 메인 메뉴 · 로딩 화면 규칙(엔진 없음): 보일 글(제목 · 안내 · 클리어 · 위 작은 줄 · 메인 버튼 글)과
///        칸 자리 표(HudLayoutRule.Box 와 같은 뜻)를 한 곳에 둔다.
///        클리어 위 작은 줄 = 보스 러시면 "보스 러시", 아니면 보스 이름(BossNameRule — 모르면 빈 글이라 줄을 끔).
/// [이유] 에디터 메뉴(HudLookPrefabTool — 메뉴 3 · 4)가 이 표대로 일시정지 프리팹 둘 · 클리어 배너 프리팹 · 메인 메뉴 씬 · 로딩 씬을 고치고 만들며,
///        같은 표를 엔진 밖 테스트가 "겹침 0 · 화면 안 · 위에서 아래 차례 · 한 세로 축"으로 검사한다. 글꼴에 없는 글자("클리어"의 "어")는
///        메뉴가 RequiredText 로 찾아 글꼴 에셋에 더한다 — 실행 중에 글꼴 파일이 바뀌지 않게.
/// [근거] game-pipeline 결정 L3-2 (새 배치 B — 사용자 "b로 하는데") · L3-3 (클리어 글 — 사용자 "정화 완료 말고 클리어 … 재단 컨셉은 버려진거야") ·
///        L3-4 (자리 숫자 = 시안 B, Claude 제안) · L3-10 (테스트 후 추가 — 일시정지 정렬 A: 같은 너비 판 · 간격 정돈, 사용자 "A로 하자") ·
///        L4-3 (메인 메뉴 · 로딩 시안 B — 판 없이 글만 · 가운데 한 축, 사용자 "B") · L4-4 (메인 버튼 글 — Claude 제안) · L4-5 (메인 · 로딩 자리 숫자 — Claude 제안)
/// </summary>
public static class ScreenLookRule
{
    // ── 글 ──
    public const string PauseTitle = "일시정지";
    public const string PauseHint = "Esc  돌아가기";      // 두 일시정지 매니저 모두 Esc 로 닫힘 (BossPauseMenuManager · PauseMenuManager)
    public const string ClearTitle = "클리어";
    public const string BossRushSubtitle = "보스 러시";

    /// 메뉴 · 실행 중 코드가 이 글꼴(HeirofLightBold SDF)로 쓰는 글 전부 — 메뉴가 글꼴 글자표와 견주어 없는 글자를 더한다
    public const string RequiredText = PauseTitle + PauseHint + ClearTitle + BossRushSubtitle + BossNameRule.WolfKing + BossNameRule.FrostDragon
                                       + MenuStart + MenuSetting + MenuQuit;

    /// 클리어 위 작은 줄 — 보스 러시 = "보스 러시" · 테마 씬 = 보스 이름 (적 데이터 이름 → BossNameRule) · 모르면 "" (줄을 끔)
    public static string ClearSubtitle(bool bossRush, string enemyDataName) => bossRush ? BossRushSubtitle : BossNameRule.DisplayName(enemyDataName);

    // ── 일시정지 (프리팹 Main 안 — 메뉴가 Main 을 가운데 1920 x 1080 · 배율 1 로 맞춤, 모두 가운데 기준) ──
    public const float PauseMainWidth = 1920f;
    public const float PauseMainHeight = 1080f;
    public static readonly HudLayoutRule.Box PauseDim = new HudLayoutRule.Box("PauseDim", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 3840f, 2160f);   // 어둡게 — 16:10 · 4:3 세로까지 덮음
    // 세로 차례 (위에서): 제목 → (8) → 금장식 선 → (24) → 버튼 판 넷 (판 사이 18) → (24) → 안내. 선 · 판 · 금테의 양 끝은 같은 세로 줄 (너비 520)
    // (처음 판은 버튼 칸이 판 없는 글자뿐이라 양 끝이 없고 간격도 제각각 — PC QA "정렬이 하나도 안돼어있어" → 시안 A, L3-10 테스트 후 추가)
    public const float PauseGroupGap = 24f;          // 무리 사이 간격 (선 → 버튼 · 버튼 → 안내)
    public const float PauseTitleLineGap = 8f;       // 제목 → 금장식 선 (한 무리)
    public static readonly HudLayoutRule.Box PauseTitleBox = new HudLayoutRule.Box("PauseTitle", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 225f, 600f, 80f);
    public static readonly HudLayoutRule.Box PauseLine = new HudLayoutRule.Box("PauseLine", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 159f, 520f, 36f);
    public static readonly HudLayoutRule.Box PauseHintBox = new HudLayoutRule.Box("PauseHint", 0.5f, 0.5f, 0.5f, 0.5f, 0f, -245f, 600f, 40f);
    public const float PauseButtonWidth = 520f;      // 판 너비 = 금장식 선 너비
    public const float PauseButtonHeight = 66f;      // 판 높이
    public const float PauseButtonGap = 18f;         // 판 사이 (세로 줄 맞춤 간격)
    public const float PauseButtonPitch = PauseButtonHeight + PauseButtonGap;   // 84 — 판 가운데 사이
    public const float PauseButtonsTop = 117f;       // 버튼 묶음 (첫 판) 윗변 (Main 가운데 기준) = 선 아랫변 141 − 24
    public const float PauseFramePad = 3f;           // 판 금테 (HudPauseFrame) — 판보다 3 바깥
    public const float PauseGlowPadX = 50f;          // 고른 칸 빛 (Select_Image) — 판보다 좌우 50 · 위아래 18 넓게
    public const float PauseGlowPadY = 18f;

    /// 버튼 묶음 (Buttons — 세로 줄 맞춤) 자리: 윗변 고정 · 높이 = 판 수 x 66 + 판 사이 18 x (판 수 − 1)
    public static HudLayoutRule.Box PauseButtons(int count) => PauseRow("PauseButtons", 0, count);

    /// i 번째 판 (위에서 0 부터) — 세로 줄 맞춤이 간격 18 로 놓는 자리와 같음 (테스트용)
    public static HudLayoutRule.Box PauseButton(int index) => PauseRow("PauseButton" + index, index, 1);

    /// 윗변 117 에서 first 번째 판부터 rows 장을 덮는 가운데 기준 칸 (너비 520)
    private static HudLayoutRule.Box PauseRow(string id, int first, int rows)
    {
        float top = PauseButtonsTop - PauseButtonPitch * first;
        float h = PauseButtonHeight * rows + PauseButtonGap * (rows - 1);
        return new HudLayoutRule.Box(id, 0.5f, 0.5f, 0.5f, 0.5f, 0f, top - h / 2f, PauseButtonWidth, h);
    }

    /// 일시정지 Main 사각형 — 캔버스(가로 1920 · 세로 h) 가운데 1920 x 1080
    public static HudLayoutRule.Rect PauseMain(float canvasHeight)
    {
        float y = (canvasHeight - PauseMainHeight) / 2f;
        return new HudLayoutRule.Rect(0f, y, PauseMainWidth, y + PauseMainHeight);
    }

    // ── 클리어 배너 (Resources 프리팹 — 씬의 ClearPanel 가운데에 붙음, 모두 배너 뿌리 안 가운데 기준) ──
    public static readonly HudLayoutRule.Box ClearRoot = new HudLayoutRule.Box("ClearRoot", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 1400f, 360f);
    public static readonly HudLayoutRule.Box ClearSubtitleBox = new HudLayoutRule.Box("ClearSubtitle", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 110f, 900f, 50f);
    public static readonly HudLayoutRule.Box ClearTitleBox = new HudLayoutRule.Box("ClearTitle", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 12f, 1200f, 140f);
    public static readonly HudLayoutRule.Box ClearLine = new HudLayoutRule.Box("ClearLine", 0.5f, 0.5f, 0.5f, 0.5f, 0f, -90f, 640f, 52f);
    public static readonly HudLayoutRule.Box[] ClearBoxes = { ClearSubtitleBox, ClearTitleBox, ClearLine };

    // ── 메인 메뉴 (MainScene 의 Main Canvas/Main — 가운데 100 x 100 칸 · 배율 1, 그 가운데 기준 = 캔버스 가운데) ──
    // 시안 B (L4-3): 판 없이 글만 · 가운데 한 세로 축 — 버튼 셋 (글 40) 의 가운데 사이 84 (칸 사이 18 — 일시정지와 같음) ·
    // 고른 칸 = 빛 (Selected_line 의 Glow — 버튼보다 좌우 30 · 위아래 17 넓게 420 x 100) + 금색 글 + 글 아래 금장식 선
    public const string MenuStart = "시작하기";
    public const string MenuSetting = "설정";
    public const string MenuQuit = "나가기";
    public static readonly string[] MenuLabels = { MenuStart, MenuSetting, MenuQuit };   // 씬의 버튼 차례 (GameStart · Setting · Quit Button)
    public const float MenuButtonWidth = 360f;       // 눌림 칸 (버튼 그림은 알파 0 — 글만 보임)
    public const float MenuButtonHeight = 66f;       // 일시정지 판 높이와 같음
    public const float MenuButtonPitch = 84f;        // 가운데 사이
    public const float MenuButtonsCenterY = -270f;   // 묶음 가운데 (가운데 버튼) — 21:9 (세로 약 823) 에서도 고른 칸 빛까지 화면 안 (-300 이면 나가기 빛이 밖)
    public const float MenuGlowPadX = 30f;
    public const float MenuGlowPadY = 17f;
    public const float MenuLogoBottom = -40f;        // 로고 그림의 아래 끝 — 로고.png 의 보이는 아랫줄 (783 px) 을 Title 배율 0.968 로 옮긴 -39.2 를 내림
    public static readonly HudLayoutRule.Box MenuLine = new HudLayoutRule.Box("MenuLine", 0.5f, 0.5f, 0.5f, 0.5f, 0f, -34f, 240f, 20f);   // 고른 칸 금장식 선 — 버튼 칸 가운데 기준 (글 아래)

    /// i 번째 버튼 (위에서 0 부터 — 시작하기 · 설정 · 나가기, 가운데 버튼 = 1)
    public static HudLayoutRule.Box MenuButton(int index) =>
        new HudLayoutRule.Box("MenuButton" + index, 0.5f, 0.5f, 0.5f, 0.5f, 0f, MenuButtonsCenterY + MenuButtonPitch * (1 - index), MenuButtonWidth, MenuButtonHeight);

    // ── 로딩 (LoadingScene 의 Canvas — 모두 캔버스 가운데 기준 · 한 세로 축 x 0) ──
    // 시안 B (L4-3): 위에서 장면 그림 (상자 640 x 440 — 실행 중 장면마다 바뀌는 그림, 비율 지킴) → 30 → 팁 글 (가운데 맞춤 · 위 맞춤 · 너비 1100) →
    // 50 → 막대 (너비 1100 · 테 없음) → 14 → % (가운데). 팁 너비 = 막대 너비라 양 끝이 같은 세로 줄 (L3-10).
    // 쌓은 높이 708 (가운데 위아래 354) — 21:9 (세로 약 823) 에서도 화면 안
    public const float LoadColumnWidth = 1100f;
    public const float LoadImageTipGap = 30f;
    public const float LoadTipBarGap = 50f;
    public const float LoadBarPercentGap = 14f;
    public static readonly HudLayoutRule.Box LoadImage = new HudLayoutRule.Box("LoadImage", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 134f, 640f, 440f);
    public static readonly HudLayoutRule.Box LoadTip = new HudLayoutRule.Box("LoadTip", 0.5f, 0.5f, 0.5f, 1f, 0f, -116f, LoadColumnWidth, 120f);   // 피벗 위 — 글은 위에서부터 (세 줄까지)
    public static readonly HudLayoutRule.Box LoadBar = new HudLayoutRule.Box("LoadBar", 0.5f, 0.5f, 0.5f, 0.5f, 0f, -295f, LoadColumnWidth, 18f);
    public static readonly HudLayoutRule.Box LoadPercent = new HudLayoutRule.Box("LoadPercent", 0.5f, 0.5f, 0.5f, 0.5f, 0f, -336f, 200f, 36f);
    public static readonly HudLayoutRule.Box[] LoadBoxes = { LoadImage, LoadTip, LoadBar, LoadPercent };
}
