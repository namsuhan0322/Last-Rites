using System;

/// <summary>
/// [역할] 묻히는 공격 이펙트 밝기의 숫자와 이름(엔진 참조 없음): 늑대왕 할퀴기 밝은 재질 복사본의 배율 · 곱할 색 칸 셋 ·
///        원본 재질 4개와 복사본 이름 · 늑대왕 할퀴기 칸 4개와 원본 프리팹 · 복사본 프리팹 이름.
/// [이유] 메뉴(EffectLookPrefabTool) · 조절 창(EffectLookTuner)이 같은 값을 쓰고, 엔진 밖에서 테스트하려고(작업 규칙 8장).
/// [근거] 이펙트 밝기·색 맞추기 명세 E21(할퀴기만 ×3 시작값 — 타격 불꽃 셰이더엔 밝기 값이 없어 그대로) · E23(프리팹 복사본 + 칸 다시 연결) ·
///        E24 · 3.6. 할퀴기 셰이더 UberFXSG 의 최종 색 = HDR 색 단계(밝은 _WhiteColor · 중간 _MidColor · 어두운 _LastColor) × 꼭짓점 색(부분 4b 조사).
///        배율은 빛의 세기(선형)에 곱함 — 프로젝트가 선형 색 공간이라 재질에 저장된 값(감마)에 바로 곱하면 실제로는 약 배율^2.2 가 됨(계획 4b 보충).
/// </summary>
public static class EffectBrightRules
{
    public const float ClawBrightness = 3f;          // 시작값(E21, 시안 fx8: 할퀴기 0.17 → 0.22, 옛 0.25) — 조절 창 "할퀴기 배율"로 보고 정한 숫자를 여기로
    public const float ClawMin = 1f, ClawMax = 5f;   // 조절 창 슬라이더 범위(1 = 옛 모습)

    // 곱할 색 칸(밝은 · 중간 · 어두운 색). 테두리 빛(_FresnelColor)은 네 재질 모두 꺼져 있어(_Tint_Fresnel 0) 곱하지 않음
    public static readonly string[] ColorProps = { "_WhiteColor", "_MidColor", "_LastColor" };

    // 원본 재질(내려받은 에셋 폴더) — 같은 재질을 다른 이펙트 약 30개가 같이 써서 원본은 바꾸지 않고 복사본을 만듦
    public const string MaterialDir = "Assets/DownloadAssets/Enemy/Materials/Werewolf";
    public static readonly string[] Materials = { "Werewolf_Slash", "Werewolf_Slash_002_Alpha", "Werewolf_Splash", "Werewolf_Dot_Clip" };

    public const string Suffix = "_Bright";
    public static string BrightName(string original) => original + Suffix;
    public static bool IsBright(string name) => name != null && name.EndsWith(Suffix, StringComparison.Ordinal);

    // 늑대왕(WolfBoss) 할퀴기 칸 → 원본 프리팹 → 복사본 프리팹 이름(영어 — 원본의 한글 · 띄어쓰기가 경로 · 메뉴 보고에서 헷갈리지 않게)
    private const string Thema1Fx = "Assets/Prefabs/Effect/Enemy/Tutorial, Thema1/Thema1 Boss/";
    public static readonly (string field, string source, string copy)[] ClawPrefabs =
    {
        ("clawVFXPrefab", "Assets/DownloadAssets/Enemy/Characters/Boss_04_ShadowWerewolf/Prefabs/WerewolfVFXs/Werewolf_Claw.prefab", "WolfClaw_Basic_Bright"),
        ("clawDdongVFXPrefab", Thema1Fx + "할퀴기.prefab", "WolfClaw_Slash_Bright"),
        ("rightleftVFXPrefab", Thema1Fx + "양옆으로 할퀴기.prefab", "WolfClaw_SideToSide_Bright"),
        ("updownVFXPrefab", Thema1Fx + "위에서 아래로 할퀴기.prefab", "WolfClaw_TopDown_Bright"),
    };

    /// 선형 색에 배율: 빨강 · 초록 · 파랑만 곱하고 투명도 칸은 그대로(색 단계의 알파는 섞는 데 쓰지 않음)
    public static (float r, float g, float b, float a) Scale((float r, float g, float b, float a) linear, float k)
        => (linear.r * k, linear.g * k, linear.b * k, linear.a);
}
