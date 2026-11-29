#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// [역할] 에디터 Play 중 G 키로 여는 범위 표시 조절 창: 지금 맵의 진홍 R·G·B·불투명도와 겉모습 값(바깥 비율·동심원·테두리·앞선·
///        흔들림·무늬)을 슬라이더로 바꾸고 숫자를 보여 준다. "숫자 출력"은 규칙 상수에 옮길 줄을 Console 에 찍는다.
/// [이유] 눈으로 맞출 값을 실제 씬·진열장에서 Play 중에 바꿔 보고 정한 숫자를 받으려고(작업 규칙 5장). 파일은 바꾸지 않는다.
/// [근거] 이펙트 밝기·색 맞추기 명세 3.7. 키는 G — 셰이더 통일 조절 창(Tab)이 모든 씬에 자동으로 붙어 겹치지 않게(계획 보충).
///        부분 4a: 용 기 모으기 경고 미리 보기 버튼(시작 · 약점 부숨 흉내 · 폭발 흉내)과 빛남 세기 · 가장자리 불투명도 슬라이더 —
///        실제 패턴은 용 체력이 정해진 비율까지 내려가야 나와서, 씬에 있는 용으로 바로 보게 함.
///        부분 4b: 늑대왕 할퀴기 밝기 칸(명세 E22 · E25) — 배율 슬라이더 · 밝게 켜기(끄면 ×1 = 옛 모습) · 재생 버튼 4개(늑대왕의 실제 함수).
///        Play 중 밝은 재질 복사본(에셋)을 바로 바꾸고, 조절 창이 사라질 때(Play 끝) 처음 값으로 되돌림(R14). 이름이 _Bright 인 재질만 바꿈.
///        부분 5b: 이펙트 크기 = 범위 칸(명세 E32 · E33) — 켜기(끄면 옛 배율) · 씬에 있는 보스의 미리 보기 버튼(늑대왕 8 · 용 10, 보스의 PreviewFit —
///        실제 값의 범위 표시 → 실제와 같은 이펙트 함수, 피해 없음) · 고른 공격의 "이 공격 배율"(눈으로 맞춤) · 숫자 출력에 공격별 배율 15개.
/// </summary>
public class EffectLookTuner : MonoBehaviour
{
    private bool _open;
    private Rect _rect = new Rect(400, 40, 380, 780);
    private Vector2 _scroll;

    // ── 부분 4b: 늑대왕 할퀴기 밝기 ──
    public static float ClawK = EffectBrightRules.ClawBrightness;
    public static bool ClawOn = true;
    // 바꾼 재질 칸: 처음 저장 값(파일과 같음 — Play 끝에 그대로 되돌림) · 원본 선형 색(= 복사본 선형 값 ÷ 규칙 배율)
    private readonly List<(Material mat, string prop, Color saved, (float r, float g, float b, float a) baseLin)> _claw =
        new List<(Material, string, Color, (float, float, float, float))>();
    private float _appliedK = -1f;
    private bool _appliedOn;
    // 늑대왕 공격 방향(Enemy 의 보호된 칸) — 아직 공격 전이라 비어 있으면 재생 전에 늑대가 보는 방향을 넣음(늑대왕 코드는 안 고침, R15)
    private static readonly FieldInfo DirField = typeof(Enemy).GetField("attackDirection", BindingFlags.NonPublic | BindingFlags.Instance);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        var go = new GameObject("EffectLook Tuner (에디터 전용)");
        DontDestroyOnLoad(go);
        go.AddComponent<EffectLookTuner>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G)) _open = !_open;
    }

    private void OnGUI()
    {
        if (_open) _rect = GUI.Window(9131, _rect, Draw, "범위 표시 조절 (G)");
    }

    private void Draw(int id)
    {
        _scroll = GUILayout.BeginScrollView(_scroll);
        GUILayout.Label("── 지금 맵: " + TelegraphSettings.CurrentMapName + " ──");
        var f = TelegraphSettings.CurrentFill;
        float r = Row("진홍 R", f.Color.R, 0f, 1f), g = Row("진홍 G", f.Color.G, 0f, 1f), b = Row("진홍 B", f.Color.B, 0f, 1f);
        float a = Row("불투명도", f.Alpha, 0f, 1f);
        if (r != f.Color.R || g != f.Color.G || b != f.Color.B || a != f.Alpha)
            TelegraphSettings.SetCurrentFill(new EffectLookRules.MapFill(new EffectLookRules.Rgb(r, g, b), a));
        TelegraphSettings.Enabled = GUILayout.Toggle(TelegraphSettings.Enabled, "범위 표시 켜기(끄면 하드 흉내)");

        GUILayout.Label("── 겉모습 (모든 맵 같음) ──");
        TelegraphSettings.OuterK = Row("바깥 면 비율", TelegraphSettings.OuterK, 0f, 1f);
        TelegraphSettings.RingAlpha = Row("동심원", TelegraphSettings.RingAlpha, 0f, 0.3f);
        TelegraphSettings.RingStep = Row("동심원 간격", TelegraphSettings.RingStep, 0.05f, 0.5f);
        var rc = TelegraphSettings.RimColor;
        TelegraphSettings.RimColor = new Color(Row("테두리 R", rc.r, 0f, 1f), Row("테두리 G", rc.g, 0f, 1f), Row("테두리 B", rc.b, 0f, 1f));
        TelegraphSettings.RimIntensity = Row("테두리 세기", TelegraphSettings.RimIntensity, 0f, 6f);
        TelegraphSettings.RimWidth = Row("테두리 두께", TelegraphSettings.RimWidth, 0.02f, 1f);
        TelegraphSettings.FrontK = Row("차오름 앞선", TelegraphSettings.FrontK, 0f, 1f);
        TelegraphSettings.FrontWidth = Row("앞선 두께", TelegraphSettings.FrontWidth, 0.02f, 1f);
        TelegraphSettings.Rough = Row("가장자리 흔들림", TelegraphSettings.Rough, 0f, 1f);
        TelegraphSettings.NoiseScale = Row("흔들림 무늬 크기", TelegraphSettings.NoiseScale, 0.5f, 10f);
        TelegraphSettings.EdgeSoft = Row("가장자리 부드러움", TelegraphSettings.EdgeSoft, 0.01f, 0.5f);
        if (GUILayout.Button("처음 값으로(규칙 값)")) { TelegraphSettings.ResetLook(); BreathChargeWarning.ResetLook(); ClawK = EffectBrightRules.ClawBrightness; ClawOn = true; EffectFit.ResetCorrections(); EffectFit.Enabled = true; }

        GUILayout.Label("── 용 기 모으기 경고 (부분 4a) ──");
        BreathChargeWarning.GlowIntensity = Row("빛남 세기", BreathChargeWarning.GlowIntensity, 0f, 4f);
        BreathChargeWarning.EdgeMaxAlpha = Row("가장자리 불투명도", BreathChargeWarning.EdgeMaxAlpha, 0f, 1f);
        var dragon = FindAnyObjectByType<DragonBoss>();
        if (dragon == null) GUILayout.Label("(씬에 용이 없음 — 용 씬에서 Play)");
        else
        {
            // 시작: 실제 패턴처럼 날개 약점을 켬(EnableWingWeakPoints 끝에서 경고가 시작됨, 시전 + 충전 시간)
            if (GUILayout.Button("기 모으기 경고 시작(날개 약점 켬)")) dragon.EnableWingWeakPoints();
            // 약점 부숨 흉내: 경고만 취소 흐려짐 → 약점 끔. 용의 CancelBreathCharge 는 애니메이션 신호를 남겨서 부르지 않음
            if (GUILayout.Button("약점 부숨 흉내(0.3초 흐려짐)")) { BreathChargeWarning.For(dragon.gameObject).Cancel(); dragon.DisableWingWeakPoints(); }
            // 폭발 흉내: 폭발 이펙트만(피해 없음) → 화면 번쩍 → 약점 끔
            if (GUILayout.Button("폭발 흉내(이펙트만 · 피해 없음)")) { dragon.PlayBreathChargeExplosionEffect(); dragon.DisableWingWeakPoints(); }
        }

        GUILayout.Label("── 늑대왕 할퀴기 밝기 (부분 4b) ──");
        var wolf = FindAnyObjectByType<WolfBoss>();
        if (wolf == null) GUILayout.Label("(씬에 늑대왕이 없음 — Thema1 에서 Play)");
        else if (!CollectClaw(wolf)) GUILayout.Label("(밝은 할퀴기 재질이 없음 — 메뉴 1 을 먼저)");
        else
        {
            ClawK = Row("할퀴기 배율", ClawK, EffectBrightRules.ClawMin, EffectBrightRules.ClawMax);
            ClawOn = GUILayout.Toggle(ClawOn, "밝게 켜기 (끄면 옛 모습 ×1)");
            ApplyClaw();
            // 재생: 늑대왕의 실제 함수 그대로 — 실제 공격과 같은 손 위치 · 크기 · 방향 · 지속 시간
            if (GUILayout.Button("할퀴기 재생: 기본(Werewolf_Claw)")) { Face(wolf); wolf.SpawnClawVFX(); }
            if (GUILayout.Button("할퀴기 재생: 할퀴기")) { Face(wolf); wolf.SpawnClawDdongVFX(); }
            if (GUILayout.Button("할퀴기 재생: 양옆으로")) { Face(wolf); wolf.RightLeftClasVFX(); }
            if (GUILayout.Button("할퀴기 재생: 위에서 아래로")) { Face(wolf); wolf.UptoDownClasVFX(); }
            if (DirField == null) GUILayout.Label("(방향 칸을 못 찾음 — Enemy.attackDirection 이름이 바뀌었는지 확인)");
        }

        GUILayout.Label("── 이펙트 크기 = 범위 (부분 5) ──");
        EffectFit.Enabled = GUILayout.Toggle(EffectFit.Enabled, "범위에 맞춘 크기 (끄면 옛 배율)");
        GUILayout.Label("미리 보기를 누르면 그 공격을 고름 → 아래 슬라이더로 테두리에 맞춤");
        var player = GameObject.FindGameObjectWithTag("Player");
        if (wolf != null)
        {
            GUILayout.Label("늑대왕");
            Pair(wolf, dragon, player, (FitAttack.WolfClaw, true, "할퀴기"), (FitAttack.WolfSpin, true, "휘두르기"));
            Pair(wolf, dragon, player, (FitAttack.WolfCombo1, true, "2단 콤보 1"), (FitAttack.WolfCombo2, true, "2단 콤보 2"));
            Pair(wolf, dragon, player, (FitAttack.WolfJump, true, "점프"), (FitAttack.WolfFire, true, "불 장판"));
            Pair(wolf, dragon, player, (FitAttack.WolfExplosion, true, "폭발"), (FitAttack.WolfChargeField, true, "강화 돌진 장판"));
        }
        if (dragon != null)
        {
            GUILayout.Label("용");
            Pair(wolf, dragon, player, (FitAttack.DragonJump, true, "점프 착지"), (FitAttack.DragonMeteorWave, true, "메테오 충격파 1→2→3"));
            Pair(wolf, dragon, player, (FitAttack.DragonMeteorRain, true, "메테오 비(한 곳)"), (FitAttack.DragonFireball, true, "파이어볼"));
            Pair(wolf, dragon, player, (FitAttack.DragonWingSlam, true, "날개 쓸기 왼"), (FitAttack.DragonWingSlam, false, "날개 쓸기 오"));
            Pair(wolf, dragon, player, (FitAttack.DragonTail, true, "꼬리 왼"), (FitAttack.DragonTail, false, "꼬리 오"));
            Pair(wolf, dragon, player, (FitAttack.DragonWingCrush, true, "날개 내려찍기 왼"), (FitAttack.DragonWingCrush, false, "날개 내려찍기 오"));
        }
        if (wolf == null && dragon == null) GUILayout.Label("(씬에 늑대왕 · 용이 없음 — Thema1 · Thema2 · 보스 러시에서 Play)");
        GUILayout.Label("고른 공격: " + EffectFit.Name(EffectFit.Picked));
        float fc = EffectFit.GetCorrection(EffectFit.Picked);
        float nc = Row("이 공격 배율", fc, EffectFitMeasured.CorrectionMin, EffectFitMeasured.CorrectionMax);
        if (nc != fc) EffectFit.SetCorrection(EffectFit.Picked, nc);
        GUILayout.Label("(누를 때마다 Console [EffectLook][크기] 에 범위 · 잰 시작값 · 배율)");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("이 공격 처음 값")) EffectFit.SetCorrection(EffectFit.Picked, EffectFitMeasured.Correction[(int)EffectFit.Picked]);
        if (GUILayout.Button("이 공격 다시 재생")) Preview(wolf, dragon, player, EffectFit.Picked, _lastLeft);
        GUILayout.EndHorizontal();

        if (GUILayout.Button("숫자 출력(Console) — 알려 주면 규칙 상수로 옮김"))
        {
            var c = TelegraphSettings.CurrentFill; var rim = TelegraphSettings.RimColor;
            Debug.Log($"[EffectLookTuner] 맵 {TelegraphSettings.CurrentMapName} 진홍 ({c.Color.R:0.000}, {c.Color.G:0.000}, {c.Color.B:0.000}) · 불투명도 {c.Alpha:0.000} | " +
                      $"바깥 {TelegraphSettings.OuterK:0.000} · 동심원 {TelegraphSettings.RingAlpha:0.000}/{TelegraphSettings.RingStep:0.000} · " +
                      $"테두리 ({rim.r:0.000}, {rim.g:0.000}, {rim.b:0.000}) × {TelegraphSettings.RimIntensity:0.00} 두께 {TelegraphSettings.RimWidth:0.000} · " +
                      $"앞선 {TelegraphSettings.FrontK:0.000}/{TelegraphSettings.FrontWidth:0.000} · 흔들림 {TelegraphSettings.Rough:0.000} 무늬 {TelegraphSettings.NoiseScale:0.00} · 부드러움 {TelegraphSettings.EdgeSoft:0.000} | " +
                      $"기 모으기 빛남 {BreathChargeWarning.GlowIntensity:0.00} · 가장자리 불투명도 {BreathChargeWarning.EdgeMaxAlpha:0.000} | " +
                      $"할퀴기 배율 {ClawK:0.00} ({(ClawOn ? "켬" : "끔")}) | " +
                      $"크기 맞춤 {(EffectFit.Enabled ? "켬" : "끔")} · 공격별 배율 " + FitCorrections());
        }
        GUILayout.EndScrollView();
        GUI.DragWindow();
    }

    /// 늑대왕 할퀴기 칸 4개의 프리팹이 쓰는 밝은 재질 복사본(이름이 _Bright)만 모음 — 원본 재질은 절대 넣지 않음. 이미 모았으면 그대로
    private bool CollectClaw(WolfBoss wolf)
    {
        if (_claw.Count > 0) return true;
        var seen = new HashSet<Material>();
        foreach (var prefab in new[] { wolf.clawVFXPrefab, wolf.clawDdongVFXPrefab, wolf.rightleftVFXPrefab, wolf.updownVFXPrefab })
        {
            if (prefab == null) continue;
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !EffectBrightRules.IsBright(m.name) || !seen.Add(m)) continue;
                    foreach (string prop in EffectBrightRules.ColorProps)
                    {
                        if (!m.HasProperty(prop)) continue;
                        Color saved = m.GetColor(prop), lin = saved.linear;
                        var baseLin = EffectBrightRules.Scale((lin.r, lin.g, lin.b, lin.a), 1f / EffectBrightRules.ClawBrightness);
                        _claw.Add((m, prop, saved, baseLin));
                    }
                }
        }
        return _claw.Count > 0;
    }

    /// 배율 · 켜기가 바뀌었을 때만: 색 칸 = 원본 선형 색 × (켬 ? 배율 : 1) → 감마로 저장(메뉴와 같은 계산). 투명도 칸은 처음 값 그대로
    private void ApplyClaw()
    {
        if (ClawK == _appliedK && ClawOn == _appliedOn) return;
        float k = ClawOn ? ClawK : 1f;
        foreach (var c in _claw)
        {
            if (c.mat == null) continue;
            var s = EffectBrightRules.Scale(c.baseLin, k);
            Color g = new Color(s.r, s.g, s.b, 1f).gamma;
            g.a = c.saved.a;
            c.mat.SetColor(c.prop, g);
        }
        _appliedK = ClawK; _appliedOn = ClawOn;
    }

    /// 공격 방향이 비어 있으면(아직 공격 전) 늑대가 보는 방향 — 비어 있을 때만 넣어 실제 패턴의 방향은 건드리지 않음
    private static void Face(WolfBoss wolf)
    {
        if (DirField == null) return;
        var d = (Vector3)DirField.GetValue(wolf);
        if (d.sqrMagnitude < 0.001f) DirField.SetValue(wolf, wolf.transform.forward);
    }

    // ── 부분 5b: 이펙트 크기 미리 보기 ──
    private bool _lastLeft = true;

    private void Pair(WolfBoss wolf, DragonBoss dragon, GameObject player, (FitAttack a, bool left, string label) x, (FitAttack a, bool left, string label) y)
    {
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(x.label)) Preview(wolf, dragon, player, x.a, x.left);
        if (GUILayout.Button(y.label)) Preview(wolf, dragon, player, y.a, y.left);
        GUILayout.EndHorizontal();
    }

    /// 고른 공격으로 정하고, 그 보스의 미리 보기(실제 값의 범위 표시 → 실제와 같은 이펙트 함수, 피해 없음). 떨어지는 공격의 자리 = 플레이어(없으면 보스 앞)
    private void Preview(WolfBoss wolf, DragonBoss dragon, GameObject player, FitAttack a, bool left)
    {
        EffectFit.Picked = a; _lastLeft = left;
        bool isWolf = a <= FitAttack.WolfChargeField;
        if (isWolf && wolf != null)
            wolf.PreviewFit(a, player != null ? player.transform.position : wolf.transform.position + wolf.transform.forward * 6f);
        else if (!isWolf && dragon != null)
            dragon.PreviewFit(a, left, player != null ? player.transform.position : dragon.transform.position + dragon.transform.forward * 12f);
    }

    /// 숫자 출력용: "늑대왕 할퀴기 1.00, …" 15개
    private static string FitCorrections()
    {
        var parts = new List<string>();
        foreach (FitAttack a in System.Enum.GetValues(typeof(FitAttack))) parts.Add($"{EffectFit.Name(a)} {EffectFit.GetCorrection(a):0.00}");
        return string.Join(", ", parts);
    }

    /// 조절 창이 사라질 때(Play 끝) 바꾼 재질 칸을 처음 저장 값으로 — 파일 내용과 같아 git 변경이 생기지 않음(R14)
    private void OnDestroy()
    {
        foreach (var c in _claw) if (c.mat != null) c.mat.SetColor(c.prop, c.saved);
        _claw.Clear();
    }

    private static float Row(string label, float v, float min, float max)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(110));
        v = GUILayout.HorizontalSlider(v, min, max);
        GUILayout.Label(v.ToString("0.000"), GUILayout.Width(48));
        GUILayout.EndHorizontal();
        return v;
    }
}
#endif
