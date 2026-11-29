#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// [역할] 진열장 테스트 씬(EffectLookTest)의 키 조작: 1~6 맵 테마(볼륨 + 그 맵의 진홍) · Space 다시 재생 · ←→ 차오름 시간 ·
///        ↑↓ 멈춤/진행 · T 범위 표시 끄기(하드 흉내). 모양 이름표와 키 안내를 늘 보여 준다.
/// [이유] 범위 표시 모양 5종을 실제 바닥 재질 3줄 위에서 맵 후처리를 바꿔 가며 반복해 보고 값을 맞추려고(작업 규칙 5장).
/// [근거] 이펙트 밝기·색 맞추기 명세 3.7. 값은 EffectLookTestSceneBuilder 가 채운다. 조절 창은 EffectLookTuner(G 키, 모든 씬).
/// </summary>
public class EffectLookShowroom : MonoBehaviour
{
    public Volume sceneVolume;
    public VolumeProfile[] themeProfiles;   // 1~6 순서: 로비·Thema1·Thema2·탑·보스 러시·메인
    public string[] themeNames;
    public string[] themeScenes;            // 같은 순서의 씬 이름(진홍 고르기)
    public Telegraph[] telegraphs;
    public Transform[] labelTargets;
    public string[] labelNames;
    public float duration = 1.5f;           // 차오름 시간(←→ 로 0.5~5초)
    public float gap = 0.4f;                // 사라진 뒤 다시 나타날 때까지(초)

    private int _theme = 1;
    private bool _paused;
    private float _waitUntil;

    private void Start()
    {
        SetTheme(_theme);
        Restart();
    }

    private void Update()
    {
        for (int i = 0; i < themeProfiles.Length && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) SetTheme(i);
        if (Input.GetKeyDown(KeyCode.Space)) Restart();
        if (Input.GetKeyDown(KeyCode.LeftArrow)) duration = Mathf.Max(0.5f, duration - 0.25f);
        if (Input.GetKeyDown(KeyCode.RightArrow)) duration = Mathf.Min(5f, duration + 0.25f);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            _paused = !_paused;
            foreach (var t in telegraphs) if (t != null) t.SetPaused(_paused);
        }
        if (Input.GetKeyDown(KeyCode.T)) TelegraphSettings.Enabled = !TelegraphSettings.Enabled;

        // 모두 사라지면 gap 뒤에 다시
        bool any = false;
        foreach (var t in telegraphs) if (t != null && t.IsPlaying) { any = true; break; }
        if (!any)
        {
            if (_waitUntil <= 0f) _waitUntil = Time.time + gap;
            else if (Time.time >= _waitUntil) Restart();
        }
    }

    private void Restart()
    {
        _waitUntil = 0f;
        foreach (var t in telegraphs) if (t != null) { t.Play(duration); t.SetPaused(_paused); }
    }

    private void SetTheme(int i)
    {
        if (i < 0 || i >= themeProfiles.Length) return;
        _theme = i;
        if (sceneVolume != null && themeProfiles[i] != null) sceneVolume.sharedProfile = themeProfiles[i];
        TelegraphSettings.SceneOverride = themeScenes[i];
    }

    private void OnGUI()
    {
        var cam = Camera.main;
        if (cam != null)
            for (int i = 0; i < labelTargets.Length; i++)
            {
                if (labelTargets[i] == null) continue;
                var p = cam.WorldToScreenPoint(labelTargets[i].position);
                if (p.z > 0) GUI.Label(new Rect(p.x - 40, Screen.height - p.y, 160, 22), labelNames[i]);
            }
        GUI.Label(new Rect(10, 10, 1100, 24),
            $"[진열장] 테마 {_theme + 1} {themeNames[_theme]} · 차오름 {duration:0.00}초{(_paused ? " (멈춤)" : "")} · 범위 표시 {(TelegraphSettings.Enabled ? "켜짐" : "꺼짐(하드 흉내)")}"
            + "   |   1~6 테마 · Space 다시 · ←→ 시간 · ↑↓ 멈춤 · T 끄기 · G 조절 창");
        GUI.Label(new Rect(10, 34, 900, 24), "위 줄 던전 돌 바닥 · 가운데 얼음 · 아래 나무 바닥 — 색은 고른 테마 맵의 진홍");
    }
}
#endif
