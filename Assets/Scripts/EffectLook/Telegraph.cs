using UnityEngine;

/// <summary>
/// [역할] 보스 공격 범위 표시(예고) 부품: 모양·크기를 정하고 Play(시간)으로 나타나 안쪽이 차오르고, 다 차거나 Finish()가 오면 번쩍 후 사라진다.
///        판정이 이어지는 공격은 Play(차오름, 남는 시간)으로 판정 시작에 번쩍(계속 보임) → 꽉 찬 채 남음 → 판정 끝에 번쩍 후 사라짐(E18).
///        자식 사각판(Last-Rites/Telegraph 셰이더)에 MaterialPropertyBlock 으로 값을 넣는다.
/// [이유] 20여 가지 범위 표시를 한 모습·한 규칙으로 묶으려고(접근법 1, E7). 기존 코드가 Transform 크기(localScale = 지름)로
///        범위를 정하므로, 실제 크기 = 모양 크기 × Transform 크기로 읽어 바꿀 코드를 줄인다.
/// [근거] 이펙트 밝기·색 맞추기 명세 E3·E7·E9·E11·E18, 3.1·3.2. 시간 규칙은 EffectLookRules(Progress·FadeInAlpha·FlashAmount·IsDone).
///        부분 3b: 남기(hold) · 번쩍(Pulse) · 대상이 사라지면 끝(FinishWhenGone) · 끝나면 지움(destroyWhenDone) 추가 — 기존 Play(시간) 동작은 그대로.
/// </summary>
public class Telegraph : MonoBehaviour
{
    [Tooltip("모양: 원(구멍 비율을 주면 도넛) · 부채꼴 · 사각/띠 · 삼각")]
    public EffectLookRules.Shape shape = EffectLookRules.Shape.Circle;
    [Tooltip("원·부채꼴 = 반지름, 사각·삼각 = 길이(앞 방향). 실제 크기 = 이 값 × Transform 크기")]
    public float size = 0.5f;
    [Tooltip("부채꼴 = 절반 각도(도), 사각·삼각 = 길이 대비 절반 폭(EffectLookRules.HalfWidthRatio)")]
    public float param = 30f;
    [Tooltip("원의 안전 구멍 비율(도넛), 0 = 없음")]
    [Range(0f, 0.95f)] public float hole;
    [Tooltip("켜질 때(SetActive true) 바로 차오르기 시작 — SetActive 로 켜고 끄던 기존 표시용")]
    public bool playOnEnable;
    [Tooltip("playOnEnable 일 때 차오르는 시간(초)")]
    public float defaultDuration = 1.5f;
    [Tooltip("시간이 다 되면 스스로 번쩍 후 사라짐. 끄면 Finish() 를 기다림(판정 이벤트에 맞출 때)")]
    public bool autoFinish = true;
    [Tooltip("다 끝나 숨겨지면 스스로 지움(코드가 그때그때 만든 범위 표시 — 부분 3b)")]
    public bool destroyWhenDone;
    [SerializeField] private Renderer meshRenderer;   // 자식 사각판

    private float _elapsed, _duration, _finishAt = -1f;
    private float _holdEnd = -1f, _pulseAt = -1f;     // 남기 끝(차오름 시작부터 초) · 판정 시작 번쩍 시각
    private GameObject _watch; private bool _watching;  // 이것이 사라지면 끝(브레스 · 투사체)
    private bool _playing, _paused;
    private MaterialPropertyBlock _mpb;

    private static readonly int IdShape = Shader.PropertyToID("_TG_Shape"), IdSize = Shader.PropertyToID("_TG_Size"),
        IdParam = Shader.PropertyToID("_TG_Param"), IdHole = Shader.PropertyToID("_TG_Hole"), IdProgress = Shader.PropertyToID("_TG_Progress"),
        IdAlpha = Shader.PropertyToID("_TG_Alpha"), IdFlash = Shader.PropertyToID("_TG_Flash"), IdFill = Shader.PropertyToID("_TG_Fill"),
        IdRim = Shader.PropertyToID("_TG_Rim"), IdLook = Shader.PropertyToID("_TG_Look"), IdWidths = Shader.PropertyToID("_TG_Widths"),
        IdNoise = Shader.PropertyToID("_TG_NoiseScale"), IdOrigin = Shader.PropertyToID("_TG_Origin"), IdForward = Shader.PropertyToID("_TG_Forward");

    public bool IsPlaying => _playing;
    /// 지금 차오름 0~1 (판정 시작 번쩍 뒤 · 다 찬 뒤 번쩍 중이면 1)
    public float Progress => _finishAt >= 0f || _pulseAt >= 0f ? 1f : EffectLookRules.Progress(_elapsed, _duration);
    public Renderer MeshRenderer => meshRenderer;

    /// 에디터 메뉴가 프리팹을 만들 때 자식 사각판을 연결
    public void SetRenderer(Renderer r) { meshRenderer = r; }

    private void Awake()
    {
        if (meshRenderer == null) meshRenderer = GetComponentInChildren<Renderer>(true);
        if (!_playing && meshRenderer != null) meshRenderer.enabled = false;
    }

    private void OnEnable()
    {
        if (playOnEnable) Play(defaultDuration);
    }

    /// 모양을 바꿈(크기는 Transform 크기와 곱해짐)
    public void Configure(EffectLookRules.Shape newShape, float newSize, float newParam, float newHole)
    {
        shape = newShape; size = newSize; param = newParam; hole = newHole;
        Fit();
    }

    /// 나타나서 duration 초 동안 차오름
    public void Play(float duration)
    {
        _duration = Mathf.Max(0f, duration);
        _elapsed = 0f; _finishAt = -1f; _playing = true; _paused = false;
        _holdEnd = -1f; _pulseAt = -1f; _watch = null; _watching = false;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        Fit();
        Apply();
    }

    /// 판정이 이어지는 공격(E18): fillTime 동안 차오르고, 다 차면(또는 Pulse()) 번쩍하며 꽉 찬 채 holdTime 동안 남았다가 번쩍 후 사라짐.
    /// holdTime 은 안전 끝이기도 함 — 판정 끝 이벤트(Finish)가 오지 않아도 사라짐
    public void Play(float fillTime, float holdTime)
    {
        Play(fillTime);
        if (holdTime > 0f) _holdEnd = _duration + holdTime;
    }

    /// 판정 시작(E18): 꽉 채우고 번쩍 — 사라지지 않음. 한 번만
    public void Pulse()
    {
        if (_playing && _finishAt < 0f && _pulseAt < 0f) _pulseAt = _elapsed;
    }

    /// target 이 지워지면(Destroy) 번쩍 후 사라짐 — 브레스 · 투사체처럼 판정이 오브젝트에 달린 공격
    public void FinishWhenGone(GameObject target)
    {
        _watch = target; _watching = target != null;
    }

    /// 판정 순간: 차오름과 상관없이 번쩍 후 사라짐(시간이 어긋나도 공격과 맞춤, E11)
    public void Finish()
    {
        if (_playing && _finishAt < 0f) _finishAt = _elapsed;
    }

    /// 바로 숨김(공격이 취소될 때 등). destroyWhenDone 이면 지움
    public void Hide()
    {
        _playing = false;
        if (meshRenderer != null) meshRenderer.enabled = false;
        if (destroyWhenDone) Destroy(gameObject);
    }

    /// 진열장: 차오름 멈춤/진행
    public void SetPaused(bool paused) { _paused = paused; }

    /// 실제 크기(유닛)로 맞춤 — 원 프리팹(크기 0.5) = 지름, 부채꼴(크기 1) = 반지름, 사각·삼각(크기 1·폭 비율 0.5) = 폭 x · 길이 z.
    /// 부모(보스, 크기 2.5 등)의 크기를 나눠 localScale 을 정함(부분 2a: 판정 값 그대로 그리려고)
    public void SetWorldSize(float worldX, float worldZ)
    {
        Vector3 p = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        float px = Mathf.Max(Mathf.Abs(p.x), 1e-4f), py = Mathf.Max(Mathf.Abs(p.y), 1e-4f), pz = Mathf.Max(Mathf.Abs(p.z), 1e-4f);
        transform.localScale = new Vector3(worldX / px, 1f / py, worldZ / pz);
        Fit();
    }

    /// 바닥 위 앞 방향: 루트의 앞(수평 성분). 루트를 눕혀 만든 기존 코드(회전 (-90, 0, 0))면 위(up)의 수평 성분
    private Vector3 FlatForward()
    {
        Vector3 f = transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) { f = transform.up; f.y = 0f; }
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        return f.normalized;
    }

    private void Update()
    {
        if (!_playing) return;
        if (!_paused) _elapsed += Time.deltaTime;
        if (_watching && _watch == null) Finish();
        if (_holdEnd >= 0f)
        {
            // 남기(E18): 다 차면 번쩍(계속 보임), 남는 시간이 끝나면 번쩍 후 사라짐
            if (_pulseAt < 0f && _elapsed >= _duration) Pulse();
            if (_finishAt < 0f && _elapsed >= _holdEnd) _finishAt = _elapsed;
        }
        else if (_finishAt < 0f && autoFinish && _elapsed >= _duration) _finishAt = _duration;
        if (_finishAt >= 0f && EffectLookRules.IsDone(_elapsed - _finishAt)) { Hide(); return; }
        Apply();
    }

    /// 자식 사각판을 모양에 맞게 놓음(여유 = 테두리 + 흔들림 + 0.3). 바닥에서 GroundLift 만큼 띄움
    public void Fit()
    {
        if (meshRenderer == null) return;
        var t = meshRenderer.transform;
        if (t == transform) return;
        // 루트가 눕혀져 있으면(기존 코드가 (-90, 0, 0) 으로 만듦) 바로 세움 — 아래 계산은 세워진 루트를 전제(부분 2a)
        if (Mathf.Abs(transform.up.y) < 0.99f) transform.rotation = Quaternion.LookRotation(FlatForward(), Vector3.up);
        Vector3 s = transform.lossyScale;
        float sx = Mathf.Max(Mathf.Abs(s.x), 1e-4f), sy = Mathf.Max(Mathf.Abs(s.y), 1e-4f), sz = Mathf.Max(Mathf.Abs(s.z), 1e-4f);
        float m = EffectLookRules.RimWidth + EffectLookRules.Rough + 0.3f;   // 여유(유닛)
        t.localRotation = Quaternion.Euler(90f, 0f, 0f);                       // 사각판 +Y → 앞(+Z)
        if (shape == EffectLookRules.Shape.Circle || shape == EffectLookRules.Shape.Sector)
        {
            t.localPosition = new Vector3(0f, EffectLookRules.GroundLift / sy, 0f);
            t.localScale = new Vector3(2f * (size + m / sx), 2f * (size + m / sz), 1f);
        }
        else
        {
            float halfW = param * size;                                       // 삼각은 먼 끝의 절반 폭
            t.localPosition = new Vector3(0f, EffectLookRules.GroundLift / sy, size * 0.5f);
            t.localScale = new Vector3(2f * (halfW + m / sx), size + 2f * m / sz, 1f);
        }
    }

    private void Apply()
    {
        if (meshRenderer == null) return;
        meshRenderer.enabled = TelegraphSettings.Enabled;
        if (!TelegraphSettings.Enabled) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();

        Vector3 s = transform.lossyScale;
        float sx = Mathf.Abs(s.x), sz = Mathf.Max(Mathf.Abs(s.z), 1e-4f);
        float worldSize, worldParam = param;
        if (shape == EffectLookRules.Shape.Circle || shape == EffectLookRules.Shape.Sector) worldSize = size * sx;
        else { worldSize = size * sz; worldParam = param * sx / sz; }   // 폭·길이를 따로 키운 사각판(예: localScale (폭, 1, 길이))
        Vector3 fwd = FlatForward();

        var fill = TelegraphSettings.CurrentFill;
        var fillLin = new Color(fill.Color.R, fill.Color.G, fill.Color.B).linear;
        var rimLin = TelegraphSettings.RimColor.linear * TelegraphSettings.RimIntensity;
        float flash = _finishAt >= 0f ? EffectLookRules.FlashAmount(_elapsed - _finishAt) : 0f;
        if (_pulseAt >= 0f) flash = Mathf.Max(flash, EffectLookRules.FlashAmount(_elapsed - _pulseAt));   // 판정 시작 번쩍(E18)

        meshRenderer.GetPropertyBlock(_mpb);
        _mpb.SetFloat(IdShape, (float)shape);
        _mpb.SetFloat(IdSize, worldSize);
        _mpb.SetFloat(IdParam, worldParam);
        _mpb.SetFloat(IdHole, hole);
        _mpb.SetFloat(IdProgress, Progress);
        _mpb.SetFloat(IdAlpha, EffectLookRules.FadeInAlpha(_elapsed));
        _mpb.SetFloat(IdFlash, flash);
        _mpb.SetVector(IdFill, new Vector4(fillLin.r, fillLin.g, fillLin.b, fill.Alpha));
        _mpb.SetVector(IdRim, new Vector4(rimLin.r, rimLin.g, rimLin.b, 0f));
        _mpb.SetVector(IdLook, new Vector4(TelegraphSettings.OuterK, TelegraphSettings.RingAlpha, TelegraphSettings.RingStep, TelegraphSettings.FrontK));
        _mpb.SetVector(IdWidths, new Vector4(TelegraphSettings.RimWidth, TelegraphSettings.FrontWidth, TelegraphSettings.Rough, TelegraphSettings.EdgeSoft));
        _mpb.SetFloat(IdNoise, TelegraphSettings.NoiseScale);
        _mpb.SetVector(IdOrigin, transform.position);
        _mpb.SetVector(IdForward, new Vector4(fwd.x, fwd.z, 0f, 0f));
        meshRenderer.SetPropertyBlock(_mpb);
    }
}
