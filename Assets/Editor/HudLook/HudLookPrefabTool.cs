using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// [역할] 메뉴 "SuHan/HudLook/1 전투 HUD · 보스바 새 배치": PlayerState · Enemy_HpBar 프리팹의 있는 오브젝트는 그대로 두고(씬이 가리키는 연결 유지)
///        자리 · 그림 · 글자만 배치 규칙(HudLayoutRule)대로 바꾸고, 없는 칸(초상 틀 · 무기 그림 · 키 글자 판 · V 금테 · 보스 이름 · 장식)만 새로 만든다.
///        바꾼 자리는 뿌리의 HudLayoutFit 목록에도 적어 — 씬이 덮어쓴 자리(뿌리 · Thema2 보스바 자식)를 실행 중에 이긴다.
///        메뉴 "SuHan/HudLook/2 보스 러시 타이머": BossRushScene 의 타이머 상자를 오른쪽 위로 옮기고 시계 그림을 더한다.
///        메뉴 "SuHan/HudLook/3 일시정지 · 클리어 새 모양" 은 같은 클래스의 다른 파일 (HudLookScreenTool.cs — 도움 함수를 함께 씀, L3).
///        메뉴 "SuHan/HudLook/4 메인 메뉴 · 로딩 새 모양" 도 같은 클래스의 다른 파일 (HudLookMenuTool.cs — 씬 둘을 직접 열어 고침, L4).
///        메뉴 "SuHan/HudLook/5 설정 · 로비 글 · 키 표시" 도 같은 클래스의 다른 파일 (HudLookLobbyTool.cs — 설정 프리팹 · 로비 씬, L5).
/// [이유] 씬 다섯 곳의 UICooldown · PlayerHUD · BossHealthUI 가 프리팹 안 오브젝트를 직접 가리키므로, 오브젝트를 새로 만들면 연결이 끊긴다 —
///        이름으로 찾아 값만 고친다. 다시 눌러도 같은 결과(새 칸은 없을 때만 만듦). 되돌리기는 git(PC 에서 변경 버리기).
///        에셋은 에디터 메뉴로만 고친다(작업 규칙 9장). 그림은 지금 UI 전체가 쓰는 GUI 묶음 그대로(새 그림 없음).
/// [근거] game-pipeline 결정 L2-1 (시안 B — 사용자 "B로 하자") · L2-2 (에디터 메뉴로 프리팹 고치기 · 있는 오브젝트 유지 — Claude 제안) ·
///        L2-3 (자리는 HudLayoutFit 이 실행 중에 다시 넣음) · L2-4 (자리 숫자) · L2-8 (그림 · 글자 크기 — 시안 B)
/// </summary>
public static partial class HudLookPrefabTool
{
    public const string PlayerPrefab = "Assets/Prefabs/UI/PlayerState.prefab";
    public const string BossPrefab = "Assets/Prefabs/UI/Enemy_HpBar.prefab";
    public const string BossRushScene = "Assets/Scenes/BossRushScene.unity";

    private const string Gui = "Assets/DownloadAssets/GUI/ResourcesData/Sprites/";
    private const string SpRed = Gui + "components/red.png";                       // HP · 보스 채움 (빨강)
    private const string SpGold = Gui + "components/exp_bar_top.png";              // 스태미나 채움 (금색)
    private const string SpBarBg = Gui + "components/slider_bg.png";               // 막대 바탕
    private const string SpFrame = Gui + "components/rank_bar_bg.png";             // 막대 테두리 (금색 선)
    private const string SpPortrait = Gui + "components/hero_frame.png";           // 초상 틀
    private const string SpKeyBg = Gui + "components/Hexagon_01.png";              // 키 글자 판
    private const string SpRing = Gui + "components/golden_ring_transparent.png";  // V 금테
    private const string SpOrnament = Gui + "components/vs_progress_mid.png";      // 보스바 가운데 장식
    private const string SpBoots = Gui + "flaticon/textured/btn_boots.png";        // 회피 (예전: 다른 묶음의 되돌리기 화살표)
    private const string SpTimer = Gui + "flaticon/textured/btn_timer.png";        // 타이머 시계
    private const string SpSword = Gui + "flaticon/textured/btn_sword_1.png";      // 초상 틀 미리 보기 (단두대 weaponIcon 과 같은 그림)
    private const string FontBold = "Assets/Fonts/HeirofLightBold SDF.asset";      // 보스 이름 글자 9개 모두 들어 있음 (L2 조사)

    private static readonly Color Cream = new Color(0.94f, 0.88f, 0.75f, 1f);      // 키 글자 · 보스 이름 (시안 B)
    private static readonly Color IconTint = new Color(0.95f, 0.9f, 0.8f, 1f);     // 은색 아이콘을 따뜻하게
    private static readonly Color BarBg = new Color(0f, 0f, 0f, 0.7f);

    private const float IconRatio = 0.83f;   // 칸 안 아이콘 크기 = 칸의 83% (지금 프리팹 비율 그대로 — 100 칸에 83)

    // 칸 id → 칸 안 아이콘 오브젝트 이름 (칸 바탕은 아이콘의 부모 — SkillSlotBg 5개가 같은 이름이라 아이콘으로 찾음)
    private static readonly (HudLayoutRule.Box box, string icon)[] Slots =
    {
        (HudLayoutRule.SkillQ, "Skill_Q Img"),
        (HudLayoutRule.SkillW, "Skill_W Img"),
        (HudLayoutRule.SkillE, "Skill_E Img"),
        (HudLayoutRule.SkillR, "Skill_R Img"),
        (HudLayoutRule.SkillV, "Skill_V Img"),
        (HudLayoutRule.Roll, "Roll Img"),
        (HudLayoutRule.Potion, "Posion Img"),   // 철자 "Posion" 은 원래 이름 그대로
    };

    private static int _changed, _created;
    private static readonly List<string> Missing = new List<string>();
    private static readonly List<string> SaveFailed = new List<string>();     // 저장하지 않은 프리팹 (바뀌지 않음)
    private static readonly List<string> SaveUnknown = new List<string>();    // 저장 호출이 예외 · 실패 — 저장 여부 미확인 (git status)
    private static readonly List<string> VerifyFailed = new List<string>();   // 저장했지만 저장 뒤 연결 확인이 실패한 프리팹 (git 으로 되돌림)
    private static readonly List<string> CleanupFailed = new List<string>();  // 프리팹 · 씬 닫기 예외
    private static List<HudLayoutFit.Entry> _recorded;   // 프리팹 하나를 고치는 동안 Anchor · Stretch 가 적는 자리 목록 (씬 밖 — 타이머 — 에서는 null)
    private static TMP_FontAsset _font;   // HeirofLightBold SDF — 보스 이름 글자를 확인한 글꼴 (L2 조사)

    [MenuItem("SuHan/HudLook/1 전투 HUD · 보스바 새 배치")]
    public static void ApplyPrefabs()
    {
        ClearReport();
        if (!LoadFont()) return;
        foreach (var (path, apply) in new (string, System.Action<GameObject>)[] { (PlayerPrefab, ApplyPlayer), (BossPrefab, ApplyBoss) })
        {
            try { EditPrefab(path, apply); }
            catch (System.Exception e) { SaveFailed.Add($"{path} (처리 중 예외 — {e.Message})"); }   // 마지막 방어 — 다음 프리팹 · 보고는 계속
        }
        Report("1 전투 HUD · 보스바");
    }

    [MenuItem("SuHan/HudLook/2 보스 러시 타이머")]
    public static void ApplyTimer()
    {
        ClearReport();
        if (!LoadFont()) return;
        Sprite timerSprite;   // 붙잡아 두고 그대로 씀 (다시 읽지 않음)
        string spriteWhy = "없음";
        try { timerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpTimer); }
        catch (System.Exception e) { timerSprite = null; spriteWhy = "예외 — " + e.Message; }
        if (timerSprite == null)
        {
            Missing.Add($"{SpTimer} ({spriteWhy})");   // 시계 그림을 먼저 확인 — 못 불러오면 씬을 열지도 고치지도 않음
            Report("2 보스 러시 타이머");
            return;
        }
        // 다른 씬은 묻지도 저장하지도 않는다 (SuHanTestScene 등 — 게임 CLAUDE.md 10장). BossRushScene 하나만, 언제나 메뉴가 직접 열어 고치고 저장한다 —
        // 이미 열려 있으면 멈춤 (메뉴가 연 씬이면 실패 때 저장 없이 닫아 버리면 되므로 바꾼 값을 되돌릴 일이 없음)
        // 하이어라키에 BossRushScene 항목이 있으면 (내려 둔 상태라도) 멈춤 — 메뉴가 닫으며 사용자가 둔 씬 항목까지 없애지 않게
        bool inHierarchy;
        try { inHierarchy = EditorSceneManager.GetSceneManagerSetup().Any(s => s.path == BossRushScene); }
        catch (System.Exception e)
        {
            Missing.Add("BossRushScene 하이어라키 확인 예외 — " + e.Message);   // 씬을 열기 전에 멈춤
            Report("2 보스 러시 타이머");
            return;
        }
        if (inHierarchy)
        {
            Debug.LogWarning("[HudLook] 2 보스 러시 타이머 — 하이어라키에 BossRushScene 이 있어 멈춤 (그 씬을 빼고 다른 씬을 연 뒤 다시 누름)");
            return;
        }
        Scene scene;
        try { scene = EditorSceneManager.OpenScene(BossRushScene, OpenSceneMode.Additive); }
        catch (System.Exception e)
        {
            Missing.Add("BossRushScene 열기 실패 — " + e.Message);
            Report("2 보스 러시 타이머");
            return;
        }

        // 단계: 확인 → 고치기 → 저장. 저장 전 단계의 실패 · 예외는 저장 없이 닫음 (씬 파일 그대로). 저장 자체의 실패 · 예외만 씬을 열어 둠.
        string stage = "확인";
        bool saved = false;
        try
        {
            var manager = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<BossRushGameplayManager>(true)).FirstOrDefault();
            RectTransform box = null, text = null, oldIcon = null;
            if (manager == null || manager.timerObj == null || manager.timerText == null)
                Missing.Add("BossRushGameplayManager.timerObj · timerText");
            else
            {
                box = manager.timerObj.transform as RectTransform;
                text = manager.timerText.transform as RectTransform;
                if (box == null || manager.timerObj.GetComponent<Image>() == null) Missing.Add("timerObj (RectTransform · Image)");
                if (box != null)
                {
                    // 근거: timerObj = 씬의 뿌리 Canvas 바로 아래 "Canvas/Image" — 부모가 다르면 오른쪽 위 기준이 달라짐
                    var parent = box.parent;
                    if (parent == null || parent.parent != null || parent.GetComponent<Canvas>() == null || box.gameObject.scene != scene)
                        Missing.Add($"timerObj 의 부모가 BossRushScene 의 뿌리 Canvas 가 아님 ({PathOf(box)})");
                    var found = box.Find("HudTimerIcon");   // 앞서 메뉴가 만든 시계 그림 (바로 아래 자식) — 있으면 형식 확인
                    if (found != null)
                    {
                        oldIcon = found as RectTransform;
                        if (oldIcon == null || found.GetComponent<Image>() == null) Missing.Add("timerObj/HudTimerIcon (RectTransform · Image)");
                    }
                }
                if (text == null) Missing.Add("timerText (RectTransform)");
                else if (text.parent != manager.timerObj.transform) Missing.Add("timerText 의 부모가 timerObj 가 아님");   // 글 여백이 상자 기준이 아니게 됨
            }

            if (Missing.Count == 0)
            {
                stage = "고치기";
                SetBox(box, HudLayoutRule.Timer);
                var icon = oldIcon != null ? oldIcon : Child(box, "HudTimerIcon", typeof(Image));
                Anchor(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(40f, 40f));
                var iconImage = icon.GetComponent<Image>();   // 새로 만들었거나 위에서 형식을 확인한 칸 — 붙잡아 둔 그림을 바로 넣음
                iconImage.sprite = timerSprite; iconImage.type = Image.Type.Simple; iconImage.color = IconTint;
                iconImage.preserveAspect = true; iconImage.raycastTarget = false;
                Stretch(text, new Vector2(64f, 0f), new Vector2(-12f, 0f));
                SetText(manager.timerText, 30f, TextAlignmentOptions.Center, null);
                if (iconImage.sprite != timerSprite) Missing.Add("HudTimerIcon 그림 넣기 실패");
            }

            if (Missing.Count == 0 && !EditorSceneManager.MarkSceneDirty(scene))
                Missing.Add("BossRushScene 바뀜 표시 실패");   // 저장 전 단계 — 저장 없이 닫음
            if (Missing.Count == 0)
            {
                stage = "저장";   // SaveScene 호출 바로 앞에서만
                saved = EditorSceneManager.SaveScene(scene);
                if (!saved)
                {
                    SaveUnknown.Add("BossRushScene (저장 실패 — 씬을 열어 둠 · git status 로 확인)");
                    Report("2 보스 러시 타이머");
                    return;   // 바꾼 것을 잃지 않게 열어 둠
                }
            }
        }
        catch (System.Exception e)
        {
            if (stage == "저장")
            {
                SaveUnknown.Add($"BossRushScene (저장 중 예외 — {e.Message} · 씬을 열어 둠 · 저장 여부 미확인 — git status 로 확인)");
                Report("2 보스 러시 타이머");
                return;
            }
            Missing.Add($"타이머 {stage} 중 예외 — {e.Message}");
        }

        try
        {
            if (!EditorSceneManager.CloseScene(scene, true))   // 저장했으면 닫음 · 못 했으면 저장 없이 닫음 (씬 파일 그대로)
                CleanupFailed.Add("BossRushScene (닫기 실패 — 씬이 열려 있음)");
        }
        catch (System.Exception e) { CleanupFailed.Add("BossRushScene (닫기 예외 — " + e.Message + ")"); }
        Report(saved ? "2 보스 러시 타이머" : "2 보스 러시 타이머 (저장하지 않음 · 씬 파일 그대로)");
    }

    // ── 플레이어 HUD ──
    // 프리팹 표에 있는 오브젝트 · 부품은 표의 경로대로 바로 아래 자식을 하나씩 따라가 (NeedChild) 찾고, 형식 (Tmp · Img · HasMask) 까지 확인한다.
    // 못 찾으면 경로 · 형식이 Missing 에 적혀 그 프리팹은 저장하지 않는다 (EditPrefab — 메모리의 반쯤 고친 내용은 버려짐).
    private static void ApplyPlayer(GameObject root)
    {
        var rootRt = (RectTransform)root.transform;
        // 뿌리: 화면 전체로 늘림 — 이 아래 Anchor · Stretch 가 모두 HudLayoutFit 목록에도 적힘 (씬 덮어쓰기를 실행 중에 이김, L2-3)
        Stretch(rootRt, Vector2.zero, Vector2.zero);

        // 초상 틀 + 지금 무기 그림 (새 칸)
        var portrait = Child(rootRt, "HudPortrait", typeof(Image));
        if (portrait == null || Img(portrait) == null) return;
        portrait.SetAsFirstSibling();
        SetBox(portrait, HudLayoutRule.Portrait);
        SetImage(portrait, SpPortrait, Color.white, preserveAspect: false);
        var weapon = Child(portrait, "HudWeaponIcon", typeof(Image));
        if (weapon == null || Img(weapon) == null) return;
        Anchor(weapon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(70f, 70f));
        SetImage(weapon, SpSword, IconTint, preserveAspect: true);   // 미리 보기용 기본 그림 — 실행 중에는 HudWeaponIcon 이 지금 무기로 바꿈
        if (weapon.GetComponent<HudWeaponIcon>() == null) weapon.gameObject.AddComponent<HudWeaponIcon>();

        // HP · 스태미나 막대
        Bar(rootRt, "HpBar", "HpSlider", "Max HP Text", HudLayoutRule.Hp, SpRed, 20f);
        Bar(rootRt, "StaminaBar", "StaminaSlider", "Max  Stamina Text", HudLayoutRule.Stamina, SpGold, 13f);   // 이름의 띄어쓰기 둘은 원래 그대로

        // 스킬 · 회피 · 물약 칸
        foreach (var (box, iconName) in Slots)
        {
            var icon = SlotIcon(rootRt, box.Id, iconName);
            if (icon == null) continue;
            var slot = (RectTransform)icon.parent;
            if (Img(slot) == null || Img(icon) == null) continue;
            SetBox(slot, box);

            Anchor(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(box.W * IconRatio, box.H * IconRatio));
            if (box.Id == "Roll") SetImage(icon, SpBoots, IconTint, preserveAspect: true);

            var cover = NeedChild(icon, "Image");   // 쿨타임 가림막 (UICooldown 이 켜고 끔 — 씬이 가리킴)
            if (cover == null || Img(cover) == null) continue;
            Stretch(cover, Vector2.zero, Vector2.zero);

            if (box.Id == "SkillV")
            {
                var ring = Child(slot, "HudRing", typeof(Image));
                if (ring == null || Img(ring) == null) continue;
                Anchor(ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(box.W * 1.24f, box.H * 1.24f));
                SetImage(ring, SpRing, Color.white, preserveAspect: true);
                ring.SetAsFirstSibling();   // 아이콘 뒤 — 가운데는 아이콘이 가리고 둘레만 보임 · 아이콘 아래의 키 판을 가리지 않음
            }

            // 키 글자 판 — 칸 아래 가운데 (칸 바닥에서 위로 6 걸침). 판과 키 글자 모두 아이콘 아래에 둔다:
            // 있는 키 글자 "Text" (스킬 다섯 · 물약) 는 부모를 바꾸지 않고 (씬이 가리키는 경로 그대로 — 관문 1 판 5),
            // 회피 칸에만 원래 키 글자가 없어 새로 만든다 (스킬 · 물약 칸에서 없으면 못 찾은 칸).
            // 아이콘 바닥은 칸 바닥보다 (칸 − 아이콘) / 2 위라 그만큼 내림. 그리는 차례: … → 판 → 글자 (글자가 판 위)
            string label = HudLayoutRule.KeyLabel(box.Id);
            var badgePos = new Vector2(0f, HudLayoutRule.KeyBadgeOverlap - (box.H - box.H * IconRatio) / 2f);
            var badgeSize = new Vector2(HudLayoutRule.KeyBadgeWidth(label), HudLayoutRule.KeyBadgeHeight);
            var key = box.Id == "Roll" ? Child(icon, "Text", typeof(TextMeshProUGUI)) : NeedChild(icon, "Text");
            if (key == null) continue;
            var keyText = Tmp(key);
            if (keyText == null) continue;
            var badge = Child(icon, "HudKeyBg", typeof(Image));
            if (badge == null || Img(badge) == null) continue;
            Anchor(badge, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), badgePos, badgeSize);
            SetImage(badge, SpKeyBg, Color.white, preserveAspect: false);
            badge.SetAsLastSibling();
            key.SetAsLastSibling();
            Anchor(key, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), badgePos, badgeSize);
            SetText(keyText, 15f, TextAlignmentOptions.Center, Cream);
            if (keyText.text != label) { keyText.text = label; }

            if (box.Id == "Potion")
            {
                var count = NeedChild(icon, "Count");   // 물약 개수 — 칸 안 오른쪽 위 (UICooldown 이 씀 — 씬이 가리킴)
                var countText = count != null ? Tmp(count) : null;
                if (countText == null) continue;
                Anchor(count, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(6f, 6f), new Vector2(40f, 22f));
                SetText(countText, 18f, TextAlignmentOptions.TopRight, Color.white);
            }
            if (box.Id == "Roll")
            {
                var cool = NeedChild(icon, "CoolTimeText");   // 회피 남은 초 — 아이콘 가운데 (UICooldown 이 씀 — 씬이 가리킴)
                var coolText = cool != null ? Tmp(cool) : null;
                if (coolText == null) continue;
                Stretch(cool, Vector2.zero, Vector2.zero);
                SetText(coolText, 24f, TextAlignmentOptions.Center, Color.white);
            }
        }
    }

    private static void Bar(RectTransform root, string barName, string sliderName, string textName, HudLayoutRule.Box box, string fillSprite, float fontSize)
    {
        // 표의 경로: <막대>/<슬라이더>/Background/Fill Area/Fill · <막대>/Image_EmptyFrame · <막대>/<글자> (모두 바로 아래 자식)
        var bar = NeedChild(root, barName);
        if (bar == null) return;
        var slider = NeedChild(bar, sliderName);
        var background = slider != null ? NeedChild(slider, "Background") : null;
        var area = background != null ? NeedChild(background, "Fill Area") : null;
        var fill = area != null ? NeedChild(area, "Fill") : null;
        var frame = NeedChild(bar, "Image_EmptyFrame");
        var text = NeedChild(bar, textName);
        if (slider == null || fill == null || frame == null || text == null) return;
        var textTmp = Tmp(text);
        if (Img(background) == null || !HasMask(background) || Img(fill) == null || Img(frame) == null || !HasMask(frame) || textTmp == null) return;
        if (!FillLinked(slider, fill)) return;   // 슬라이더 연결까지 확인한 뒤에야 고침

        SetBox(bar, box);
        Stretch(slider, Vector2.zero, Vector2.zero);
        Stretch(background, Vector2.zero, Vector2.zero);
        SetImage(background, SpBarBg, BarBg, preserveAspect: false);
        Stretch(area, Vector2.zero, Vector2.zero);
        if (FitFill(slider, fill))
            SetImage(fill, fillSprite, Color.white, preserveAspect: false);   // Filled(0.314) → Simple: 슬라이더 값만큼 다 보이게
        Stretch(frame, new Vector2(-3f, -3f), new Vector2(3f, 3f));
        SetImage(frame, SpFrame, Color.white, preserveAspect: false);
        Stretch(text, Vector2.zero, new Vector2(-10f, 0f));
        SetText(textTmp, fontSize, TextAlignmentOptions.Right, Color.white);
    }

    // ── 보스 체력바 ──
    private static void ApplyBoss(GameObject root)
    {
        var rootRt = (RectTransform)root.transform;
        // 표의 경로: Slider/Background/Fill Area/Fill · Image_EmptyFrame · HP_Text_Group · Image (모두 바로 아래 자식)
        var slider = NeedChild(rootRt, "Slider");
        var background = slider != null ? NeedChild(slider, "Background") : null;
        var area = background != null ? NeedChild(background, "Fill Area") : null;
        var fill = area != null ? NeedChild(area, "Fill") : null;
        var frame = NeedChild(rootRt, "Image_EmptyFrame");
        var group = NeedChild(rootRt, "HP_Text_Group");
        // 보스 아이콘 칸 "Image" — 프리팹은 그림이 비어 있고 씬들이 Thema1 · Thema2 Boss Icon 을 덮어 넣는다 (뿌리 바로 아래)
        var icon = NeedChild(rootRt, "Image");
        if (fill == null || frame == null || group == null || icon == null) return;
        if (Img(background) == null || !HasMask(background) || Img(fill) == null || Img(frame) == null || !HasMask(frame) || Img(icon) == null) return;
        if (!FillLinked(slider, fill)) return;
        foreach (var n in new[] { "HP_Max", "HP_Divider", "HP_Current" })   // 숫자 세 칸도 고치기 전에 확인
        {
            var c = NeedChild(group, n);
            if (c == null || Tmp(c) == null) return;
        }

        SetBox(rootRt, HudLayoutRule.BossRoot);   // 위 가운데 — HudLayoutFit 목록에도 적힘 (L2-3)
        SetBox(slider, HudLayoutRule.BossBar);
        Stretch(background, Vector2.zero, Vector2.zero);
        SetImage(background, SpBarBg, BarBg, false);
        Stretch(area, Vector2.zero, Vector2.zero);
        if (FitFill(slider, fill)) SetImage(fill, SpRed, Color.white, false);

        var bb = HudLayoutRule.BossBar;
        Anchor(frame, new Vector2(bb.AnchorX, bb.AnchorY), new Vector2(bb.PivotX, bb.PivotY), new Vector2(bb.X, bb.Y + 3f), new Vector2(bb.W + 6f, bb.H + 6f));
        SetImage(frame, SpFrame, Color.white, false);

        var ornament = Child(rootRt, "HudBossOrnament", typeof(Image));
        if (ornament == null || Img(ornament) == null) return;
        SetBox(ornament, HudLayoutRule.BossOrnament);
        SetImage(ornament, SpOrnament, Color.white, preserveAspect: true);
        ornament.SetSiblingIndex(frame.GetSiblingIndex() + 1);

        var name = Child(rootRt, BossHealthUI.BossNameObjectName, typeof(TextMeshProUGUI));
        var nameTmp = name != null ? Tmp(name) : null;
        if (nameTmp == null) return;
        SetBox(name, HudLayoutRule.BossName);
        SetText(nameTmp, 24f, TextAlignmentOptions.Center, Cream);

        Anchor(group, new Vector2(bb.AnchorX, bb.AnchorY), new Vector2(bb.PivotX, bb.PivotY), new Vector2(bb.X, bb.Y), new Vector2(bb.W, bb.H));
        group.SetAsLastSibling();
        BossNumber(group, "HP_Max", HudLayoutRule.BossMax, TextAlignmentOptions.Left);            // ①-2 — "/" 바로 뒤에 붙임
        BossNumber(group, "HP_Divider", HudLayoutRule.BossDivider, TextAlignmentOptions.Center);
        BossNumber(group, "HP_Current", HudLayoutRule.BossCurrent, TextAlignmentOptions.Right);

        // 아이콘은 그림을 그대로 두고 자리만 막대 왼쪽 끝으로
        SetBox(icon, HudLayoutRule.BossIcon);
        var img = icon.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    private static void BossNumber(RectTransform group, string name, HudLayoutRule.Box box, TextAlignmentOptions align)
    {
        var t = NeedChild(group, name);
        var tmp = t != null ? Tmp(t) : null;
        if (tmp == null) return;
        SetBox(t, box);   // 자리 = 배치 규칙 표 (HP_Text_Group 은 보스 막대와 같은 사각형) — L2 ①-2
        SetText(tmp, 17f, align, Color.white);
    }

    // ── 도움 함수 ──
    /// 프리팹을 열어 고치고, 고친 자리 목록을 뿌리의 HudLayoutFit 에 적은 뒤 저장한다. 단계: 연결 표 → 열기 → 고치기 → 배치 목록 → 저장 → 닫기 → 저장 뒤 연결 확인.
    ///   저장 전 단계의 실패 · 예외 · 못 찾은 칸 → 저장하지 않음 (SaveFailed — "그 프리팹은 바뀌지 않음").
    ///   저장 호출 자체의 예외 → SaveUnknown ("저장 여부 미확인 — git status"). 닫기 예외 → CleanupFailed.
    ///   저장 성공 뒤 연결 표를 못 만들거나 id · 경로 · 형식이 바뀜 → VerifyFailed ("저장됨 — git 으로 되돌릴 것").
    ///   어느 경우든 다음 프리팹 처리와 마지막 보고는 계속한다. 같은 이름 SkillSlotBg 다섯은 아이콘 자식 이름으로 구별.
    /// layoutFit = 바꾼 자리를 뿌리의 HudLayoutFit 목록에 적어 실행 중에 다시 넣음 (기본 — 메뉴 1 · 3). 글만 바꾸는 프리팹 (메뉴 5 의 설정) 은 false —
    /// 뿌리에 HudLayoutFit 을 더하지 않음 (game-pipeline 결정 L5-8)
    private static void EditPrefab(string path, System.Action<GameObject> edit, bool layoutFit = true)
    {
        Dictionary<long, string> before;
        string why;
        bool snapOk;
        try { snapOk = Snapshot(path, out before, out why); }
        catch (System.Exception e) { snapOk = false; before = null; why = "예외 — " + e.Message; }
        if (!snapOk)
        {
            SaveFailed.Add($"{path} (저장 전 연결 표를 못 만듦 — {why} · 고치지 않음)");
            return;
        }

        int missingBefore = Missing.Count;
        GameObject root;
        try { root = PrefabUtility.LoadPrefabContents(path); }
        catch (System.Exception e)
        {
            SaveFailed.Add($"{path} (열기 실패 — {e.Message} · 고치지 않음)");
            return;
        }

        string stage = "고치기";
        bool saved = false;
        try
        {
            _recorded = layoutFit ? new List<HudLayoutFit.Entry>() : null;
            edit(root);
            if (layoutFit)
            {
                stage = "배치 목록";
                var fit = root.GetComponent<HudLayoutFit>();
                if (fit == null) fit = root.AddComponent<HudLayoutFit>();
                fit.entries = new List<HudLayoutFit.Entry>(_recorded);
                fit.Apply();
            }
            if (Missing.Count > missingBefore)
            {
                SaveFailed.Add(path + " (못 찾은 칸이 있어 저장하지 않음)");
            }
            else
            {
                stage = "저장";
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok) SaveUnknown.Add($"{path} (저장 실패 — 저장 여부 미확인 · git status 로 보고 바뀌었으면 git 으로 되돌릴 것)"); else saved = true;
            }
        }
        catch (System.Exception e)
        {
            if (stage == "저장") SaveUnknown.Add($"{path} (저장 중 예외 — {e.Message} · 저장 여부 미확인 — git status 로 보고 바뀌었으면 git 으로 되돌릴 것)");
            else SaveFailed.Add($"{path} ({stage} 중 예외 — {e.Message} · 저장하지 않음)");
        }
        finally
        {
            _recorded = null;
            try { PrefabUtility.UnloadPrefabContents(root); }
            catch (System.Exception e) { CleanupFailed.Add($"{path} (닫기 예외 — {e.Message})"); }
        }
        if (!saved) return;

        // 저장 뒤 확인 — 연결 표 만들기부터 비교 · 결과 적기까지 한 범위 (이 단계의 예외는 저장된 뒤라 VerifyFailed)
        try
        {
            if (!Snapshot(path, out var after, out string whyAfter))
            {
                VerifyFailed.Add($"{path} (저장됨 · 저장 뒤 연결 표를 못 만듦 — {whyAfter} · git 으로 되돌릴 것)");
                return;
            }
            var changed = new List<string>();
            foreach (var kv in before)
                if (!after.TryGetValue(kv.Key, out var now) || now != kv.Value)
                    changed.Add($"{kv.Key} {kv.Value} → {(now ?? "없음")}");
            if (changed.Count > 0)
                VerifyFailed.Add($"{path} (저장됨 · 연결이 바뀜 {changed.Count}개 — git 으로 되돌릴 것: " + string.Join(" | ", changed.Take(5)) + ")");
            else
                Debug.Log($"[HudLook] {path} 저장 뒤 연결 확인 — 옛 오브젝트 · 부품 {before.Count}개 모두 같은 id · 경로 · 형식");
        }
        catch (System.Exception e)
        {
            VerifyFailed.Add($"{path} (저장됨 · 저장 뒤 확인 중 예외 — {e.Message} · git 으로 되돌릴 것)");
        }
    }

    /// 프리팹 안 모든 오브젝트 · 부품의 파일 안 id → "경로 · 형식". 하나라도 못 읽으면 false (why 에 까닭)
    private static bool Snapshot(string path, out Dictionary<long, string> map, out string why)
    {
        map = new Dictionary<long, string>();
        why = "";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { why = "프리팹을 못 읽음"; return false; }
        foreach (var tr in asset.GetComponentsInChildren<Transform>(true))
        {
            string where = PathOf(tr);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(tr.gameObject, out string _, out long goId)) { why = where + " 오브젝트 id"; return false; }
            map[goId] = where + " · GameObject";
            foreach (var c in tr.GetComponents<Component>())
            {
                if (c == null) { why = where + " 에 빈 부품 (스크립트 없음)"; return false; }
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long id)) { why = where + " · " + c.GetType().Name + " id"; return false; }
                map[id] = where + " · " + c.GetType().Name;
            }
        }
        return true;
    }

    private static string PathOf(Transform tr)
    {
        var parts = new List<string>();
        for (var t = tr; t != null; t = t.parent)
            parts.Insert(0, t.name == "SkillSlotBg" ? t.name + "[" + IconNameOf(t) + "]" : t.name);
        return string.Join("/", parts);
    }

    /// 칸 바탕의 아이콘 자식 이름 ("Skill_Q Img" …) — 메뉴가 더하는 HudRing 같은 자식과 차례에 상관없이
    private static string IconNameOf(Transform slot)
    {
        foreach (Transform c in slot)
            if (c.name.EndsWith(" Img")) return c.name;
        return "?";
    }

    /// 스킬 · 회피 · 물약 칸의 아이콘 — 표의 경로대로: 회피 = 뿌리/Roll Bg/Roll Img · 물약 = 뿌리/PosionBg/Posion Img ·
    /// 스킬 = 뿌리 바로 아래 SkillSlotBg 중 그 아이콘을 바로 아래 자식으로 가진 칸. 없으면 Missing 에
    private static RectTransform SlotIcon(RectTransform root, string id, string iconName)
    {
        if (id == "Roll" || id == "Potion")
        {
            var bg = NeedChild(root, id == "Roll" ? "Roll Bg" : "PosionBg");
            return bg != null ? NeedChild(bg, iconName) : null;
        }
        foreach (Transform c in root)
            if (c.name == "SkillSlotBg")
                foreach (Transform k in c)
                    if (k.name == iconName) return AsRect(c) != null ? AsRect(k) : null;   // 칸 바탕 · 아이콘 모두 RectTransform 이어야 함
        Missing.Add(PathOf(root) + "/SkillSlotBg/" + iconName);
        return null;
    }

    /// 표에 Mask 로 적힌 칸 (막대 바탕 · 테두리) — 없으면 "경로 (Mask)" 를 Missing 에
    private static bool HasMask(RectTransform rt)
    {
        if (rt.GetComponent<Mask>() != null) return true;
        Missing.Add(PathOf(rt) + " (Mask)");
        return false;
    }

    /// 프리팹 표에 있는 칸 — 바로 아래 자식에서 이름으로 찾고, 없으면 Missing 에
    private static RectTransform NeedChild(RectTransform parent, string name)
    {
        foreach (Transform c in parent)
            if (c.name == name) return AsRect(c);
        Missing.Add(PathOf(parent) + "/" + name);
        return null;
    }

    /// 찾은 칸이 RectTransform 인지 — 아니면 "경로 (RectTransform 이어야 함)" 을 Missing 에 (그 프리팹 · 씬은 저장하지 않음)
    private static RectTransform AsRect(Transform t)
    {
        if (t is RectTransform rt) return rt;
        Missing.Add(PathOf(t) + " (RectTransform 이어야 함)");
        return null;
    }

    /// 표에 TextMeshProUGUI 로 적힌 칸 — 없으면 "경로 (TextMeshProUGUI)" 를 Missing 에
    private static TextMeshProUGUI Tmp(RectTransform rt)
    {
        var t = rt.GetComponent<TextMeshProUGUI>();
        if (t == null) Missing.Add(PathOf(rt) + " (TextMeshProUGUI)");
        return t;
    }

    /// 표에 Image 로 적힌 칸 — 없으면 "경로 (Image)" 를 Missing 에
    private static Image Img(RectTransform rt)
    {
        var i = rt.GetComponent<Image>();
        if (i == null) Missing.Add(PathOf(rt) + " (Image)");
        return i;
    }

    private static void ClearReport()
    {
        _changed = 0; _created = 0;
        Missing.Clear(); SaveFailed.Clear(); SaveUnknown.Clear(); VerifyFailed.Clear(); CleanupFailed.Clear();
    }

    /// 마지막 보고 한 줄 — 단계별로 나눠 적음 (저장 안 함 / 저장 여부 미확인 / 저장 뒤 연결 확인 실패 / 닫기 실패)
    private static void Report(string what)
    {
        string miss = Missing.Count == 0 ? "없음" : string.Join(", ", Missing);
        string failed = SaveFailed.Count == 0 ? "" : $" · 저장 안 함 {string.Join(", ", SaveFailed)} (그 파일은 바뀌지 않음 — 프리팹 · 씬)";
        string unknown = SaveUnknown.Count == 0 ? "" : $" · 저장 여부 미확인 {string.Join(", ", SaveUnknown)}";
        string verify = VerifyFailed.Count == 0 ? "" : $" · 저장 뒤 연결 확인 실패 {string.Join(", ", VerifyFailed)}";
        string cleanup = CleanupFailed.Count == 0 ? "" : $" · 닫기 실패 {string.Join(", ", CleanupFailed)}";
        string line = $"[HudLook] {what} — 배치를 시도한 칸 {_changed} · 메모리에서 만든 오브젝트 {_created} (Child 로 만든 것만 · 저장 안 한 프리팹 · 씬 몫도 셈) · 못 찾은 칸 {miss}{failed}{unknown}{verify}{cleanup}";
        if (SaveUnknown.Count > 0 || VerifyFailed.Count > 0) Debug.LogError(line);
        else if (Missing.Count == 0 && SaveFailed.Count == 0 && CleanupFailed.Count == 0) Debug.Log(line);
        else Debug.LogWarning(line);
    }

    /// 글꼴을 메뉴 시작 때 한 번 불러온다. 못 불러오면 아무것도 고치지 않고 멈춘다 (다른 글꼴로 저장되지 않게)
    private static bool LoadFont() => LoadFontAt(FontBold, out _font);

    /// 글꼴 에셋 하나를 불러온다 (굵게 · 보통 — 메뉴 5 는 보통 글꼴에도 글자를 더함). 못 불러오면 오류 줄을 남기고 false
    private static bool LoadFontAt(string path, out TMP_FontAsset font)
    {
        string why = "없음";
        try { font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); }
        catch (System.Exception e) { font = null; why = "예외 — " + e.Message; }
        if (font != null) return true;
        Debug.LogError($"[HudLook] 글꼴을 못 불러옴: {path} ({why}) — 아무것도 고치지 않고 멈춤");
        return false;
    }

    /// 슬라이더 채움 칸 — 슬라이더의 Fill Rect 가 이 칸인지 확인하고 (아니면 false · 아무것도 안 바꿈), 위치 0 · 크기 0 · 배율 1 · 회전 없음 (길이는 슬라이더가 기준점으로 정함)
    private static bool FillLinked(RectTransform slider, RectTransform fill)
    {
        var s = slider.GetComponent<Slider>();
        if (s == null) { Missing.Add(PathOf(slider) + " (Slider)"); return false; }   // 부품이 없음 — 저장하지 않게 됨 (EditPrefab)
        if (s.fillRect == fill) return true;
        Missing.Add(PathOf(slider) + " (Slider 의 Fill Rect 가 " + PathOf(fill) + " 이 아님)");
        return false;
    }

    private static bool FitFill(RectTransform slider, RectTransform fill)
    {
        if (!FillLinked(slider, fill)) return false;   // Fill 은 건드리지 않음
        fill.anchoredPosition = Vector2.zero;
        fill.sizeDelta = Vector2.zero;
        fill.localScale = Vector3.one;
        fill.localRotation = Quaternion.identity;
        _changed++;
        return true;
    }

    /// 바로 아래 자식을 이름으로 찾고, 없으면 만든다 (다시 눌러도 하나)
    private static RectTransform Child(RectTransform parent, string name, System.Type component)
    {
        foreach (Transform c in parent)
            if (c.name == name) return AsRect(c);   // 형식이 다르면 null — 부르는 쪽이 멈춤
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), component);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        _created++;
        return (RectTransform)go.transform;
    }

    private static void SetBox(RectTransform rt, HudLayoutRule.Box box)
    {
        Anchor(rt, new Vector2(box.AnchorX, box.AnchorY), new Vector2(box.PivotX, box.PivotY), new Vector2(box.X, box.Y), new Vector2(box.W, box.H));
    }

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
        _changed++;
        _recorded?.Add(new HudLayoutFit.Entry { target = rt, stretch = false, anchor = anchor, pivot = pivot, position = pos, size = size });
    }

    /// 부모를 가득 채움 (offsetMin = 왼쪽 아래 여백, offsetMax = 오른쪽 위 여백 — 음수면 안으로)
    private static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
        _changed++;
        _recorded?.Add(new HudLayoutFit.Entry { target = rt, stretch = true, position = offsetMin, size = offsetMax });
    }

    private static void SetImage(RectTransform rt, string spritePath, Color color, bool preserveAspect)
    {
        var img = rt.GetComponent<Image>();
        if (img == null) { Missing.Add(rt.name + " (Image)"); return; }
        if (spritePath != null)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null) { Missing.Add(spritePath); return; }
            img.sprite = sprite;
            img.type = Image.Type.Simple;
        }
        img.color = color;
        img.preserveAspect = preserveAspect;
        img.raycastTarget = false;   // HUD 는 눌리지 않음
    }

    private static void SetText(TextMeshProUGUI text, float size, TextAlignmentOptions align, Color? color)
    {
        if (text == null) { Missing.Add("TextMeshProUGUI 없음"); return; }
        text.font = _font;   // LoadFont 가 메뉴 시작 때 불러 둠 (못 불러오면 메뉴가 아무것도 고치지 않고 멈춤)
        text.enableAutoSizing = false;
        text.margin = Vector4.zero;   // 프리팹에 남은 여백 (보스 숫자는 오른쪽 125 남짓) 이 새 칸보다 커서 글이 밀리지 않게
        text.fontSize = size;
        text.alignment = align;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        if (color.HasValue) text.color = color.Value;
        text.raycastTarget = false;
    }
}
