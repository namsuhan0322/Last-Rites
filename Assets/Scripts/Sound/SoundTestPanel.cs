using UnityEngine;

/// <summary>
/// [역할] 소리 테스트 씬(SoundTest)의 확인 창: 소리 표의 모든 줄을 그룹별 버튼으로 틀기 · 옛 이름 호출(다리) 버튼 ·
///        3D 거리 큐브 · 시간 멈춤 토글 · 볼륨 칸 3개 · 상태 글씨(그룹별 지금 나는 소리 수 · 게임 소리 멈춤 · 지금 BGM · 마지막 경고).
///        누를 때마다 "[SoundTest]" 줄을 로그에 남겨 체크리스트 답을 Editor.log 로 맞춰 본다.
/// [이유] 전역 5장 — 테스트가 쉽도록 눈에 보이는 피드백, 테스트 씬은 메뉴 한 번으로 다시 만듦(SuHan/Setup Sound Test).
/// [근거] 사운드 전면 개편 명세 S14 · 3.4
/// </summary>
public class SoundTestPanel : MonoBehaviour
{
    public Transform cube;                 // 3D 거리 확인용(씬 빌더가 연결)
    private Rect _win = new Rect(10, 10, 520, 760);
    private Vector2 _scroll;
    private int _tab;                      // 0 UI · 1 적 · 2 플레이어 · 3 BGM
    private bool _moveCube, _timeStopped;
    private float _nextHit;
    private readonly int[] _vol = { 10, 10, 10 };
    private static readonly string[] Tabs = { "UI", "적", "플레이어", "BGM" };
    private static readonly string[] VolParams = { "Master", "BGM", "SFX" };
    private static readonly string[] VolNames = { "마스터", "배경음", "효과음" };

    private void Update()
    {
        if (cube == null) return;
        var cam = Camera.main;
        if (_moveCube && cam != null)
        {
            // 듣는 위치(카메라)에서 2 ~ 40 거리로 6초마다 오감 — 3D 소리는 5 안에서 가장 크고 30 밖에서 거의 안 들려야 함
            float d = Mathf.Lerp(2f, 40f, Mathf.PingPong(Time.unscaledTime / 3f, 1f));
            cube.position = cam.transform.position + cam.transform.forward * d;
            if (Time.unscaledTime >= _nextHit)
            {
                _nextHit = Time.unscaledTime + 0.6f;
                SoundFx.PlayAt(SoundId.GreatSwordHit, cube.position);
            }
        }
    }

    private void OnGUI()
    {
        _win = GUI.Window(9301, _win, DrawWindow, "소리 테스트 (사운드 개편 1a)");
        DrawStatus();
    }

    private void DrawWindow(int id)
    {
        var p = SoundPlayer.Instance;
        if (p == null || p.Bank == null) { GUILayout.Label("소리 표가 없습니다 — 메뉴 SuHan/Sound/2 소리 표 만들기"); GUI.DragWindow(); return; }

        _tab = GUILayout.Toolbar(_tab, Tabs);
        _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(330));
        foreach (var e in p.Bank.entries)
        {
            if ((int)e.group != _tab) continue;
            GUILayout.BeginHorizontal();
            string label = $"{e.id}  ({(e.legacy.Length > 0 ? e.legacy[0] : "-")}, {(e.space == SoundSpace.ThreeD ? "3D" : "2D")}, {e.volume:0.##}{(e.loop ? ", 반복" : "")})";
            if (GUILayout.Button(label))
            {
                if (e.group == SoundGroup.Bgm) SoundFx.PlayBgm(e.id);
                else if (e.space == SoundSpace.ThreeD) SoundFx.PlayAt(e.id, cube != null ? cube.position : Vector3.zero);
                else SoundFx.Play(e.id);
                Log("표 " + e.id);
            }
            if ((e.loop || e.group == SoundGroup.Bgm) && GUILayout.Button("멈춤", GUILayout.Width(60)))
            {
                if (e.group == SoundGroup.Bgm) SoundFx.StopBgm(); else SoundFx.Stop(e.id);
                Log("멈춤 " + e.id);
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();

        GUILayout.Label("── 옛 이름 호출(다리) ──");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("PlaySound(\"WolfBite\")")) { SoundManager.Instance.PlaySound("WolfBite"); Log("옛 PlaySound WolfBite"); }
        if (GUILayout.Button("PlaySFX(\"GS_001\")")) { SFXManager.Instance.PlaySFX("GS_001", cube != null ? cube.position : Vector3.zero); Log("옛 PlaySFX GS_001"); }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("날갯짓 반복 켜기")) { SoundManager.Instance.PlaySound("DragonWingFlap"); Log("옛 PlaySound DragonWingFlap"); }
        if (GUILayout.Button("날갯짓 끄기")) { SoundManager.Instance.StopSound("DragonWingFlap"); Log("옛 StopSound DragonWingFlap"); }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("PlayBGM(\"LobbyBGM\")")) { SoundManager.Instance.PlayBGM("LobbyBGM"); Log("옛 PlayBGM LobbyBGM"); }
        if (GUILayout.Button("PlayBGM(\"\") 끄기")) { SoundManager.Instance.PlayBGM(""); Log("옛 PlayBGM 빈 이름"); }
        if (GUILayout.Button("없는 이름")) { SoundManager.Instance.PlaySound("없는소리"); Log("옛 PlaySound 없는소리"); }
        GUILayout.EndHorizontal();

        GUILayout.Label("── 3D · 시간 · 볼륨 ──");
        bool mv = GUILayout.Toggle(_moveCube, " 큐브 오가며 GS_002 반복(3D 거리 2 ~ 40)");
        if (mv != _moveCube) { _moveCube = mv; Log("큐브 " + (mv ? "켬" : "끔")); }
        bool ts = GUILayout.Toggle(_timeStopped, " 시간 멈춤(timeScale 0)");
        if (ts != _timeStopped) { _timeStopped = ts; Time.timeScale = ts ? 0f : 1f; Log("시간 " + (ts ? "멈춤" : "다시")); }
        for (int i = 0; i < 3; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{VolNames[i]} {_vol[i]}", GUILayout.Width(90));
            int v = Mathf.RoundToInt(GUILayout.HorizontalSlider(_vol[i], 0, SoundRules.VolumeSteps));
            if (v != _vol[i])
            {
                _vol[i] = v;
                if (p.Bank.mixer != null) p.Bank.mixer.SetFloat(VolParams[i], SoundRules.StepToDb(v));
                Log($"볼륨 {VolNames[i]} {v} ({SoundRules.StepToDb(v):0.0}dB)");
            }
            GUILayout.EndHorizontal();
        }
        GUI.DragWindow();
    }

    private void DrawStatus()
    {
        var p = SoundPlayer.Instance;
        if (p == null) return;
        var r = new Rect(Screen.width - 330, 10, 320, 150);
        GUI.Box(r, "");
        GUILayout.BeginArea(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12));
        GUILayout.Label($"지금 나는 소리 — UI {p.ActiveCount(SoundGroup.UI)} · 적 {p.ActiveCount(SoundGroup.Enemy)} · 플레이어 {p.ActiveCount(SoundGroup.Player)} · BGM {p.ActiveCount(SoundGroup.Bgm)}");
        GUILayout.Label($"게임 소리 멈춤: {(p.GamePaused ? "예" : "아니요")}   (timeScale {Time.timeScale})");
        GUILayout.Label($"지금 BGM: {p.CurrentBgm}   표 {p.EntryCount}줄");
        GUILayout.Label($"마지막 경고: {p.LastWarning}");
        GUILayout.EndArea();
    }

    private void Log(string what)
    {
        var p = SoundPlayer.Instance;
        if (p == null) return;
        Debug.Log($"[SoundTest] 누름: {what} | UI {p.ActiveCount(SoundGroup.UI)} · 적 {p.ActiveCount(SoundGroup.Enemy)} · 플레이어 {p.ActiveCount(SoundGroup.Player)} · BGM {p.ActiveCount(SoundGroup.Bgm)} | 멈춤 {(p.GamePaused ? "예" : "아니요")} | BGM {p.CurrentBgm}");
    }
}
