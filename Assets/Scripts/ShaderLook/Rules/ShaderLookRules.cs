using System;
using System.Collections.Generic;

/// <summary>
/// [역할] 셰이더 통일(유화풍)의 판단 규칙(엔진 없음): 어떤 재질을 바꿀지, 옛 속성을 새 속성 어디로 옮길지,
///        새로 넣을 값·키워드, 빙하 값, 씬 테마 값, 빛 램프 계산.
/// [이유] 재질 교체 메뉴·F9·조절 창이 같은 규칙을 쓰고, 엔진 밖(dotnet)에서 테스트하려고(작업 규칙 8장).
/// [근거] 셰이더 통일 명세 L9·L13~L17, 3.2·3.3·3.5
/// </summary>
public static class ShaderLookRules
{
    public const string PaintedShaderName = "Last-Rites/Painted Lit";

    // 원본 셰이더 이름 (그래프는 m_Path + 파일 이름, 2026-11-14 확인)
    public const string UrpLit = "Universal Render Pipeline/Lit";
    public const string PilotoShader = "Piloto Studio/Piloto PBR Simple";
    public const string MalbersShader = "Shader Graphs/MalbersStandardPack";
    public const string MalbersEyeLens = "Shader Graphs/MalbersEyeLens";
    public const string RgbRecolorShader = "Shader Graphs/RGBRecolor";
    public const string GlacierShader = "BK/StandardLayered_SSS";
    public const string IcelakeShader = "BK/Icelake";

    public enum Kind { Skip, AlreadyPainted, Dungeon, Piloto, Malbers, RgbRecolor, Glacier, Icelake }

    /// 새 셰이더의 마스크 텍스처 채널 배치(팩마다 다름, 명세 2.3)
    public enum MaskLayout { None = 0, UrpMetalSmooth = 1, PilotoOrm = 2, MalbersRma = 3 }

    public enum PropType { Texture, Float, Color }

    /// 옛 속성 → 새 속성. Float 는 Scale 을 곱해 옮김(노멀 세기 약하게 등)
    public readonly struct PropMove
    {
        public readonly string From, To; public readonly PropType Type; public readonly float Scale;
        public PropMove(string from, string to, PropType type, float scale = 1f) { From = from; To = to; Type = type; Scale = scale; }
    }

    /// 엔진 없는 색 (선형 값)
    public readonly struct Rgba
    {
        public readonly float R, G, B, A;
        public Rgba(float r, float g, float b, float a = 1f) { R = r; G = g; B = b; A = a; }
        public override string ToString() => $"({R:0.###}, {G:0.###}, {B:0.###}, {A:0.###})";
    }

    /// 재질을 바꿀 때 넣을 것 전부
    public sealed class Setup
    {
        public Kind Kind;
        public readonly List<PropMove> Moves = new List<PropMove>();
        public readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
        public readonly Dictionary<string, Rgba> Colors = new Dictionary<string, Rgba>();
        public readonly List<string> Keywords = new List<string>();
    }

    // ── 공통 값 (명세 3.2) ─────────────────────────────────────
    public const float NormalFactor = 0.2f;        // 노멀 세기 = 원래 세기 × 0.2 (잔주름 줄임)
    public const float PaintSaturation = 1.25f;    // 재질별 채도 기본값
    public const float BrushScaleDungeon = 4f;     // 던전 조각은 타일 하나가 UV 0~1 → 무늬를 덜 반복
    public const float BrushScaleCharacter = 8f;   // 캐릭터는 아틀라스라 UV 한 칸이 작음 → 더 촘촘히

    /// 1) 대상 판단. transparent = 원본이 투명(_SURFACE_TYPE_TRANSPARENT) 인지
    public static Kind Classify(string shaderName, string assetPath, bool transparent, out string reason)
    {
        reason = "";
        if (shaderName == PaintedShaderName) { reason = "이미 Painted Lit"; return Kind.AlreadyPainted; }
        if (shaderName == GlacierShader) return Kind.Glacier;     // 빙하는 투명 여부와 무관하게 값만 바꿈(L6)
        if (shaderName == IcelakeShader) return Kind.Icelake;
        if (transparent) { reason = "투명 재질은 원래 셰이더 유지(L13)"; return Kind.Skip; }
        string p = (assetPath ?? "").Replace('\\', '/');
        if (shaderName == UrpLit && p.Contains("/Fantastic Dungeon Pack/")) return Kind.Dungeon;
        if (shaderName == PilotoShader) return Kind.Piloto;
        if (shaderName == MalbersShader) return Kind.Malbers;
        if (shaderName == RgbRecolorShader) return Kind.RgbRecolor;
        if (shaderName == MalbersEyeLens) { reason = "드래곤 눈 렌즈(투명)는 유지(L13)"; return Kind.Skip; }
        reason = "대상 셰이더 아님";
        return Kind.Skip;
    }

    /// 2) 바꿀 내용. sourceKeywords = 원본 재질의 켜진 키워드, setTextures = 원본에서 텍스처가 들어 있는 속성 이름
    public static Setup Plan(Kind kind, ICollection<string> sourceKeywords, ICollection<string> setTextures)
    {
        var s = new Setup { Kind = kind };
        bool Has(string tex) => setTextures != null && setTextures.Contains(tex);
        bool Kw(string k) => sourceKeywords != null && sourceKeywords.Contains(k);
        switch (kind)
        {
            case Kind.Dungeon:
                Move(s, "_BaseMap", "_BaseMap", PropType.Texture);
                Move(s, "_BaseColor", "_BaseColor", PropType.Color);
                Move(s, "_BumpMap", "_BumpMap", PropType.Texture);
                Move(s, "_BumpScale", "_BumpScale", PropType.Float, NormalFactor);
                Move(s, "_MetallicGlossMap", "_MaskMap", PropType.Texture);
                Move(s, "_Smoothness", "_Smoothness", PropType.Float);
                Move(s, "_Metallic", "_Metallic", PropType.Float);
                Move(s, "_EmissionMap", "_EmissionMap", PropType.Texture);
                Move(s, "_EmissionColor", "_EmissionColor", PropType.Color);
                Move(s, "_Cutoff", "_Cutoff", PropType.Float);
                Move(s, "_Cull", "_Cull", PropType.Float);
                s.Floats["_MaskLayout"] = (float)(Has("_MetallicGlossMap") ? MaskLayout.UrpMetalSmooth : MaskLayout.None);
                s.Floats["_BrushScale"] = BrushScaleDungeon;
                s.Floats["_RimOn"] = 0f;                      // 환경은 테두리 끔(명세 3.2-8)
                if (Has("_BumpMap")) s.Keywords.Add("_NORMALMAP");
                if (Kw("_EMISSION")) s.Keywords.Add("_EMISSION");
                if (Kw("_ALPHATEST_ON")) s.Keywords.Add("_ALPHATEST_ON");
                break;
            case Kind.Piloto:
                Move(s, "_BaseColorMap", "_BaseMap", PropType.Texture);
                Move(s, "_Normal", "_BumpMap", PropType.Texture);
                Move(s, "_NormalScale", "_BumpScale", PropType.Float, NormalFactor);
                Move(s, "_OcclusionRoughtMetal", "_MaskMap", PropType.Texture);
                Move(s, "_SmoothnessScale", "_Smoothness", PropType.Float);
                Move(s, "_MetallicScale", "_Metallic", PropType.Float);
                Move(s, "_OcclusionScale", "_OcclusionStrength", PropType.Float);
                Move(s, "_BaseColorTint", "_BaseColorTint", PropType.Color);
                Move(s, "_AlphaClipping", "_Cutoff", PropType.Float);
                s.Floats["_MaskLayout"] = (float)MaskLayout.PilotoOrm;
                s.Floats["_Self_Ilumination_Intensity"] = 0f; // L9: 피격 뒤 모습과 같게 0
                s.Floats["_BrushScale"] = BrushScaleCharacter;
                s.Floats["_RimOn"] = 1f;
                if (Has("_Normal")) s.Keywords.Add("_NORMALMAP");
                break;
            case Kind.Malbers:
                Move(s, "_Albedo", "_BaseMap", PropType.Texture);
                Move(s, "_Normal_Map", "_BumpMap", PropType.Texture);
                Move(s, "_Normal_Power", "_BumpScale", PropType.Float, NormalFactor);
                Move(s, "_RoughMetallicAO", "_MaskMap", PropType.Texture);
                Move(s, "_Metallic", "_Metallic", PropType.Float);
                Move(s, "_AO", "_OcclusionStrength", PropType.Float);
                // 색 조정 묶음(L15) — 이름 그대로
                Move(s, "_Tint", "_Tint", PropType.Color);
                Move(s, "_Hue", "_Hue", PropType.Float);
                Move(s, "_Saturation", "_Saturation", PropType.Float);
                Move(s, "_Soft_Light_Tint", "_Soft_Light_Tint", PropType.Color);
                Move(s, "_Soft_Mult", "_Soft_Mult", PropType.Float);
                Move(s, "_EmissionMap", "_EmissionMap", PropType.Texture);
                Move(s, "_EmissionColor", "_EmissionColor", PropType.Color);
                Move(s, "_EmissionPower", "_EmissionPower", PropType.Float);
                Move(s, "_Emission_Hue", "_Emission_Hue", PropType.Float);
                Move(s, "_HitFlashColor", "_HitFlashColor", PropType.Color);
                Move(s, "_HitFlashAmount", "_HitFlashAmount", PropType.Float);
                s.Floats["_MaskLayout"] = (float)MaskLayout.MalbersRma;
                s.Floats["_Smoothness"] = 1f;                 // 하이라이트용 근사(보충 B2)
                s.Floats["_BrushScale"] = BrushScaleCharacter;
                s.Floats["_RimOn"] = 1f;
                s.Keywords.Add("_COLOR_ADJUST");
                if (Has("_Normal_Map")) s.Keywords.Add("_NORMALMAP");
                if (Has("_EmissionMap")) s.Keywords.Add("_EMISSION");
                break;
            case Kind.RgbRecolor:
                Move(s, "_MainTex", "_BaseMap", PropType.Texture);
                foreach (var c in new[] { "_Color1", "_Color2", "_Color3", "_EyeWhiteColor", "_CorneaColor", "_LipColor", "_FlashColor" })
                    Move(s, c, c, PropType.Color);
                foreach (var f in new[] { "_R_Smoothness", "_G_Smoothness", "_B_Smoothness", "_R_Metallic", "_G_Metallic", "_B_Metallic", "_Cutoff" })
                    Move(s, f, f, PropType.Float);
                s.Floats["_MaskLayout"] = (float)MaskLayout.None;
                s.Floats["_BrushScale"] = BrushScaleCharacter;
                s.Floats["_RimOn"] = 1f;
                s.Keywords.Add("_RGB_RECOLOR");
                if (Kw("_ALPHATEST_ON")) s.Keywords.Add("_ALPHATEST_ON");
                break;
            default:
                return s;   // Skip·빙하 등은 Plan 이 아니라 GlacierValues 를 씀
        }
        s.Floats["_PaintSaturation"] = PaintSaturation;
        if (s.Keywords.Contains("_ALPHATEST_ON")) s.Floats["_AlphaClip"] = 1f;
        return s;
    }

    static void Move(Setup s, string from, string to, PropType t, float scale = 1f) => s.Moves.Add(new PropMove(from, to, t, scale));

    /// 셰이더 키워드 → 재질 창 토글 값 이름 (PaintedLit.shader 의 [Toggle(키워드)] 와 같아야 함)
    public static readonly Dictionary<string, string> KeywordToggles = new Dictionary<string, string>
    {
        { "_ALPHATEST_ON", "_AlphaClip" }, { "_NORMALMAP", "_NormalMapOn" }, { "_EMISSION", "_EmissionOn" },
        { "_RGB_RECOLOR", "_RgbRecolor" }, { "_COLOR_ADJUST", "_ColorAdjust" },
    };

    // ── 빙하(L6, 명세 3.3) ─────────────────────────────────────
    public static readonly Rgba GlacierScatter = new Rgba(0.55f, 0.72f, 1.0f);   // 청록 → 옅은 파랑
    public const float GlacierDesaturate = 0.3f;                                   // 기본색 채도를 30% 낮춤

    /// 빙하 재질에 넣을 값. originalColor = 원래 _Color(빙산·절벽만 씀)
    public static Setup GlacierValues(Kind kind, Rgba originalColor)
    {
        var s = new Setup { Kind = kind };
        if (kind == Kind.Glacier)
        {
            s.Floats["_SmoothnessPower"] = 0.35f;
            s.Floats["_NormalPower"] = 0.5f;
            s.Colors["_SSS"] = new Rgba(GlacierScatter.R, GlacierScatter.G, GlacierScatter.B, 1f);
            s.Colors["_ScatteringColor"] = new Rgba(GlacierScatter.R, GlacierScatter.G, GlacierScatter.B, 0f);
            s.Colors["_Color"] = Desaturate(originalColor, GlacierDesaturate);
        }
        else if (kind == Kind.Icelake)
        {
            s.Floats["_Smoothness"] = 0.6f;
            s.Floats["_NormalPower"] = 1f;
        }
        return s;
    }

    /// 휘도 쪽으로 amount 만큼 섞음 (0 = 그대로, 1 = 회색). 알파는 그대로
    public static Rgba Desaturate(Rgba c, float amount)
    {
        float l = c.R * 0.2126f + c.G * 0.7152f + c.B * 0.0722f;
        return new Rgba(c.R + (l - c.R) * amount, c.G + (l - c.G) * amount, c.B + (l - c.B) * amount, c.A);
    }

    // ── 드래곤 칠한 텍스처(L16) ─────────────────────────────────
    public static readonly string[] DragonAlbedosToPaint =
    {
        "T_Kuzar_Brown_Body_Albedo", "T_Kuzar_Brown_Wings_Albedo", "T_Kuzar_Green_Body_Albedo", "T_Kuzar_Green_Wings_Albedo",
        "T_Kuzar_White_Body_Albedo", "T_Kuzar_Horns_Color", "T_Kuzar_Spikes_Albedo",
    };
    public const string PaintedSuffix = "_Painted";
    public const int PaintedMaxSize = 2048;

    /// 가공본 파일 이름(확장자 없음). 가공 대상이 아니면 null
    public static string PaintedNameFor(string albedoFileNameNoExt) =>
        Array.IndexOf(DragonAlbedosToPaint, albedoFileNameNoExt) >= 0 ? albedoFileNameNoExt + PaintedSuffix : null;

    // ── 공통 바탕·테마(L17, 명세 3.5) ──────────────────────────
    public readonly struct Theme
    {
        public readonly float Temperature; public readonly Rgba VignetteColor; public readonly bool KeepDepthOfField;
        // 보스 색감(테스트 후 추가 L26): 그림자·밝은 곳 색(감마 값, 회색 0.5 = 효과 없음) · 균형(−100~100, URP Split Toning) · 노출(EV)
        public readonly Rgba SplitShadows, SplitHighlights; public readonly float SplitBalance, PostExposure;
        // 옛 씬 프로필의 켜진 효과를 모두 테마로 가져옴(테스트 후 추가 L27, 로비만)
        public readonly bool KeepOldLook;
        // 사용자가 직접 맞춘 값(테스트 후 추가 L28, 로비만): 비네트 세기 · Lift·Gamma·Gain(A = w 밝기 칸). 없으면 null
        public readonly float? VignetteIntensity;
        public readonly Rgba? Lift, Gamma, Gain;
        public Theme(float t, Rgba v, bool dof) : this(t, v, dof, Neutral, Neutral, 0f, 0f) { }
        public Theme(float t, Rgba v, bool dof, bool keepOldLook, float vignetteIntensity, Rgba lift, Rgba gamma, Rgba gain)
            : this(t, v, dof, Neutral, Neutral, 0f, 0f)
        {
            KeepOldLook = keepOldLook; VignetteIntensity = vignetteIntensity; Lift = lift; Gamma = gamma; Gain = gain;
        }
        public Theme(float t, Rgba v, bool dof, Rgba shadows, Rgba highlights, float balance, float exposure)
        {
            Temperature = t; VignetteColor = v; KeepDepthOfField = dof;
            SplitShadows = shadows; SplitHighlights = highlights; SplitBalance = balance; PostExposure = exposure;
            KeepOldLook = false; VignetteIntensity = null; Lift = Gamma = Gain = null;
        }
        /// 그림자·밝은 곳 색 중 하나라도 회색이 아니면 Split Toning 을 켠다
        public bool HasTint => !IsNeutral(SplitShadows) || !IsNeutral(SplitHighlights);
    }
    static readonly Rgba Black = new Rgba(0, 0, 0);
    /// Split Toning 의 "효과 없음" 색(URP 기본값 회색 0.5)
    public static readonly Rgba Neutral = new Rgba(0.5f, 0.5f, 0.5f);
    static bool IsNeutral(Rgba c) => Math.Abs(c.R - 0.5f) < 1e-4f && Math.Abs(c.G - 0.5f) < 1e-4f && Math.Abs(c.B - 0.5f) < 1e-4f;
    public static readonly Dictionary<string, Theme> Themes = new Dictionary<string, Theme>
    {
        { "MainScene",     new Theme(0f,   Black, false) },
        { "LoadingScene",  new Theme(0f,   Black, false) },
        // 보스 색감(L26) 시작값 = 시안 tint1_example.png 의 A. 정한 값은 조절 창(Tab)에서 받아 여기로 옮김
        // 로비(재단): (테스트 후 추가) L27 — 옛 로비 프로필의 효과를 모두 가져옴(피사계 심도 유지 L18), 보스 색감·노출은 없음.
        // (테스트 후 추가) L28 — 사용자가 Inspector 에서 직접 맞춘 값("내가 세부 세팅해서 다 했어", Theme_LobbyScene.asset 2026-11-14 22:31):
        // 흰 균형 62.5 · 비네트 세기 0.344 · Lift·Gamma·Gain 은 초록만 올려 보라(자홍)를 옛 값의 약 절반으로. (L27 의 계산식 보라 절반은 이 값으로 바뀜)
        { "LobbyScene",    new Theme(62.5f, Black, true, keepOldLook: true, vignetteIntensity: 0.344f,
                                     lift: new Rgba(1f, 0.96456695f, 0.9933476f, 0f),
                                     gamma: new Rgba(0.8892486f, 0.9185966f, 1f, 0f),
                                     gain: new Rgba(1f, 0.93527454f, 0.97808015f, 0f)) },
        // Thema1(늑대왕): 붉은 갈색 그림자 + 호박색 밝은 곳, 그림자 쪽을 넓게(균형 −15), 살짝 어둡게 −0.2
        { "Thema1Scene",   new Theme(14f,  Black, false, new Rgba(0.64f, 0.38f, 0.30f), new Rgba(0.66f, 0.50f, 0.36f), -15f, -0.2f) },
        // Thema2(빙결의 용): 푸른 그림자 + 흰 밝은 곳, 밝은 쪽을 넓게(균형 +10), 노출 +0.2
        { "Thema2Scene",   new Theme(-25f, new Rgba(0.60f, 0.86f, 1.0f), false, new Rgba(0.36f, 0.46f, 0.66f), new Rgba(0.56f, 0.57f, 0.58f), 10f, 0.2f) },
        { "TowerScene",    new Theme(24f,  Black, false) },
        { "BossRushScene", new Theme(24f,  Black, false) },
    };
    public const float BaseContrast = 8f;
    public const float BaseBloomThreshold = 0.8f, BaseBloomIntensity = 1.0f;
    public const float BaseVignetteIntensity = 0.3f, BaseVignetteSmoothness = 0.3f;
    public static readonly Rgba BaseShadows = new Rgba(0.96f, 0.98f, 1.06f, 0f);
    public static readonly Rgba BaseHighlights = new Rgba(1.05f, 1.0f, 0.93f, 0f);

    /// 테마 프로필에 들어가도 되는 효과 이름(VolumeComponent 타입 이름). 로비(Theme.KeepOldLook, L27)는 옛 프로필 효과를 모두 가져오므로 이 목록과 별개.
    /// 블룸은 (테스트 후 추가) L24 — 씬별 빛 번짐 세기를 되살림. 색을 트는 효과(Lift·Gamma·Gain·그림자/중간/밝은 영역·대비)는 계속 공통 바탕만
    public static bool AllowedInTheme(string componentTypeName, bool keepDepthOfField) =>
        componentTypeName == "WhiteBalance" || componentTypeName == "Vignette" || componentTypeName == "Bloom" ||
        componentTypeName == "SplitToning" || componentTypeName == "ColorAdjustments" ||   // 보스 색감(L26). ColorAdjustments 는 노출만, 대비는 공통 바탕
        (keepDepthOfField && componentTypeName == "DepthOfField");

    /// 옛 씬 프로필에서 테마 프로필로 옮길 "분위기 세기" 값 이름(VolumeComponent 의 필드 이름). 옛 프로필이 덮어쓴 값만 옮긴다.
    /// [근거] (테스트 후 추가) L24 — 사용자 "B로 하자"(공통 바탕 + 테마 색 + 씬별 블룸·비네트 세기). 비네트 색은 테마 색(Theme.VignetteColor)이 맡음
    public static string[] MoodParams(string componentTypeName)
    {
        switch (componentTypeName)
        {
            case "Bloom": return new[] { "threshold", "intensity" };
            case "Vignette": return new[] { "intensity", "smoothness" };
            default: return new string[0];
        }
    }

    // ── 빛 램프(명세 3.2-3) — 셰이더 PaintedRamp 와 같은 식 ───────
    /// v(밝기 0~1) → 그림자 색 → 경계 색 → 흰색. p0 < p1 < p2 = 램프 위치
    public static Rgba Ramp(float v, Rgba shadow, Rgba mid, float p0, float p1, float p2)
    {
        var white = new Rgba(1, 1, 1);
        if (v <= p1) return Lerp(shadow, mid, SmoothStep(p0, p1, v));
        return Lerp(mid, white, SmoothStep(p1, p2, v));
    }

    public static float SmoothStep(float a, float b, float x)
    {
        if (b <= a) return x < a ? 0f : 1f;
        float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
        return t * t * (3f - 2f * t);
    }

    static Rgba Lerp(Rgba a, Rgba b, float t) => new Rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
}
