using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// [역할] 메뉴 "SuHan/ShaderLook/1 재질 백업 + 교체" · "2 되돌리기": 빌드 씬에서 쓰는 재질을 규칙대로 Painted Lit 로 바꾸거나(빙하는 값만)
///        백업에서 되살린다. 가공 텍스처 가져오기 설정과 전역 스타일 에셋도 맞춘다. 볼륨은 ShaderLookVolumeTool 이 맡는다.
/// [이유] 원본 재질의 셰이더를 바꾸면 프리팹·씬을 고치지 않아도 되고(L8), 백업으로 언제든 되돌리려고.
/// [근거] 셰이더 통일 명세 L8·L9·L13~L17, 3.1·3.3·3.4. 판단은 ShaderLookRules(엔진 밖 테스트).
///        여러 번 눌러도 같은 결과: 이미 바뀐 재질은 건너뛰고, 백업은 처음 한 번만 만든다.
/// </summary>
public static class ShaderLookMaterialTool
{
    private const string Root = "Assets/ShaderLook";
    private const string BackupDir = Root + "/Backup/Materials";
    private const string TextureDir = Root + "/Textures";
    private const string BrushPath = TextureDir + "/T_BrushStrokes.png";

    [MenuItem("SuHan/ShaderLook/1 재질 백업 + 교체")]
    public static void ApplyMenu()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("ShaderLook", "Play 중에는 쓸 수 없습니다.", "확인"); return; }
        if (!EditorUtility.DisplayDialog("ShaderLook 재질 교체",
                "빌드 씬에서 쓰는 재질(던전·적·드래곤·플레이어)을 Painted Lit 로 바꾸고, 빙하 값과 공통 볼륨·씬 테마 프로필을 맞춥니다.\n" +
                "바꾸기 전 원본은 Assets/ShaderLook/Backup 에 복사합니다(처음 한 번만). 빌드 씬 7개를 차례로 열어 저장합니다.",
                "교체", "취소")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var report = Apply();
        Debug.Log("[ShaderLook] " + report);
        EditorUtility.DisplayDialog("ShaderLook 재질 교체", report, "확인");
    }

    [MenuItem("SuHan/ShaderLook/2 되돌리기")]
    public static void RevertMenu()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("ShaderLook", "Play 중에는 쓸 수 없습니다.", "확인"); return; }
        if (!EditorUtility.DisplayDialog("ShaderLook 되돌리기", "대응표의 백업으로 재질·기본 프로필·씬 볼륨 참조를 되살립니다. 백업 파일은 지우지 않습니다.", "되돌리기", "취소")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var report = Revert();
        Debug.Log("[ShaderLook] " + report);
        EditorUtility.DisplayDialog("ShaderLook 되돌리기", report, "확인");
    }

    // ── 교체 ─────────────────────────────────────────────────────
    public static string Apply()
    {
        EnsureFolder(BackupDir); EnsureFolder(TextureDir); EnsureFolder(Root + "/Profiles"); EnsureFolder(Root + "/Resources");
        var painted = Shader.Find(ShaderLookRules.PaintedShaderName);
        if (painted == null) return "Painted Lit 셰이더를 찾지 못함 — 셰이더 오류를 Console 에서 확인";
        var map = LoadOrCreateMap();
        int changed = 0, unchanged = 0, glacier = 0, glacierUnchanged = 0;
        var skipped = new Dictionary<string, int>();

        int texFixed = FixPaintedTextureImport();
        EnsureStyle();

        // 1) 판단: 하나라도 바꾸기 전에 모두 먼저 판단한다.
        //    재질 변형(Material Variant)은 부모를 바꾸면 셰이더가 따라 바뀌어, 차례대로 하면 "이미 Painted Lit"로 잘못 보여서(L22)
        var work = new List<(Material mat, ShaderLookRules.Kind kind)>();
        foreach (var path in BuildSceneMaterialPaths())
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.shader == null) continue;
            bool transparent = mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") || (mat.HasProperty("_Surface") && mat.GetFloat("_Surface") > 0.5f);
            var kind = ShaderLookRules.Classify(mat.shader.name, path, transparent, out var why);
            switch (kind)
            {
                case ShaderLookRules.Kind.AlreadyPainted: unchanged++; break;
                case ShaderLookRules.Kind.Skip:
                    if (why != "대상 셰이더 아님") { skipped.TryGetValue(why, out var n); skipped[why] = n + 1; }
                    break;
                case ShaderLookRules.Kind.Glacier:
                case ShaderLookRules.Kind.Icelake:
                    if (map.FindByCurrent(mat) != null) { glacierUnchanged++; break; }
                    work.Add((mat, kind));
                    break;
                default:
                    work.Add((mat, kind));
                    break;
            }
        }
        // 2) 백업: 모두 먼저 백업(변형의 백업은 부모 연결을 끊고 지금 보이는 값으로, Backup 참고)
        var backups = work.Select(w => Backup(map, w.mat)).ToList();
        EditorUtility.SetDirty(map);
        AssetDatabase.SaveAssets();
        // 3) 바꾸기: 원래 값은 백업에서 읽음 → 변형에도 자기 텍스처(날개·파랑 드래곤)가 들어감(L22)
        for (int i = 0; i < work.Count; i++)
        {
            var (mat, kind) = work[i];
            if (kind == ShaderLookRules.Kind.Glacier || kind == ShaderLookRules.Kind.Icelake) { ApplyGlacier(mat, kind, backups[i]); glacier++; }
            else { Convert(mat, backups[i], kind, painted); changed++; }
        }
        EditorUtility.SetDirty(map);
        AssetDatabase.SaveAssets();
        // 볼륨 도구는 씬을 열 때마다 대응표를 파일에서 다시 읽는다. 씬을 열면 Unity 가 지역 변수로만 잡은 에셋(대응표·스타일)을
        // 메모리에서 내려서, 그 뒤에 쓰면 MissingReferenceException 이 나고 고친 내용이 저장되지 않음(L23, 2026-11-14 메뉴 1번 오류)
        string vol = ShaderLookVolumeTool.Apply();
        AssetDatabase.SaveAssets();
        ShaderLookGlobals.Apply(AssetDatabase.LoadAssetAtPath<ShaderLookStyle>(ShaderLookStyle.AssetPath));

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"재질 교체 {changed}개, 변경 없음(이미 Painted Lit) {unchanged}개");
        sb.AppendLine($"빙하 값 {glacier}개, 변경 없음 {glacierUnchanged}개");
        foreach (var kv in skipped) sb.AppendLine($"제외 {kv.Value}개 — {kv.Key}");
        sb.AppendLine($"가공 텍스처 가져오기 설정 {texFixed}장");
        sb.Append(vol);
        return sb.ToString();
    }

    /// 빌드에 켜진 씬이 (간접으로라도) 쓰는 재질 경로
    public static List<string> BuildSceneMaterialPaths()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        return AssetDatabase.GetDependencies(scenes, true).Where(p => p.EndsWith(".mat")).Distinct().OrderBy(p => p).ToList();
    }

    private static ShaderLookMap LoadOrCreateMap()
    {
        var map = AssetDatabase.LoadAssetAtPath<ShaderLookMap>(ShaderLookMap.AssetPath);
        if (map != null) return map;
        map = ScriptableObject.CreateInstance<ShaderLookMap>();
        AssetDatabase.CreateAsset(map, ShaderLookMap.AssetPath);
        return map;
    }

    /// 원본 복사본(처음 한 번만) + 대응표 한 줄
    private static Material Backup(ShaderLookMap map, Material mat)
    {
        var pair = map.FindByCurrent(mat);
        if (pair != null && pair.backup != null) return pair.backup;
        string src = AssetDatabase.GetAssetPath(mat);
        string guid = AssetDatabase.AssetPathToGUID(src).Substring(0, 8);   // 팩마다 같은 이름이 있어 GUID 앞 8자를 붙임
        string dst = $"{BackupDir}/{Path.GetFileNameWithoutExtension(src)}__{guid}.mat";
        if (!File.Exists(dst)) AssetDatabase.CopyAsset(src, dst);
        var backup = AssetDatabase.LoadAssetAtPath<Material>(dst);
        if (backup.parent != null)
        {
            // 재질 변형의 복사본은 부모(곧 바뀔 원본)를 가리킴 → 부모가 바뀌면 백업도 따라 바뀜.
            // 연결을 끊고 지금 보이는 값(부모에서 물려받은 값 포함)을 그대로 넣는다(L22). 반드시 어떤 재질도 바꾸기 전에 불림(Apply 2단계).
            backup.parent = null;
            backup.shader = mat.shader;
            backup.CopyPropertiesFromMaterial(mat);
            backup.shaderKeywords = mat.shaderKeywords;
            backup.renderQueue = mat.rawRenderQueue;
            EditorUtility.SetDirty(backup);
        }
        if (pair == null) map.materials.Add(new ShaderLookMap.MaterialPair { current = mat, backup = backup });
        else pair.backup = backup;
        return backup;
    }

    private static void Convert(Material mat, Material src, ShaderLookRules.Kind kind, Shader painted)
    {
        // 1) 원래 값 읽기 — 백업(src)에서. 재질 변형은 부모가 먼저 바뀌면 자기 원래 값이 안 보여서(L22). 백업이 없으면 자신
        if (src == null) src = mat;
        var keywords = new HashSet<string>(src.shaderKeywords);
        var setTextures = new HashSet<string>(src.GetTexturePropertyNames().Where(n => src.GetTexture(n) != null));
        var plan = ShaderLookRules.Plan(kind, keywords, setTextures);
        var tex = new Dictionary<string, Texture>(); var fl = new Dictionary<string, float>(); var col = new Dictionary<string, Color>();
        var st = new Dictionary<string, (Vector2 scale, Vector2 offset)>();
        foreach (var m in plan.Moves)
        {
            if (!src.HasProperty(m.From)) continue;
            switch (m.Type)
            {
                case ShaderLookRules.PropType.Texture:
                    tex[m.To] = src.GetTexture(m.From);
                    st[m.To] = (src.GetTextureScale(m.From), src.GetTextureOffset(m.From));
                    break;
                case ShaderLookRules.PropType.Float: fl[m.To] = src.GetFloat(m.From) * m.Scale; break;
                case ShaderLookRules.PropType.Color: col[m.To] = src.GetColor(m.From); break;
            }
        }
        // 2) 셰이더 교체 후 값 넣기
        mat.shader = painted;
        foreach (var kv in tex)
        {
            var t = kv.Value;
            if (kv.Key == "_BaseMap" && t != null)
            {
                string pn = ShaderLookRules.PaintedNameFor(t.name);   // 드래곤 알베도 → 칠한 복사본(L16)
                if (pn != null)
                {
                    var pt = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureDir}/{pn}.png");
                    if (pt != null) t = pt; else Debug.LogWarning($"[ShaderLook] 가공 텍스처 없음: {pn}.png — paint_dragon.py 를 먼저 돌리세요");
                }
            }
            mat.SetTexture(kv.Key, t);
            mat.SetTextureScale(kv.Key, st[kv.Key].scale);
            mat.SetTextureOffset(kv.Key, st[kv.Key].offset);
        }
        foreach (var kv in fl) mat.SetFloat(kv.Key, kv.Value);
        foreach (var kv in col) mat.SetColor(kv.Key, kv.Value);
        foreach (var kv in plan.Floats) mat.SetFloat(kv.Key, kv.Value);
        foreach (var kv in plan.Colors) mat.SetColor(kv.Key, new Color(kv.Value.R, kv.Value.G, kv.Value.B, kv.Value.A));
        // 3) 키워드: 이 셰이더의 키워드만 계획대로, 토글 값도 맞춤(재질 창 표시)
        mat.shaderKeywords = new string[0];
        foreach (var kv in ShaderLookRules.KeywordToggles)
        {
            bool on = plan.Keywords.Contains(kv.Key);
            mat.SetFloat(kv.Value, on ? 1f : 0f);
            if (on) mat.EnableKeyword(kv.Key);
        }
        mat.renderQueue = plan.Keywords.Contains("_ALPHATEST_ON") ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
        EditorUtility.SetDirty(mat);
    }

    private static void ApplyGlacier(Material mat, ShaderLookRules.Kind kind, Material backup)
    {
        // 채도는 백업(원래 값)에서 계산 → 여러 번 눌러도 같은 결과
        var c = backup != null && backup.HasProperty("_Color") ? backup.GetColor("_Color") : Color.white;
        var v = ShaderLookRules.GlacierValues(kind, new ShaderLookRules.Rgba(c.r, c.g, c.b, c.a));
        foreach (var kv in v.Floats) if (mat.HasProperty(kv.Key)) mat.SetFloat(kv.Key, kv.Value);
        foreach (var kv in v.Colors) if (mat.HasProperty(kv.Key)) mat.SetColor(kv.Key, new Color(kv.Value.R, kv.Value.G, kv.Value.B, kv.Value.A));
        EditorUtility.SetDirty(mat);
    }

    /// 칠한 텍스처: 원본의 가져오기 설정을 복사하고 최대 2048. 붓 자국 무늬: 회색조·반복·sRGB 끔
    private static int FixPaintedTextureImport()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            bool dirty = false;
            if (path == BrushPath)
            {
                if (imp.sRGBTexture || imp.wrapMode != TextureWrapMode.Repeat || imp.textureType != TextureImporterType.SingleChannel)
                {
                    imp.textureType = TextureImporterType.SingleChannel;
                    imp.sRGBTexture = false;
                    imp.wrapMode = TextureWrapMode.Repeat;
                    dirty = true;
                }
            }
            else if (name.EndsWith(ShaderLookRules.PaintedSuffix))
            {
                string orig = name.Substring(0, name.Length - ShaderLookRules.PaintedSuffix.Length);
                var srcGuid = AssetDatabase.FindAssets(orig + " t:Texture2D").Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == orig && !p.StartsWith(Root));
                var src = srcGuid != null ? AssetImporter.GetAtPath(srcGuid) as TextureImporter : null;
                if (src != null && imp.userData != "ShaderLook:copied")
                {
                    var s = new TextureImporterSettings();
                    src.ReadTextureSettings(s);
                    imp.SetTextureSettings(s);
                    var ps = src.GetPlatformTextureSettings("Standalone");
                    ps.maxTextureSize = Mathf.Min(ps.overridden ? ps.maxTextureSize : src.maxTextureSize, ShaderLookRules.PaintedMaxSize);
                    imp.SetPlatformTextureSettings(ps);
                    imp.maxTextureSize = ShaderLookRules.PaintedMaxSize;
                    imp.userData = "ShaderLook:copied";   // 다시 눌러도 다시 가져오지 않게
                    dirty = true;
                }
            }
            if (dirty) { imp.SaveAndReimport(); n++; }
        }
        return n;
    }

    private static ShaderLookStyle EnsureStyle()
    {
        var style = AssetDatabase.LoadAssetAtPath<ShaderLookStyle>(ShaderLookStyle.AssetPath);
        if (style == null)
        {
            style = ScriptableObject.CreateInstance<ShaderLookStyle>();
            AssetDatabase.CreateAsset(style, ShaderLookStyle.AssetPath);
        }
        if (style.brushTexture == null)
        {
            style.brushTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(BrushPath);
            EditorUtility.SetDirty(style);
        }
        return style;
    }

    // ── 되돌리기 ──────────────────────────────────────────────────
    public static string Revert()
    {
        var map = AssetDatabase.LoadAssetAtPath<ShaderLookMap>(ShaderLookMap.AssetPath);
        if (map == null) return "대응표가 없음 — 되돌릴 것이 없습니다.";
        int n = 0;
        foreach (var p in map.materials)
        {
            if (p.current == null || p.backup == null) continue;
            p.current.shader = p.backup.shader;
            p.current.CopyPropertiesFromMaterial(p.backup);
            p.current.shaderKeywords = p.backup.shaderKeywords;
            p.current.renderQueue = p.backup.renderQueue;
            EditorUtility.SetDirty(p.current);
            n++;
        }
        map.materials.Clear();
        EditorUtility.SetDirty(map);
        AssetDatabase.SaveAssets();   // 볼륨 되돌리기가 씬을 열기 전에 저장(씬을 열면 대응표가 메모리에서 내려감, L23)
        string vol = ShaderLookVolumeTool.Revert();
        AssetDatabase.SaveAssets();
        return $"재질 {n}개 되살림\n" + vol;
    }

    internal static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
