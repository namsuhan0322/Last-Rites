using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// [역할] 범위 표시 전역 설정: 켜기/끄기(하드 대비) · 지금 맵의 진홍 · 조절 창이 Play 중에 바꾸는 겉모습 값.
/// [이유] 모든 범위 표시(Telegraph)가 같은 값을 읽게 하고, 난이도 기능을 만들 때 Enabled 하나만 바꾸면 되게(E5·E8, 미룬 항목 F1).
/// [근거] 이펙트 밝기·색 맞추기 명세 E8·E9, 3.1·3.2. 시작값은 EffectLookRules — 정한 숫자는 규칙 상수로 옮긴다(작업 규칙 5장).
/// </summary>
public static class TelegraphSettings
{
    /// false 면 범위 표시를 그리지 않음(공격 시간·판정은 그대로). 하드 난이도용
    public static bool Enabled = true;

    /// 진열장: 1~6 키로 고른 맵 이름(이 맵의 진홍을 씀). null 이면 지금 씬 이름
    public static string SceneOverride;

    // ── 겉모습 값(조절 창이 바꿈, 시작 = 규칙 값) ──
    public static float OuterK, RingAlpha, RingStep, RimIntensity, RimWidth, FrontK, FrontWidth, Rough, NoiseScale, EdgeSoft;
    public static Color RimColor;

    private static readonly Dictionary<string, EffectLookRules.MapFill> FillEdits = new Dictionary<string, EffectLookRules.MapFill>();

    static TelegraphSettings() { ResetLook(); }

    /// 도메인 다시 읽기를 끈 에디터에서도 Play 마다 처음 값으로
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Enabled = true;
        SceneOverride = null;
        FillEdits.Clear();
        ResetLook();
    }

    public static void ResetLook()
    {
        OuterK = EffectLookRules.OuterK; RingAlpha = EffectLookRules.RingAlpha; RingStep = EffectLookRules.RingStep;
        RimIntensity = EffectLookRules.RimIntensity; RimWidth = EffectLookRules.RimWidth;
        FrontK = EffectLookRules.FrontK; FrontWidth = EffectLookRules.FrontWidth;
        Rough = EffectLookRules.Rough; NoiseScale = EffectLookRules.NoiseScale; EdgeSoft = EffectLookRules.EdgeSoft;
        var c = EffectLookRules.RimColor; RimColor = new Color(c.R, c.G, c.B);
    }

    /// 진홍을 고르는 데 쓰는 맵 이름
    public static string CurrentMapName => !string.IsNullOrEmpty(SceneOverride) ? SceneOverride : SceneManager.GetActiveScene().name;

    /// 지금 맵의 진홍(조절 창에서 바꿨으면 그 값)
    public static EffectLookRules.MapFill CurrentFill
    {
        get
        {
            string map = CurrentMapName;
            return FillEdits.TryGetValue(map, out var f) ? f : EffectLookRules.FillFor(map);
        }
    }

    /// 조절 창: 지금 맵의 진홍을 Play 중에만 바꿈(파일은 바꾸지 않음 — 정한 숫자는 규칙으로 옮김)
    public static void SetCurrentFill(EffectLookRules.MapFill fill) { FillEdits[CurrentMapName] = fill; }
}
