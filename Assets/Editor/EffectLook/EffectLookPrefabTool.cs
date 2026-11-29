using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// [역할] 메뉴 "SuHan/EffectLook/1 범위 표시 만들기 + 연결": 공용 재질 M_Telegraph 와 범위 표시 프리팹 6개(TG_Circle·Sector·Donut·Rect·Triangle·Line)를 만들고,
///        보스·적 프리팹의 표시 칸을 새 범위 표시 프리팹으로 다시 연결한다(옛 값은 대응표 EffectLookMap 에). 메뉴 "2 되돌리기"는 대응표대로 옛 값을 다시 넣는다.
/// [이유] 에셋은 에디터 메뉴로만 만들고, 다시 눌러도 같은 결과("같음 N · 그대로 M")가 나오게(작업 규칙 9장). 옛 표시 프리팹은 지우지 않음(E8).
/// [근거] 이펙트 밝기·색 맞추기 명세 E8, 3.1·3.3 · 계획 부분 2a(늑대왕)·2b(용 기존 3종 · 탑 적 4종)·3b(용 새 범위 표시 칸 4개). 프리팹 크기 = "Transform 크기 1 일 때 크기 1"(원 반지름 0.5 = 지름 1) —
///        코드가 Telegraph.SetWorldSize 로 실제 판정 크기를 줌. 라인(능지)은 TG_Rect(폭 비율 0.5)를 씀 — TG_Line 은 폭이 좁은 기본값이라.
///        부분 4a: 용 기 모으기 경고가 쓰는 화면 가장자리 재질 M_EdgeWarning 과 스타일 자산(Resources/EffectLookStyle)도 함께 만듦.
///        저장은 공용 AssetDatabase.SaveAssets() 대신 이 메뉴가 만든 자산만(SaveAssetIfDirty) — 다른 곳에서 메모리에서 바뀐 에셋(예: 화면 이펙트
///        프리팹, HS_ScreenEffect)을 함께 저장하지 않게(계획 B50 · 명세 R13 · 사용자 결정 C).
///        부분 4b: 늑대왕 할퀴기 밝은 복사본(재질 4 · 프리팹 4)을 원본에서 만들고 늑대왕 할퀴기 칸 8개를 복사본으로 연결(명세 E21 · E23 · E24).
///        부분 4b 테스트 후: 할퀴기 프리팹 복사본은 원본의 변형(Prefab Variant) — "재질 칸만 다름"만 적힌 파일이라 다시 눌러도 같은 파일이고,
///        원본을 고치면 메뉴 없이 따라감(계획 B58 · 명세 E26).
/// </summary>
public static class EffectLookPrefabTool
{
    public const string Root = "Assets/EffectLook";
    public const string MaterialPath = Root + "/Materials/M_Telegraph.mat";
    public const string PrefabDir = Root + "/Prefabs";
    public const string ShaderName = "Last-Rites/Telegraph";
    // 부분 4a: 기 모으기 경고(화면 가장자리 재질 · 약점 글자 글꼴)
    public const string EdgeWarningShader = "Last-Rites/UI/EdgeWarning";
    public const string EdgeWarningMatPath = Root + "/Materials/M_EdgeWarning.mat";
    // 약점 글자 한글 글꼴: 프로젝트 TMP 글꼴 중 "약" "점" 두 글자가 이미 다 들어 있는 것(계획 4a 조사 — HeirofLightBold 는 "약"이 없어
    // 동적 글꼴이 실행 중 글자를 더하며 글꼴 에셋 파일이 바뀜 · NotoSansKR 은 둘 다 없음)
    public const string LabelFontPath = "Assets/Fonts/HeirofLightRegular SDF.asset";

    // (이름, 모양, 크기, 값, 구멍) — 크기 1 기준. 띠는 사각과 같은 모양이고 폭이 좁은 기본값(길이 1 · 폭 0.1)
    public static readonly (string name, EffectLookRules.Shape shape, float size, float param, float hole)[] Prefabs =
    {
        ("TG_Circle", EffectLookRules.Shape.Circle, 0.5f, 0f, 0f),
        ("TG_Sector", EffectLookRules.Shape.Sector, 1f, 30f, 0f),
        ("TG_Donut", EffectLookRules.Shape.Circle, 0.5f, 0f, 1f / 3f),
        ("TG_Rect", EffectLookRules.Shape.Rect, 1f, 0.5f, 0f),
        ("TG_Triangle", EffectLookRules.Shape.Triangle, 1f, 0.5f, 0f),
        ("TG_Line", EffectLookRules.Shape.Rect, 1f, 0.05f, 0f),
    };

    private const string Wolf = "Assets/Prefabs/Enemy/Thema1Boss.prefab";
    private const string WolfRush = "Assets/Prefabs/Enemy/BR_Thema1Boss.prefab";
    private const string Dragon = "Assets/Prefabs/Enemy/Theam2/Thema2Boss.prefab";          // 폴더 이름 "Theam2" 는 원래 철자 그대로
    private const string DragonRush = "Assets/Prefabs/Enemy/Theam2/Thema2BossRush.prefab";
    // 다시 연결할 표시 칸: (프리팹, 컴포넌트 형식, 칸 이름, 넣을 범위 표시) — 명세 3.3 대응표
    public static readonly (string prefab, System.Type type, string field, string telegraph)[] Links =
    {
        // 부분 2a: 늑대왕(Thema1 · 보스 러시)
        (Wolf, typeof(WolfBoss), "slashIndicatorPrefab", "TG_Sector"),
        (Wolf, typeof(WolfBoss), "throwIndicatorPrefab", "TG_Circle"),
        (Wolf, typeof(WolfBoss), "jumpIndicatorPrefab", "TG_Circle"),
        (Wolf, typeof(WolfBoss), "chargeIndicatorPrefab", "TG_Rect"),
        (Wolf, typeof(WolfBoss), "spinIndicatorPrefab", "TG_Circle"),
        (Wolf, typeof(WolfBoss), "stompIndicatorPrefab", "TG_Circle"),
        (Wolf, typeof(WolfBoss), "circleIndicatorPrefab", "TG_Circle"),
        (WolfRush, typeof(WolfBoss), "slashIndicatorPrefab", "TG_Sector"),
        (WolfRush, typeof(WolfBoss), "throwIndicatorPrefab", "TG_Circle"),
        (WolfRush, typeof(WolfBoss), "jumpIndicatorPrefab", "TG_Circle"),
        (WolfRush, typeof(WolfBoss), "chargeIndicatorPrefab", "TG_Rect"),
        (WolfRush, typeof(WolfBoss), "spinIndicatorPrefab", "TG_Circle"),
        (WolfRush, typeof(WolfBoss), "stompIndicatorPrefab", "TG_Circle"),
        (WolfRush, typeof(WolfBoss), "circleIndicatorPrefab", "TG_Circle"),
        ("Assets/Prefabs/UI/TriangleAOE.prefab", typeof(TriangleMesh), "telegraphPrefab", "TG_Triangle"),
        ("Assets/Prefabs/Enemy/Line.prefab", typeof(LineAOE), "telegraphPrefab", "TG_Rect"),
        // 부분 2b: 용(Thema2 · 보스 러시) 기존 3종 — 점프·메테오 낙하·메테오 소환은 원, 돌진은 사각
        (Dragon, typeof(DragonBoss), "jumpWarningPrefab", "TG_Circle"),
        (Dragon, typeof(DragonBoss), "meteorWarningPrefab", "TG_Circle"),
        (Dragon, typeof(DragonBoss), "chargeIndicatorPrefab", "TG_Rect"),
        (DragonRush, typeof(DragonBoss), "jumpWarningPrefab", "TG_Circle"),
        (DragonRush, typeof(DragonBoss), "meteorWarningPrefab", "TG_Circle"),
        (DragonRush, typeof(DragonBoss), "chargeIndicatorPrefab", "TG_Rect"),
        // 부분 3b: 용 새 범위 표시 7가지가 쓰는 범위 표시 프리팹(새 칸 — 옛 값은 비어 있음)
        (Dragon, typeof(DragonBoss), "tgCirclePrefab", "TG_Circle"),
        (Dragon, typeof(DragonBoss), "tgSectorPrefab", "TG_Sector"),
        (Dragon, typeof(DragonBoss), "tgRectPrefab", "TG_Rect"),
        (Dragon, typeof(DragonBoss), "tgTrianglePrefab", "TG_Triangle"),
        (DragonRush, typeof(DragonBoss), "tgCirclePrefab", "TG_Circle"),
        (DragonRush, typeof(DragonBoss), "tgSectorPrefab", "TG_Sector"),
        (DragonRush, typeof(DragonBoss), "tgRectPrefab", "TG_Rect"),
        (DragonRush, typeof(DragonBoss), "tgTrianglePrefab", "TG_Triangle"),
        // 부분 2b: 탑 적 4종 — 데몬 거미 점프는 내려찍기 칸의 범위 표시를 코드가 하나 더 만들어 씀(옛 jumpIndicator 는 보스 안 오브젝트)
        ("Assets/Prefabs/Enemy/Wolf Elite.prefab", typeof(WolfElite), "stompIndicatorPrefab", "TG_Circle"),
        ("Assets/Prefabs/Enemy/Wolf Elite.prefab", typeof(WolfElite), "chargeIndicatorPrefab", "TG_Rect"),
        ("Assets/Prefabs/Enemy/Spider/SpiderElite.prefab", typeof(SpiderElite), "stompIndicatorPrefab", "TG_Circle"),
        ("Assets/Prefabs/Enemy/Spider/DemonSpiderBoss.prefab", typeof(DemonSpiderBoss), "stompIndicatorPrefab", "TG_Circle"),
        ("Assets/Prefabs/Enemy/Tower/BombGuy.prefab", typeof(SuicideBombEnemy), "explosionIndicatorPrefab", "TG_Circle"),
        // 부분 4b: 늑대왕 할퀴기 이펙트 4칸 → 밝은 복사본 프리팹(명세 E23 · E24 — 이름은 EffectBrightRules.ClawPrefabs 와 같아야 함, BuildClawAssets 가 확인)
        (Wolf, typeof(WolfBoss), "clawVFXPrefab", "WolfClaw_Basic_Bright"),
        (Wolf, typeof(WolfBoss), "clawDdongVFXPrefab", "WolfClaw_Slash_Bright"),
        (Wolf, typeof(WolfBoss), "rightleftVFXPrefab", "WolfClaw_SideToSide_Bright"),
        (Wolf, typeof(WolfBoss), "updownVFXPrefab", "WolfClaw_TopDown_Bright"),
        (WolfRush, typeof(WolfBoss), "clawVFXPrefab", "WolfClaw_Basic_Bright"),
        (WolfRush, typeof(WolfBoss), "clawDdongVFXPrefab", "WolfClaw_Slash_Bright"),
        (WolfRush, typeof(WolfBoss), "rightleftVFXPrefab", "WolfClaw_SideToSide_Bright"),
        (WolfRush, typeof(WolfBoss), "updownVFXPrefab", "WolfClaw_TopDown_Bright"),
    };

    public static string PrefabPath(string name) => $"{PrefabDir}/{name}.prefab";

    [MenuItem("SuHan/EffectLook/1 범위 표시 만들기 + 연결")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[EffectLook] Play 중에는 실행하지 않음"); return; }
        var shader = Shader.Find(ShaderName);
        if (shader == null) { Debug.LogError($"[EffectLook] 셰이더 {ShaderName} 를 찾지 못함 — Assets/EffectLook/Shaders/Telegraph.shader 가져오기 오류를 먼저 확인"); return; }
        EnsureFolder(Root + "/Materials");
        EnsureFolder(PrefabDir);

        // 공용 재질
        bool matNew = false;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null) { mat = new Material(shader) { name = "M_Telegraph" }; AssetDatabase.CreateAsset(mat, MaterialPath); matNew = true; }
        if (mat.shader != shader) { mat.shader = shader; EditorUtility.SetDirty(mat); }
        if (mat.renderQueue != EffectLookRules.RenderQueue) { mat.renderQueue = EffectLookRules.RenderQueue; EditorUtility.SetDirty(mat); }

        // 프리팹 6개
        int made = 0, changed = 0, same = 0;
        var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        foreach (var p in Prefabs)
        {
            string path = PrefabPath(p.name);
            byte[] before = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var root = new GameObject(p.name);
            var meshGo = new GameObject("Mesh");
            meshGo.transform.SetParent(root.transform, false);
            meshGo.AddComponent<MeshFilter>().sharedMesh = quad;
            var mr = meshGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.enabled = false;   // Play 해서 Telegraph 가 값을 넣기 전에는 숨김(편집 화면에서 월드 원점에 기본 원이 그려지지 않게)
            var tg = root.AddComponent<Telegraph>();
            tg.SetRenderer(mr);
            tg.Configure(p.shape, p.size, p.param, p.hole);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
            Object.DestroyImmediate(root);
            if (!ok) { Debug.LogError($"[EffectLook] 프리팹 저장 실패: {path}"); continue; }
            byte[] after = File.ReadAllBytes(path);
            if (before == null) made++;
            else if (!SameBytes(before, after)) changed++;
            else same++;
        }
        string claw = BuildClawAssets();       // 부분 4b: 할퀴기 밝은 복사본 — 연결 전에(연결이 이 프리팹을 찾음), 안에서 저장
        AssetDatabase.SaveAssetIfDirty(mat);   // 공용 저장 대신 이 재질만(B50) — 프리팹은 위에서 하나씩 직접 저장함

        var (linked, kept, missing) = Connect();   // 대응표는 안에서 저장
        string warn = BuildWarningAssets();         // 기 모으기 재질 · 스타일은 안에서 저장
        Debug.Log($"[EffectLook] 범위 표시: 재질 {(matNew ? "새로 만듦" : "그대로")} · 프리팹 새 {made} · 바뀜 {changed} · 같음 {same} · " +
                  $"표시 칸 연결 {linked} · 그대로 {kept}" + (missing > 0 ? $" · 못 찾음 {missing}" : "") + " | " + warn + " | " + claw);
    }

    /// 부분 4a: 기 모으기 경고 재질 · 스타일 자산(Resources — 코드가 만드는 화면 UI 라 프리팹 칸이 없어서). 이미 있으면 값만 맞춤
    private static string BuildWarningAssets()
    {
        var shader = Shader.Find(EdgeWarningShader);
        if (shader == null) { Debug.LogError($"[EffectLook] 셰이더 {EdgeWarningShader} 를 찾지 못함 — Assets/EffectLook/Shaders/EdgeWarning.shader 가져오기 오류를 먼저 확인"); return "기 모으기: 셰이더 없음"; }
        bool matNew = false;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(EdgeWarningMatPath);
        if (mat == null) { mat = new Material(shader) { name = "M_EdgeWarning" }; AssetDatabase.CreateAsset(mat, EdgeWarningMatPath); matNew = true; }
        if (mat.shader != shader) { mat.shader = shader; EditorUtility.SetDirty(mat); }
        EnsureFolder(Root + "/Resources");
        bool styleNew = false, styleChanged = false;
        var style = AssetDatabase.LoadAssetAtPath<EffectLookStyle>(EffectLookStyle.AssetPath);
        if (style == null) { style = ScriptableObject.CreateInstance<EffectLookStyle>(); AssetDatabase.CreateAsset(style, EffectLookStyle.AssetPath); styleNew = true; }
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontPath);
        if (font == null) Debug.LogWarning($"[EffectLook] 약점 글자 글꼴을 못 찾음: {LabelFontPath} — 고리만 보이고 글자는 빠짐");
        if (style.edgeWarningMaterial != mat || style.labelFont != font)
        {
            style.edgeWarningMaterial = mat; style.labelFont = font;
            EditorUtility.SetDirty(style); styleChanged = true;
        }
        AssetDatabase.SaveAssetIfDirty(mat);     // 공용 저장 대신 이 둘만(B50)
        AssetDatabase.SaveAssetIfDirty(style);
        return $"기 모으기: 재질 {(matNew ? "새로 만듦" : "그대로")} · 스타일 {(styleNew ? "새로 만듦" : styleChanged ? "바뀜" : "그대로")} · 글꼴 {(font != null ? font.name : "없음")}";
    }

    /// 부분 4b: 늑대왕 할퀴기 밝은 복사본. 재질 4개 = 원본을 통째로 복사 → 이름만 바꿈 → 색 칸 셋을 빛의 세기(선형)로 × 배율,
    /// 프리팹 4개 = 원본의 변형(Prefab Variant)으로, 모든 렌더러의 재질 칸(파티클 꼬리 재질 칸 포함)에서 원본 재질 4개를 복사본으로 바꿔 저장(E26).
    /// 바이트 비교로 새 · 변형으로 바꿈 · 바뀜 · 같음(범위 표시 프리팹과 같은 방식). 자기 자산만 저장(E20)
    private static string BuildClawAssets()
    {
        foreach (var c in EffectBrightRules.ClawPrefabs)   // 연결 목록 이름과 규칙 이름이 어긋나면 알림(연결이 다른 프리팹을 찾지 않게)
            if (!Links.Any(l => l.prefab == Wolf && l.field == c.field && l.telegraph == c.copy) || !Links.Any(l => l.prefab == WolfRush && l.field == c.field && l.telegraph == c.copy))
                Debug.LogError($"[EffectLook] 연결 목록에 할퀴기 칸이 없거나 이름이 다름: {c.field} → {c.copy}");

        var swap = new Dictionary<Material, Material>();
        int mNew = 0, mChanged = 0, mSame = 0;
        foreach (string name in EffectBrightRules.Materials)
        {
            string srcPath = $"{EffectBrightRules.MaterialDir}/{name}.mat";
            var src = AssetDatabase.LoadAssetAtPath<Material>(srcPath);
            if (src == null) { Debug.LogError($"[EffectLook] 할퀴기 원본 재질 없음: {srcPath}"); return "할퀴기: 원본 재질 없음"; }
            string bright = EffectBrightRules.BrightName(name);
            string path = $"{Root}/Materials/{bright}.mat";
            byte[] before = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var dst = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (dst == null) { dst = new Material(src); AssetDatabase.CreateAsset(dst, path); }
            else EditorUtility.CopySerialized(src, dst);   // 원본에서 다시(셰이더 · 키워드 · 다른 값까지)
            dst.name = bright;                               // CopySerialized 가 이름도 덮어써서 다시
            foreach (string prop in EffectBrightRules.ColorProps)
            {
                if (!src.HasProperty(prop)) continue;
                // 저장 값은 감마 — 선형으로 바꿔 곱하고 다시 감마로(선형 색 공간: 저장 값에 바로 ×3 하면 실제 빛은 약 ×11, 계획 4b 보충)
                Color lin = src.GetColor(prop).linear;
                var s = EffectBrightRules.Scale((lin.r, lin.g, lin.b, lin.a), EffectBrightRules.ClawBrightness);
                Color outGamma = new Color(s.r, s.g, s.b, s.a).gamma;
                outGamma.a = src.GetColor(prop).a;            // 투명도 칸은 원본 저장 값 그대로(감마 변환을 거치지 않게)
                dst.SetColor(prop, outGamma);
            }
            EditorUtility.SetDirty(dst);
            AssetDatabase.SaveAssetIfDirty(dst);
            byte[] after = File.ReadAllBytes(path);
            if (before == null) mNew++; else if (!SameBytes(before, after)) mChanged++; else mSame++;
            swap[src] = dst;
        }

        int pNew = 0, pVariant = 0, pChanged = 0, pSame = 0;
        foreach (var c in EffectBrightRules.ClawPrefabs)
        {
            var srcAsset = AssetDatabase.LoadAssetAtPath<GameObject>(c.source);
            if (srcAsset == null) { Debug.LogError($"[EffectLook] 할퀴기 원본 프리팹 없음: {c.source}"); continue; }
            string path = PrefabPath(c.copy);
            byte[] before = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var cur = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            // 이미 이 원본의 변형이면 그 변형을 열어 재질 칸만 다시 맞춤. 일반 프리팹으로 덮어쓰면 안에 같은 이름 오브젝트가 있을 때
            // Unity 가 내부 번호(fileID)를 못 이어 줘 누를 때마다 파일이 바뀌었음(B58) — 변형은 원본 번호를 가리켜서 그대로
            bool isVariant = cur != null && PrefabUtility.GetPrefabAssetType(cur) == PrefabAssetType.Variant
                             && PrefabUtility.GetCorrespondingObjectFromSource(cur) == srcAsset;
            GameObject root;
            Scene preview = default;
            if (isVariant) root = PrefabUtility.LoadPrefabContents(path);
            else
            {
                // 없거나 일반 프리팹(부분 4b 첫 판)이면: 보이지 않는 임시 장면에 원본을 프리팹 연결 상태로 꺼냄 → 저장하면 변형이 됨.
                // 지금 열린 씬에 꺼내지 않는 이유: 씬이 "고침" 상태가 되지 않게(메뉴는 자기 자산만 바꿈 — E20)
                preview = EditorSceneManager.NewPreviewScene();
                root = (GameObject)PrefabUtility.InstantiatePrefab(srcAsset, preview);
            }
            int bright = SwapToBright(root, swap);
            if (bright == 0) Debug.LogWarning($"[EffectLook] 할퀴기 복사본에 밝은 재질 칸이 없음: {c.source}");
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
            if (isVariant) PrefabUtility.UnloadPrefabContents(root);
            else EditorSceneManager.ClosePreviewScene(preview);
            if (!ok) { Debug.LogError($"[EffectLook] 할퀴기 복사본 저장 실패: {path}"); continue; }
            byte[] after = File.ReadAllBytes(path);
            if (before == null) pNew++; else if (!isVariant) pVariant++; else if (!SameBytes(before, after)) pChanged++; else pSame++;
        }
        return $"할퀴기: 재질 새 {mNew} · 바뀜 {mChanged} · 같음 {mSame} · 프리팹 새 {pNew} · 변형으로 바꿈 {pVariant} · 바뀜 {pChanged} · 같음 {pSame}";
    }

    /// 모든 렌더러의 재질 칸에서 원본 재질을 밝은 복사본으로 바꿈. 돌려주는 값 = 바꾼 뒤 밝은 재질이 들어 있는 칸 수
    /// (이미 밝은 칸도 셈 — 변형을 다시 열 때는 바꿀 칸이 0 이라 "바꾼 수"로 세면 경고가 잘못 뜸)
    private static int SwapToBright(GameObject root, Dictionary<Material, Material> swap)
    {
        var bright = new HashSet<Material>(swap.Values);
        int n = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool hit = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && swap.TryGetValue(mats[i], out var b)) { mats[i] = b; hit = true; }
                if (mats[i] != null && bright.Contains(mats[i])) n++;
            }
            if (hit) r.sharedMaterials = mats;   // 바꿀 칸이 있을 때만 씀(같은 값을 다시 써서 파일이 바뀌지 않게)
        }
        return n;
    }

    /// 표시 칸을 새 범위 표시로. 처음 바꾸는 칸만 옛 값을 대응표에 적음(다시 눌러도 옛 값이 덮어써지지 않게)
    private static (int linked, int kept, int missing) Connect()
    {
        EnsureFolder(Root + "/Backup");
        if (AssetDatabase.LoadAssetAtPath<EffectLookMap>(EffectLookMap.AssetPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<EffectLookMap>(), EffectLookMap.AssetPath);
        int linked = 0, kept = 0, missing = 0;
        foreach (var group in Links.GroupBy(l => l.prefab))
        {
            // 대응표는 프리팹마다 파일에서 다시 읽음 — 지역 변수로만 잡은 에셋을 Unity 가 내리는 문제(셰이더 통일 L23)를 피함
            var map = AssetDatabase.LoadAssetAtPath<EffectLookMap>(EffectLookMap.AssetPath);
            if (!File.Exists(group.Key)) { missing += group.Count(); Debug.LogWarning($"[EffectLook] 프리팹 없음: {group.Key}"); continue; }
            var root = PrefabUtility.LoadPrefabContents(group.Key);
            bool dirty = false;
            foreach (var l in group)
            {
                var comp = root.GetComponentInChildren(l.type, true);
                var tg = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(l.telegraph));
                var prop = comp != null ? new SerializedObject(comp).FindProperty(l.field) : null;
                if (prop == null || tg == null) { missing++; Debug.LogWarning($"[EffectLook] 못 찾음: {group.Key} {l.type.Name}.{l.field}"); continue; }
                var cur = prop.objectReferenceValue as GameObject;
                if (cur == tg) { kept++; continue; }
                var entry = map.Find(group.Key, l.type.Name, l.field);
                if (entry == null)
                    map.links.Add(new EffectLookMap.FieldLink { prefabPath = group.Key, component = l.type.Name, field = l.field, oldValue = cur, newValue = tg });
                else entry.newValue = tg;   // 다시 연결: 옛 값은 그대로, 넣은 값 기록만 새로(할퀴기 복사본이 변형으로 바뀌어 맨 위 번호가 달라질 때 — E26)
                prop.objectReferenceValue = tg;
                prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                dirty = true; linked++;
            }
            // 대응표: 새 연결이 생겼을 때만, 프리팹을 저장하기 전에 그 자리에서 저장(공용 저장 대신 — B50 · 지역 변수로 잡은 대응표가 내려가는 문제 L23)
            if (dirty) { EditorUtility.SetDirty(map); AssetDatabase.SaveAssetIfDirty(map); }
            if (dirty) PrefabUtility.SaveAsPrefabAsset(root, group.Key);
            PrefabUtility.UnloadPrefabContents(root);
        }
        return (linked, kept, missing);
    }

    [MenuItem("SuHan/EffectLook/2 되돌리기")]
    public static void Revert()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[EffectLook] Play 중에는 실행하지 않음"); return; }
        var first = AssetDatabase.LoadAssetAtPath<EffectLookMap>(EffectLookMap.AssetPath);
        if (first == null || first.links.Count == 0) { Debug.Log("[EffectLook] 되돌릴 것 없음(대응표가 비어 있음)"); return; }
        int restored = 0, missing = 0;
        foreach (var path in first.links.Select(l => l.prefabPath).Distinct().ToList())
        {
            var map = AssetDatabase.LoadAssetAtPath<EffectLookMap>(EffectLookMap.AssetPath);
            if (!File.Exists(path)) { missing += map.links.Count(l => l.prefabPath == path); continue; }
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var l in map.links.Where(x => x.prefabPath == path))
            {
                var comp = root.GetComponentsInChildren<Component>(true).FirstOrDefault(c => c != null && c.GetType().Name == l.component);
                var prop = comp != null ? new SerializedObject(comp).FindProperty(l.field) : null;
                if (prop == null) { missing++; continue; }
                prop.objectReferenceValue = l.oldValue;
                prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                restored++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        var m = AssetDatabase.LoadAssetAtPath<EffectLookMap>(EffectLookMap.AssetPath);
        m.links.Clear();
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);   // 공용 저장 대신 대응표만(B50) — 프리팹은 위에서 하나씩 직접 저장함
        Debug.Log($"[EffectLook] 되돌림: 표시 칸 {restored}" + (missing > 0 ? $" · 못 찾음 {missing}" : "") + " (새 범위 표시 프리팹·재질은 남김)");
    }

    private static bool SameBytes(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
