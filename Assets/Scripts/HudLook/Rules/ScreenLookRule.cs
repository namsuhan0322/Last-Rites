/// <summary>
/// [역할] 일시정지 · 클리어 · 메인 메뉴 · 로딩 화면 규칙(엔진 없음): 보일 글(제목 · 안내 · 클리어 · 위 작은 줄 · 메인 버튼 글)과
///        칸 자리 표(HudLayoutRule.Box 와 같은 뜻)를 한 곳에 둔다.
///        클리어 위 작은 줄 = 보스 러시면 "보스 러시", 아니면 보스 이름(BossNameRule — 모르면 빈 글이라 줄을 끔).
/// [이유] 에디터 메뉴(HudLookPrefabTool — 메뉴 3 · 4)가 이 표대로 일시정지 프리팹 둘 · 클리어 배너 프리팹 · 메인 메뉴 씬 · 로딩 씬을 고치고 만들며,
///        같은 표를 엔진 밖 테스트가 "겹침 0 · 화면 안 · 위에서 아래 차례 · 한 세로 축"으로 검사한다. 글꼴에 없는 글자("클리어"의 "어")는
///        메뉴가 RequiredText 로 찾아 글꼴 에셋에 더한다 — 실행 중에 글꼴 파일이 바뀌지 않게.
/// [근거] game-pipeline 결정 L3-2 (새 배치 B — 사용자 "b로 하는데") · L3-3 (클리어 글 — 사용자 "정화 완료 말고 클리어 … 재단 컨셉은 버려진거야") ·
///        L3-4 (자리 숫자 = 시안 B, Claude 제안) · L3-10 (테스트 후 추가 — 일시정지 정렬 A: 같은 너비 판 · 간격 정돈, 사용자 "A로 하자") ·
///        L4-3 (메인 메뉴 · 로딩 시안 B — 판 없이 글만 · 가운데 한 축, 사용자 "B") · L4-4 (메인 버튼 글 — Claude 제안) · L4-5 (메인 · 로딩 자리 숫자 — Claude 제안) ·
///        L5-2 (설정 · 로비 = 판 · 배치 그대로 + 글 · 표시 · 정렬, 사용자 "A 글 · 표시 · 정렬") · L5-3 (로비 씬 키 표시까지, 사용자 "B 씬 키 표시까지") ·
///        L5-4 ~ L5-7 (설정 글 · 키 표시 · 팝업 표시 · 강화 확률 칸 숫자 — Claude 제안)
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

    // ── 설정 (SettingPanel 프리팹 — 메뉴 5 가 글만 바꿈 · 자리 그대로, L5-4) ──
    public const string SettingTitle = "설정";
    public const string SettingTabGraphics = "그래픽";    // 옛 "GamePlay" — 그 탭의 줄은 해상도 · 프레임 · 디스플레이 · 모션블러 · 밝기 · 대비
    public const string SettingTabKeys = "조작 키";       // 옛 "Key Bindings"
    public const string SettingTabSound = "사운드";       // 옛 "Audio"
    public static readonly string[] SettingTabLabels = { SettingTabGraphics, SettingTabKeys, SettingTabSound };   // 프리팹 탭 차례 (GamePlay · Key Bindings · Audio Tap — Controller 탭은 꺼진 채 그대로)
    /// 조작 키 줄 12 의 왼쪽 글 = 그 줄의 keyName (오른쪽 설명 칸 제목) — 줄 차례 ESC · Q · W · E · R · V · F1 · 왼쪽 클릭 · 오른쪽 클릭 · Space · Save · Reset.
    /// 옛 왼쪽 글 "스킬 키" 다섯 · keyName "무기 스킬" 셋 (Q · W · E) 을 나눠 씀 (기획서 플레이어 데이터 명세서 — Q · W · E 무기 스킬 · R 특수 기술 · V 궁극기)
    public static readonly string[] KeyRowLabels = { "메뉴 / 일시정지", "무기 스킬 1", "무기 스킬 2", "무기 스킬 3", "특수 기술", "궁극기", "보조 도구", "기본 공격", "이동", "회피", "저장", "초기화" };
    /// 그래픽 값 글 — 저장은 번호 (SaveData.displayModeIndex · motionBlurIndex) 라 차례 · 개수는 옛 것 그대로 (Full Screen · Borderless · Windowed / ON · OFF)
    public static readonly string[] DisplayModeLabels = { "전체 화면", "테두리 없음", "창 모드" };
    public static readonly string[] MotionBlurLabels = { "켜기", "끄기" };
    /// 메뉴 5 가 글꼴 둘에 확인하는 글 — 굵게 (HeirofLightBold SDF): RequiredText (L3 · L4 — 메뉴 3 · 4 가 쓰는 그대로) + 설정 제목 · 탭 · 키 표시 글 +
    /// 키 이름 (오른쪽 설명 칸 제목 DescriptionTitle 이 굵은 글꼴로 keyName 을 보임) / 보통 (HeirofLightRegular SDF): 키 줄 왼쪽 글 · 그래픽 값
    public static readonly string RequiredBoldText = RequiredText + SettingTitle + SettingTabGraphics + SettingTabKeys + SettingTabSound
                                                     + HintConfirm + HintBack + HintClose + string.Concat(KeyRowLabels);
    public static readonly string RequiredRegularText = string.Concat(KeyRowLabels) + string.Concat(DisplayModeLabels) + string.Concat(MotionBlurLabels);

    // ── 로비 키 표시 (LobbyScene — 판 셋 아래 줄 · 팝업 다섯, 메뉴 5 · L5-5 · L5-6) ──
    // 판 아래 줄 (Controller_Button — 판 오른쪽 아래 1142.8 x 130, 판 단위 · 판 배율 0.5): 오른쪽 끝에서 [Esc] 뒤로가기 → 74 → [Enter] 확인.
    // 표시 하나 = 키 그림 (높이 100 · 그림 비율) → 16 → 글 (굵게 46 · 왼쪽 맞춤 · 크림색). 팝업 (팝업 Main 단위 · 배율 0.62): 가운데 [Esc] 닫기 하나
    // (팝업이 열려 있을 때 매니저가 직접 처리하는 키는 Esc — Enter 는 팝업이 닫혀 있을 때 여는 키: ShopUIManager · ShopAIUnlockManager · InfusionUIManager ·
    //  MapTeleportManager · TowerLobbyManager · WeaponLoadoutManager. 사용자 결정 (L5-3) 에 따라 팝업에는 [Esc] 닫기만 표시)
    public const string HintConfirm = "확인";
    public const string HintBack = "뒤로가기";
    public const string HintClose = "닫기";
    public const float HintFontSize = 46f;           // 옛 표시 글 크기 그대로
    public const float HintHeight = 130f;            // 표시 칸 높이 (옛 버튼 칸 그대로)
    public const float HintIconHeight = 100f;
    public const float HintEnterIconWidth = 237f;    // Enter_1.png 299 x 126 → 높이 100 (237.3)
    public const float HintEscIconWidth = 102f;      // Esc.png 129 x 126 → 높이 100 (102.4)
    public const float HintIconTextGap = 16f;
    public const float HintPairGap = 74f;            // 두 표시 사이 (확인 글 끝 → Esc 그림)
    public const float PopupHintScale = 0.62f;       // 팝업 표시 칸 배율 (옛 씬 값 0.619 를 하나로)

    /// 글 칸 너비 = 글자 수 x 46 — 한글 한 글자가 1 em (HeirofLightBold.ttf 로 잼: 확인 92 · 뒤로가기 184 · 닫기 92)
    public static float HintTextWidth(string label) => HintFontSize * label.Length;
    public static float HintWidth(float iconWidth, string label) => iconWidth + HintIconTextGap + HintTextWidth(label);

    /// 판 아래 줄 칸 (판 안 — 오른쪽 아래 기준, 옛 값 그대로) · 그 안의 표시 둘 (오른쪽 가운데 기준)
    public static readonly HudLayoutRule.Box HintBar = new HudLayoutRule.Box("HintBar", 1f, 0f, 1f, 0f, -234f, 92f, 1142.8f, HintHeight);
    public static readonly HudLayoutRule.Box HintBackBox = new HudLayoutRule.Box("HintBack", 1f, 0.5f, 1f, 0.5f, 0f, 0f, HintWidth(HintEscIconWidth, HintBack), HintHeight);
    public static readonly HudLayoutRule.Box HintConfirmBox = new HudLayoutRule.Box("HintConfirm", 1f, 0.5f, 1f, 0.5f,
        -(HintWidth(HintEscIconWidth, HintBack) + HintPairGap), 0f, HintWidth(HintEnterIconWidth, HintConfirm), HintHeight);
    /// 팝업 표시 칸 (팝업 Main 안 — 가운데 기준 · 옛 높이 -398.2 그대로 · 배율 PopupHintScale) · 그 안의 [Esc] 닫기 (칸을 가득)
    public static readonly HudLayoutRule.Box PopupHintBar = new HudLayoutRule.Box("PopupHintBar", 0.5f, 0.5f, 0.5f, 0.5f, 0f, -398.2f, HintWidth(HintEscIconWidth, HintClose), HintHeight);
    public static readonly HudLayoutRule.Box PopupHintClose = new HudLayoutRule.Box("PopupHintClose", 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, HintWidth(HintEscIconWidth, HintClose), HintHeight);

    /// 표시 하나 안의 키 그림 (왼쪽 가운데 기준 · 0)
    public static HudLayoutRule.Box HintIcon(float iconWidth) => new HudLayoutRule.Box("HintIcon", 0f, 0.5f, 0f, 0.5f, 0f, 0f, iconWidth, HintIconHeight);

    /// 표시 하나 안의 글 (왼쪽 가운데 기준 · 그림 너비 + 16, 높이 80 — 옛 글 칸 높이)
    public static HudLayoutRule.Box HintText(float iconWidth, string label) =>
        new HudLayoutRule.Box("HintText", 0f, 0.5f, 0f, 0.5f, iconWidth + HintIconTextGap, 0f, HintTextWidth(label), 80f);

    // ── 강화 확률 (LobbyCanvas/Blacksmith_Panel/Enhancement/Side — Side 위 가운데 기준, 메뉴 5 · L5-7) ──
    // 옛 칸 200 x 50 (가운데에서 왼쪽 184) + 글 오른쪽 여백 −382 → 글 영역 582 (가운데 약 7) 라 긴 글이 여러 줄로 접힘 → 화살표 축 (x 0) 가운데 · 한 줄. 실행 중 글 (EnhancementUIManager) =
    // "강화 확률 : {확률}% (기운: {기운}%)" — 확률 (Success_Rate 정수 1 ~ 100) · 기운 (Fall_Bonus 정수의 합 · 0 ~ 100 으로 묶임) 이 정수라 소수점 없이 찍힘 ·
    // 마지막 단계는 "최대 레벨 도달". HeirofLightBold.ttf 67 로 재면 가장 긴 글 ("강화 확률 : 100% (기운: 100%)") 947 · 가장 짧은 글 ("최대 레벨 도달") 430 —
    // 너비 1200 은 양쪽 무기 틀 사이 (안쪽 끝 x −665 ~ 695.5 — 전체 1360.5, 화살표 축 x 0 을 가운데로 쓸 수 있는 최대 너비 1330) 안.
    // 글 여백은 0 (메뉴 5 — 옛 오른쪽 여백 −382 는 200 칸을 오른쪽으로 넓혀 글을 가운데 가까이 두던 값이라 새 칸에서는 글을 191 밀어냄)
    public static readonly HudLayoutRule.Box EnhanceChance = new HudLayoutRule.Box("EnhanceChance", 0.5f, 1f, 0.5f, 1f, 0f, -161f, 1200f, 90f);
}
