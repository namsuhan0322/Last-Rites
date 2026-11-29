#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// [역할] Play 중 Tab 으로 여는 조절 창: 전역 스타일 · 빙하 재질 값 · 공통 볼륨 주요 값을 슬라이더로 바꾸고 숫자를 보여 준다.
/// [이유] 눈으로 맞출 값(그림자 색·붓 자국·테두리)을 Play 중에 바꿔 보고 정한 숫자를 받으려고(작업 규칙 5장).
/// [근거] 셰이더 통일 명세 L21, 3.6. 에디터에서 에셋을 바꾸므로 값은 바로 파일에 남는다("저장"은 디스크에 씀).
/// </summary>
public class ShaderLookTuner : MonoBehaviour
{
    private const string DefaultProfilePath = "Assets/DefaultVolumeProfile.asset";
    private bool _open;
    private Rect _rect = new Rect(10, 40, 380, 600);
    private Vector2 _scroll;
    private readonly List<Material> _glacier = new List<Material>();
    private VolumeProfile _default;
    private Volume _themeVolume;   // 지금 씬의 테마 프로필을 쓰는 전역 Volume(진열장은 1~6 키로 프로필이 바뀌어 Volume 을 잡아 둠)
    private const string ThemePrefix = "Assets/ShaderLook/Profiles/Theme_";

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Tab)) return;
        _open = !_open;
        if (_open) Collect();
    }

    private void Collect()
    {
        _glacier.Clear();
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m != null && !_glacier.Contains(m) && m.shader != null &&
                    (m.shader.name == ShaderLookRules.GlacierShader || m.shader.name == ShaderLookRules.IcelakeShader))
                    _glacier.Add(m);
        _default = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultProfilePath);
        _themeVolume = null;
        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (v.isGlobal && v.sharedProfile != null && AssetDatabase.GetAssetPath(v.sharedProfile).StartsWith(ThemePrefix) &&
                (_themeVolume == null || v.priority > _themeVolume.priority))
                _themeVolume = v;
    }

    private void OnGUI()
    {
        var t = ShaderLookToggle.Instance;
        string mode = t != null && t.MaterialsOld ? "지금 (F9)" : "새 (F9)";
        GUI.Label(new Rect(Screen.width - 160, 10, 150, 24), mode);
        if (_open) _rect = GUI.Window(9121, _rect, Draw, "셰이더 조절 (Tab)");
    }

    private void Draw(int id)
    {
        _scroll = GUILayout.BeginScrollView(_scroll);
        var s = ShaderLookGlobals.Current;
        if (s == null) GUILayout.Label("ShaderLookStyle 이 없음 — 재질 교체 메뉴를 먼저 실행");
        else
        {
            GUILayout.Label("── 전역 스타일 ──");
            s.shadowColor = ColorRow("그림자 색", s.shadowColor);
            s.midColor = ColorRow("경계 색", s.midColor);
            s.rampShadow = Row("램프 그림자", s.rampShadow, 0f, 1f);
            s.rampMid = Row("램프 경계", s.rampMid, 0f, 1f);
            s.rampLit = Row("램프 밝음", s.rampLit, 0f, 1f);
            s.brushStrength = Row("붓 자국 세기", s.brushStrength, 0f, 1f);
            s.rimColor = ColorRow("테두리 색", s.rimColor);
            s.rimStart = Row("테두리 시작", s.rimStart, 0f, 1f);
            s.rimEnd = Row("테두리 끝", s.rimEnd, 0f, 1f);
            s.ambientStrength = Row("환경광 세기", s.ambientStrength, 0f, 2f);
            s.highlightStrength = Row("하이라이트", s.highlightStrength, 0f, 1f);
            ShaderLookGlobals.Apply(s);
        }
        if (_glacier.Count > 0)
        {
            GUILayout.Label("── 빙하 재질 (" + _glacier.Count + "개, 같은 값) ──");
            var g = _glacier[0];
            foreach (var p in new[] { "_SmoothnessPower", "_Smoothness", "_NormalPower" })
            {
                if (!g.HasProperty(p)) continue;
                float v = Row(p, g.GetFloat(p), 0f, 2f);
                foreach (var m in _glacier) if (m.HasProperty(p)) m.SetFloat(p, v);
            }
        }
        if (_default != null)
        {
            GUILayout.Label("── 공통 볼륨 (기본 프로필) ──");
            if (_default.TryGet(out Bloom bloom)) bloom.intensity.value = Row("블룸 세기", bloom.intensity.value, 0f, 3f);
            if (_default.TryGet(out ColorAdjustments ca)) ca.contrast.value = Row("대비", ca.contrast.value, -30f, 30f);
            if (_default.TryGet(out Vignette vig)) vig.intensity.value = Row("비네트", vig.intensity.value, 0f, 1f);
        }
        var theme = _themeVolume != null ? _themeVolume.sharedProfile : null;
        if (theme != null) DrawTheme(theme);
        if (GUILayout.Button("저장 (스타일 · 빙하 재질 · 기본 프로필 · 이 씬 테마를 디스크에)"))
        {
            if (s != null) EditorUtility.SetDirty(s);
            foreach (var m in _glacier) EditorUtility.SetDirty(m);
            if (_default != null) EditorUtility.SetDirty(_default);
            if (theme != null)
            {
                EditorUtility.SetDirty(theme);
                if (theme.TryGet(out SplitToning st)) EditorUtility.SetDirty(st);
                if (theme.TryGet(out ColorAdjustments ca)) EditorUtility.SetDirty(ca);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[ShaderLookTuner] 저장함");
        }
        GUILayout.EndScrollView();
        GUI.DragWindow();
    }

    /// 이 씬 테마의 보스 색감(L26): 슬라이더를 움직였을 때만 테마 프로필에 씀(열어 보기만 하면 파일을 바꾸지 않음)
    private static void DrawTheme(VolumeProfile theme)
    {
        GUILayout.Label("── 이 씬 테마: " + theme.name + " ──");
        GUILayout.Label("  (메뉴 1번을 다시 누르면 규칙 값으로 돌아감 — 정한 숫자를 알려 주면 규칙에 옮김)");
        theme.TryGet(out SplitToning st);
        theme.TryGet(out ColorAdjustments ca);
        bool on = st != null && st.shadows.overrideState;
        Color sh = on ? st.shadows.value : Color.grey, hi = on ? st.highlights.value : Color.grey;
        float bal = on ? st.balance.value : 0f;
        float ev = ca != null && ca.postExposure.overrideState ? ca.postExposure.value : 0f;
        bool before = GUI.changed; GUI.changed = false;
        sh = ColorRow("그림자 색", sh);
        hi = ColorRow("밝은 곳 색", hi);
        bal = Row("균형", bal, -100f, 100f);
        ev = Row("노출", ev, -2f, 2f);
        if (GUI.changed)
        {
            if (st == null) { st = theme.Add<SplitToning>(false); AssetDatabase.AddObjectToAsset(st, theme); }
            if (ca == null) { ca = theme.Add<ColorAdjustments>(false); AssetDatabase.AddObjectToAsset(ca, theme); }
            st.shadows.Override(sh); st.highlights.Override(hi); st.balance.Override(bal);
            ca.postExposure.Override(ev);
        }
        GUI.changed |= before;
    }

    private static float Row(string label, float v, float min, float max)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(120));
        v = GUILayout.HorizontalSlider(v, min, max, GUILayout.Width(170));
        GUILayout.Label(v.ToString("0.###"), GUILayout.Width(50));
        GUILayout.EndHorizontal();
        return v;
    }

    private static Color ColorRow(string label, Color c)
    {
        GUILayout.Label(label + $"  ({c.r:0.00}, {c.g:0.00}, {c.b:0.00})");
        c.r = Row("  R", c.r, 0f, 1f);
        c.g = Row("  G", c.g, 0f, 1f);
        c.b = Row("  B", c.b, 0f, 1f);
        return c;
    }
}
#endif
