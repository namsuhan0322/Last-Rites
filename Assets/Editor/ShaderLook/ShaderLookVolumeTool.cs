using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// [역할] 공통 바탕(URP 기본 볼륨 프로필 값)과 씬 테마 프로필(흰 균형·비네트 색)을 맞추고, 빌드 씬 Volume 의 프로필 참조를 바꾼다. 되돌리기도.
/// [이유] 씬마다 제각각인 색 보정을 공통 바탕 + 테마 색으로 정리하려고(질문 3 B). 옛 프로필 파일은 고치지 않는다.
/// [근거] 셰이더 통일 명세 L17·L18, 3.5. 값은 ShaderLookRules(엔진 밖 테스트).
/// </summary>
public static class ShaderLookVolumeTool
{
    public const string DefaultProfilePath = "Assets/DefaultVolumeProfile.asset";
    private const string BackupPath = "Assets/ShaderLook/Backup/DefaultVolumeProfile_Backup.asset";
    private const string ProfileDir = "Assets/ShaderLook/Profiles";

    public static string ThemePath(string sceneName) => $"{ProfileDir}/Theme_{sceneName}.asset";

    /// 대응표는 매개변수로 받지 않고 파일에서 읽는다: 씬을 열면 Unity 가 지역 변수로만 잡은 에셋을 메모리에서 내려서(L23)
    private static ShaderLookMap LoadMap() => AssetDatabase.LoadAssetAtPath<ShaderLookMap>(ShaderLookMap.AssetPath);

    public static string Apply()
    {
        var def = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultProfilePath);
        if (def == null) return "기본 프로필 없음: " + DefaultProfilePath;
        var map = LoadMap();
        if (map == null) return "대응표 없음: " + ShaderLookMap.AssetPath;
        if (map.defaultProfileBackup == null)
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(BackupPath) == null) AssetDatabase.CopyAsset(DefaultProfilePath, BackupPath);
            map.defaultProfileBackup = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BackupPath);
        }
        SetBaseValues(def);
        EditorUtility.SetDirty(def);
        EditorUtility.SetDirty(map);
        AssetDatabase.SaveAssets();   // 첫 씬을 열기 전에 기본 프로필·대응표(기본 프로필 백업 연결) 저장(L23)

        int themes = 0, scenes = 0, sceneUnchanged = 0;
        string restore = EditorSceneManager.GetActiveScene().path;
        foreach (var s in EditorBuildSettings.scenes.Where(x => x.enabled))
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(s.path);
            if (!ShaderLookRules.Themes.TryGetValue(name, out var theme)) continue;
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            map = LoadMap();   // 씬을 열면 대응표가 메모리에서 내려갈 수 있음 → 파일에서 다시 읽음(L23)
            var vol = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(v => v.isGlobal);
            if (vol == null) { Debug.LogWarning($"[ShaderLook] {name}: 전역 Volume 없음"); continue; }
            var pair = map.FindScene(s.path);
            var oldProfile = pair != null ? pair.oldProfile : vol.sharedProfile;
            var themeProfile = EnsureTheme(name, theme, oldProfile);
            themes++;
            if (vol.sharedProfile == themeProfile) sceneUnchanged++;
            else
            {
                if (pair == null) map.scenes.Add(new ShaderLookMap.ScenePair { scenePath = s.path, oldProfile = vol.sharedProfile, newProfile = themeProfile });
                vol.sharedProfile = themeProfile;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                scenes++;
            }
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();   // 다음 씬을 열기 전에 대응표·테마 프로필 저장(L23)
        }
        if (!string.IsNullOrEmpty(restore)) EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
        return $"공통 바탕(기본 프로필) 값 맞춤, 테마 프로필 {themes}개, 씬 Volume 참조 바꿈 {scenes}개, 변경 없음 {sceneUnchanged}개";
    }

    /// 공통 바탕 값(명세 3.5) — 기본 프로필에 있는 효과의 값만 덮어씀
    private static void SetBaseValues(VolumeProfile p)
    {
        if (p.TryGet(out Tonemapping tm)) tm.mode.Override(TonemappingMode.Neutral);
        if (p.TryGet(out ColorAdjustments ca)) ca.contrast.Override(ShaderLookRules.BaseContrast);
        if (p.TryGet(out Bloom bloom)) { bloom.threshold.Override(ShaderLookRules.BaseBloomThreshold); bloom.intensity.Override(ShaderLookRules.BaseBloomIntensity); }
        if (p.TryGet(out Vignette vig))
        {
            vig.intensity.Override(ShaderLookRules.BaseVignetteIntensity);
            vig.smoothness.Override(ShaderLookRules.BaseVignetteSmoothness);
            vig.color.Override(Color.black);
        }
        if (p.TryGet(out ShadowsMidtonesHighlights smh))
        {
            var sh = ShaderLookRules.BaseShadows; var hi = ShaderLookRules.BaseHighlights;
            smh.shadows.Override(new Vector4(sh.R, sh.G, sh.B, sh.A));
            smh.highlights.Override(new Vector4(hi.R, hi.G, hi.B, hi.A));
        }
    }

    /// Theme_<씬>.asset: 흰 균형 + 비네트 색(+ 로비 피사계 심도). 있으면 값만 맞춤
    private static VolumeProfile EnsureTheme(string sceneName, ShaderLookRules.Theme theme, VolumeProfile oldProfile)
    {
        string path = ThemePath(sceneName);
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
        }
        if (theme.KeepOldLook) CopyOldLook(p, oldProfile);   // 로비: 옛 프로필 효과를 모두(L27). 아래 값들이 그 위에 덮음
        var wb = Get<WhiteBalance>(p);
        wb.temperature.Override(theme.Temperature);
        var vig = Get<Vignette>(p);
        vig.color.Override(new Color(theme.VignetteColor.R, theme.VignetteColor.G, theme.VignetteColor.B));
        // 분위기 세기: 옛 씬 프로필의 블룸(임계·세기)·비네트(세기·부드러움) 중 덮어쓴 값만 옮김 — (테스트 후 추가) L24
        CopyMood<Bloom>(p, oldProfile);
        CopyMood<Vignette>(p, oldProfile);
        // 보스 색감: 그림자·밝은 곳 색 + 노출 — (테스트 후 추가) L26
        SetTint(p, theme);
        // 사용자가 직접 맞춘 값(로비: 비네트 세기 · Lift·Gamma·Gain) — (테스트 후 추가) L28. 옛 값·분위기 세기보다 나중에 덮음
        SetUserValues(p, theme);
        if (theme.KeepDepthOfField && oldProfile != null && oldProfile.TryGet(out DepthOfField oldDof))
        {
            var dof = Get<DepthOfField>(p);
            for (int i = 0; i < oldDof.parameters.Count; i++)
            {
                dof.parameters[i].SetValue(oldDof.parameters[i]);
                dof.parameters[i].overrideState = oldDof.parameters[i].overrideState;
            }
            dof.active = oldDof.active;
        }
        EditorUtility.SetDirty(p);
        return p;
    }

    /// 사용자가 직접 맞춘 값(L28): 비네트 세기 · Lift·Gamma·Gain. 지정이 없는 테마는 아무것도 안 함
    private static void SetUserValues(VolumeProfile p, ShaderLookRules.Theme theme)
    {
        if (theme.VignetteIntensity.HasValue)
        {
            var vig = Get<Vignette>(p);
            vig.intensity.Override(theme.VignetteIntensity.Value);
            EditorUtility.SetDirty(vig);
        }
        if (theme.Lift.HasValue || theme.Gamma.HasValue || theme.Gain.HasValue)
        {
            var lgg = Get<LiftGammaGain>(p);
            if (theme.Lift.HasValue) lgg.lift.Override(ToVector4(theme.Lift.Value));
            if (theme.Gamma.HasValue) lgg.gamma.Override(ToVector4(theme.Gamma.Value));
            if (theme.Gain.HasValue) lgg.gain.Override(ToVector4(theme.Gain.Value));
            EditorUtility.SetDirty(lgg);
        }
    }

    private static Vector4 ToVector4(ShaderLookRules.Rgba c) => new Vector4(c.R, c.G, c.B, c.A);

    /// 옛 프로필의 켜진 효과를 모두 테마로 복사(덮어쓴 값과 그 표시 그대로, L27). 매번 옛 프로필에서 다시 복사하므로 메뉴를 여러 번 눌러도 같은 결과
    private static void CopyOldLook(VolumeProfile theme, VolumeProfile oldProfile)
    {
        if (oldProfile == null) return;
        foreach (var src in oldProfile.components)
        {
            if (src == null || !src.active) continue;
            var dst = GetByType(theme, src.GetType());
            for (int i = 0; i < src.parameters.Count; i++)
            {
                dst.parameters[i].SetValue(src.parameters[i]);
                dst.parameters[i].overrideState = src.parameters[i].overrideState;
            }
            EditorUtility.SetDirty(dst);
        }
    }

    private static VolumeComponent GetByType(VolumeProfile p, System.Type t)
    {
        foreach (var c in p.components) if (c != null && c.GetType() == t) return c;
        var n = p.Add(t, false);
        AssetDatabase.AddObjectToAsset(n, p);
        return n;
    }

    /// 보스 색감(L26): 색이 회색이 아니면 Split Toning 을, 노출이 0 이 아니면 ColorAdjustments.postExposure 를 덮어씀.
    /// 회색·0 이면 덮어쓰기를 꺼서 공통 바탕 그대로 → 메뉴를 다시 눌러도 같은 결과. ColorAdjustments 는 노출만(대비는 공통 바탕)
    private static void SetTint(VolumeProfile p, ShaderLookRules.Theme theme)
    {
        if (theme.HasTint || p.Has<SplitToning>())
        {
            var st = Get<SplitToning>(p);
            st.shadows.value = new Color(theme.SplitShadows.R, theme.SplitShadows.G, theme.SplitShadows.B);
            st.highlights.value = new Color(theme.SplitHighlights.R, theme.SplitHighlights.G, theme.SplitHighlights.B);
            st.balance.value = theme.SplitBalance;
            st.shadows.overrideState = st.highlights.overrideState = st.balance.overrideState = theme.HasTint;
            EditorUtility.SetDirty(st);
        }
        bool exposure = Mathf.Abs(theme.PostExposure) > 1e-4f;
        if (exposure || p.Has<ColorAdjustments>())
        {
            var ca = Get<ColorAdjustments>(p);
            ca.postExposure.value = theme.PostExposure;
            ca.postExposure.overrideState = exposure;
            EditorUtility.SetDirty(ca);
        }
    }

    /// 옛 프로필의 같은 효과에서 ShaderLookRules.MoodParams 값만 옮긴다(L24).
    /// 옛 프로필이 덮어쓰지 않은 값(또는 옛 효과가 없거나 꺼짐)은 테마에서도 비워 공통 바탕 값을 쓰게 함 → 메뉴를 다시 눌러도 같은 결과
    private static void CopyMood<T>(VolumeProfile theme, VolumeProfile oldProfile) where T : VolumeComponent
    {
        T old = null;
        bool has = oldProfile != null && oldProfile.TryGet(out old) && old.active;
        if (!has && !theme.Has<T>()) return;   // 옛 것도 없고 테마에도 없으면 효과를 만들지 않음
        var dst = Get<T>(theme);
        foreach (var name in ShaderLookRules.MoodParams(typeof(T).Name))
        {
            var f = typeof(T).GetField(name);
            if (f == null) { Debug.LogWarning($"[ShaderLook] {typeof(T).Name}.{name} 값을 찾지 못함"); continue; }
            var d = (VolumeParameter)f.GetValue(dst);
            var o = has ? (VolumeParameter)f.GetValue(old) : null;
            if (o != null && o.overrideState) { d.SetValue(o); d.overrideState = true; }
            else d.overrideState = false;
        }
        EditorUtility.SetDirty(dst);
    }

    private static T Get<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T c)) return c;
        c = p.Add<T>(false);
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    public static string Revert()
    {
        var map = LoadMap();
        if (map == null) return "대응표 없음 — 볼륨은 되돌리지 않음";
        int scenes = 0;
        var def = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultProfilePath);
        bool defRestored = false;
        if (def != null && map.defaultProfileBackup != null)
        {
            ShaderLookVolumes.CopyInto(def, map.defaultProfileBackup, false);
            EditorUtility.SetDirty(def);
            defRestored = true;
        }
        // 씬을 열면 대응표·프로필이 메모리에서 내려갈 수 있어 경로로 기억하고, 대응표는 씬을 열기 전에 저장(L23)
        var pairs = map.scenes.Select(p => (scenePath: p.scenePath, oldPath: p.oldProfile != null ? AssetDatabase.GetAssetPath(p.oldProfile) : null)).ToList();
        map.scenes.Clear();
        EditorUtility.SetDirty(map);
        AssetDatabase.SaveAssets();
        string restore = EditorSceneManager.GetActiveScene().path;
        foreach (var pair in pairs)
        {
            if (string.IsNullOrEmpty(pair.oldPath) || !System.IO.File.Exists(pair.scenePath)) continue;
            var scene = EditorSceneManager.OpenScene(pair.scenePath, OpenSceneMode.Single);
            var vol = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(v => v.isGlobal);
            if (vol == null) continue;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(pair.oldPath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            scenes++;
        }
        if (!string.IsNullOrEmpty(restore)) EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
        return $"기본 프로필 {(defRestored ? "되살림" : "백업 없음")}, 씬 Volume 참조 {scenes}개 되살림";
    }
}
