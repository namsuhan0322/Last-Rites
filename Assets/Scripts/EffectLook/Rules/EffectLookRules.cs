using System;
using System.Collections.Generic;

/// <summary>
/// [역할] 이펙트 밝기·색 맞추기(범위 표시 통일)의 엔진 없는 규칙: 범위 표시 겉모습 값 · 맵별 진홍 · 시간(나타남·차오름·번쩍) ·
///        모양 값 계산 · 셰이더(Last-Rites/Telegraph)와 같은 모양 식(부호 거리 · 차오름 좌표 · 거친 가장자리 노이즈).
/// [이유] 판정·수치를 엔진 밖 dotnet 테스트로 확인하고(작업 규칙 8장), 셰이더·부품·진열장이 같은 숫자를 쓰게 하려고.
/// [근거] 이펙트 밝기·색 맞추기 명세 E2~E4·E9·E10, 3.2 표. 식의 원본은 DevDocs/Tools/effect-look/telegraph_proto.py
///        (미리보기 1 유닛 ≈ 18px: 테두리 4.5px = 0.25, 앞선 3px = 0.17, 흔들림 4px = 0.22, 무늬 55px = 3).
/// </summary>
public static class EffectLookRules
{
    /// 범위 표시 모양 4종(셰이더 _Shape 값과 같은 번호). 도넛 = Circle + 구멍 비율.
    public enum Shape { Circle = 0, Sector = 1, Rect = 2, Triangle = 3 }

    public readonly struct Rgb
    {
        public readonly float R, G, B;
        public Rgb(float r, float g, float b) { R = r; G = g; B = b; }
    }

    /// 맵별 면 색(감마 0~1) · 불투명도
    public readonly struct MapFill
    {
        public readonly Rgb Color;
        public readonly float Alpha;
        public MapFill(Rgb color, float alpha) { Color = color; Alpha = alpha; }
    }

    // ── 겉모습 값(명세 3.2, 진열장 조절 창에서 확정되면 여기로 옮김) ──
    public const float OuterK = 0.45f;          // 바깥(안 차오른 곳) 불투명도 = 맵 불투명도 × 0.45
    public const float RingAlpha = 0.06f;       // 은은한 동심원 무늬
    public const float RingStep = 0.2f;         // 동심원 간격(차오름 좌표)
    public static readonly Rgb RimColor = new Rgb(1f, 0.28f, 0.36f);   // 테두리 분홍빛 빨강
    public const float RimIntensity = 2.2f;     // HDR 배율 → 블룸으로 빛남
    public const float RimWidth = 0.25f;        // 테두리 두께(유닛, 모양 크기와 상관없이 같음 — E9)
    public const float FrontK = 0.35f;          // 차오름 앞선 밝기 = 테두리 × 0.35
    public const float FrontWidth = 0.17f;      // 차오름 앞선 두께(유닛)
    public const float Rough = 0.22f;           // 거친 가장자리 흔들림(유닛)
    public const float NoiseScale = 3f;         // 거친 가장자리 무늬 크기(유닛)
    public const float EdgeSoft = 0.07f;        // 가장자리 부드러움(유닛, 화면 1~2px)
    public const float FadeIn = 0.1f;           // 나타날 때 서서히(초)
    public const float FlashTime = 0.12f;       // 다 차면 번쩍(초)
    public const int RenderQueue = 2950;        // 공격 이펙트(3000)보다 먼저 = 밑에 깔림
    public const float GroundLift = 0.03f;      // 바닥에서 띄우는 높이(유닛) — 바닥과 깜빡임(z-fighting) 방지

    /// 맵별 진홍(명세 3.2 표, 레퍼런스 화면 진홍 (170, 50, 70) 목표). 보스 러시에 두 보스가 함께 나와 보스별이 아니라 맵별.
    public static readonly IReadOnlyDictionary<string, MapFill> MapFills = new Dictionary<string, MapFill>
    {
        ["Thema1Scene"] = new MapFill(new Rgb(0.80f, 0.275f, 0.30f), 0.72f),    // → (171, 50, 50)
        ["Thema2Scene"] = new MapFill(new Rgb(0.75f, 0.025f, 0.00f), 0.82f),    // → (167, 49, 94) 보랏빛 조금(F2)
        ["TowerScene"] = new MapFill(new Rgb(0.75f, 0.20f, 0.275f), 0.72f),     // → (166, 50, 70) Thema1 바닥으로 어림(R9)
        ["BossRushScene"] = new MapFill(new Rgb(0.75f, 0.20f, 0.275f), 0.72f),
    };
    /// 표에 없는 씬(진열장·테스트 씬 등)은 탑 값
    public static readonly MapFill DefaultFill = new MapFill(new Rgb(0.75f, 0.20f, 0.275f), 0.72f);

    public static MapFill FillFor(string sceneName)
        => sceneName != null && MapFills.TryGetValue(sceneName, out var f) ? f : DefaultFill;

    // ── 시간 ──
    /// 차오름 0~1 (duration ≤ 0 이면 바로 다 참)
    public static float Progress(float elapsed, float duration)
        => duration <= 0f ? 1f : Clamp01(elapsed / duration);

    /// 나타날 때 불투명도 배율(0 → 1, FadeIn 초)
    public static float FadeInAlpha(float elapsed) => Clamp01(elapsed / FadeIn);

    /// 다 찬 뒤 지난 시간 → 번쩍 세기(1 → 0, FlashTime 초). 음수(아직 안 참)는 0
    public static float FlashAmount(float sinceFinish)
        => sinceFinish < 0f ? 0f : Math.Max(0f, 1f - sinceFinish / FlashTime);

    /// 번쩍까지 끝났으면 숨김
    public static bool IsDone(float sinceFinish) => sinceFinish >= FlashTime;

    // ── 모양 값 ──
    /// 부채꼴 전체 각도(도) → 셰이더에 넣는 절반 각도
    public static float SectorHalfAngle(float totalDegrees) => Clamp(totalDegrees * 0.5f, 1f, 180f);

    /// 도넛: 바깥 반지름·안전 반지름 → 구멍 비율(0 = 구멍 없음)
    public static float HoleRatio(float outerRadius, float safeRadius)
        => outerRadius <= 0f ? 0f : Clamp(safeRadius / outerRadius, 0f, 0.95f);

    /// 사각·띠·삼각: 폭·길이 → 길이 대비 절반 폭(삼각은 먼 끝의 절반 폭)
    public static float HalfWidthRatio(float width, float length) => length <= 0f ? 0f : width * 0.5f / length;

    // ── 셰이더와 같은 식(Telegraph.shader 의 TG_SignedDistance · TG_Charge · TG_Noise 와 한 줄씩 대응) ──
    /// 바닥 국소 좌표(유닛, 앞 = +ly)의 부호 거리(안 = 음수, 유닛). size = 반지름 또는 길이.
    /// param: 부채꼴 = 절반 각도(도), 사각·삼각 = HalfWidthRatio. hole: 원의 구멍 비율.
    public static float SignedDistance(Shape shape, float lx, float ly, float size, float param, float hole)
    {
        float d = (float)Math.Sqrt(lx * lx + ly * ly);
        switch (shape)
        {
            case Shape.Circle:
            {
                float sd = d - size;
                if (hole > 0f) sd = Math.Max(sd, hole * size - d);
                return sd;
            }
            case Shape.Sector:
            {
                float ang = Math.Abs((float)(Math.Atan2(lx, ly) * 180.0 / Math.PI));
                float overDeg = ang - param;
                return Math.Max(d - size, (float)(overDeg * Math.PI / 180.0) * Math.Max(d, 0.2f * size));
            }
            case Shape.Rect:
                return Math.Max(Math.Abs(lx) - param * size, Math.Max(-ly, ly - size));
            default:   // Triangle: 보스 쪽(ly = 0) 꼭짓점에서 먼 쪽으로 넓어짐
                return Math.Max(Math.Max(-ly, ly - size), (Math.Abs(lx) - ly * param) / (float)Math.Sqrt(1f + param * param));
        }
    }

    /// 차오름 좌표 0~1: 원·부채꼴은 가운데(구멍)에서 바깥, 사각·삼각은 보스 쪽에서 먼 쪽
    public static float ChargeCoord(Shape shape, float lx, float ly, float size, float hole)
    {
        if (size <= 0f) return 1f;
        if (shape == Shape.Circle || shape == Shape.Sector)
        {
            float d = (float)Math.Sqrt(lx * lx + ly * ly) / size;
            return hole >= 1f ? 1f : (d - hole) / (1f - hole);
        }
        return ly / size;
    }

    /// 거친 가장자리 노이즈(무작위 없는 sin 합, 약 −1~1). 셰이더는 (위치 / NoiseScale)를 넣고 × Rough
    public static float EdgeNoise(float x, float y)
        => (float)(Math.Sin(x * 7.1 + y * 3.3) * 0.5 + Math.Sin(x * 13.7 - y * 9.1 + 1.7) * 0.3 + Math.Sin(-x * 23.3 + y * 17.9 + 4.1) * 0.2);

    private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    private static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
}
