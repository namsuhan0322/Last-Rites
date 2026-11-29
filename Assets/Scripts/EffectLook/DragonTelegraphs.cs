using UnityEngine;

/// <summary>
/// [역할] 용 새 범위 표시 7가지를 만들고 판정 이벤트에 맞춰 번쩍 · 끝낸다 — 앞 브레스 띠 · 옆 브레스 부채꼴 · 날개 쓸기 · 꼬리 부채꼴(E19) ·
///        날개 내려찍기 삼각 · 파이어볼 원 · 회오리 띠 5줄. DragonBoss 의 Play… 함수(공격 시작)와 판정 이벤트 함수가 한 줄씩 부른다.
/// [이유] 모든 용 콤보가 DragonBoss.Play… 를 부르므로(계획 B30) 한곳에 붙이면 콤보에도 같이 나옴. DragonBoss(2600줄)를 덜 고치려고 따로 둠.
///        회오리는 쏘는 방향을 시전 시작에 미리 정해 범위 표시와 실제 방향을 맞춤(명세 E11 · 3.4).
/// [근거] 명세 3.4 · E11 · E17 · E18, 계획 부분 3b. 숫자는 EffectLookMeasured(재기 결과). 위치는 보스 위치 + 보스 방향 기준 거리(크기 2.5 포함 월드 거리).
///        판정이 이어지는 공격은 Play(차오름, 남는 시간) — 판정 끝 이벤트가 안 와도 남는 시간이 지나면 사라짐(행동이 애니메이션보다 먼저 끝나는 경우, B30).
/// </summary>
public class DragonTelegraphs
{
    private readonly Transform boss;
    private readonly GameObject circle, sector, rect, triangle;
    private Telegraph frontBreath, sideBreath, wingLeft, wingRight, tailLeft, tailRight, crushLeft, crushRight, fireball;
    private readonly Telegraph[] tornado = new Telegraph[5];
    private float plannedTornadoYaw;
    private bool hasPlannedTornado;

    public DragonTelegraphs(Transform boss, GameObject circle, GameObject sector, GameObject rect, GameObject triangle)
    {
        this.boss = boss; this.circle = circle; this.sector = sector; this.rect = rect; this.triangle = triangle;
    }

    private float BossYaw => boss.eulerAngles.y;
    /// 보스 기준 (오른쪽 x, 앞 z) 거리의 월드 위치(바닥 높이 = 보스 발밑)
    private Vector3 Local(float x, float z) => boss.position + Quaternion.Euler(0f, BossYaw, 0f) * new Vector3(x, 0f, z);

    private Telegraph Spawn(GameObject prefab, Vector3 pos, float yaw)
    {
        if (prefab == null) return null;
        var go = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, yaw, 0f));
        var tg = go.GetComponent<Telegraph>();
        if (tg == null) { Object.Destroy(go); return null; }
        tg.destroyWhenDone = true;
        return tg;
    }

    /// 칸에 새 표시를 넣음 — 앞의 것이 아직 있으면 번쩍 후 끝냄(같은 공격을 잇달아 쓸 때)
    private static void Put(ref Telegraph slot, Telegraph t) { if (slot != null) slot.Finish(); slot = t; }
    private static void Pulse(Telegraph t) { if (t != null) t.Pulse(); }
    private static void End(ref Telegraph slot) { if (slot != null) slot.Finish(); slot = null; }

    // ── 앞 브레스: 입에서 앞으로 띠(브레스 판정 상자 그대로). 브레스가 남는 동안(2.42초) 남음 ──
    public void FrontBreath()
    {
        var t = Spawn(rect, Local(EffectLookMeasured.FrontBreathMouthX, EffectLookMeasured.FrontBandStart), BossYaw);
        if (t == null) return;
        t.SetWorldSize(EffectLookMeasured.BreathBoxWidth, EffectLookMeasured.BreathBoxLength);
        t.Play(EffectLookMeasured.FrontBreathHit, EffectLookMeasured.BreathLife);
        Put(ref frontBreath, t);
    }
    public void FrontBreathStart(GameObject breath)
    {
        if (frontBreath == null) return;
        frontBreath.Pulse(); frontBreath.FinishWhenGone(breath);
        frontBreath = null;   // 이제 브레스 오브젝트가 끝을 정함
    }

    // ── 옆 브레스: 보스 정면 ±70° 부채꼴 반지름 32(E17) ──
    public void SideBreath(float actionDuration)
    {
        var t = Spawn(sector, boss.position, BossYaw);
        if (t == null) return;
        t.Configure(EffectLookRules.Shape.Sector, 1f, EffectLookMeasured.SideBreathHalfAngle, 0f);
        t.SetWorldSize(EffectLookMeasured.SideBreathRadius, EffectLookMeasured.SideBreathRadius);
        t.Play(EffectLookMeasured.SideBreathHit, EffectLookMeasured.HoldTime(EffectLookMeasured.SideBreathHit, EffectLookMeasured.SideBreathEnd, actionDuration));
        Put(ref sideBreath, t);
    }
    public void SideBreathStart() => Pulse(sideBreath);
    public void SideBreathEnd() => End(ref sideBreath);

    /// 보스 원점 부채꼴(가운데 각도는 보스 정면 기준)
    private Telegraph SpawnArc(EffectLookMeasured.Arc a)
    {
        var t = Spawn(sector, boss.position, BossYaw + a.Center);
        if (t == null) return null;
        t.Configure(EffectLookRules.Shape.Sector, 1f, a.Half, 0f);
        t.SetWorldSize(a.Radius, a.Radius);
        return t;
    }

    // ── 날개 쓸기: 그쪽 주된 부채꼴(왼 −17° ±96° 19.4 · 오 +19° ±98° 20.6, E19 · 테스트 후 ② — 옛: 용 둘레 원) ──
    public void WingSlam(bool left, float actionDuration)
    {
        var t = SpawnArc(left ? EffectLookMeasured.WingSlamLeft : EffectLookMeasured.WingSlamRight);
        if (t == null) return;
        t.Play(EffectLookMeasured.WingSlamHit, EffectLookMeasured.HoldTime(EffectLookMeasured.WingSlamHit, EffectLookMeasured.WingSlamEnd, actionDuration));
        if (left) Put(ref wingLeft, t); else Put(ref wingRight, t);
    }
    public void WingSlamStart(bool left) => Pulse(left ? wingLeft : wingRight);
    public void WingSlamEnd(bool left) { if (left) End(ref wingLeft); else End(ref wingRight); }

    // ── 꼬리: 반대쪽 뒤만 빈 부채꼴(왼 −54° ±145° · 오 +55° ±146°, 반지름 25, E19 — 옛: 용 둘레 원) ──
    public void Tail(bool left, float actionDuration)
    {
        float hit = left ? EffectLookMeasured.TailHitLeft : EffectLookMeasured.TailHitRight;
        float end = left ? EffectLookMeasured.TailEndLeft : EffectLookMeasured.TailEndRight;
        var t = SpawnArc(left ? EffectLookMeasured.TailLeft : EffectLookMeasured.TailRight);
        if (t == null) return;
        t.Play(hit, EffectLookMeasured.HoldTime(hit, end, actionDuration));
        if (left) Put(ref tailLeft, t); else Put(ref tailRight, t);
    }
    public void TailStart(bool left) => Pulse(left ? tailLeft : tailRight);
    public void TailEnd(bool left) { if (left) End(ref tailLeft); else End(ref tailRight); }

    // ── 날개 내려찍기: 날개 지점에서 정면으로 삼각(길이 · 폭은 DragonBoss 값), 한순간 ──
    public void WingCrush(bool left, float length, float width)
    {
        var t = Spawn(triangle, Local(left ? -EffectLookMeasured.WingCrushX : EffectLookMeasured.WingCrushX, EffectLookMeasured.WingCrushZ), BossYaw);
        if (t == null) return;
        t.SetWorldSize(width, length);
        t.Play(EffectLookMeasured.WingCrushHit);
        if (left) Put(ref crushLeft, t); else Put(ref crushRight, t);
    }
    public void WingCrushHit(bool left) { if (left) End(ref crushLeft); else End(ref crushRight); }

    // ── 파이어볼: 고정한 자리에 원 5. 쏜 뒤 파이어볼이 터져(지워져) 사라지면 끝 ──
    public void Fireball(Vector3 target, Vector3 from, float speed)
    {
        var t = Spawn(circle, target, 0f);
        if (t == null) return;
        float d = EffectLookMeasured.FireballRadius * 2f;
        t.SetWorldSize(d, d);
        t.Play(EffectLookMeasured.FireballFill(Vector3.Distance(from, target), speed), 1.5f);   // 1.5초 = 안전 끝(파이어볼이 늦게 닿아도)
        Put(ref fireball, t);
    }
    public void FireballShot(GameObject projectile)
    {
        if (fireball == null) return;
        fireball.FinishWhenGone(projectile);
        fireball = null;
    }

    // ── 회오리 5개: 시전 시작에 방향을 정하고 띠 5줄(폭 2.9 × 2, 길이 18.7 + 2.9), 파티클이 사는 동안 남음 ──
    public void FiveTornado()
    {
        plannedTornadoYaw = BossYaw; hasPlannedTornado = true;
        float[] yaws = EffectLookMeasured.TornadoYaws(BossYaw);
        for (int i = 0; i < tornado.Length && i < yaws.Length; i++)
        {
            var t = Spawn(rect, boss.position, yaws[i]);
            if (t == null) continue;
            t.SetWorldSize(EffectLookMeasured.TornadoHalfWidth * 2f, EffectLookMeasured.TornadoBandLength);
            t.Play(EffectLookMeasured.TornadoShoot + EffectLookMeasured.TornadoBurst, EffectLookMeasured.TornadoLife);
            Put(ref tornado[i], t);
        }
    }
    /// 쏘는 방향: 시전 시작에 정한 방향(보스 방향 + 80°). 정한 것이 없으면 원래 방향(쏘는 지점의 앞)
    public Vector3 TornadoBaseDir(Vector3 fallback)
    {
        if (!hasPlannedTornado) return fallback;
        hasPlannedTornado = false;
        return Quaternion.Euler(0f, plannedTornadoYaw + EffectLookMeasured.TornadoBaseYaw, 0f) * Vector3.forward;
    }
    public void FiveTornadoStart()
    {
        for (int i = 0; i < tornado.Length; i++) { Pulse(tornado[i]); tornado[i] = null; }   // 남는 시간(파티클 수명)이 끝을 정함
    }
}
