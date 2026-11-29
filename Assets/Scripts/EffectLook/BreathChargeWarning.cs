using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [역할] 용 기 모으기 경고: 시전 + 충전 시간 동안 ① 화면 가장자리 진홍이 안쪽으로 차오르고(화면 UI, HUD 아래) ② 용이 붉게 빛나며
///        (Painted Lit _WarnColor · _WarnAmount, 테두리 쪽이 더) ③ 날개 약점 체력바 둘레에 금빛 고리 + "약점" 글자가 맥박한다.
///        약점을 부숴 취소되면 0.3초에 걸쳐 사라지고, 못 부숴 폭발하면 화면 전체가 0.15초 진홍으로 번쩍한다.
/// [이유] 맵 전체를 덮는 폭발(반지름 100)이라 바닥 범위 표시 대신 화면 가장자리로 남은 시간을, 약점으로 피하는 법을 알림
///        (사용자 질문 6 "A로 하자", E6). 보스 빛남은 피격 번쩍임(_HitFlash…)과 따로 움직이게 새 속성을 씀(E12) —
///        HitFlashEffect 와 같이 GetPropertyBlock 으로 다른 값을 남겨 둠.
/// [근거] 이펙트 밝기·색 맞추기 명세 E6 · E12 · 3.5 · 계획 부분 4a. 숫자 · 식은 BreathChargeRules. DragonBoss 가 처음 쓸 때 붙임(For).
///        조절 창(G)에서 빛남 세기 · 가장자리 불투명도를 바꿔 볼 수 있게 정적 값으로 둠.
/// </summary>
public class BreathChargeWarning : MonoBehaviour
{
    // 조절 창(G)에서 바꿔 보는 값(시작값 = 규칙)
    public static float GlowIntensity = BreathChargeRules.GlowIntensity;
    public static float EdgeMaxAlpha = BreathChargeRules.EdgeMaxAlpha;
    public static void ResetLook() { GlowIntensity = BreathChargeRules.GlowIntensity; EdgeMaxAlpha = BreathChargeRules.EdgeMaxAlpha; }

    private enum State { Off, Charging, Cancel, Boom }
    private State _state = State.Off;
    private float _start, _duration, _cancelAt, _boomAt, _lastProgress, _lastGlow;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _mpb;
    private Canvas _canvas;
    private RawImage _edge;
    private Material _edgeMat;
    private readonly List<(Transform root, Image ring, TMP_Text label)> _marks = new List<(Transform, Image, TMP_Text)>();
    private static Sprite _ringSprite;

    private static readonly int IdWarnColor = Shader.PropertyToID("_WarnColor"), IdWarnAmount = Shader.PropertyToID("_WarnAmount"),
        IdColor = Shader.PropertyToID("_EW_Color"), IdProgress = Shader.PropertyToID("_EW_Progress"), IdPulse = Shader.PropertyToID("_EW_Pulse"),
        IdFade = Shader.PropertyToID("_EW_Fade"), IdBoom = Shader.PropertyToID("_EW_Boom"), IdMaxAlpha = Shader.PropertyToID("_EW_MaxAlpha"),
        IdSoft = Shader.PropertyToID("_EW_Soft"), IdReachStart = Shader.PropertyToID("_EW_ReachStart"), IdReachK = Shader.PropertyToID("_EW_ReachK");

    /// 보스에 하나만 붙여 돌려줌
    public static BreathChargeWarning For(GameObject boss)
    {
        var w = boss.GetComponent<BreathChargeWarning>();
        return w != null ? w : boss.AddComponent<BreathChargeWarning>();
    }

    /// 시전 시작: totalTime(시전 + 충전) 동안 차오름. 날개 약점에 고리 · 글자
    public void Begin(float totalTime, params WeakPoint[] weakPoints)
    {
        _state = State.Charging; _start = Time.time; _duration = Mathf.Max(0.1f, totalTime);
        EnsureOverlay();
        if (_canvas != null) _canvas.enabled = true;
        foreach (var wp in weakPoints) EnsureMark(wp);
        SetMarksVisible(true, 1f);
        Tick();
    }

    /// 약점을 부숨 → 0.3초에 걸쳐 사라짐
    public void Cancel()
    {
        if (_state != State.Charging) return;
        _state = State.Cancel; _cancelAt = Time.time;
    }

    /// 못 부숨 → 폭발 순간 화면 전체 번쩍(0.15초), 빛남 · 고리는 바로 끔
    public void Explode()
    {
        if (_state != State.Charging && _state != State.Cancel) return;
        _state = State.Boom; _boomAt = Time.time;
        SetGlow(0f);
        SetMarksVisible(false, 0f);
    }

    /// 기 모으기가 끝남(약점 끔). 취소 · 폭발 없이 끊겼으면 취소처럼 흐려짐
    public void End()
    {
        if (_state == State.Charging) Cancel();
    }

    private void Update() { if (_state != State.Off) Tick(); }

    // 보스가 꺼지면(죽음 · 씬 정리) 화면 가장자리가 남지 않게 바로 끔 — 화면 UI 는 보스 밖에 따로 있어서
    private void OnDisable() { if (_state != State.Off) Off(); }

    private void Tick()
    {
        float now = Time.time, t = now - _start;
        float pulse = BreathChargeRules.Pulse(t);
        switch (_state)
        {
            case State.Charging:
                _lastProgress = Mathf.Clamp01(t / _duration);
                _lastGlow = BreathChargeRules.GlowAmount(_lastProgress, t);
                SetGlow(_lastGlow);
                SetEdge(_lastProgress, pulse, 1f, 0f);
                SetMarksVisible(true, 1f, pulse);
                break;
            case State.Cancel:
                float f = BreathChargeRules.FadeOut(now - _cancelAt);
                SetGlow(_lastGlow * f);
                SetEdge(_lastProgress, pulse, f, 0f);
                SetMarksVisible(f > 0f, f, pulse);
                if (f <= 0f) Off();
                break;
            case State.Boom:
                float since = now - _boomAt;
                SetEdge(1f, 1f, 0f, BreathChargeRules.BoomAmount(since));
                if (since >= BreathChargeRules.BoomFlash) Off();
                break;
        }
    }

    private void Off()
    {
        _state = State.Off;
        SetGlow(0f);
        SetEdge(0f, 1f, 0f, 0f);
        if (_canvas != null) _canvas.enabled = false;
        SetMarksVisible(false, 0f);
    }

    // ── 보스 빛남 ──
    private void SetGlow(float amount)
    {
        if (_renderers == null) { _renderers = GetComponentsInChildren<Renderer>(true); _mpb = new MaterialPropertyBlock(); }
        var c = BreathChargeRules.GlowColor;
        var col = new Color(c.R, c.G, c.B, 1f) * GlowIntensity;   // 선형 HDR
        foreach (var r in _renderers)
        {
            if (r == null || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(IdWarnColor, col);
            _mpb.SetFloat(IdWarnAmount, amount);
            r.SetPropertyBlock(_mpb);
        }
    }

    // ── 화면 가장자리 ──
    private void EnsureOverlay()
    {
        if (_canvas != null) return;
        var style = EffectLookStyle.Load();
        Material src = style != null ? style.edgeWarningMaterial : null;
        if (src == null)
        {
            var sh = Shader.Find("Last-Rites/UI/EdgeWarning");
            if (sh == null) { Debug.LogWarning("[BreathChargeWarning] 가장자리 재질 · 셰이더를 못 찾음 — 메뉴 1 을 눌러 EffectLookStyle 을 만들어 주세요"); return; }
            src = new Material(sh);
        }
        var go = new GameObject("[EffectLook] 기 모으기 경고(화면 가장자리)");
        _canvas = go.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = -5;   // HUD 캔버스(정렬 0)보다 아래 — 체력바 · 스킬 칸은 가리지 않음(명세 3.5)
        var imgGo = new GameObject("가장자리");
        imgGo.transform.SetParent(go.transform, false);
        _edge = imgGo.AddComponent<RawImage>();
        _edge.raycastTarget = false;
        var rt = _edge.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        _edgeMat = new Material(src);
        _edge.material = _edgeMat;
        var c = BreathChargeRules.EdgeColor;
        _edgeMat.SetColor(IdColor, new Color(c.R, c.G, c.B, 1f));
        _edgeMat.SetFloat(IdSoft, BreathChargeRules.EdgeSoft);
        _edgeMat.SetFloat(IdReachStart, BreathChargeRules.ReachStart);
        _edgeMat.SetFloat(IdReachK, BreathChargeRules.EdgeReach + BreathChargeRules.ReachExtra);
        _canvas.enabled = false;
    }

    private void SetEdge(float progress, float pulse, float fade, float boom)
    {
        if (_edgeMat == null) return;
        _edgeMat.SetFloat(IdProgress, progress);
        _edgeMat.SetFloat(IdPulse, pulse);
        _edgeMat.SetFloat(IdFade, fade);
        _edgeMat.SetFloat(IdBoom, boom);
        _edgeMat.SetFloat(IdMaxAlpha, EdgeMaxAlpha);
    }

    // ── 약점 고리 · 글자 ──
    private void EnsureMark(WeakPoint wp)
    {
        if (wp == null || wp.ui == null) return;
        var parent = wp.ui.transform;
        foreach (var m in _marks) if (m.root == parent) return;
        var ringGo = new GameObject("[EffectLook] 약점 고리", typeof(RectTransform));
        ringGo.transform.SetParent(parent, false);
        var ring = ringGo.AddComponent<Image>();
        ring.sprite = RingSprite(); ring.raycastTarget = false;
        var rc = BreathChargeRules.RingColor; ring.color = new Color(rc.R, rc.G, rc.B, 1f);
        ring.rectTransform.sizeDelta = new Vector2(150f, 150f);   // 체력바 원(100 · 바깥 110)보다 조금 크게
        TMP_Text label = null;
        var style = EffectLookStyle.Load();
        if (style != null && style.labelFont != null)
        {
            var lGo = new GameObject("[EffectLook] 약점 글자", typeof(RectTransform));
            lGo.transform.SetParent(parent, false);
            var tmp = lGo.AddComponent<TextMeshProUGUI>();
            tmp.font = style.labelFont; tmp.text = BreathChargeRules.Label; tmp.fontSize = 44f; tmp.alignment = TextAlignmentOptions.Center;
            var lc = BreathChargeRules.LabelColor; tmp.color = new Color(lc.R, lc.G, lc.B, 1f); tmp.raycastTarget = false;
            tmp.rectTransform.sizeDelta = new Vector2(200f, 60f); tmp.rectTransform.anchoredPosition = new Vector2(0f, 110f);
            label = tmp;
        }
        _marks.Add((parent, ring, label));
    }

    private void SetMarksVisible(bool on, float alpha, float pulse = 1f)
    {
        float k = (pulse - BreathChargeRules.PulseMin) / BreathChargeRules.PulseAmp;   // -1 ~ 1
        float scale = 1f + BreathChargeRules.RingPulse * 0.5f * (k + 1f);
        foreach (var m in _marks)
        {
            if (m.ring != null)
            {
                m.ring.enabled = on;
                var c = m.ring.color; c.a = alpha; m.ring.color = c;
                m.ring.rectTransform.localScale = Vector3.one * scale;
            }
            if (m.label != null)
            {
                m.label.enabled = on;
                var c = m.label.color; c.a = alpha; m.label.color = c;
            }
        }
    }

    /// 고리 그림(코드로 한 번 만듦): 바깥 반지름 0.5 · 두께 0.08, 가장자리 부드럽게
    private static Sprite RingSprite()
    {
        if (_ringSprite != null) return _ringSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "EffectLook WeakRing" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.44f) / 0.04f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        _ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        return _ringSprite;
    }

    private void OnDestroy()
    {
        if (_canvas != null) Destroy(_canvas.gameObject);
        if (_edgeMat != null) Destroy(_edgeMat);
    }
}
