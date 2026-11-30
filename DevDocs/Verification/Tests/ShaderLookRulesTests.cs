using System.Collections.Generic;
using System.Linq;

/// <summary>
/// [역할] 셰이더 통일 규칙 테스트: 대상 판단 · 속성 대응 · 키워드 · 빙하 값 · 칠한 텍스처 이름 · 테마 · 램프.
/// [근거] 셰이더 통일 명세 L9·L13~L18, 3.2·3.3·3.5
/// </summary>
public static class ShaderLookRulesTests
{
    const string Dungeon = "Assets/DownloadAssets/Fantastic Dungeon Pack/materials/M_MOD_Floor_01_v3.mat";

    static string MoveTo(ShaderLookRules.Setup s, string from) => s.Moves.FirstOrDefault(m => m.From == from).To;

    public static void Register()
    {
        T.Add("셰이더 통일: 던전 URP Lit(불투명) → Dungeon, 투명 → 유지", () =>
        {
            T.Equal(ShaderLookRules.Kind.Dungeon, ShaderLookRules.Classify(ShaderLookRules.UrpLit, Dungeon, false, out _), "불투명");
            T.Equal(ShaderLookRules.Kind.Skip, ShaderLookRules.Classify(ShaderLookRules.UrpLit, Dungeon, true, out var why), "투명");
            T.True(why.Contains("투명"), "이유에 투명");
        });
        T.Add("셰이더 통일: 던전 팩 밖의 URP Lit 은 대상 아님 (장판·표시 재질 보호)", () =>
        {
            T.Equal(ShaderLookRules.Kind.Skip, ShaderLookRules.Classify(ShaderLookRules.UrpLit, "Assets/Materials/Line.mat", false, out _), "팩 밖");
        });
        T.Add("셰이더 통일: Piloto·Malbers·RGBRecolor·빙하·얼음 호수·눈 렌즈 판단", () =>
        {
            T.Equal(ShaderLookRules.Kind.Piloto, ShaderLookRules.Classify(ShaderLookRules.PilotoShader, "a.mat", false, out _), "Piloto");
            T.Equal(ShaderLookRules.Kind.Malbers, ShaderLookRules.Classify(ShaderLookRules.MalbersShader, "a.mat", false, out _), "Malbers");
            T.Equal(ShaderLookRules.Kind.RgbRecolor, ShaderLookRules.Classify(ShaderLookRules.RgbRecolorShader, "a.mat", false, out _), "RGB");
            T.Equal(ShaderLookRules.Kind.Glacier, ShaderLookRules.Classify(ShaderLookRules.GlacierShader, "a.mat", false, out _), "빙하");
            T.Equal(ShaderLookRules.Kind.Icelake, ShaderLookRules.Classify(ShaderLookRules.IcelakeShader, "a.mat", true, out _), "얼음 호수(반투명이어도 값만)");
            T.Equal(ShaderLookRules.Kind.Skip, ShaderLookRules.Classify(ShaderLookRules.MalbersEyeLens, "a.mat", false, out _), "눈 렌즈");
        });
        T.Add("셰이더 통일: 이미 바뀐 재질은 다시 바꾸지 않음", () =>
        {
            T.Equal(ShaderLookRules.Kind.AlreadyPainted, ShaderLookRules.Classify(ShaderLookRules.PaintedShaderName, Dungeon, false, out _), "두 번째");
        });
        T.Add("셰이더 통일: 던전 대응 — 마스크·노멀 세기 ×0.2·테두리 끔·키워드는 원본 따라", () =>
        {
            var s = ShaderLookRules.Plan(ShaderLookRules.Kind.Dungeon, new[] { "_EMISSION", "_NORMALMAP" }, new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" });
            T.Equal("_MaskMap", MoveTo(s, "_MetallicGlossMap"), "마스크");
            T.Near(0.2f, s.Moves.First(m => m.From == "_BumpScale").Scale, 1e-6f, "노멀 배율");
            T.Equal(1f, s.Floats["_MaskLayout"], "URP 배치");
            T.Equal(0f, s.Floats["_RimOn"], "테두리 끔");
            T.True(s.Keywords.Contains("_EMISSION") && s.Keywords.Contains("_NORMALMAP"), "키워드");
            T.False(s.Keywords.Contains("_ALPHATEST_ON"), "알파 없음");
        });
        T.Add("셰이더 통일: 던전 — 마스크 텍스처가 없으면 배치 None, 알파 잘라내기는 원본 키워드 따라", () =>
        {
            var s = ShaderLookRules.Plan(ShaderLookRules.Kind.Dungeon, new[] { "_ALPHATEST_ON" }, new[] { "_BaseMap" });
            T.Equal(0f, s.Floats["_MaskLayout"], "None");
            T.True(s.Keywords.Contains("_ALPHATEST_ON"), "알파");
            T.Equal(1f, s.Floats["_AlphaClip"], "_AlphaClip 1");
            T.False(s.Keywords.Contains("_NORMALMAP"), "노멀 없음");
        });
        T.Add("셰이더 통일: Piloto — 자체발광 0(L9)·피격 색 그대로·ORM 배치·테두리 켬", () =>
        {
            var s = ShaderLookRules.Plan(ShaderLookRules.Kind.Piloto, new string[0], new[] { "_BaseColorMap", "_Normal", "_OcclusionRoughtMetal" });
            T.Equal(0f, s.Floats["_Self_Ilumination_Intensity"], "자체발광");
            T.Equal("_BaseColorTint", MoveTo(s, "_BaseColorTint"), "피격 색");
            T.Equal("_BaseMap", MoveTo(s, "_BaseColorMap"), "바탕");
            T.Equal(2f, s.Floats["_MaskLayout"], "ORM");
            T.Equal(1f, s.Floats["_RimOn"], "테두리");
            T.True(s.Keywords.Contains("_NORMALMAP"), "노멀");
        });
        T.Add("셰이더 통일: Malbers — 색 조정 묶음·피격 속성·발광 이름 그대로, 키워드 _COLOR_ADJUST", () =>
        {
            var s = ShaderLookRules.Plan(ShaderLookRules.Kind.Malbers, new string[0], new[] { "_Albedo", "_Normal_Map", "_RoughMetallicAO", "_EmissionMap" });
            foreach (var p in new[] { "_Tint", "_Hue", "_Saturation", "_Soft_Light_Tint", "_Soft_Mult", "_HitFlashColor", "_HitFlashAmount", "_EmissionPower", "_Emission_Hue" })
                T.Equal(p, MoveTo(s, p), p);
            T.True(s.Keywords.Contains("_COLOR_ADJUST") && s.Keywords.Contains("_EMISSION"), "키워드");
            T.Equal(3f, s.Floats["_MaskLayout"], "RMA");
            T.False(s.Keywords.Contains("_ALPHATEST_ON"), "드래곤은 알파 잘라내기 없음(원본 URP 키워드 없음)");
        });
        T.Add("셰이더 통일: RGBRecolor — 6색·플래시 색·채널별 값 그대로, 키워드 _RGB_RECOLOR·알파", () =>
        {
            var s = ShaderLookRules.Plan(ShaderLookRules.Kind.RgbRecolor, new[] { "_ALPHATEST_ON" }, new[] { "_MainTex" });
            foreach (var p in new[] { "_Color1", "_Color2", "_Color3", "_EyeWhiteColor", "_CorneaColor", "_LipColor", "_FlashColor", "_R_Smoothness", "_B_Metallic" })
                T.Equal(p, MoveTo(s, p), p);
            T.Equal("_BaseMap", MoveTo(s, "_MainTex"), "바탕");
            T.True(s.Keywords.Contains("_RGB_RECOLOR") && s.Keywords.Contains("_ALPHATEST_ON"), "키워드");
        });
        T.Add("셰이더 통일: 모든 대상에 채도 1.25 · 붓 자국 크기", () =>
        {
            foreach (var k in new[] { ShaderLookRules.Kind.Dungeon, ShaderLookRules.Kind.Piloto, ShaderLookRules.Kind.Malbers, ShaderLookRules.Kind.RgbRecolor })
            {
                var s = ShaderLookRules.Plan(k, new string[0], new string[0]);
                T.Near(1.25f, s.Floats["_PaintSaturation"], 1e-6f, k + " 채도");
                T.True(s.Floats["_BrushScale"] > 0f, k + " 붓 자국");
            }
        });
        T.Add("셰이더 통일: 빙하 값 — 매끈함 0.35·노멀 0.5·산란 옅은 파랑·기본색 채도 30%↓ / 얼음 호수 0.6·1", () =>
        {
            var g = ShaderLookRules.GlacierValues(ShaderLookRules.Kind.Glacier, new ShaderLookRules.Rgba(0.753f, 0.847f, 0.894f));
            T.Near(0.35f, g.Floats["_SmoothnessPower"], 1e-6f, "매끈함");
            T.Near(0.5f, g.Floats["_NormalPower"], 1e-6f, "노멀");
            T.Near(0.72f, g.Colors["_ScatteringColor"].G, 1e-6f, "산란 G");
            var c = g.Colors["_Color"];
            T.True(c.B < 0.894f && c.R > 0.753f, "채도 낮아짐(파랑↓ 빨강↑)");
            var l = ShaderLookRules.GlacierValues(ShaderLookRules.Kind.Icelake, default);
            T.Near(0.6f, l.Floats["_Smoothness"], 1e-6f, "호수 매끈함");
            T.Equal(0, l.Colors.Count, "호수는 색 안 바꿈");
        });
        T.Add("셰이더 통일: 칠한 텍스처 이름 — 드래곤 알베도 7종만", () =>
        {
            T.Equal(7, ShaderLookRules.DragonAlbedosToPaint.Length, "7종");
            T.Equal("T_Kuzar_Green_Body_Albedo_Painted", ShaderLookRules.PaintedNameFor("T_Kuzar_Green_Body_Albedo"), "가공 이름");
            T.Equal(null, ShaderLookRules.PaintedNameFor("T_Dragon_Eyes_Albedo"), "눈은 안 칠함");
        });
        T.Add("셰이더 통일: 테마 — 빌드 씬 7개, Thema2 흰 균형 −25·하늘색 비네트, 로비만 피사계 심도", () =>
        {
            T.Equal(7, ShaderLookRules.Themes.Count, "씬 수");
            T.Near(-25f, ShaderLookRules.Themes["Thema2Scene"].Temperature, 1e-6f, "Thema2");
            T.Near(0.86f, ShaderLookRules.Themes["Thema2Scene"].VignetteColor.G, 1e-6f, "하늘색");
            T.Equal(1, ShaderLookRules.Themes.Values.Count(t => t.KeepDepthOfField), "피사계 심도 1곳");
            T.True(ShaderLookRules.Themes["LobbyScene"].KeepDepthOfField, "로비");
        });
        T.Add("셰이더 통일: 테마 프로필에 들어가도 되는 효과", () =>
        {
            T.True(ShaderLookRules.AllowedInTheme("WhiteBalance", false), "흰 균형");
            T.True(ShaderLookRules.AllowedInTheme("Vignette", false), "비네트");
            T.True(ShaderLookRules.AllowedInTheme("Bloom", false), "블룸 세기는 씬별(L24)");
            T.False(ShaderLookRules.AllowedInTheme("LiftGammaGain", false), "색 틀기는 공통");
            T.False(ShaderLookRules.AllowedInTheme("ShadowsMidtonesHighlights", false), "그림자/중간/밝은 영역은 공통");
            T.True(ShaderLookRules.AllowedInTheme("ColorAdjustments", false), "노출만(대비는 공통, L26)");
            T.True(ShaderLookRules.AllowedInTheme("SplitToning", false), "그림자·밝은 곳 색(L26)");
            T.False(ShaderLookRules.AllowedInTheme("DepthOfField", false), "피사계 심도는 로비만");
            T.True(ShaderLookRules.AllowedInTheme("DepthOfField", true), "로비");
        });
        T.Add("셰이더 통일: 테마로 옮길 분위기 세기 — 블룸 임계·세기, 비네트 세기·부드러움만(L24)", () =>
        {
            T.Equal("threshold,intensity", string.Join(",", ShaderLookRules.MoodParams("Bloom")), "블룸");
            T.Equal("intensity,smoothness", string.Join(",", ShaderLookRules.MoodParams("Vignette")), "비네트(색은 테마 색이 맡음)");
            T.Equal(0, ShaderLookRules.MoodParams("LiftGammaGain").Length, "색 틀기는 안 옮김");
            T.Equal(0, ShaderLookRules.MoodParams("WhiteBalance").Length, "흰 균형은 테마 값");
            T.Equal(0, ShaderLookRules.MoodParams("DepthOfField").Length, "피사계 심도는 따로(L18)");
        });
        T.Add("셰이더 통일: 보스 색감 — Thema1·Thema2 만 그림자·밝은 곳 색, Thema1 어둡게(L26, 로비는 L27)", () =>
        {
            var th = ShaderLookRules.Themes;
            T.Equal(2, th.Values.Count(t => t.HasTint), "색감 있는 맵 수(로비는 L27 옛 모습)");
            T.True(th["Thema1Scene"].HasTint && th["Thema2Scene"].HasTint, "Thema1·Thema2");
            T.False(th["TowerScene"].HasTint || th["BossRushScene"].HasTint || th["MainScene"].HasTint || th["LoadingScene"].HasTint, "나머지는 회색(효과 없음)");
            T.True(th["Thema1Scene"].SplitShadows.R > th["Thema1Scene"].SplitShadows.B, "늑대왕 그림자는 붉게");
            T.True(th["Thema2Scene"].SplitShadows.B > th["Thema2Scene"].SplitShadows.R, "빙결의 용 그림자는 푸르게");
            T.True(th["Thema1Scene"].PostExposure < 0f, "Thema1 살짝 어둡게");
            T.Equal(0f, th["TowerScene"].PostExposure, "탑 노출 그대로");
        });
        T.Add("셰이더 통일: 로비 — 옛 프로필 효과를 모두 가져오고, 흰 균형·비네트·Lift·Gamma·Gain 은 사용자가 맞춘 값(L27·L28)", () =>
        {
            var lob = ShaderLookRules.Themes["LobbyScene"];
            T.True(lob.KeepOldLook, "로비는 옛 프로필 효과를 모두 가져옴");
            T.Equal(1, ShaderLookRules.Themes.Values.Count(t => t.KeepOldLook), "로비만");
            T.False(lob.HasTint, "로비는 보스 색감 없음");
            T.Equal(0f, lob.PostExposure, "노출 없음");
            T.True(lob.KeepDepthOfField, "피사계 심도 유지(L18)");
            T.Near(62.5f, lob.Temperature, 1e-6f, "흰 균형(사용자 값)");
            T.Near(0.344f, lob.VignetteIntensity.Value, 1e-6f, "비네트 세기(사용자 값)");
            T.Near(0.96456695f, lob.Lift.Value.G, 1e-7f, "Lift 초록(사용자 값)");
            T.Near(0.9185966f, lob.Gamma.Value.G, 1e-7f, "Gamma 초록(사용자 값)");
            T.Near(0.93527454f, lob.Gain.Value.G, 1e-7f, "Gain 초록(사용자 값)");
            // 사용자 값의 자홍(보라) 성분 (R − 2G + B)/6 이 옛 로비 값의 60% 미만 — "보라색 느낌만 조금 뺀"
            float Mag(ShaderLookRules.Rgba c) => (c.R - 2 * c.G + c.B) / 6f;
            T.True(Mag(lob.Lift.Value) < 0.6f * Mag(new ShaderLookRules.Rgba(1f, 0.9331753f, 0.99341804f)), "Lift 보라 줄어듦");
            T.True(Mag(lob.Gamma.Value) < 0.6f * Mag(new ShaderLookRules.Rgba(0.8902012f, 0.89349306f, 1f)), "Gamma 보라 줄어듦");
            T.True(Mag(lob.Gain.Value) < 0.6f * Mag(new ShaderLookRules.Rgba(1f, 0.88359517f, 0.9784661f)), "Gain 보라 줄어듦");
            foreach (var kv in ShaderLookRules.Themes)
                if (kv.Key != "LobbyScene")
                    T.False(kv.Value.VignetteIntensity.HasValue || kv.Value.Lift.HasValue || kv.Value.Gamma.HasValue || kv.Value.Gain.HasValue, kv.Key + " 직접 지정 없음");
        });
        T.Add("셰이더 통일: 계획이 켜는 키워드는 모두 재질 창 토글이 있음(셰이더 [Toggle] 와 짝)", () =>
        {
            var all = new[] { "_EMISSION", "_NORMALMAP", "_ALPHATEST_ON" };
            var tex = new[] { "_BaseMap", "_BumpMap", "_Normal", "_Normal_Map", "_EmissionMap", "_MetallicGlossMap" };
            foreach (var k in new[] { ShaderLookRules.Kind.Dungeon, ShaderLookRules.Kind.Piloto, ShaderLookRules.Kind.Malbers, ShaderLookRules.Kind.RgbRecolor })
                foreach (var kw in ShaderLookRules.Plan(k, all, tex).Keywords)
                    T.True(ShaderLookRules.KeywordToggles.ContainsKey(kw), k + " " + kw);
        });
        T.Add("셰이더 통일: 램프 — 위치 0.05 이하 그림자 색, 0.22 경계 색, 0.50 이상 흰색", () =>
        {
            var sh = new ShaderLookRules.Rgba(0.52f, 0.46f, 0.60f); var mid = new ShaderLookRules.Rgba(0.80f, 0.64f, 0.62f);
            T.Near(0.52f, ShaderLookRules.Ramp(0.0f, sh, mid, 0.05f, 0.22f, 0.50f).R, 1e-5f, "그림자");
            T.Near(0.64f, ShaderLookRules.Ramp(0.22f, sh, mid, 0.05f, 0.22f, 0.50f).G, 1e-5f, "경계");
            T.Near(1.0f, ShaderLookRules.Ramp(0.9f, sh, mid, 0.05f, 0.22f, 0.50f).B, 1e-5f, "흰색");
            float a = ShaderLookRules.Ramp(0.3f, sh, mid, 0.05f, 0.22f, 0.50f).R, b = ShaderLookRules.Ramp(0.4f, sh, mid, 0.05f, 0.22f, 0.50f).R;
            T.True(a < b, "밝을수록 밝아짐");
        });
    }
}
