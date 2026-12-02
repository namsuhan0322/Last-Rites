using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [역할] 메뉴 "SuHan/HudLook/3 일시정지 · 클리어 새 모양":
///        ① 글꼴(HeirofLightBold SDF)에 없는 글자(ScreenLookRule.RequiredText — "클리어"의 "어")를 더해 저장하고
///        ② 일시정지 프리팹 둘(전투 Game Popup_Pause · 로비 Setting/Popup_Pause)의 있는 오브젝트는 그대로 두고 값만 바꿔 —
///           상자 · 제목 판을 끄고, 화면을 어둡게, 가운데 글자 메뉴(제목 "일시정지" · 금장식 선 · 고른 칸 빛 · 아래 "Esc 돌아가기")로 —
///        ③ 클리어 배너 프리팹(Assets/HudLook/Resources/HudClearBanner.prefab — 위 작은 줄 · "클리어" 두 겹 · 금장식 선)을 만들거나 고친다.
/// [이유] 씬 넷 · 로비 캔버스가 일시정지 프리팹 안 버튼(PopupPauseUI)을 직접 가리키므로 오브젝트를 새로 만들지 않고 이름으로 찾아 값만 고친다(L2 길).
///        클리어 패널은 씬 셋에 따로 있어 씬을 저장하지 않고 실행 중에 배너를 붙인다(HudClearBanner.ShowOn). 다시 눌러도 같은 결과 · 되돌리기는 git.
///        글자를 미리 더하는 까닭: 동적 글꼴은 없는 글자를 실행 중에 더하며 글꼴 파일을 바꾼다(L2 조사) — 메뉴에서 한 번에 더해 PC 가 커밋한다.
/// [근거] game-pipeline 결정 L3-2 (새 배치 B — 사용자 "b로 하는데") · L3-3 (클리어 글 — 사용자) · L3-4 (자리 = ScreenLookRule, Claude 제안) ·
///        L3-5 (일시정지는 메뉴 · 클리어는 Resources 배너 — Claude 제안) · L3-6 (글꼴에 "어" 더하기 — Claude 제안) ·
///        L3-10 (테스트 후 추가 — 일시정지 정렬 A: 버튼마다 같은 너비 판 · 금테 · 간격 정돈, 사용자 "A로 하자")
/// </summary>
public static partial class HudLookPrefabTool
{
    public const string GamePausePrefab = "Assets/Prefabs/UI/Game Popup_Pause.prefab";      // 전투 씬 넷 (Thema1 · Thema2 · BossRush · Tower)
    public const string LobbyPausePrefab = "Assets/Prefabs/UI/Setting/Popup_Pause.prefab";  // LobbyCanvas 안 (로비 — 로비 칸 대신 설정 칸)
    public const string ClearBannerFolder = "Assets/HudLook/Resources";
    public const string ClearBannerPrefab = ClearBannerFolder + "/" + HudClearBanner.ResourceName + ".prefab";

    private const string SpSelectedLine = Gui + "components/selected_line.png";   // 금장식 선 (일시정지 제목 아래 · 클리어 아래)
    private const string SpGlow = Gui + "components/Glow.png";                    // 고른 칸 빛 (메인 메뉴 버튼의 Selected_line 과 같은 그림)

    private static readonly Color Gold = new Color(0.933f, 0.867f, 0.51f, 1f);         // 옛 클리어 글 색 그대로 (씬 Clear Text)
    private static readonly Color GhostGold = new Color(0.933f, 0.867f, 0.51f, 0.07f);  // 옛 두 겹 글 (Clear Text (1)) 알파 그대로
    private static readonly Color Dim = new Color(0.03f, 0.03f, 0.04f, 0.75f);         // 일시정지 바탕 (옛 검정 87% → 75%)
    private static readonly Color GlowTint = new Color(1f, 1f, 1f, 0.9f);
    private static readonly Color HintColor = new Color(0.94f, 0.88f, 0.75f, 0.6f);    // 크림색 60%
    private static readonly Color PlateColor = new Color(0f, 0f, 0f, 0.55f);            // 버튼 판 (L2 막대 바탕 그림 · 검정 55%)
    private static readonly Color FrameColor = new Color(1f, 1f, 1f, 0.6f);             // 판 금테 (L2 막대 테두리 그림 · 60%)

    [MenuItem("SuHan/HudLook/3 일시정지 · 클리어 새 모양")]
    public static void ApplyScreens()
    {
        ClearReport();
        if (!LoadFont()) return;
        if (!EnsureGlyphs())
        {
            Report("3 일시정지 · 클리어 (글꼴 글자를 못 더해 아무 프리팹도 고치지 않음)");
            return;
        }
        foreach (var path in new[] { GamePausePrefab, LobbyPausePrefab })
        {
            try { EditPrefab(path, ApplyPause); }
            catch (System.Exception e) { SaveFailed.Add($"{path} (처리 중 예외 — {e.Message})"); }   // 다음 대상 · 보고는 계속
        }
        try { BuildClearBanner(); }
        catch (System.Exception e) { SaveFailed.Add($"{ClearBannerPrefab} (처리 중 예외 — {e.Message})"); }
        Report("3 일시정지 · 클리어");
    }

    /// 굵은 글꼴에 없는 글자를 더하고 저장한다. 글자표를 못 읽거나 하나라도 못 더하면 false (아무 프리팹도 고치지 않음)
    private static bool EnsureGlyphs() => EnsureGlyphsIn(_font, FontBold, ScreenLookRule.RequiredText);

    /// 글꼴 하나에 글 text 의 없는 글자를 더하고 저장한다 (메뉴 3 · 4 = 굵게 · 메뉴 5 = 굵게 + 보통). 글자표를 못 읽거나 하나라도 못 더하면 false.
    /// saved 를 주면 글자를 더해 저장한 글꼴 경로를 적는다 (메뉴 5 — 다음 글꼴이 실패할 때 이미 바뀐 파일을 보고에 적으려고)
    private static bool EnsureGlyphsIn(TMP_FontAsset font, string path, string text, List<string> saved = null)
    {
        // 글자 조회표를 먼저 만듦 — 6000.6 TMP_FontAsset.characterLookupTable 도 비어 있으면 이것을 부르지만 (HasCharacters 앞) 드러내 둠
        font.ReadFontAssetDefinition();
        bool all = font.HasCharacters(text, out List<char> missing);
        if (missing == null)
        {
            Missing.Add(path + " (글자표를 못 읽음)");
            return false;
        }
        if (all || missing.Count == 0) return true;
        string add = new string(missing.Distinct().ToArray());
        if (!font.TryAddCharacters(add, out string still) || !string.IsNullOrEmpty(still))
        {
            Missing.Add($"{path} (글자를 못 더함: {still})");
            return false;
        }
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssetIfDirty(font);
        saved?.Add(path);
        Debug.Log($"[HudLook] 글꼴에 글자를 더함: {add} ({path} — PC 커밋에 함께)");
        return true;
    }

    // ── 일시정지 ──
    // 표의 경로: Main/Bg panel · Main/Image_PopUp_Bg · Main/Image · Main/Text · Main/Buttons/<버튼 넷>/Select_Image · UnSelect_Image · Text (TMP)
    // (두 프리팹이 같은 꼴 — 로비 쪽만 Button_Lobby 대신 Button_Setting). 고치기 전에 모두 확인하고, 하나라도 못 찾으면 저장하지 않음 (EditPrefab)
    private static void ApplyPause(GameObject root)
    {
        var rootRt = (RectTransform)root.transform;
        var main = NeedChild(rootRt, "Main");
        if (main == null) return;
        var dim = NeedChild(main, "Bg panel");
        var panel = NeedChild(main, "Image_PopUp_Bg");
        var plate = NeedChild(main, "Image");
        var title = NeedChild(main, "Text");
        var buttons = NeedChild(main, "Buttons");
        if (dim == null || panel == null || plate == null || title == null || buttons == null) return;
        var dimImg = Img(dim);
        var panelImg = Img(panel);
        var plateImg = Img(plate);
        var titleTmp = Tmp(title);
        var layout = buttons.GetComponent<VerticalLayoutGroup>();
        if (layout == null) Missing.Add(PathOf(buttons) + " (VerticalLayoutGroup)");
        if (dimImg == null || panelImg == null || plateImg == null || titleTmp == null || layout == null) return;

        // 버튼 — Buttons 바로 아래 자식 중 PopupPauseUI 가 붙은 것 (씬 · 로비 캔버스가 가리키는 그 부품)
        var items = new List<(RectTransform btn, PopupPauseUI ui, Image plate, RectTransform sel, Image unselImg, RectTransform text, TextMeshProUGUI tmp)>();
        foreach (Transform c in buttons)
        {
            var ui = c.GetComponent<PopupPauseUI>();
            if (ui == null) continue;
            var btn = AsRect(c);
            if (btn == null) return;
            var btnPlate = Img(btn);   // 버튼 자기 그림 — 판으로 씀 (눌림 칸 · Button 의 targetGraphic)
            if (btnPlate == null) return;
            var sel = NeedChild(btn, "Select_Image");
            var unsel = NeedChild(btn, "UnSelect_Image");
            var text = NeedChild(btn, "Text (TMP)");
            if (sel == null || unsel == null || text == null) return;
            var selImg = Img(sel);
            var unselImg = Img(unsel);
            var tmp = Tmp(text);
            if (selImg == null || unselImg == null || tmp == null) return;
            if (ui.Select_Bg != sel.gameObject || ui.UnSelect_Bg != unsel.gameObject)
            {
                Missing.Add(PathOf(btn) + " (PopupPauseUI 의 Select_Bg · UnSelect_Bg 가 Select_Image · UnSelect_Image 가 아님)");
                return;
            }
            items.Add((btn, ui, btnPlate, sel, unselImg, text, tmp));
        }
        if (items.Count != 4)
        {
            Missing.Add($"{PathOf(buttons)} (PopupPauseUI 버튼 {items.Count}개 — 4개여야 함)");
            return;
        }
        foreach (var sp in new[] { SpSelectedLine, SpGlow, SpBarBg, SpFrame })   // 그림도 고치기 전에 확인
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(sp) != null) continue;
            Missing.Add(sp);
            return;
        }

        // Main = 가운데 1920 x 1080 · 배율 1 (옛 0.655 배율을 풀어 아래 숫자를 화면 단위로) — HudLayoutFit 목록에도 적힘
        Anchor(main, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ScreenLookRule.PauseMainWidth, ScreenLookRule.PauseMainHeight));
        SetBox(dim, ScreenLookRule.PauseDim);
        dimImg.color = Dim;            // 그림 (유니티 내장) · 눌림 막기 (raycastTarget) 는 그대로 — 뒤 게임 화면 UI 를 막음
        panelImg.enabled = false;      // 옛 상자 · 제목 판 — 오브젝트는 그대로 두고 그림만 끔
        plateImg.enabled = false;

        SetBox(title, ScreenLookRule.PauseTitleBox);
        SetText(titleTmp, 64f, TextAlignmentOptions.Center, Cream);
        titleTmp.characterSpacing = 10f;
        titleTmp.text = ScreenLookRule.PauseTitle;

        var deco = Child(main, "HudPauseLine", typeof(Image));
        if (deco == null || Img(deco) == null) return;
        SetBox(deco, ScreenLookRule.PauseLine);
        SetImage(deco, SpSelectedLine, Color.white, preserveAspect: false);
        deco.SetSiblingIndex(title.GetSiblingIndex() + 1);

        // 버튼 묶음 — 윗변 고정 · 높이 = 판 수 x 66 + 판 사이 18, 세로 줄 맞춤이 위에서부터 간격 18 로 놓음 (씬의 버튼 자리 덮어쓰기도 줄 맞춤이 다시 정함)
        SetBox(buttons, ScreenLookRule.PauseButtons(items.Count));
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = ScreenLookRule.PauseButtonGap;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var plateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpBarBg);   // 위에서 확인한 그림
        foreach (var it in items)
        {
            it.btn.sizeDelta = new Vector2(ScreenLookRule.PauseButtonWidth, ScreenLookRule.PauseButtonHeight);   // 자리는 줄 맞춤이 정함 (HudLayoutFit 목록에 넣지 않음)
            it.btn.localScale = Vector3.one;
            _changed++;
            // 판 = 버튼 자기 그림 (옛 알파 0 그림) — 눌림 칸이라 raycastTarget 은 켠 채 (SetImage 는 끄므로 쓰지 않음)
            it.plate.sprite = plateSprite;
            it.plate.type = Image.Type.Simple;
            it.plate.color = PlateColor;
            it.plate.preserveAspect = false;
            it.plate.raycastTarget = true;
            Stretch(it.sel, new Vector2(-ScreenLookRule.PauseGlowPadX, -ScreenLookRule.PauseGlowPadY), new Vector2(ScreenLookRule.PauseGlowPadX, ScreenLookRule.PauseGlowPadY));
            SetImage(it.sel, SpGlow, GlowTint, preserveAspect: false);
            it.sel.SetAsFirstSibling();    // 빛이 판 위 · 금테 · 글자 뒤
            var frame = Child(it.btn, "HudPauseFrame", typeof(Image));
            if (frame == null || Img(frame) == null) return;
            Stretch(frame, new Vector2(-ScreenLookRule.PauseFramePad, -ScreenLookRule.PauseFramePad), new Vector2(ScreenLookRule.PauseFramePad, ScreenLookRule.PauseFramePad));
            SetImage(frame, SpFrame, FrameColor, preserveAspect: false);
            frame.SetSiblingIndex(it.sel.GetSiblingIndex() + 1);
            it.unselImg.enabled = false;   // 옛 비활성 틀 — 그림만 끔 (PopupPauseUI 가 오브젝트를 켜고 끄는 것은 그대로)
            Stretch(it.text, Vector2.zero, Vector2.zero);
            it.text.SetAsLastSibling();    // 글자가 맨 위
            SetText(it.tmp, 40f, TextAlignmentOptions.Center, Cream);
            it.tmp.characterSpacing = 6f;
            it.ui.label = it.tmp;          // 고른 칸 글자는 금색 (PopupPauseUI.SetSelectedState)
            it.ui.labelNormal = Cream;
            it.ui.labelSelected = Gold;
        }

        var hint = Child(main, "HudPauseHint", typeof(TextMeshProUGUI));
        var hintTmp = hint != null ? Tmp(hint) : null;
        if (hintTmp == null) return;
        SetBox(hint, ScreenLookRule.PauseHintBox);
        SetText(hintTmp, 22f, TextAlignmentOptions.Center, HintColor);
        hintTmp.characterSpacing = 4f;
        hintTmp.text = ScreenLookRule.PauseHint;
        hint.SetAsLastSibling();
    }

    // ── 클리어 배너 ──
    /// Resources 배너 프리팹을 만들거나 (없을 때) 같은 이름 칸을 다시 써서 고친다 (다시 눌러도 같은 결과). 씬은 건드리지 않음
    private static void BuildClearBanner()
    {
        if (AssetDatabase.LoadAssetAtPath<Sprite>(SpSelectedLine) == null)
        {
            Missing.Add(SpSelectedLine);
            SaveFailed.Add(ClearBannerPrefab + " (그림이 없어 만들지 않음)");
            return;
        }
        if (!EnsureFolder(ClearBannerFolder))
        {
            SaveFailed.Add(ClearBannerPrefab + " (폴더를 못 만듦)");
            return;
        }
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(ClearBannerPrefab) != null;
        GameObject root = exists ? PrefabUtility.LoadPrefabContents(ClearBannerPrefab) : new GameObject(HudClearBanner.ResourceName, typeof(RectTransform));
        int missingBefore = Missing.Count;
        bool saved = false;
        string stage = "고치기";
        try
        {
            var rt = AsRect(root.transform);
            var sub = rt != null ? Child(rt, "Subtitle", typeof(TextMeshProUGUI)) : null;
            var ghost = rt != null ? Child(rt, "TitleGhost", typeof(TextMeshProUGUI)) : null;
            var title = rt != null ? Child(rt, "Title", typeof(TextMeshProUGUI)) : null;
            var deco = rt != null ? Child(rt, "Line", typeof(Image)) : null;
            var subTmp = sub != null ? Tmp(sub) : null;
            var ghostTmp = ghost != null ? Tmp(ghost) : null;
            var titleTmp = title != null ? Tmp(title) : null;
            if (subTmp != null && ghostTmp != null && titleTmp != null && deco != null && Img(deco) != null)
            {
                SetBox(rt, ScreenLookRule.ClearRoot);
                var banner = root.GetComponent<HudClearBanner>();
                if (banner == null) banner = root.AddComponent<HudClearBanner>();

                SetBox(sub, ScreenLookRule.ClearSubtitleBox);
                SetText(subTmp, 34f, TextAlignmentOptions.Center, Cream);
                subTmp.characterSpacing = 12f;
                subTmp.text = BossNameRule.WolfKing;   // 미리 보기 — 실행 중에는 ShowOn 이 보스 이름 · "보스 러시" 로 바꾸거나 끔
                SetBox(ghost, ScreenLookRule.ClearTitleBox);
                SetText(ghostTmp, 118f, TextAlignmentOptions.Center, GhostGold);
                ghostTmp.characterSpacing = 30f;       // 흐린 겹은 간격만 달리함 (옛 글의 두 겹 꼴 — 진한 3.73 · 흐린 -1.29)
                ghostTmp.text = ScreenLookRule.ClearTitle;
                SetBox(title, ScreenLookRule.ClearTitleBox);
                SetText(titleTmp, 118f, TextAlignmentOptions.Center, Gold);
                titleTmp.characterSpacing = 18f;
                titleTmp.text = ScreenLookRule.ClearTitle;
                SetBox(deco, ScreenLookRule.ClearLine);
                SetImage(deco, SpSelectedLine, Color.white, preserveAspect: false);

                banner.subtitle = subTmp;
                banner.title = titleTmp;
                banner.titleGhost = ghostTmp;
            }
            if (Missing.Count > missingBefore)
                SaveFailed.Add(ClearBannerPrefab + " (못 찾은 칸이 있어 저장하지 않음)");
            else
            {
                stage = "저장";
                PrefabUtility.SaveAsPrefabAsset(root, ClearBannerPrefab, out bool ok);
                if (!ok) SaveUnknown.Add($"{ClearBannerPrefab} (저장 실패 — 저장 여부 미확인 · git status 로 확인)");
                else saved = true;
            }
        }
        catch (System.Exception e)
        {
            if (stage == "저장") SaveUnknown.Add($"{ClearBannerPrefab} (저장 중 예외 — {e.Message} · 저장 여부 미확인 — git status 로 확인)");
            else SaveFailed.Add($"{ClearBannerPrefab} ({stage} 중 예외 — {e.Message} · 저장하지 않음)");
        }
        finally
        {
            try
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);   // 만들려고 씬에 잠깐 둔 오브젝트
            }
            catch (System.Exception e) { CleanupFailed.Add($"{ClearBannerPrefab} (닫기 예외 — {e.Message})"); }
        }
        if (saved) Debug.Log($"[HudLook] {ClearBannerPrefab} {(exists ? "고침" : "만듦")}");
    }

    /// "Assets/…/…" 폴더 — 없는 칸만 만든다. 못 만들면 false
    private static bool EnsureFolder(string folder)
    {
        string parent = "Assets";
        foreach (var part in folder.Substring("Assets/".Length).Split('/'))
        {
            string next = parent + "/" + part;
            if (!AssetDatabase.IsValidFolder(next) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, part))) return false;
            parent = next;
        }
        return true;
    }
}
