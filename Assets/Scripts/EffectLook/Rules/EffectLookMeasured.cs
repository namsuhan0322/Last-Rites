using System;

/// <summary>
/// [역할] 재기 결과 상수와 계산: 새 범위 표시가 언제(판정 시간) · 어디에(모양 값) · 얼마나 남을지(E18)를 정하는 숫자. 엔진 참조 없음.
/// [이유] 판정 시간은 애니메이션 이벤트, 모양 값은 애니메이션이 움직이는 뼈 위치라 Unity 안에서 잰 값을 상수로 옮김(명세 E11).
///        판정이 바뀌면 메뉴 "SuHan/EffectLook/3 공격 재기 (용 · 늑대왕)" 를 다시 누르고 analyze_measure.py 결과로 이 값을 갈아 끼움.
/// [근거] 명세 E11 · E17 · E18 · E19 · 계획 부분 3a · 3a-2 · 3b · 3b 테스트 후 ①. 출처 = DevDocs/Tools/effect-look/measure/effectlook_measure.json(2026-11-15 14:01 · 14:17).
///        위치는 보스 원점 · 정면 +z · 오른쪽 +x 의 월드 거리(프리팹 크기 2.5 포함), 각도는 위에서 봐서 정면 0° · 오른쪽 +.
///        두 용 프리팹(Thema2Boss · Thema2BossRush)의 값이 같음(확인).
/// </summary>
public static class EffectLookMeasured
{
    // ── 용: 판정 시간(트리거부터 초) — 애니메이션 이벤트, 트리거 넘어가기 0.25초 · 시작 0 이라 클립 안 시간 그대로 ──
    public const float FrontBreathHit = 2.00f;      // "패턴 브레스 발사 짧은용" SpawnBreath
    public const float BreathLife = 2.42f;          // 브레스.prefab DragonBreathDamage.lifeTime(판정이 남는 시간)
    public const float SideBreathHit = 1.667f;      // "좌우 브레스" SpawnAttachedBreath
    public const float SideBreathEnd = 4.40f;       //               StopAttachedBreath
    public const float WingSlamHit = 0.967f;        // "왼/오른쪽 날개 쓸기" Enable…WingHitbox
    public const float WingSlamEnd = 2.933f;        //                     Disable…WingHitbox
    public const float TailHitLeft = 0.567f, TailEndLeft = 2.033f;    // "왼쪽으로 꼬리 휘두르기"
    public const float TailHitRight = 0.667f, TailEndRight = 1.967f;  // "오른쪽으로 꼬리 휘두르기"
    public const float WingCrushHit = 1.367f;       // "왼/오른쪽 날개 내려찍기" Do…WingCrushImpact(한순간)
    public const float FireballShoot = 1.167f;      // "파이어볼" ShootFireball(그 뒤 날아가는 시간)
    public const float TornadoShoot = 2.233f;       // "5갈래 토네이도" ShootFiveWayTornado
    public const float TornadoBurst = 0.1f;         // Tornado.prefab 판정 파티클이 0.1초에 5개를 내보냄
    public const float TornadoLife = 1.9f;          // 파티클 수명(흘려 보기: 1.95초에 마지막 2개, 2.1초에 0개)

    // ── 용: 모양 값(E17) ──
    public const float FrontBreathMouthX = 0.18f, FrontBreathMouthZ = 13.91f;   // SpawnBreath 순간 입 위치
    public const float BreathBoxNear = -1.27f;      // 브레스 판정 상자 앞 끝(입 기준, 가운데 8.30 − 길이/2)
    public const float BreathBoxLength = 19.14f, BreathBoxWidth = 4.25f;
    public const float FrontBandStart = FrontBreathMouthZ + BreathBoxNear;      // 12.64
    public const float SideBreathHalfAngle = 70f, SideBreathRadius = 32f;      // 보스 원점 기준 덮인 각도 ±70° · 바깥 32
    /// 보스 원점 부채꼴: 가운데 각도(정면 0° · 오른쪽 +) · 절반 각도 · 반지름
    public readonly struct Arc
    {
        public readonly float Center, Half, Radius;
        public Arc(float center, float half, float radius) { Center = center; Half = half; Radius = radius; }
    }
    // (3b 테스트 후, E19) 날개 쓸기 · 꼬리 = 플레이어 몸(높이 0~2 · 반지름 0.3)에 닿는 자리의 주된 쪽 부채꼴 —
    //   용 몸통 안(원점 3 안)은 빼고, 바깥 거리가 최대의 절반 이상인 각도만(analyze_measure.py fit_lobe, 재기 14:49). 옛 값(용 둘레 원 22 · 24 · 25)은 높이를 무시한 것
    //   (3b 테스트 후 ②) 날개는 판정 칸 자기 상자(L/R Hand)만 — 용에 Rigidbody 가 없어 자식 상자(약점 · 손가락)는 판정이 아님(옛: −18° ±109° 22 · +19° ±98° 24)
    public static readonly Arc WingSlamLeft = new Arc(-17f, 96f, 19.4f);
    public static readonly Arc WingSlamRight = new Arc(19f, 98f, 20.6f);
    public static readonly Arc TailLeft = new Arc(-54f, 145f, 25f);
    public static readonly Arc TailRight = new Arc(55f, 146f, 25f);
    public const float WingCrushX = 0.15f, WingCrushZ = 10.61f;                 // 삼각 시작점(왼쪽은 −X), 정면으로 뻗음
    public const float FireballRadius = 5f;         // 파이어볼 프리팹 explosionRadius
    public const float FireballSpeed = 16f;         // 파이어볼 프리팹 speed
    public const float TornadoBaseYaw = 80f;        // 쏘는 순간 tornadoSpawnPoint 방향(보스 정면 기준)
    public static readonly float[] TornadoLocalYaws = { 18f, 90f, 162f, -126f, -54f };   // 이펙트 안 5갈래(흘려 보기, 72° 간격)
    public const float TornadoReach = 18.7f;        // 파티클이 사라질 때까지 날아간 거리
    public const float TornadoHalfWidth = 2.9f;     // 파티클 반지름 2.4(크기 1.2 × 배율 4 ÷ 2) + 플레이어 0.5 — 닿아야 판정(어림, 계획 B)
    public const float TornadoBandLength = TornadoReach + TornadoHalfWidth;
    public const float ChargeRun = 23.3f;           // 돌진 1.5초 동안 루트 모션으로 움직인 거리(흘려 보기, V9)

    // ── (3c) 플레이어 몸: 높이 0.3~1.7 선분 + 반지름 0.3 (Player.prefab CharacterController 높이 2 · 반지름 0.3 · 가운데 1) ──
    public const float PlayerRadius = 0.3f, PlayerSegLow = 0.3f, PlayerSegHigh = 1.7f;

    /// 높이 y · 반지름 r 인 구가 플레이어 몸에 닿는 가로 거리(구 가운데 ↔ 플레이어 가운데). 높이 차가 커서 안 닿으면 0
    public static float SphereReach(float y, float r)
    {
        float dy = Math.Max(0f, Math.Max(PlayerSegLow - y, y - PlayerSegHigh));
        float reach = r + PlayerRadius;
        return dy >= reach ? 0f : (float)Math.Sqrt(reach * reach - dy * dy);
    }

    /// 높이 [low, high] 선분 · 반지름 r 인 세로 캡슐이 플레이어 몸에 닿는 가로 거리
    public static float CapsuleReach(float low, float high, float r)
    {
        float gap = Math.Max(0f, Math.Max(low - PlayerSegHigh, PlayerSegLow - high));
        float reach = r + PlayerRadius;
        return gap >= reach ? 0f : (float)Math.Sqrt(reach * reach - gap * gap);
    }

    // ── (3c) 늑대왕(Thema1Boss · BR_Thema1Boss) — 애니메이션 이벤트 · 재기 메뉴 3(2026-11-15 16:33) ──
    public const float WolfTornadoForm = 0.433f;    // "회오리" OnTornadoTransform(늑대 숨김 · 회오리 켬)
    // 회오리 판정 = Sand tornado 세로 캡슐(이펙트를 보스 자리로 옮긴 뒤): 높이 4.94~6.28 · 반지름 7.70 · 가운데 (−0.43, −0.18)
    public const float WolfTornadoCenterX = -0.43f, WolfTornadoCenterZ = -0.18f;
    public static readonly float WolfTornadoRadius = CapsuleReach(4.94f, 6.28f, 7.70f);   // 약 7.31
    public const float WolfComboRotate = 0.4f;      // DoubleComboAttack 의 RotateLikeSlash(0.4f)
    public const float WolfComboStompHit = 0.283f;  // "2단콤보 1" DealDamage
    public const float WolfComboClawHit = 0.233f;   // "2단콤보2" DealDamage
    public const float WolfDarkShotHit = 0.317f;    // "BallShoot" FireDarkShot
    // 암흑 구슬: 쏘는 순간 혀 뼈 firePoint(늑대 기준 오른쪽 −0.53 · 정면 5.50 · 높이 2.10), 구슬 트리거 반지름 0.51, 중력 없이 수평
    public const float WolfDarkShotFireX = -0.53f, WolfDarkShotFireZ = 5.50f;
    public static readonly float WolfDarkShotHalfWidth = SphereReach(2.10f, 0.51f);       // 약 0.70

    /// 두 번 연속(E16): Enemy.DealDamage 의 내적 기준 → 절반 각도(도)
    public static float ComboHalfAngle(float dot) => (float)(Math.Acos(dot) * 180.0 / Math.PI);
    /// 두 번 연속 반지름 = attackRange(OverlapSphere) + 플레이어 몸 반지름
    public static float ComboRadius(float attackRange) => attackRange + PlayerRadius;
    /// 암흑 구슬 3발 방향(가운데 기준): 가운데 · 왼쪽 −spread/2 · 오른쪽 +spread/2 — WolfBoss.FireSpreadProjectiles 순서
    public static float[] DarkShotYaws(float spread) => new[] { 0f, -spread * 0.5f, spread * 0.5f };
    /// 암흑 구슬 띠 길이 = 속도 × 수명 + 절반 폭
    public static float DarkShotLength(float speed, float life) => speed * life + WolfDarkShotHalfWidth;

    /// 판정이 이어지는 동안 남는 시간 = (판정 끝과 행동 끝 중 먼저) − 판정 시작. 음수면 0 (E18 · 계획 B30)
    public static float HoldTime(float hit, float end, float actionEnd) => Math.Max(0f, Math.Min(end, actionEnd) - hit);

    /// 각도를 (-180, 180] 로
    public static float NormalizeYaw(float yaw)
    {
        float y = yaw % 360f;
        if (y <= -180f) y += 360f;
        if (y > 180f) y -= 360f;
        return y;
    }

    /// 회오리 5갈래 방향(월드 기준) = 보스 방향 + 쏘는 지점 방향 + 이펙트 안 방향
    public static float[] TornadoYaws(float bossYaw)
    {
        var r = new float[TornadoLocalYaws.Length];
        for (int i = 0; i < r.Length; i++) r[i] = NormalizeYaw(bossYaw + TornadoBaseYaw + TornadoLocalYaws[i]);
        return r;
    }

    /// 파이어볼 범위 표시가 차오르는 시간 = 쏘는 시간 + 날아갈 거리 ÷ 속도
    public static float FireballFill(float distance, float speed) => FireballShoot + distance / Math.Max(speed, 0.5f);

    /// 돌진 사각 길이 = 움직이는 거리 + 판정 구 지름(보스 뒤 반지름부터 그림, 부분 2b 와 같은 방식)
    public static float ChargeLength(float hitRadius) => ChargeRun + hitRadius * 2f;
}
