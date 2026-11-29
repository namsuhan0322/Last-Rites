/// <summary>
/// [역할] 공격 이펙트 크기를 범위에 맞추는 재기 값과 공격 이름(엔진 참조 없음, 도구가 만든 파일): 쓰임 17가지의 시작 층 둘레 모양(정면 0° 부터 오른쪽으로 10° 칸 36개,
///        코드 배율 1) · 쓰임 → 공격 · 공격 15가지 이름 · 눈으로 맞춘 공격별 배율(Correction, 시작 1).
/// [이유] 맞추는 식(EffectFitRules) · 게임 코드(EffectFit) · 조절 창이 같은 값을 쓰고, 엔진 밖에서 테스트하려고. 손으로 옮기지 않게 도구로 만듦.
/// [근거] 이펙트 밝기·색 맞추기 명세 E31 · E33 · 3.10, 계획 B64 · 부분 5b. 값 = 메뉴 4(2026-11-18) `measure/effect_size.json` 의 층 파티클 둘레 모양,
///        도구 `DevDocs/Tools/effect-look/make_p5b_measured.py`. 공격별 배율은 조절 창 "숫자 출력" 줄을 받아 Correction 에 옮김(테스트 후 추가).
/// </summary>
public enum FitUse { WolfClaw, WolfCombo2, WolfCombo1, WolfSpin, WolfJump, WolfFire, WolfExplosion, DragonJump, DragonMeteorWave, DragonMeteorRain, DragonWingLeft, DragonWingRight, DragonTailLeft, DragonTailRight, DragonCrushLeft, DragonCrushRight, DragonFireball }

public enum FitAttack { WolfClaw, WolfCombo1, WolfCombo2, WolfJump, WolfSpin, WolfFire, WolfExplosion, WolfChargeField, DragonJump, DragonMeteorWave, DragonMeteorRain, DragonWingSlam, DragonTail, DragonWingCrush, DragonFireball }

public static class EffectFitMeasured
{
    public const float CorrectionMin = 0.3f, CorrectionMax = 3f;   // 조절 창 "이 공격 배율" 슬라이더 범위
    public const float ArmSeconds = 4f;   // "다음 한 번은 맞춘 크기" 표시가 남는 시간 — 범위 표시 → 이펙트(휘두르기 1.5 + 0.27초, 콤보 0.4 + 0.28초)보다 길게(R20)

    public static readonly string[] AttackNames = { "늑대왕 할퀴기", "늑대왕 2단 콤보 1", "늑대왕 2단 콤보 2", "늑대왕 점프", "늑대왕 휘두르기", "늑대왕 불 장판", "늑대왕 폭발", "늑대왕 강화 돌진 장판", "용 점프 착지", "용 메테오 충격파", "용 메테오 비", "용 날개 쓸기", "용 꼬리", "용 날개 내려찍기", "용 파이어볼" };

    // 눈으로 맞춘 공격별 배율(E33) — 조절 창 "숫자 출력" 줄을 받아 여기로(도구 CORRECTION). 1 = 재기 값 그대로
    // 출처: 2026-11-18 Thema1 조절 창 숫자 출력(늑대왕 할퀴기 1.47 · 2단 콤보 1 1.72 · 2단 콤보 2 1.52) — 용 7가지는 아직 맞추지 않아 1
    public static readonly float[] Correction = { 1.47f, 1.72f, 1.52f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };

    public static string UseName(FitUse u) => UseNames[(int)u];
    public static readonly string[] UseNames = { "늑대왕 할퀴기 — 할퀸 결", "2단 콤보 2(할퀴기) — 할퀸 결", "2단 콤보 1(위에서 아래로) — 할퀸 결 두 개", "휘두르기 — 할퀸 결", "점프 — 갈라짐", "불 장판 — 불꽃 몸통", "폭발 · 강화 돌진 장판 — 바닥 빛", "용 점프 착지 — 옆 물결", "용 메테오 충격파 — 옆 물결", "용 메테오 비 — 고리", "용 날개 쓸기 왼 — 결 두 개", "용 날개 쓸기 오 — 결 두 개", "용 꼬리 왼 — 결", "용 꼬리 오 — 결", "용 날개 내려찍기 왼 — 얼음 길", "용 날개 내려찍기 오 — 얼음 길", "용 파이어볼 — 고리" };

    public static float[] Polar(FitUse u) => Polars[(int)u];
    private static readonly float[][] Polars =
    {
        // WolfClaw: 늑대왕 할퀴기 — 할퀸 결 (json wolf_claw · 층 WolfClaw_Basic_Bright/ClawSlash_Claw · 둘레 3.12)
        new[] { 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f },
        // WolfCombo2: 2단 콤보 2(할퀴기) — 할퀸 결 (json wolf_combo2 · 층 WolfClaw_Slash_Bright/ClawSlash_Claw · 둘레 3.12)
        new[] { 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f },
        // WolfCombo1: 2단 콤보 1(위에서 아래로) — 할퀸 결 두 개 (json wolf_combo1 · 층 WolfClaw_TopDown_Bright/할퀴기/ClawSlash_Claw + WolfClaw_TopDown_Bright/할퀴기 (1)/ClawSlash_Claw · 둘레 4.21)
        new[] { 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 3.4813f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 4.2113f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f, 2.7613f },
        // WolfSpin: 휘두르기 — 할퀸 결 (json wolf_spin · 층 Werewolf_Claw_Spin/ClawSlash_Claw · 둘레 3.13)
        new[] { 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f },
        // WolfJump: 점프 — 갈라짐 (json wolf_jump · 층 테마1 보스 점프 공격/EarthSlamSpikesAoe/Particle System/Cracks · 둘레 1.05)
        new[] { 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0546f, 1.0469f, 1.0469f, 1.0469f, 1.0469f, 1.0469f },
        // WolfFire: 불 장판 — 불꽃 몸통 (json wolf_fire · 층 Normal_Boom · 둘레 3.75)
        new[] { 1.0315f, 1.0315f, 1.0315f, 3.7498f, 2.5054f, 1.0315f, 1.0315f, 1.0315f, 3.0355f, 1.0315f, 1.0315f, 1.0315f, 1.0315f, 3.4012f, 1.0315f, 1.0315f, 1.0315f, 2.8408f, 2.5499f, 1.0315f, 2.8008f, 3.0891f, 2.7763f, 3.5633f, 3.0784f, 1.5678f, 1.0315f, 1.0315f, 1.0315f, 1.0315f, 1.0315f, 3.2569f, 1.0315f, 1.0315f, 3.5372f, 2.7175f },
        // WolfExplosion: 폭발 · 강화 돌진 장판 — 바닥 빛 (json wolf_explosion · 층 Energy_09/energy_floor · 둘레 3.78)
        new[] { 3.6492f, 3.6491f, 3.7538f, 3.4004f, 3.7553f, 3.4353f, 3.6994f, 1.1799f, 3.3988f, 3.5637f, 3.6945f, 3.514f, 1.1799f, 3.3847f, 3.48f, 1.1799f, 3.7131f, 3.6427f, 3.7576f, 3.6143f, 3.7331f, 3.7728f, 3.7799f, 3.6755f, 3.4096f, 3.3426f, 3.3709f, 3.6517f, 3.5703f, 3.5876f, 3.3272f, 3.6217f, 3.7048f, 3.6039f, 3.6102f, 1.1799f },
        // DragonJump: 용 점프 착지 — 옆 물결 (json dragon_jump · 층 점프 후 이펙트/SideWaves + 점프 후 이펙트/SideWaves2 · 둘레 6.79)
        new[] { 0f, 6.7447f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 6.7882f, 0f, 0f, 0f, 0f, 0f, 0f, 6.7508f, 0f, 0f, 0f, 0f, 0f, 0f, 6.7182f, 0f, 0f, 0f, 0f, 0f, 0f, 6.7553f, 0f, 0f, 0f, 0f, 0f },
        // DragonMeteorWave: 용 메테오 충격파 — 옆 물결 (json dragon_meteor_wave · 층 점프 후 이펙트/SideWaves + 점프 후 이펙트/SideWaves2 · 둘레 6.77)
        new[] { 0f, 6.7642f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 6.771f, 0f, 0f, 0f, 0f, 0f, 0f, 6.7383f, 0f, 0f, 0f, 0f, 0f, 0f, 6.7698f, 0f, 0f, 0f, 0f, 0f, 0f, 6.764f, 0f, 0f, 0f, 0f, 0f },
        // DragonMeteorRain: 용 메테오 비 — 고리 (json dragon_meteor_rain · 층 메테오 터질때/line_ring · 둘레 10.67)
        new[] { 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 10.6682f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f, 8.9772f },
        // DragonWingLeft: 용 날개 쓸기 왼 — 결 두 개 (json dragon_wing_left · 층 날개 휘두르기 왼쪽/ClawSlash_Claw + 날개 휘두르기 왼쪽/ClawSlash_Claw (1) · 둘레 3.12)
        new[] { 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f },
        // DragonWingRight: 용 날개 쓸기 오 — 결 두 개 (json dragon_wing_right · 층 날개 휘두르기 오른쪽/ClawSlash_Claw + 날개 휘두르기 오른쪽/ClawSlash_Claw (1) · 둘레 3.12)
        new[] { 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f, 3.1213f },
        // DragonTailLeft: 용 꼬리 왼 — 결 (json dragon_tail_left · 층 꼬리 휘두르기/ClawSlash_Claw · 둘레 3.13)
        new[] { 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f },
        // DragonTailRight: 용 꼬리 오 — 결 (json dragon_tail_right · 층 꼬리 휘두르기/ClawSlash_Claw · 둘레 3.13)
        new[] { 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f, 3.1337f },
        // DragonCrushLeft: 용 날개 내려찍기 왼 — 얼음 길 (json dragon_crush_left · 층 내려찍기/PathSlash · 둘레 10.55)
        new[] { 10.5503f, 8.785f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 9.5925f, 10.5321f },
        // DragonCrushRight: 용 날개 내려찍기 오 — 얼음 길 (json dragon_crush_right · 층 내려찍기/PathSlash · 둘레 10.15)
        new[] { 10.1503f, 9.5816f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 9.5927f, 10.0092f },
        // DragonFireball: 용 파이어볼 — 고리 (json dragon_fireball · 층 파이어볼 터질 때/line_ring · 둘레 10.76)
        new[] { 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.6472f, 10.762f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f, 9.225f },
    };
}
