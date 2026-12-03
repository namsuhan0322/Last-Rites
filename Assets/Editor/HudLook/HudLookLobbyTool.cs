using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// [역할] 메뉴 "SuHan/HudLook/5 설정 · 로비 글 · 키 표시":
///        ① 글꼴 둘(HeirofLightBold SDF · HeirofLightRegular SDF)에 없는 글자(ScreenLookRule.RequiredBoldText · RequiredRegularText)를 더하고
///        ② 설정 프리팹(SettingPanel — 메인 메뉴 · 로비가 함께 씀)의 글만 한글로 — 제목 "설정" · 탭 "그래픽 · 조작 키 · 사운드" ·
///           조작 키 줄 12 의 왼쪽 글 = keyName (Q · W · E = 무기 스킬 1 · 2 · 3). 자리는 그대로
///        ③ 로비 씬(LobbyScene)을 직접 열어 — 판 셋(상점 · 대장간 · 맵 이동) 아래 줄 = 오른쪽 끝에서 [Esc] 뒤로가기 → 74 → [Enter] 확인
///           (키 그림 높이 100 · 16 · 굵게 46 · 크림색) · 팝업 다섯(가공 · AI 해금 · 속성 부여 · 강화 결과 · 탑) = 가운데 [Esc] 닫기 하나
///           (Enter 표시는 끔 — 팝업이 열려 있을 때 매니저가 직접 처리하는 키는 Esc · 사용자 결정 L5-3 에 따라 [Esc] 닫기만 표시) ·
///           강화 확률 글 칸 = 화살표 축 가운데 1200 x 90 · 한 줄
/// [이유] 실제 게임의 로비 키 표시는 LobbyScene 에 있다 — 프리팹(LobbyCanvas)의 패드 표시 줄은 씬이 지우고(대장간 · 맵 이동 · 팝업 넷) 씬에 새 줄을 더했고,
///        상점 줄만 프리팹 줄을 씬이 덮어씀(L5 조사). 그래서 프리팹이 아니라 씬을 고친다 — L4 메뉴 4 와 같은 길(EditScene: 하이어라키에 있으면 멈춤 ·
///        고치기 전에 모두 확인 · 하나라도 못 찾으면 저장 없이 닫음). 상점 줄 · 강화 확률은 LobbyCanvas 인스턴스의 오브젝트라 바꾼 값을 덮어쓰기로 적는다.
///        멈춤은 파일마다 따로 — 설정 프리팹이 멈춰도 로비 씬은 제 확인대로 저장될 수 있다(보고 한 줄에 파일마다 적힘).
///        실행 중 코드가 가리키는 칸(탑 팝업 글 둘 — TowerLobbyManager · 강화 확률 — EnhancementUIManager)은 찾은 칸과 같은지까지 본다.
///        다시 눌러도 같은 결과 · 되돌리기는 git.
/// [근거] game-pipeline 결정 L5-1 (설정 + 로비 — 사용자 "ab 같이") · L5-2 (판 · 배치 그대로 + 글 · 표시 · 정렬 — 사용자 "A") ·
///        L5-3 (로비 씬 키 표시까지 — 사용자 "B") · L5-4 ~ L5-7 (글 · 표시 · 팝업 · 강화 확률 숫자 — Claude 제안) · L5-8 (길 — Claude 제안) ·
///        L5-9 (글꼴 글자 더하기 — Claude 제안)
/// </summary>
public static partial class HudLookPrefabTool
{
    public const string SettingPanelPrefab = "Assets/Prefabs/UI/SettingPanel.prefab";
    public const string LobbyScene = "Assets/Scenes/LobbyScene.unity";
    public const string LobbyCanvasPrefab = "Assets/Prefabs/UI/LobbyCanvas.prefab";
    private const string FontRegular = "Assets/Fonts/HeirofLightRegular SDF.asset";               // 키 줄 왼쪽 글 · 그래픽 값 (L5 조사 — 없는 글자 "켜 · 끄")
    private const string SpEnterKey = Gui + "controller icons/keyboard_mouse/Enter_1.png";      // 가로 키 299 x 126 (씬 표시가 이미 쓰는 그림)
    private const string SpEscKey = Gui + "controller icons/keyboard_mouse/Esc.png";            // 129 x 126

    private static readonly string[] SettingTabNames = { "GamePlay Tap", "Key Bindings Tap", "Audio Tap " };   // ScreenLookRule.SettingTabLabels 차례 (Audio 는 이름 끝 빈칸 — 프리팹 그대로)
    private static readonly string[] KeyRowNames = { "ESC", "Q", "W", "E", "R", "V", "F1", "Mouse Left Click", "Mouse Right Click", "SpaceBar", "Save", "Reset" };   // ScreenLookRule.KeyRowLabels 차례
    private static readonly string[] LobbyPanelNames = { "Shop_Panel", "Blacksmith_Panel", "Map2Map_Panel" };
    private static readonly string[] LobbyPopupNames = { "Popup Panel", "ShopPopup Panel", "InfusionPopup Panel", "Enhancement Result Popup", "Tower Popup" };

    // 상점 줄 · 강화 확률의 LobbyCanvas.prefab 원본 id (메인이 프리팹 YAML 에서 읽음 — 일감 근거의 표) — RT = RectTransform
    private const long SrcShopBar = 758614039054125665;              // Shop_Panel/Controller_Button RT
    private const long SrcShopConfirm = 5617301806200291558;         // …/Confirm button RT
    private const long SrcShopConfirmIcon = 4922785852877847162;     // …/Confirm button/Image RT
    private const long SrcShopConfirmImg = 2125206597508821020;      // …/Confirm button/Image Image
    private const long SrcShopConfirmText = 4151453018486026041;     // …/Confirm button/Text (TMP) RT
    private const long SrcShopConfirmTmp = 8245888866336005551;      // …/Confirm button/Text (TMP) TextMeshProUGUI
    private const long SrcShopBack = 3385838972978751950;            // …/Back button RT
    private const long SrcShopBackIcon = 4972864207389160657;        // …/Back button/Image RT
    private const long SrcShopBackImg = 5958880132100120211;         // …/Back button/Image Image
    private const long SrcShopBackText = 4391369419901769587;        // …/Back button/Text (TMP) RT
    private const long SrcShopBackTmp = 4199224965836395887;         // …/Back button/Text (TMP) TextMeshProUGUI
    private const long SrcChance = 9052536066314772772;              // Blacksmith_Panel/Enhancement/Side/Enhancement Probability Text RT
    private const long SrcChanceTmp = 4554136087058976743;           // 같은 칸 TextMeshProUGUI

    /// 씬 부품이 LobbyCanvas.prefab 의 원본 id expected 에 대응하는지 — 아니면 못 찾은 칸에 (그 씬은 저장하지 않음)
    private static void SourceIs(Component part, long expected)
    {
        var src = PrefabUtility.GetCorrespondingObjectFromSource(part);
        if (src != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(src, out string guid, out long id)
            && AssetDatabase.GUIDToAssetPath(guid) == LobbyCanvasPrefab && id == expected) return;
        Missing.Add($"{PathOf(part.transform)} · {part.GetType().Name} (LobbyCanvas.prefab 원본 id {expected} 에 대응하지 않음)");
    }

    /// 표시 하나 (Confirm button · Back button) 의 칸 — 표시 칸 · 키 그림 · 글 칸 · 글
    private sealed class HintParts
    {
        public RectTransform Btn, Icon, Text;
        public Image IconImg;
        public TextMeshProUGUI Tmp;
    }

    [MenuItem("SuHan/HudLook/5 설정 · 로비 글 · 키 표시")]
    public static void ApplySettingLobby()
    {
        ClearReport();
        // 글꼴 둘 — 굵게 · 보통을 불러온 뒤 굵게 다음 보통에 글자 확인 · 더함. 하나라도 못 불러오거나 못 더하면 (예외 포함) 설정 프리팹 · 로비 씬은
        // 시작하지 않고, 못 불러온 경로는 못 찾은 칸에 · 그 앞에 저장한 글꼴은 보고 한 줄에 적음 (메뉴 1 ~ 4 의 LoadFont 는 그대로)
        var added = new List<string>();     // 이번에 글자를 더해 저장한 글꼴 (디스크와 같음을 본 뒤)
        var flushed = new List<string>();   // 글자는 다 있었지만 앞선 바뀜이 남아 있어 저장한 글꼴 (디스크와 같음을 본 뒤)
        bool fontsOk;
        try
        {
            fontsOk = LoadFontOrMissing(FontBold, out _font) & LoadFontOrMissing(FontRegular, out var regular)
                      && GlyphsOnDisk(_font, FontBold, ScreenLookRule.RequiredBoldText, added, flushed)
                      && GlyphsOnDisk(regular, FontRegular, ScreenLookRule.RequiredRegularText, added, flushed);
        }
        catch (System.Exception e)
        {
            fontsOk = false;
            Missing.Add($"글꼴 단계 예외 (불러오기 — 글자 확인 · 저장 예외는 글꼴 경로와 함께 따로 적힘) — {e.Message} (보고 목록에 없는 글꼴은 git status 로 확인)");
        }
        if (!fontsOk)
        {
            Report($"5 설정 · 로비 (글꼴 단계가 실패해 설정 프리팹 · 로비 씬 편집은 시작하지 않음 · 그 앞에 저장한 글꼴 — {FontsLine(added, flushed)} · git 으로 되돌릴 수 있음)");
            return;
        }
        try { EditPrefab(SettingPanelPrefab, ApplySetting, layoutFit: false); }   // 글만 바꿈 — 뿌리에 HudLayoutFit 을 더하지 않음
        catch (System.Exception e) { SaveFailed.Add($"{SettingPanelPrefab} (처리 중 예외 — {e.Message})"); }   // 로비 씬 · 보고는 계속
        EditScene(LobbyScene, ApplyLobby);
        Report($"5 설정 · 로비 — 글꼴: {FontsLine(added, flushed)} · {SettingPanelPrefab}: {FileStatus(SettingPanelPrefab)} · {LobbyScene}: {FileStatus(LobbyScene)}");
    }

    /// 글꼴 보고 — 이번에 글자를 더해 저장한 것과 앞선 바뀜을 저장한 것을 나눠 적음 (저장 여부 미확인은 둘 다 아니고 못 찾은 칸에)
    private static string FontsLine(List<string> added, List<string> flushed)
    {
        string a = added.Count == 0 ? "글자를 더해 저장한 글꼴 없음" : "글자를 더해 저장 " + string.Join(", ", added);
        return flushed.Count == 0 ? a : a + " · 앞선 바뀜을 저장 " + string.Join(", ", flushed);
    }

    /// 파일 하나의 결과 — EditPrefab · EditScene 이 그 경로로 시작하는 줄을 적는 목록에서 찾음 (없으면 저장함)
    private static string FileStatus(string path)
    {
        if (SaveUnknown.Any(s => s.StartsWith(path))) return "저장 여부 미확인";
        if (VerifyFailed.Any(s => s.StartsWith(path))) return "저장됨 · 저장 뒤 연결 확인 실패";
        if (SaveFailed.Any(s => s.StartsWith(path))) return "저장 안 함";
        return "저장함";
    }

    // ── 설정 ──
    // 표의 경로: 뿌리 SettingPanel / TabMenu / left side / Text (TMP) (제목) · TabMenu / Middle / Menu / <탭 셋> (TextMeshProUGUI 가 탭 오브젝트에 바로) ·
    //           KeyBinding / Main / ScrollRect / VeiwPort / Content / <키 줄 12> (KeyOptionItem) / Text (TMP) (왼쪽 글)
    // 고치기 전에 모두 확인하고, 하나라도 못 찾으면 아무것도 고치지 않음 (EditPrefab 이 저장하지 않음)
    private static void ApplySetting(GameObject root)
    {
        int before = Missing.Count;
        var rt = AsRect(root.transform);
        if (rt == null) return;
        var titleRt = OnlyPath(rt, "TabMenu", "left side", "Text (TMP)");
        var menu = OnlyPath(rt, "TabMenu", "Middle", "Menu");
        var content = OnlyPath(rt, "KeyBinding", "Main", "ScrollRect", "VeiwPort", "Content");
        if (titleRt == null || menu == null || content == null) return;
        var title = Tmp(titleRt);
        var tabs = new List<TextMeshProUGUI>();
        foreach (var name in SettingTabNames)
        {
            var tab = OnlyChild(menu, name);
            var tmp = tab != null ? Tmp(tab) : null;
            if (tmp == null) return;
            tabs.Add(tmp);
        }
        var rows = new List<(KeyOptionItem item, TextMeshProUGUI label)>();
        foreach (var name in KeyRowNames)
        {
            var row = OnlyChild(content, name);
            if (row == null) return;
            var item = row.GetComponent<KeyOptionItem>();
            if (item == null) Missing.Add(PathOf(row) + " (KeyOptionItem)");
            var labelRt = OnlyChild(row, "Text (TMP)");
            var label = labelRt != null ? Tmp(labelRt) : null;
            if (item == null || label == null) return;
            rows.Add((item, label));
        }
        if (title == null || Missing.Count > before) return;

        title.text = ScreenLookRule.SettingTitle;
        for (int i = 0; i < tabs.Count; i++) tabs[i].text = ScreenLookRule.SettingTabLabels[i];
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].label.text = ScreenLookRule.KeyRowLabels[i];   // 왼쪽 글 = 오른쪽 설명 칸 제목 (keyName) 과 같은 말
            rows[i].item.keyName = ScreenLookRule.KeyRowLabels[i];
        }
        _changed += 1 + tabs.Count + rows.Count;
    }

    // ── 로비 ──
    // 표의 경로: 씬 뿌리 LobbyCanvas (Canvas · LobbyCanvas 프리팹 인스턴스) / <판 셋> / Controller_Button · / <팝업 다섯> / Main / Controller_Button
    //           — 줄마다 바로 아래 Confirm button · Back button, 그 아래 Image (Image) · Text (TMP) (TextMeshProUGUI) ·
    //           LobbyCanvas / Blacksmith_Panel / Enhancement / Side / Enhancement Probability Text (강화 확률) ·
    //           씬 뿌리 TowerLobbyManager (TowerLobbyManager) · EnhancementUIManager (EnhancementUIManager)
    // 상점 줄만 프리팹의 오브젝트 (씬이 덮어씀) · 나머지 일곱 줄은 씬이 더한 오브젝트 (프리팹 줄은 씬에서 지워짐) — 다르면 멈춤.
    // 고치기 전에 모두 확인하고, 하나라도 못 찾으면 아무것도 고치지 않음 (EditScene 이 저장 없이 닫음)
    private static void ApplyLobby(Scene scene)
    {
        int before = Missing.Count;
        var roots = scene.GetRootGameObjects();
        var canvasRoots = roots.Where(g => g.name == "LobbyCanvas").ToList();
        if (canvasRoots.Count != 1 || canvasRoots[0].GetComponent<Canvas>() == null
            || !PrefabUtility.IsOutermostPrefabInstanceRoot(canvasRoots[0])
            || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(canvasRoots[0]) != LobbyCanvasPrefab)
        {
            Missing.Add($"{LobbyScene} 의 뿌리 LobbyCanvas (Canvas · {LobbyCanvasPrefab} 인스턴스) — 이름이 맞는 뿌리 {canvasRoots.Count}개");
            return;
        }
        var canvas = AsRect(canvasRoots[0].transform);
        var tower = OnlyRoot<TowerLobbyManager>(roots, "TowerLobbyManager");
        var enhance = OnlyRoot<EnhancementUIManager>(roots, "EnhancementUIManager");
        if (canvas == null || tower == null || enhance == null) return;

        var bars = new List<(RectTransform bar, HintParts confirm, HintParts back, bool popup)>();
        foreach (var (owner, popup) in LobbyPanelNames.Select(n => (n, false)).Concat(LobbyPopupNames.Select(n => (n, true))))
        {
            var bar = popup ? OnlyPath(canvas, owner, "Main", "Controller_Button") : OnlyPath(canvas, owner, "Controller_Button");
            if (bar == null) return;
            var confirm = FindHint(bar, "Confirm button");
            var back = FindHint(bar, "Back button");
            if (confirm == null || back == null) return;
            bool fromPrefab = PrefabUtility.GetCorrespondingObjectFromSource(bar.gameObject) != null;
            if (fromPrefab != (owner == "Shop_Panel"))
            {
                Missing.Add(PathOf(bar) + (fromPrefab ? " (프리팹 줄 — 씬이 더한 줄이어야 함)" : " (씬이 더한 줄 — 프리팹 줄이어야 함)"));
                return;
            }
            bars.Add((bar, confirm, back, popup));
        }
        var towerBar = bars[bars.Count - 1];   // 탑 팝업 (LobbyPopupNames 끝)
        if (tower.confirmBtnText != towerBar.confirm.Tmp || tower.cancelBtnText != towerBar.back.Tmp)
            Missing.Add("TowerLobbyManager.confirmBtnText · cancelBtnText 가 " + PathOf(towerBar.bar) + " 의 Confirm · Back 글이 아님");
        var chance = OnlyPath(canvas, "Blacksmith_Panel", "Enhancement", "Side", "Enhancement Probability Text");
        var chanceTmp = chance != null ? Tmp(chance) : null;
        if (chanceTmp == null) return;
        if (enhance.probText != chanceTmp) Missing.Add("EnhancementUIManager.probText 가 " + PathOf(chance) + " 가 아님");
        // 상점 줄 · 강화 확률은 LobbyCanvas.prefab 의 그 원본 칸에 대응해야 함 (같은 이름의 씬 오브젝트로 바뀌었으면 멈춤 — 일감 표의 원본 id)
        var shop = bars[0];   // LobbyPanelNames 첫째 = Shop_Panel
        SourceIs(shop.bar, SrcShopBar);
        SourceIs(shop.confirm.Btn, SrcShopConfirm);
        SourceIs(shop.confirm.Icon, SrcShopConfirmIcon);
        SourceIs(shop.confirm.IconImg, SrcShopConfirmImg);
        SourceIs(shop.confirm.Text, SrcShopConfirmText);
        SourceIs(shop.confirm.Tmp, SrcShopConfirmTmp);
        SourceIs(shop.back.Btn, SrcShopBack);
        SourceIs(shop.back.Icon, SrcShopBackIcon);
        SourceIs(shop.back.IconImg, SrcShopBackImg);
        SourceIs(shop.back.Text, SrcShopBackText);
        SourceIs(shop.back.Tmp, SrcShopBackTmp);
        SourceIs(chance, SrcChance);
        SourceIs(chanceTmp, SrcChanceTmp);
        foreach (var sp in new[] { SpEnterKey, SpEscKey })   // 키 그림 — 없으면 이 씬은 고치지 않음
            if (AssetDatabase.LoadAssetAtPath<Sprite>(sp) == null) Missing.Add(sp);
        if (Missing.Count > before) return;

        foreach (var it in bars)
        {
            it.back.Btn.gameObject.SetActive(true);   // 뒤로가기 · 닫기 표시는 늘 보임 (끝난 기준 — 지금도 켜짐)
            if (!it.popup)
            {
                it.confirm.Btn.gameObject.SetActive(true);   // 판 아래 줄은 [Enter] 확인 · [Esc] 뒤로가기 둘 다 보임 (지금도 켜짐)
                SetBox(it.bar, ScreenLookRule.HintBar);   // 옛 자리 그대로 (판 오른쪽 아래) — 씬 줄의 소수 자리를 맞춤
                Hint(it.confirm, ScreenLookRule.HintConfirmBox, SpEnterKey, ScreenLookRule.HintEnterIconWidth, ScreenLookRule.HintConfirm);
                Hint(it.back, ScreenLookRule.HintBackBox, SpEscKey, ScreenLookRule.HintEscIconWidth, ScreenLookRule.HintBack);
            }
            else
            {
                SetBox(it.bar, ScreenLookRule.PopupHintBar);   // 팝업 가운데 축 · 옛 높이
                it.bar.localScale = Vector3.one * ScreenLookRule.PopupHintScale;
                it.confirm.Btn.gameObject.SetActive(false);    // 팝업 표시는 [Esc] 닫기만 (L5-3 · L5-6) — 오브젝트는 그대로 두고 끔 (탑 매니저가 그 글을 바꿔도 안 보임)
                Hint(it.back, ScreenLookRule.PopupHintClose, SpEscKey, ScreenLookRule.HintEscIconWidth, ScreenLookRule.HintClose);
            }
            RecordOverrides(new Object[] { it.bar }.Concat(PartsOf(it.confirm)).Concat(PartsOf(it.back)).ToArray());
        }
        SetBox(chance, ScreenLookRule.EnhanceChance);   // 화살표 축 가운데 · 1200 x 90 (글 크기 · 글꼴 · 맞춤은 그대로)
        chanceTmp.margin = Vector4.zero;   // 옛 오른쪽 여백 −382 (200 칸을 오른쪽으로 넓혀 글을 가운데 가까이 두던 값) — 남으면 새 칸에서 글이 오른쪽으로 191 밀림
        chanceTmp.textWrappingMode = TextWrappingModes.NoWrap;
        chanceTmp.overflowMode = TextOverflowModes.Overflow;
        RecordOverrides(chance, chanceTmp);
    }

    /// 표시 하나 — 칸 · 키 그림 (높이 100 · 그림 비율) · 글 (굵게 46 · 왼쪽 맞춤 · 크림색 · 그림 뒤 16)
    private static void Hint(HintParts h, HudLayoutRule.Box box, string sprite, float iconWidth, string label)
    {
        SetBox(h.Btn, box);
        SetBox(h.Icon, ScreenLookRule.HintIcon(iconWidth));
        SetImage(h.Icon, sprite, Color.white, preserveAspect: false);   // 칸이 그림 비율 그대로 (237 x 100 · 102 x 100)
        SetBox(h.Text, ScreenLookRule.HintText(iconWidth, label));
        SetText(h.Tmp, ScreenLookRule.HintFontSize, TextAlignmentOptions.Left, Cream);
        h.Tmp.characterSpacing = 0f;
        h.Tmp.text = label;
    }

    /// 표시 하나 (줄 바로 아래 name) — 바로 아래 Image (Image) · Text (TMP) (TextMeshProUGUI) 가 하나씩. 못 찾으면 null (Missing 에 적힘)
    private static HintParts FindHint(RectTransform bar, string name)
    {
        var btn = OnlyChild(bar, name);
        if (btn == null) return null;
        var icon = OnlyChild(btn, "Image");
        var text = OnlyChild(btn, "Text (TMP)");
        if (icon == null || text == null) return null;
        var img = Img(icon);
        var tmp = Tmp(text);
        if (img == null || tmp == null) return null;
        return new HintParts { Btn = btn, Icon = icon, Text = text, IconImg = img, Tmp = tmp };
    }

    /// 표시 하나에서 값을 바꾸는 것 여섯 (오브젝트 켜짐 · 칸 · 그림 칸 · 그림 · 글 칸 · 글)
    private static Object[] PartsOf(HintParts h) => new Object[] { h.Btn.gameObject, h.Btn, h.Icon, h.IconImg, h.Text, h.Tmp };

    /// 프리팹 인스턴스의 오브젝트 (상점 줄 · 강화 확률) 를 스크립트로 바꾼 값은 덮어쓰기로 적어야 씬에 남는다 — 씬이 더한 오브젝트는 적을 것 없음
    private static void RecordOverrides(params Object[] parts)
    {
        foreach (var o in parts)
            if (o != null && PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }

    /// 글꼴 하나 — 글자를 확인 · 더하고 (EnsureGlyphsIn), 글꼴이 메모리에서만 바뀐 채 남아 있으면 (앞서 누른 메뉴 5 의 저장이 예외로 끊긴 뒤 다시 누름 —
    /// 글자표에는 새 글자가 있어 EnsureGlyphsIn 은 저장 없이 true) 다시 저장해 디스크와 같게 한 뒤에만 true. 저장 뒤에도 바뀐 채면 못 찾은 칸에 적고 false
    /// (메뉴 5 만 — 메뉴 3 · 4 의 EnsureGlyphs 는 그대로)
    /// 마지막 IsDirty 가 거짓 (디스크와 같음) 임을 본 뒤에만 경로를 added (이번에 글자를 더함) 또는 flushed (글자는 다 있었고 앞선 바뀜만 저장) 에 넣는다 —
    /// 저장 뒤에도 바뀐 채거나 예외면 두 목록 어디에도 넣지 않고 "저장 여부 미확인" 만 (못 찾은 칸 · 예외 줄)
    private static bool GlyphsOnDisk(TMP_FontAsset font, string path, string text, List<string> added, List<string> flushed)
    {
        // 확인 · 더하기 · 바뀜 확인 · 다시 저장을 모두 이 글꼴의 try 안에서 — 예외는 이 경로만 "저장 여부 미확인" (앞서 확인한 글꼴의 결과는 그대로)
        try
        {
            var tried = new List<string>();   // EnsureGlyphsIn 이 글자를 더해 저장을 부른 경로
            if (!EnsureGlyphsIn(font, path, text, tried))
            {
                if (EditorUtility.IsDirty(font)) Missing.Add(path + " (글자를 다 못 더했고 메모리에서 바뀐 채 — 저장 여부 미확인 · git status 로 확인)");
                return false;
            }
            bool flush = EditorUtility.IsDirty(font);   // 앞선 바뀜 (저장이 끊긴 메뉴 · Play 중 실행 중에 더해진 글자 등) 이 남아 있음
            if (flush) AssetDatabase.SaveAssetIfDirty(font);
            if (EditorUtility.IsDirty(font))
            {
                Missing.Add(path + " (글꼴 저장을 불렀지만 바뀐 채 — 저장 여부 미확인 · git status 로 확인)");
                return false;
            }
            if (tried.Count > 0) added.Add(path);
            else if (flush) flushed.Add(path);
            return true;
        }
        catch (System.Exception e)
        {
            Missing.Add($"{path} (글자 확인 · 더하기 · 저장 중 예외 — {e.Message} · 저장 여부 미확인 — git status 로 확인)");
            return false;
        }
    }

    /// 글꼴 하나를 불러온다 — 못 불러오면 (LoadFontAt 의 오류 줄에 더해) 그 경로를 못 찾은 칸에 적음 (메뉴 5 의 마지막 보고 한 줄에 나오게)
    private static bool LoadFontOrMissing(string path, out TMP_FontAsset font)
    {
        if (LoadFontAt(path, out font)) return true;
        Missing.Add(path + " (글꼴을 못 불러옴)");
        return false;
    }

    /// 씬 뿌리 중 이름이 name 인 것이 꼭 하나이고 그 뿌리에 T 가 있을 때만 (이름으로 먼저 셈 — L4 메뉴 4 와 같은 차례)
    private static T OnlyRoot<T>(GameObject[] roots, string name) where T : Component
    {
        var hits = roots.Where(g => g.name == name).ToList();
        var c = hits.Count == 1 ? hits[0].GetComponent<T>() : null;
        if (c == null) Missing.Add($"씬 뿌리 {name} ({typeof(T).Name}) — 이름이 맞는 뿌리 {hits.Count}개");
        return c;
    }

    /// 칸을 차례로 따라감 — 단계마다 그 이름이 꼭 하나일 때만 (OnlyChild). 못 찾으면 null (Missing 에 적힘)
    private static RectTransform OnlyPath(RectTransform from, params string[] names)
    {
        var cur = from;
        foreach (var n in names)
        {
            cur = OnlyChild(cur, n);
            if (cur == null) return null;
        }
        return cur;
    }
}
