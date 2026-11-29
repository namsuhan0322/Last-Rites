using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [역할] 소리 공통 틀의 재생기: 소리 표(SoundBank)를 읽어 2D 풀 · 3D 풀 · BGM 재생기로 소리를 낸다.
///        같은 소리 동시 재생 수 · 최소 간격, 반복 소리 멈추기, 시간이 멈추면(timeScale 0) 적 · 플레이어 소리 멈추기,
///        시작할 때 저장된 볼륨을 믹서에 넣기, 옛 매니저(SoundManager · SFXManager)가 없으면 빈 다리 만들기.
///        (1b) UI 소리 요청을 프레임마다 모아 하나만 내고, 화면 전체 UI 클릭 · 호버 감지(UIPointerSound)를 돌린다.
/// [이유] 지금은 소리 길이 SoundManager(2D, MainScene 에만 있음) · SFXManager(3D) 로 나뉘고, 일시정지에도 소리가 계속 나며,
///        저장 볼륨은 설정창 Start 에서만 들어간다. 한곳에서 스스로 생겨 씬이 바뀌어도 남게 한다(EffectLookTuner 와 같은 자동 생성).
///        판단은 SoundRules(엔진 없음)에 있고 여기는 엔진 쪽 손발만 한다.
/// [근거] 사운드 전면 개편 명세 S10 ~ S14 · 3.1 · 3.3
/// </summary>
public class SoundPlayer : MonoBehaviour
{
    private const int Max2D = 32;   // 2D 재생기는 모자라면 늘림(지금 SoundManager 는 소리마다 하나 — 39개였음)
    private const int Pool3D = 15;  // 3D 는 지금 SFXManager 풀 크기 그대로(모자라면 건너뜀 — 지금과 같음)

    private sealed class Voice
    {
        public AudioSource src;
        public SoundBank.Entry entry;   // null = 비어 있음
        public float startTime;
    }

    private static SoundPlayer _instance;
    private static bool _quitting;

    private SoundBank _bank;
    private readonly Dictionary<SoundId, SoundBank.Entry> _byId = new Dictionary<SoundId, SoundBank.Entry>();
    private readonly SoundLegacyIndex _legacy = new SoundLegacyIndex();
    private readonly Dictionary<SoundId, float> _lastPlay = new Dictionary<SoundId, float>();
    private readonly List<Voice> _voices2D = new List<Voice>();
    private readonly List<Voice> _voices3D = new List<Voice>();
    private AudioSource _bgm;
    private SoundBank.Entry _bgmEntry;
    private bool _paused;
    // 1b: 한 프레임에 모인 UI 소리 요청 — LateUpdate 에서 UISoundRules.PickOne 으로 하나만 냄(명세 S16)
    private readonly List<SoundId> _uiRequests = new List<SoundId>();
    private readonly UIPointerSound _pointer = new UIPointerSound();
    /// 1b 체크리스트 확인용: 낸 UI 소리를 로그에 남김(1b 가 끝나면 끔 — 명세 S20)
    public static bool LogUI = true;

    /// 테스트 창 · 로그 확인용
    public string LastWarning { get; private set; } = "";
    public string CurrentBgm => _bgmEntry != null && _bgm != null && _bgm.isPlaying ? _bgmEntry.id.ToString() : "(없음)";
    public bool GamePaused => _paused;
    public int EntryCount => _bank != null ? _bank.entries.Count : 0;
    public SoundBank Bank => _bank;

    /// 처음 부를 때 스스로 생김(게임이 끝나는 중이면 null)
    public static SoundPlayer Instance
    {
        get
        {
            if (_instance == null && !_quitting && Application.isPlaying)
            {
                var go = new GameObject("SoundPlayer");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<SoundPlayer>();
            }
            return _instance;
        }
    }

    // 도메인 다시 불러오기를 끈 Play 에서도 처음 상태로(Enter Play Mode 설정)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { _instance = null; _quitting = false; }

    // 게임 시작: 재생기를 만들고, 옛 매니저가 없으면(MainScene 이 아닌 씬에서 바로 Play) 빈 다리를 만듦 — 명세 S14
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Instance == null) return;
        if (SoundManager.Instance == null) new GameObject("SoundManager (다리)").AddComponent<SoundManager>();
        if (SFXManager.Instance == null) new GameObject("SFXManager (다리)").AddComponent<SFXManager>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        _bank = Resources.Load<SoundBank>(SoundBank.ResourcePath);
        if (_bank == null) { Warn("[SoundPlayer] 소리 표가 없습니다 — 메뉴 SuHan/Sound/2 소리 표 만들기"); }
        else
        {
            foreach (var e in _bank.entries)
            {
                if (e == null || _byId.ContainsKey(e.id)) continue;
                _byId.Add(e.id, e);
                _legacy.Add((int)e.id, e.legacy);
            }
            foreach (var p in _legacy.Problems) Warn("[SoundPlayer] " + p);
        }
        _bgm = gameObject.AddComponent<AudioSource>();
        _bgm.playOnAwake = false;
        _bgm.loop = true;
        _bgm.ignoreListenerPause = true;   // BGM 은 일시정지 중에도 계속(명세 3.3)
        for (int i = 0; i < Pool3D; i++) _voices3D.Add(NewVoice($"3D_{i}", true));
        Debug.Log($"[SoundPlayer] 시작 — 표 {_byId.Count}줄, 옛 이름 {_legacy.Count}개");
    }

    private IEnumerator Start()
    {
        // 저장된 볼륨을 믹서에 넣음 — 믹서는 Awake 에서 넣은 값을 무시하는 알려진 문제가 있어 한 프레임 뒤(명세 3.3)
        yield return null;
        if (_bank == null || _bank.mixer == null) yield break;
        var data = SaveDataHolder.Instance != null ? SaveDataHolder.Instance.currentData : null;
        int m = data != null ? data.masterVolume : SoundRules.VolumeSteps;
        int b = data != null ? data.bgmVolume : SoundRules.VolumeSteps;
        int s = data != null ? data.sfxVolume : SoundRules.VolumeSteps;
        _bank.mixer.SetFloat("Master", SoundRules.StepToDb(m));
        _bank.mixer.SetFloat("BGM", SoundRules.StepToDb(b));
        _bank.mixer.SetFloat("SFX", SoundRules.StepToDb(s));
        Debug.Log($"[SoundPlayer] 저장 볼륨 넣음 — 마스터 {m} · 배경음 {b} · 효과음 {s}{(data == null ? " (저장 데이터 없음, 기본값)" : "")}");
    }

    private void Update()
    {
        // 시간이 멈추면 적 · 플레이어 소리를 멈춤(UI · BGM 재생기는 ignoreListenerPause) — 명세 3.3
        bool want = SoundRules.ShouldPauseGame(Time.timeScale);
        if (want != _paused)
        {
            _paused = want;
            AudioListener.pause = want;
            Debug.Log($"[SoundPlayer] 게임 소리 {(want ? "멈춤" : "다시")} (timeScale {Time.timeScale})");
        }
        // 끝난 소리 칸 비우기. 일시정지로 멈춘 소리는 isPlaying 이 거짓일 수 있어 그동안은 비우지 않음(이어서 나야 하니까)
        Release(_voices2D);
        Release(_voices3D);
    }

    private void LateUpdate()
    {
        // 화면 전체 클릭 · 호버 감지 → 이 프레임의 UI 요청(코드가 부른 결과 소리 포함) 중 하나만 냄
        _pointer.Tick(this);
        if (_uiRequests.Count == 0) return;
        var pick = UISoundRules.PickOne(_uiRequests);
        if (LogUI && pick != SoundId.None)
            Debug.Log($"[SoundPlayer][UI] {pick}{(_uiRequests.Count > 1 ? " (요청 " + string.Join(" · ", _uiRequests) + ")" : "")}");
        _uiRequests.Clear();
        if (pick != SoundId.None) PlayEntry(Find(pick, pick.ToString()), Vector3.zero, false, 1f);
    }

    /// UI 소리 요청(같은 프레임에 여럿이면 LateUpdate 에서 하나만 — UISoundRules.PickOne)
    public void RequestUI(SoundId id)
    {
        if (id != SoundId.None) _uiRequests.Add(id);
    }

    private void Release(List<Voice> list)
    {
        foreach (var v in list)
            if (v.entry != null && !v.src.isPlaying && (!AudioListener.pause || v.src.ignoreListenerPause)) v.entry = null;
    }

    private void OnApplicationQuit() { _quitting = true; }

    private void OnDestroy()
    {
        if (_instance != this) return;
        if (_paused) AudioListener.pause = false;   // 멈춘 채 남지 않게
        _instance = null;
    }

    // ───────── 새 이름표로 부르기(1b ~) ─────────

    public void Play(SoundId id) => PlayEntry(Find(id, id.ToString()), Vector3.zero, false, 1f);

    public void PlayAt(SoundId id, Vector3 position, float volumeScale = 1f) => PlayEntry(Find(id, id.ToString()), position, true, volumeScale);

    public void Stop(SoundId id)
    {
        StopWhere(_voices2D, id);
        StopWhere(_voices3D, id);
        if (_bgmEntry != null && _bgmEntry.id == id) { _bgm.Stop(); _bgmEntry = null; }
    }

    /// BGM 바꾸기: 지금 PlayBGM 처럼 반복 소리를 전부 끄고 틂(씬이 바뀔 때 날갯짓 · 브레스 반복이 남지 않게, 명세 3.3)
    public void PlayBgm(SoundId id)
    {
        StopAllLoops();
        var e = Find(id, id.ToString());
        if (e != null) PlayOnBgm(e);
    }

    public void StopBgm()
    {
        StopAllLoops();
        _bgm.Stop();
        _bgmEntry = null;
    }

    // ───────── 옛 이름(다리) ─────────

    public void PlayLegacy(string name)
    {
        if (TryLegacy(name, out var e)) PlayEntry(e, Vector3.zero, false, 1f);
        else Warn("사운드 : " + name + " 없습니다.");              // 지금 SoundManager 와 같은 경고
    }

    public void StopLegacy(string name)
    {
        if (TryLegacy(name, out var e)) Stop(e.id);                 // 지금처럼 없는 이름은 조용히 넘어감
    }

    public void PlayLegacyAt(string name, Vector3 position, float volumeScale)
    {
        if (TryLegacy(name, out var e)) PlayEntry(e, position, true, volumeScale);
        else Warn($"[SFXManager] {name} 클립을 찾을 수 없습니다!");  // 지금 SFXManager 와 같은 경고
    }

    public void PlayBgmLegacy(string name)
    {
        if (SoundRules.IsStopBgm(name)) { StopBgm(); return; }      // 로딩 씬 PlayBGM("") = 끄기(예전 경고 없앰)
        StopAllLoops();
        if (TryLegacy(name, out var e)) PlayOnBgm(e);
        else Warn("사운드 : " + name + " 없습니다.");
    }

    // ───────── 안쪽 ─────────

    private bool TryLegacy(string name, out SoundBank.Entry e)
    {
        e = null;
        return _legacy.TryFind(name, out int n) && _byId.TryGetValue((SoundId)n, out e);
    }

    private SoundBank.Entry Find(SoundId id, string label)
    {
        if (_byId.TryGetValue(id, out var e)) return e;
        Warn("사운드 : " + label + " 없습니다.");
        return null;
    }

    private void PlayEntry(SoundBank.Entry e, Vector3 position, bool positioned, float volumeScale)
    {
        if (e == null || e.clips == null || e.clips.Length == 0) return;
        if (e.group == SoundGroup.Bgm) { PlayOnBgm(e); return; }   // BGM 줄은 BGM 재생기로

        float now = Time.unscaledTime;
        float last = _lastPlay.TryGetValue(e.id, out var t) ? t : float.NegativeInfinity;
        if (!SoundRules.IntervalPassed(last, now, e.minInterval)) return;

        bool is3D = e.space == SoundSpace.ThreeD;
        var list = is3D ? _voices3D : _voices2D;
        Voice v = null;
        if (SoundRules.DecideVoice(CountPlaying(list, e.id), e.voices) == SoundRules.VoiceAction.RestartOldest)
            v = Oldest(list, e.id);                                  // 지금 SoundManager 처럼 앞 소리를 끊고 다시
        if (v == null) v = FreeVoice(list, is3D);
        if (v == null) return;                                       // 풀이 다 참 — 지금 SFXManager 처럼 건너뜀

        var src = v.src;
        src.Stop();
        src.clip = e.clips[SoundRules.PickClip(e.clips.Length, Random.value)];
        src.volume = e.volume * volumeScale;
        src.pitch = SoundRules.PickPitch(e.pitch, e.pitchJitter, Random.value);
        src.loop = e.loop;
        src.outputAudioMixerGroup = _bank.GroupFor(e.group);
        src.ignoreListenerPause = SoundRules.IgnoresPause(e.group);
        if (is3D)
        {
            src.minDistance = e.minDistance;
            src.maxDistance = e.maxDistance;
            src.transform.position = position;
        }
        src.Play();
        v.entry = e;
        v.startTime = now;
        _lastPlay[e.id] = now;
    }

    private void PlayOnBgm(SoundBank.Entry e)
    {
        if (e.clips == null || e.clips.Length == 0) return;
        _bgm.Stop();
        _bgm.clip = e.clips[0];
        _bgm.volume = e.volume;
        _bgm.pitch = e.pitch;
        _bgm.loop = e.loop;
        _bgm.outputAudioMixerGroup = _bank.GroupFor(SoundGroup.Bgm);
        _bgm.Play();
        _bgmEntry = e;
    }

    private void StopAllLoops()
    {
        foreach (var list in new[] { _voices2D, _voices3D })
            foreach (var v in list)
                if (v.entry != null && v.entry.loop) { v.src.Stop(); v.entry = null; }
    }

    private static void StopWhere(List<Voice> list, SoundId id)
    {
        foreach (var v in list)
            if (v.entry != null && v.entry.id == id) { v.src.Stop(); v.entry = null; }
    }

    private static int CountPlaying(List<Voice> list, SoundId id)
    {
        int n = 0;
        foreach (var v in list) if (v.entry != null && v.entry.id == id) n++;
        return n;
    }

    private static Voice Oldest(List<Voice> list, SoundId id)
    {
        Voice best = null;
        foreach (var v in list)
            if (v.entry != null && v.entry.id == id && (best == null || v.startTime < best.startTime)) best = v;
        return best;
    }

    private Voice FreeVoice(List<Voice> list, bool is3D)
    {
        foreach (var v in list) if (v.entry == null) return v;
        if (is3D || list.Count >= Max2D) return null;
        var nv = NewVoice($"2D_{list.Count}", false);
        list.Add(nv);
        return nv;
    }

    private Voice NewVoice(string name, bool is3D)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = is3D ? 1f : 0f;
        return new Voice { src = src };
    }

    /// 그룹별 지금 나는 소리 수(테스트 창 상태 글씨)
    public int ActiveCount(SoundGroup g)
    {
        int n = 0;
        foreach (var list in new[] { _voices2D, _voices3D })
            foreach (var v in list) if (v.entry != null && v.entry.group == g) n++;
        if (g == SoundGroup.Bgm && _bgm != null && _bgm.isPlaying) n++;
        return n;
    }

    private void Warn(string msg)
    {
        LastWarning = msg;
        Debug.LogWarning(msg);
    }
}
