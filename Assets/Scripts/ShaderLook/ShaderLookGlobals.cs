using UnityEngine;

/// <summary>
/// [역할] ShaderLookStyle 값을 Painted Lit 셰이더의 전역 값(_SL_*)으로 넣는다. 게임 시작 때 자동으로 한 번.
/// [이유] 전역 스타일 하나로 모든 재질을 함께 바꾸려고(L11). 값이 안 들어가면 셰이더는 기본값을 씀(_SL_Ready = 0).
/// [근거] 셰이더 통일 명세 L11, 3.2. 색은 선형으로 바꿔 벡터로 넣는다(SetGlobalColor 의 자동 변환에 기대지 않음).
/// </summary>
public static class ShaderLookGlobals
{
    private static readonly int ShadowId = Shader.PropertyToID("_SL_ShadowColor");
    private static readonly int MidId = Shader.PropertyToID("_SL_MidColor");
    private static readonly int RimId = Shader.PropertyToID("_SL_RimColor");
    private static readonly int RampId = Shader.PropertyToID("_SL_Ramp");
    private static readonly int ParamsId = Shader.PropertyToID("_SL_Params");
    private static readonly int BrushId = Shader.PropertyToID("_SL_BrushTex");
    private static readonly int ReadyId = Shader.PropertyToID("_SL_Ready");

    public static ShaderLookStyle Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadAtStart()
    {
        var style = Resources.Load<ShaderLookStyle>(ShaderLookStyle.ResourceName);
        if (style != null) Apply(style);
    }

    public static void Apply(ShaderLookStyle s)
    {
        if (s == null) return;
        Current = s;
        Shader.SetGlobalVector(ShadowId, s.shadowColor.linear);
        Shader.SetGlobalVector(MidId, s.midColor.linear);
        Shader.SetGlobalVector(RimId, s.rimColor.linear);
        Shader.SetGlobalVector(RampId, new Vector4(s.rampShadow, s.rampMid, s.rampLit, s.brushStrength));
        Shader.SetGlobalVector(ParamsId, new Vector4(s.rimStart, s.rimEnd, s.ambientStrength, s.highlightStrength));
        if (s.brushTexture != null) Shader.SetGlobalTexture(BrushId, s.brushTexture);
        // 무늬가 없으면 셰이더가 흔들지 않도록 준비 표시를 끔(PL_Brush 참고)
        Shader.SetGlobalFloat(ReadyId, s.brushTexture != null ? 1f : 0f);
    }
}
