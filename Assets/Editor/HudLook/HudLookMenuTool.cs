using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// [역할] 메뉴 "SuHan/HudLook/4 메인 메뉴 · 로딩 새 모양":
///        ① 글꼴(HeirofLightBold SDF)에 없는 글자(ScreenLookRule.RequiredText)를 더하고 (메인 버튼 글 셋은 L4 조사 때 모두 있었음 — 없으면 더함)
///        ② MainScene 의 메인 메뉴 버튼 셋(GameStart · Setting · Quit Button)을 글만 · 가운데 한 축으로 — 버튼 칸 360 x 66 · 가운데 사이 84 ·
///           글 40 한글(시작하기 · 설정 · 나가기 · 크림색) · 고른 칸 = 빛(Selected_line — 버튼보다 좌우 30 · 위아래 17) + 금색 글(MenuButtonEffect.label) +
///           글 아래 금장식 선(새 칸 HudMenuLine — 빛 칸의 자식이라 빛과 함께 켜지고 꺼짐)
///        ③ LoadingScene 의 로딩 칸 넷(장면 그림 · 팁 글 · 막대 · %)을 한 세로 축으로 — 그림 상자 640 x 440 → 팁 (가운데 맞춤 · 너비 1100 · 28) →
///           막대 (너비 1100) → % (26) · 글은 크림색
/// [이유] 두 화면은 씬 하나씩에만 있어 (L3-5 의 Resources 길은 씬 여럿일 때) 메뉴가 그 씬을 직접 열어 있는 오브젝트의 값만 고치고 저장한다 —
///        L2 타이머 메뉴와 같은 길 (하이어라키에 이미 있는 씬은 멈춤 · 하나라도 못 찾으면 저장 없이 닫음 · 저장 실패만 열어 둠).
///        멈춤은 씬마다 따로 — 한 씬이 멈춰도 다른 씬은 제 확인대로 저장될 수 있다 (L3 메뉴 3 의 프리팹 둘과 같음 · 보고 한 줄에 씬마다 적힘).
///        고칠 칸이 프리팹 인스턴스에 속하거나 부모 칸의 배율 · 자리가 표와 다르면 (가운데 기준이 달라짐) 그 씬은 고치지 않는다.
///        버튼 · 칸은 MainMenuController · MainMenuButtonUI · LoadingUIController 와 Button 이 가리키므로 새로 만들지 않는다.
///        다시 눌러도 같은 결과 (금장식 선은 없을 때만 만듦) · 되돌리기는 git.
/// [근거] game-pipeline 결정 L4-2 (메인 메뉴 + 로딩 — 사용자 "A") · L4-3 (시안 B — 사용자 "B") · L4-4 (버튼 글 — Claude 제안) ·
///        L4-5 (자리 = ScreenLookRule — Claude 제안) · L4-6 (씬을 메뉴가 직접 — Claude 제안) · L4-7 (고른 칸 금색 글 — Claude 제안) ·
///        L4-8 (팁 · % 글 — Claude 제안)
/// </summary>
public static partial class HudLookPrefabTool
{
    public const string MainScene = "Assets/Scenes/MainScene.unity";
    public const string LoadingScene = "Assets/Scenes/LoadingScene.unity";

    private static readonly string[] MenuButtonNames = { "GameStart Button", "Setting Button", "Quit Button" };   // ScreenLookRule.MenuLabels 와 같은 차례
    private const float MenuFontSize = 40f;       // 일시정지 버튼 글과 같음 (L3)
    private const float MenuCharSpacing = 6f;     // 일시정지 버튼 글과 같음 (0.01 em 단위)
    private const float TipFontSize = 28f;
    private const float PercentFontSize = 26f;

    [MenuItem("SuHan/HudLook/4 메인 메뉴 · 로딩 새 모양")]
    public static void ApplyMenuLoading()
    {
        ClearReport();
        if (!LoadFont()) return;
        if (!EnsureGlyphs())
        {
            Report("4 메인 메뉴 · 로딩 (글꼴 글자를 못 더해 아무 씬도 고치지 않음)");
            return;
        }
        EditScene(MainScene, ApplyMainMenu);
        EditScene(LoadingScene, ApplyLoading);
        Report("4 메인 메뉴 · 로딩");
    }

    /// 씬 하나를 메뉴가 직접 열어 고치고 저장한다 (L2 타이머 메뉴와 같은 단계 — 확인 · 고치기 → 바뀜 표시 → 저장 → 닫기).
    /// 하이어라키에 그 씬이 있으면 (내려 둔 상태라도) 멈춤 — 메뉴가 닫으며 사용자가 둔 씬 항목까지 없애지 않게.
    /// edit 가 못 찾은 칸을 적거나 예외면 저장 없이 닫음 (씬 파일 그대로) · 저장 실패 · 예외만 씬을 열어 둠 (바꾼 것을 잃지 않게).
    private static void EditScene(string path, System.Action<Scene> edit)
    {
        bool inHierarchy;
        try { inHierarchy = EditorSceneManager.GetSceneManagerSetup().Any(s => s.path == path); }
        catch (System.Exception e)
        {
            SaveFailed.Add($"{path} (하이어라키 확인 예외 — {e.Message} · 열지 않음)");
            return;
        }
        if (inHierarchy)
        {
            SaveFailed.Add($"{path} (하이어라키에 이미 있어 멈춤 — 그 씬을 빼고 다른 씬을 연 뒤 다시 누름)");
            return;
        }
        Scene scene;
        try { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); }
        catch (System.Exception e)
        {
            SaveFailed.Add($"{path} (열기 실패 — {e.Message})");
            return;
        }

        int missingBefore = Missing.Count;
        string stage = "고치기";
        bool saved = false;
        try
        {
            edit(scene);
            if (Missing.Count > missingBefore)
                SaveFailed.Add(path + " (못 찾은 칸이 있어 저장하지 않음 · 씬 파일 그대로)");
            else if (!EditorSceneManager.MarkSceneDirty(scene))
                SaveFailed.Add(path + " (바뀜 표시 실패 · 저장하지 않음 · 씬 파일 그대로)");
            else
            {
                stage = "저장";   // SaveScene 호출 바로 앞에서만
                saved = EditorSceneManager.SaveScene(scene);
                if (!saved)
                {
                    SaveUnknown.Add($"{path} (저장 실패 — 씬을 열어 둠 · git status 로 확인)");
                    return;
                }
            }
        }
        catch (System.Exception e)
        {
            if (stage == "저장")
            {
                SaveUnknown.Add($"{path} (저장 중 예외 — {e.Message} · 씬을 열어 둠 · 저장 여부 미확인 — git status 로 확인)");
                return;
            }
            SaveFailed.Add($"{path} ({stage} 중 예외 — {e.Message} · 저장하지 않음 · 씬 파일 그대로)");
        }
        try
        {
            if (!EditorSceneManager.CloseScene(scene, true))   // 저장했으면 닫음 · 못 했으면 저장 없이 닫음 (씬 파일 그대로)
                CleanupFailed.Add(path + " (닫기 실패 — 씬이 열려 있음)");
        }
        catch (System.Exception e) { CleanupFailed.Add($"{path} (닫기 예외 — {e.Message})"); }
        if (saved) Debug.Log($"[HudLook] {path} 저장함");
    }

    // ── 메인 메뉴 ──
    // 표의 경로: 씬 뿌리 Main Canvas (MainMenuController) / Main / <버튼 셋> (Image 알파 0 · Button · MenuButtonEffect) / Text (TMP) · Selected_line (Image Glow)
    // 고치기 전에 모두 확인하고, 하나라도 못 찾으면 아무것도 고치지 않음 (EditScene 이 저장 없이 닫음)
    private static void ApplyMainMenu(Scene scene)
    {
        int before = Missing.Count;
        var roots = scene.GetRootGameObjects().Where(g => g.name == "Main Canvas").ToList();
        if (roots.Count != 1 || roots[0].GetComponent<Canvas>() == null || roots[0].GetComponent<MainMenuController>() == null)
        {
            Missing.Add($"{MainScene} 의 뿌리 Main Canvas (Canvas · MainMenuController) — 이름이 맞는 뿌리 {roots.Count}개");
            return;
        }
        var canvas = AsRect(roots[0].transform);
        if (canvas == null) return;
        var main = OnlyChild(canvas, "Main");
        if (main == null) return;
        if (!CenteredOne(main)) Missing.Add(PathOf(main) + " (가운데 · 피벗 가운데 · 위치 0 · 배율 1 · 회전 없음이 아님 — 버튼 자리의 가운데 기준이 달라짐)");
        NotPrefab(canvas, main);

        var items = new List<(RectTransform btn, Image img, MenuButtonEffect fx, RectTransform text, TextMeshProUGUI tmp, RectTransform sel, RectTransform line)>();
        foreach (var name in MenuButtonNames)
        {
            var btn = OnlyChild(main, name);
            if (btn == null) return;
            var img = Img(btn);   // 버튼 자기 그림 (알파 0 — 눌림 칸 · Button 의 targetGraphic)
            var fx = btn.GetComponent<MenuButtonEffect>();
            var button = btn.GetComponent<Button>();
            if (fx == null) Missing.Add(PathOf(btn) + " (MenuButtonEffect)");
            if (button == null) Missing.Add(PathOf(btn) + " (Button)");
            var text = OnlyChild(btn, "Text (TMP)");
            var sel = OnlyChild(btn, "Selected_line");
            if (img == null || fx == null || button == null || text == null || sel == null) return;
            var tmp = Tmp(text);
            if (tmp == null || Img(sel) == null) return;
            // 표의 연결 (메인이 셋 모두 확인): Button 의 targetGraphic = 자기 Image · MenuButtonEffect.selectedLine = 자기 Selected_line (비어 있어도 표와 다름)
            if (button.targetGraphic != img)
            {
                Missing.Add(PathOf(btn) + " (Button.targetGraphic 이 자기 Image 가 아님)");
                return;
            }
            if (fx.selectedLine != sel.gameObject)
            {
                Missing.Add(PathOf(btn) + " (MenuButtonEffect.selectedLine 이 자기 Selected_line 이 아님)");
                return;
            }
            RectTransform line = null;
            int lines = sel.Cast<Transform>().Count(t => t.name == "HudMenuLine");   // 앞서 메뉴가 만든 금장식 선 (바로 아래 자식) — 있으면 하나 · 형식 확인
            if (lines > 1)
            {
                Missing.Add(PathOf(sel) + $"/HudMenuLine ({lines}개 — 하나여야 함)");
                return;
            }
            if (lines == 1)
            {
                line = OnlyChild(sel, "HudMenuLine");
                if (line == null || Img(line) == null) return;
            }
            NotPrefab(btn, text, sel, line);
            items.Add((btn, img, fx, text, tmp, sel, line));
        }
        foreach (var sp in new[] { SpGlow, SpSelectedLine })   // 메인 메뉴만 쓰는 그림 — 없으면 이 씬만 고치지 않음 (로딩 씬은 제 확인대로)
            if (AssetDatabase.LoadAssetAtPath<Sprite>(sp) == null) Missing.Add(sp);
        if (Missing.Count > before) return;

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            SetBox(it.btn, ScreenLookRule.MenuButton(i));   // 배율 1 (옛 1.64) · 자리 · 크기 360 x 66
            it.img.color = new Color(1f, 1f, 1f, 0f);       // 판 없음 (옛 값 그대로 알파 0) — 눌림 칸이라 raycastTarget 은 그대로
            Stretch(it.text, Vector2.zero, Vector2.zero);
            SetText(it.tmp, MenuFontSize, TextAlignmentOptions.Center, Cream);
            it.tmp.characterSpacing = MenuCharSpacing;
            it.tmp.text = ScreenLookRule.MenuLabels[i];
            Stretch(it.sel, new Vector2(-ScreenLookRule.MenuGlowPadX, -ScreenLookRule.MenuGlowPadY), new Vector2(ScreenLookRule.MenuGlowPadX, ScreenLookRule.MenuGlowPadY));
            SetImage(it.sel, SpGlow, Color.white, preserveAspect: false);   // 알파는 MenuButtonEffect 가 깜빡이며 정함 (0.2 ~ 1)
            it.sel.SetAsFirstSibling();   // 빛이 글자 뒤 (옛 차례는 글자 위)
            var line = it.line != null ? it.line : Child(it.sel, "HudMenuLine", typeof(Image));
            if (line == null || Img(line) == null) return;
            SetBox(line, ScreenLookRule.MenuLine);   // 빛 칸 가운데 = 버튼 가운데 — 글 아래 (-34)
            SetImage(line, SpSelectedLine, Color.white, preserveAspect: false);
            it.fx.selectedLine = it.sel.gameObject;
            it.fx.label = it.tmp;
            it.fx.labelNormal = Cream;
            it.fx.labelSelected = Gold;
        }
    }

    // ── 로딩 ──
    // 표의 경로: 씬 뿌리 Canvas / Loading_Bar (Slider) / Bg (Image) · FillArea / Fill (Image — Slider 의 Fill Rect)
    //                        / Text_Message (TMP — %) · Tip Pnael (Canvas 를 가득 채움) / Image (장면 그림) · Text (TMP) (팁)
    // 경로로 찾은 넷이 LoadingUIController 의 네 참조 (progressBar · progressText · backgroundImage · descriptionText) 와 각각 같은지까지 확인 —
    // 하나라도 다르면 아무것도 고치지 않음 (EditScene 이 저장 없이 닫음). 막대 자식 (Bg · FillArea · Fill) 은 확인만 하고 값은 그대로 (뿌리 크기를 따라 늘어남)
    private static void ApplyLoading(Scene scene)
    {
        int before = Missing.Count;
        // 이름으로 먼저 세고 (같은 이름의 뿌리가 둘이면 멈춤) 그다음 그 뿌리의 부품을 봄 — ApplyMainMenu 와 같은 차례
        var roots = scene.GetRootGameObjects().Where(g => g.name == "Canvas").ToList();
        var ctrls = scene.GetRootGameObjects().Where(g => g.name == "LoadingUIController").ToList();
        if (roots.Count != 1 || ctrls.Count != 1 || roots[0].GetComponent<Canvas>() == null || ctrls[0].GetComponent<LoadingUIController>() == null)
        {
            Missing.Add($"{LoadingScene} 의 뿌리 Canvas (Canvas) · 뿌리 LoadingUIController (LoadingUIController) — 이름이 맞는 뿌리 {roots.Count}개 · {ctrls.Count}개 (하나씩 · 부품이 있어야 함)");
            return;
        }
        var canvas = AsRect(roots[0].transform);
        if (canvas == null) return;
        var bar = OnlyChild(canvas, "Loading_Bar");
        var pct = OnlyChild(canvas, "Text_Message");
        var panel = OnlyChild(canvas, "Tip Pnael");
        if (bar == null || pct == null || panel == null) return;
        var img = OnlyChild(panel, "Image");
        var tip = OnlyChild(panel, "Text (TMP)");
        var bg = OnlyChild(bar, "Bg");
        var fillArea = OnlyChild(bar, "FillArea");
        if (img == null || tip == null || bg == null || fillArea == null) return;
        var fill = OnlyChild(fillArea, "Fill");
        if (fill == null) return;
        var slider = bar.GetComponent<Slider>();
        if (slider == null) Missing.Add(PathOf(bar) + " (Slider)");
        var pctTmp = Tmp(pct);
        var tipTmp = Tmp(tip);
        var image = Img(img);
        if (slider == null || pctTmp == null || tipTmp == null || image == null || Img(bg) == null || Img(fill) == null) return;
        if (!FillLinked(bar, fill)) return;   // Slider 의 Fill Rect = Fill (아니면 Missing 에 적힘)
        // 그림 · 팁은 Tip Pnael 안, 막대 · % 는 Canvas 바로 아래 — Tip Pnael 이 Canvas 와 같은 사각형 (가득 · 여백 0 · 배율 1 · 회전 없음) 이어야 팁 폭 = 막대 폭
        if (!FillsParent(panel)) Missing.Add(PathOf(panel) + " (뿌리 Canvas 를 가득 · 여백 0 · 배율 1 · 회전 없음으로 채운 칸이 아님 — 그림 · 팁의 가운데 기준 · 폭이 달라짐)");
        NotPrefab(canvas, bar, pct, panel, img, tip, bg, fillArea, fill);
        var c = ctrls[0].GetComponent<LoadingUIController>();   // 씬 뿌리 LoadingUIController 오브젝트의 부품 (표의 자리)
        if (c.progressBar != slider) Missing.Add("LoadingUIController.progressBar 가 " + PathOf(bar) + " 의 Slider 가 아님");
        if (c.progressText != pctTmp) Missing.Add("LoadingUIController.progressText 가 " + PathOf(pct) + " 가 아님");
        if (c.backgroundImage != image) Missing.Add("LoadingUIController.backgroundImage 가 " + PathOf(img) + " 가 아님");
        if (c.descriptionText != tipTmp) Missing.Add("LoadingUIController.descriptionText 가 " + PathOf(tip) + " 가 아님");
        if (Missing.Count > before) return;

        SetBox(img, ScreenLookRule.LoadImage);
        image.preserveAspect = true;   // 장면마다 다른 그림 (가로 · 세로 · 정사각) 을 상자 안에 비율대로 (옛 값 그대로)
        SetBox(tip, ScreenLookRule.LoadTip);
        LoadText(tipTmp, TipFontSize, TextAlignmentOptions.Top, TextWrappingModes.Normal);
        SetBox(bar, ScreenLookRule.LoadBar);
        SetBox(pct, ScreenLookRule.LoadPercent);
        LoadText(pctTmp, PercentFontSize, TextAlignmentOptions.Center, TextWrappingModes.NoWrap);
    }

    /// 표의 칸 — 바로 아래 자식에서 이름으로 찾되 그 이름이 꼭 하나일 때만 (없거나 둘 이상이면 Missing 에 · null — 어느 쪽을 고칠지 모르므로)
    private static RectTransform OnlyChild(RectTransform parent, string name)
    {
        int n = parent.Cast<Transform>().Count(t => t.name == name);
        if (n == 1) return NeedChild(parent, name);
        Missing.Add(PathOf(parent) + "/" + name + (n == 0 ? "" : $" ({n}개 — 하나여야 함)"));
        return null;
    }

    /// 부모를 가득 채우고 여백 0 · 배율 1 · 회전 없음 — 그 안의 가운데 기준 칸이 부모 안과 같은 자리 · 같은 크기
    private static bool FillsParent(RectTransform rt) =>
        rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && rt.offsetMin == Vector2.zero && rt.offsetMax == Vector2.zero
        && rt.localScale == Vector3.one && rt.localRotation == Quaternion.identity;

    /// 부모 가운데 · 피벗 가운데 · 위치 0 · 배율 1 · 회전 없음 — 그 안의 가운데 기준 칸이 부모 가운데와 같은 자리 · 같은 크기
    private static bool CenteredOne(RectTransform rt) =>
        rt.anchorMin == new Vector2(0.5f, 0.5f) && rt.anchorMax == new Vector2(0.5f, 0.5f) && rt.pivot == new Vector2(0.5f, 0.5f)
        && rt.anchoredPosition == Vector2.zero && rt.localScale == Vector3.one && rt.localRotation == Quaternion.identity;

    /// 값을 바꿀 칸이 프리팹 인스턴스에 속하면 Missing 에 (씬 값만 바꾸면 인스턴스 덮어쓰기가 됨 — L4 조사: 모두 씬에 바로 저장된 오브젝트)
    private static void NotPrefab(params RectTransform[] rts)
    {
        foreach (var rt in rts)
            if (rt != null && PrefabUtility.IsPartOfAnyPrefab(rt.gameObject))
                Missing.Add(PathOf(rt) + " (프리팹 인스턴스에 속함 — 씬에 바로 저장된 오브젝트여야 함)");
    }

    /// 로딩 글 — 글꼴은 그대로 (HeirofLightRegular SDF — 팁 글은 실행 중 데이터라 글자를 미리 더하지 않음) · 크기 · 맞춤 · 줄 바꿈 · 크림색
    private static void LoadText(TextMeshProUGUI t, float size, TextAlignmentOptions align, TextWrappingModes wrap)
    {
        t.enableAutoSizing = false;
        t.margin = Vector4.zero;
        t.fontSize = size;
        t.characterSpacing = 0f;
        t.alignment = align;
        t.textWrappingMode = wrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.color = Cream;
        t.raycastTarget = false;
        _changed++;
    }
}
