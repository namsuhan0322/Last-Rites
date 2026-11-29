#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// [역할] 진열장 테스트 씬의 키 조작과 이름표: 1~6 테마 프로필, L 조명 세트, V 볼륨 지금↔새, F 피격 번쩍임.
/// [이유] 한 화면에서 지금(위 줄)과 새(아래 줄)를 나란히 보며 테마·조명을 바꿔 보려고(질문 6 C).
/// [근거] 셰이더 통일 명세 L20, 3.6. 값은 ShaderLookTestSceneBuilder 가 채운다.
/// </summary>
public class ShaderLookShowroom : MonoBehaviour
{
    public Volume sceneVolume;
    public VolumeProfile[] themeProfiles;     // 1~6 순서: 로비·Thema1·Thema2·탑·보스 러시·메인
    public string[] themeNames;
    public string[] themeScenePaths;          // 같은 순서, 대응표에서 옛 프로필을 찾는 데 씀
    public GameObject[] lightRigs;
    public string[] lightRigNames;
    public Renderer[] oldRowRenderers;        // 위 줄(옛 재질) — F9 가 바꾸지 않게
    public Transform[] labelTargets;
    public string[] labelNames;
    public bool converted;                    // 재질 교체 전에 만들었으면 false → "교체 전" 표시

    private int _theme, _rig;

    private void Start()
    {
        foreach (var r in oldRowRenderers) if (r != null) ShaderLookToggle.Excluded.Add(r);
        SetTheme(0);
        SetRig(0);
    }

    private void Update()
    {
        for (int i = 0; i < themeProfiles.Length && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) SetTheme(i);
        if (Input.GetKeyDown(KeyCode.L) && lightRigs.Length > 0) SetRig((_rig + 1) % lightRigs.Length);
        if (Input.GetKeyDown(KeyCode.V) && ShaderLookToggle.Instance != null)
            ShaderLookToggle.Instance.SetVolumeOld(!ShaderLookToggle.Instance.VolumeOld);
        if (Input.GetKeyDown(KeyCode.F))
            foreach (var h in FindObjectsByType<HitFlashEffect>(FindObjectsSortMode.None)) h.PlayFlash();
    }

    private void SetTheme(int i)
    {
        _theme = i;
        if (sceneVolume != null && themeProfiles[i] != null) sceneVolume.sharedProfile = themeProfiles[i];
        var t = ShaderLookToggle.Instance;
        if (t == null) return;
        var pair = t.Map != null ? t.Map.FindScene(themeScenePaths[i]) : null;
        t.OldSceneProfileOverride = pair != null ? pair.oldProfile : null;
        t.RefreshOldVolume();
    }

    private void SetRig(int i)
    {
        _rig = i;
        for (int k = 0; k < lightRigs.Length; k++) if (lightRigs[k] != null) lightRigs[k].SetActive(k == i);
    }

    private void OnGUI()
    {
        var cam = Camera.main;
        if (cam != null)
            for (int i = 0; i < labelTargets.Length; i++)
            {
                if (labelTargets[i] == null) continue;
                var p = cam.WorldToScreenPoint(labelTargets[i].position);
                if (p.z > 0) GUI.Label(new Rect(p.x - 50, Screen.height - p.y, 120, 22), labelNames[i]);
            }
        var t = ShaderLookToggle.Instance;
        string vol = t != null && t.VolumeOld ? "지금" : "새";
        GUI.Label(new Rect(10, 10, 900, 24),
            $"[진열장] 테마 {_theme + 1} {themeNames[_theme]} · 조명 {lightRigNames[_rig]} · 볼륨 {vol}   |   1~6 테마 · L 조명 · V 볼륨 · F 피격 · Tab 조절 창 · F9 재질+볼륨"
            + (converted ? "" : "   ※ 재질 교체 전 — 두 줄이 같음"));
        GUI.Label(new Rect(10, 34, 600, 24), "위 줄 = 지금(백업 재질) · 아래 줄 = 새(Painted Lit)");
    }
}
#endif
