using System;
using System.Linq;

/// <summary>
/// [역할] 재기 결과 상수 · 계산 테스트: 용 새 범위 표시의 판정 시간 · 모양 값(E17) · 남는 시간(E18) · 회오리 방향 · 파이어볼 · 돌진 길이.
/// [근거] 이펙트 밝기·색 맞추기 명세 E11 · E17 · E18, 계획 부분 3b. 기대값은 재기 메뉴 3 결과(measure/effectlook_measure.json, 2026-11-15 14:01 · 14:17)와
///        애니메이션 이벤트(파일에서 읽은 값과 같음).
/// </summary>
public static class EffectLookMeasuredTests
{
    public static void Register()
    {
        T.Add("이펙트(재기): 용 판정 시간 = 애니메이션 이벤트(트리거부터 초)", () =>
        {
            T.Near(2.00f, EffectLookMeasured.FrontBreathHit, 0.01f, "앞 브레스 SpawnBreath");
            T.Near(1.67f, EffectLookMeasured.SideBreathHit, 0.01f, "옆 브레스 시작");
            T.Near(4.40f, EffectLookMeasured.SideBreathEnd, 0.01f, "옆 브레스 끝");
            T.Near(0.97f, EffectLookMeasured.WingSlamHit, 0.01f, "날개 쓸기 켬");
            T.Near(2.93f, EffectLookMeasured.WingSlamEnd, 0.01f, "날개 쓸기 끔");
            T.Near(0.57f, EffectLookMeasured.TailHitLeft, 0.01f, "꼬리 왼 켬");
            T.Near(0.67f, EffectLookMeasured.TailHitRight, 0.01f, "꼬리 오 켬");
            T.Near(1.37f, EffectLookMeasured.WingCrushHit, 0.01f, "날개 내려찍기");
            T.Near(1.17f, EffectLookMeasured.FireballShoot, 0.01f, "파이어볼 쏨");
            T.Near(2.23f, EffectLookMeasured.TornadoShoot, 0.01f, "회오리 쏨");
        });
        T.Add("이펙트(재기): 모양 값 = E17 · E19(주된 쪽 부채꼴) · 브레스 상자", () =>
        {
            // E19: 플레이어 몸(높이 0~2)에 닿는 자리의 주된 쪽 — 왼쪽은 가운데가 왼쪽(−), 오른쪽은 오른쪽(+)
            // (3b 테스트 후 ②) 날개 칸 자기 상자(손)만 — 약점 · 손가락 상자를 빼서 작아짐(옛: −18° ±109° 22 · +19° ±98° 24)
            T.Near(-17f, EffectLookMeasured.WingSlamLeft.Center, 1e-6f, "날개 쓸기 왼 가운데");
            T.Near(96f, EffectLookMeasured.WingSlamLeft.Half, 1e-6f, "날개 쓸기 왼 절반 각도");
            T.Near(19.4f, EffectLookMeasured.WingSlamLeft.Radius, 1e-6f, "날개 쓸기 왼 반지름");
            T.Near(19f, EffectLookMeasured.WingSlamRight.Center, 1e-6f, "날개 쓸기 오 가운데");
            T.Near(98f, EffectLookMeasured.WingSlamRight.Half, 1e-6f, "날개 쓸기 오 절반 각도");
            T.Near(20.6f, EffectLookMeasured.WingSlamRight.Radius, 1e-6f, "날개 쓸기 오 반지름");
            T.Near(-54f, EffectLookMeasured.TailLeft.Center, 1e-6f, "꼬리 왼 가운데");
            T.Near(145f, EffectLookMeasured.TailLeft.Half, 1e-6f, "꼬리 왼 절반 각도");
            T.Near(55f, EffectLookMeasured.TailRight.Center, 1e-6f, "꼬리 오 가운데");
            T.Near(146f, EffectLookMeasured.TailRight.Half, 1e-6f, "꼬리 오 절반 각도");
            T.Near(25f, EffectLookMeasured.TailLeft.Radius, 1e-6f, "꼬리 반지름");
            T.True(EffectLookMeasured.WingSlamLeft.Half < 180f && EffectLookMeasured.WingSlamRight.Half < 180f, "날개는 원이 아님(반대쪽이 빔)");
            T.Near(70f, EffectLookMeasured.SideBreathHalfAngle, 1e-6f, "옆 브레스 절반 각도");
            T.Near(32f, EffectLookMeasured.SideBreathRadius, 1e-6f, "옆 브레스 반지름");
            T.Near(12.64f, EffectLookMeasured.FrontBandStart, 0.01f, "앞 브레스 띠 시작 = 입 13.91 + 상자 앞 끝 -1.27");
            T.Near(19.14f, EffectLookMeasured.BreathBoxLength, 0.01f, "앞 브레스 띠 길이");
            T.Near(4.25f, EffectLookMeasured.BreathBoxWidth, 0.01f, "앞 브레스 띠 폭");
            T.Near(10.61f, EffectLookMeasured.WingCrushZ, 0.01f, "날개 내려찍기 시작점 앞");
            T.Near(5f, EffectLookMeasured.FireballRadius, 1e-6f, "파이어볼 폭발");
            T.Near(16f, EffectLookMeasured.FireballSpeed, 1e-6f, "파이어볼 속도");
        });
        T.Add("이펙트(재기): 남는 시간 = 판정 끝과 행동 끝 중 먼저 − 판정 시작(E18)", () =>
        {
            T.Near(1.28f, EffectLookMeasured.HoldTime(0.97f, 2.93f, 2.25f), 0.001f, "날개 쓸기: 행동 2.25초가 먼저");
            T.Near(2.73f, EffectLookMeasured.HoldTime(1.67f, 4.40f, 4.5f), 0.001f, "옆 브레스: 판정 끝 4.40 이 먼저");
            T.Near(0f, EffectLookMeasured.HoldTime(1.0f, 0.5f, 3f), 1e-6f, "끝이 시작보다 앞이면 0");
        });
        T.Add("이펙트(재기): 각도 정리 (-180, 180]", () =>
        {
            T.Near(-170f, EffectLookMeasured.NormalizeYaw(190f), 1e-4f, "190");
            T.Near(170f, EffectLookMeasured.NormalizeYaw(-190f), 1e-4f, "-190");
            T.Near(180f, EffectLookMeasured.NormalizeYaw(-180f), 1e-4f, "-180 → 180");
            T.Near(0f, EffectLookMeasured.NormalizeYaw(720f), 1e-4f, "720");
        });
        T.Add("이펙트(재기): 회오리 5갈래 = 보스 방향 + 80° + 이펙트 안 {18, 90, 162, -126, -54}(흘려 보기 결과), 72° 간격", () =>
        {
            var y = EffectLookMeasured.TornadoYaws(0f);
            T.Equal(5, y.Length, "5개");
            float[] want = { 98f, 170f, -118f, -46f, 26f };
            for (int i = 0; i < 5; i++) T.Near(want[i], y[i], 1e-3f, "보스 0° 일 때 " + i);
            var s = y.OrderBy(v => v).ToArray();
            for (int i = 1; i < 5; i++) T.Near(72f, s[i] - s[i - 1], 1e-3f, "간격 " + i);
            T.Near(-162f, EffectLookMeasured.TornadoYaws(100f)[0], 1e-3f, "보스 100° → 198 → -162");
            T.Near(18.7f + 2.9f, EffectLookMeasured.TornadoBandLength, 0.01f, "띠 길이 = 날아간 거리 + 절반 폭");
        });
        // ── (3c) 늑대왕 ──
        T.Add("이펙트(재기): 플레이어 몸에 닿는 가로 거리 — 구(높이 · 반지름)와 캡슐(높이 범위 · 반지름)", () =>
        {
            // 플레이어 몸 = 높이 0.3~1.7 선분 + 반지름 0.3 (Player.prefab CharacterController 높이 2 · 반지름 0.3 · 가운데 1)
            T.Near((float)Math.Sqrt(0.81 * 0.81 - 0.40 * 0.40), EffectLookMeasured.SphereReach(2.10f, 0.51f), 1e-3f, "암흑 구슬: 높이 2.10 · 반지름 0.51 → 몸 위쪽에 걸려 약 0.70");
            T.Near(0.81f, EffectLookMeasured.SphereReach(1.0f, 0.51f), 1e-4f, "몸 높이 안이면 반지름 + 0.3 그대로");
            T.Near(0f, EffectLookMeasured.SphereReach(5f, 0.51f), 1e-6f, "너무 높으면 안 닿음(0)");
            T.Near((float)Math.Sqrt(8.0 * 8.0 - 3.24 * 3.24), EffectLookMeasured.CapsuleReach(4.94f, 6.28f, 7.70f), 1e-2f, "모래 회오리: 높이 4.94~6.28 · 반지름 7.70 → 약 7.31");
        });
        T.Add("이펙트(재기): 늑대왕 모래 회오리 · 두 번 연속 · 암흑 구슬 값", () =>
        {
            T.Near(0.43f, EffectLookMeasured.WolfTornadoForm, 0.01f, "회오리 변신 OnTornadoTransform");
            T.Near(7.31f, EffectLookMeasured.WolfTornadoRadius, 0.01f, "회오리 반지름 = CapsuleReach");
            T.Near(0.4f, EffectLookMeasured.WolfComboRotate, 1e-6f, "두 번 연속 돌아보기(RotateLikeSlash 0.4)");
            T.Near(0.28f, EffectLookMeasured.WolfComboStompHit, 0.01f, "1타 DealDamage");
            T.Near(0.23f, EffectLookMeasured.WolfComboClawHit, 0.01f, "2타 DealDamage");
            T.Near(45.57f, EffectLookMeasured.ComboHalfAngle(0.7f), 0.01f, "내적 0.7 = 절반 각도 45.57°(E16)");
            T.Near(4.8f, EffectLookMeasured.ComboRadius(4.5f), 1e-4f, "attackRange 4.5 + 몸 0.3");
            T.Near(0.32f, EffectLookMeasured.WolfDarkShotHit, 0.01f, "암흑 구슬 FireDarkShot");
            var y = EffectLookMeasured.DarkShotYaws(50f);
            T.Equal(3, y.Length, "3발"); T.Near(0f, y[0], 1e-6f, "가운데"); T.Near(-25f, y[1], 1e-6f, "왼쪽 −25"); T.Near(25f, y[2], 1e-6f, "오른쪽 +25");
            T.Near(25f + EffectLookMeasured.WolfDarkShotHalfWidth, EffectLookMeasured.DarkShotLength(5f, 5f), 1e-4f, "띠 길이 = 속도 × 수명 + 절반 폭");
            T.Near(5.50f, EffectLookMeasured.WolfDarkShotFireZ, 0.01f, "쏘는 지점 정면");
        });
        T.Add("이펙트(재기): 파이어볼 차오름 = 쏘는 시간 + 거리 ÷ 속도, 돌진 길이 = 루트 모션 거리 + 판정 지름", () =>
        {
            T.Near(1.167f + 1f, EffectLookMeasured.FireballFill(16f, 16f), 1e-3f, "16 거리 · 속도 16 = 쏘는 1.167 + 1");
            T.True(EffectLookMeasured.FireballFill(10f, 0f) < 100f, "속도 0 이어도 터무니없는 값 아님");
            T.Near(28.3f, EffectLookMeasured.ChargeLength(2.5f), 0.01f, "23.3 + 2.5 × 2");
        });
    }
}
