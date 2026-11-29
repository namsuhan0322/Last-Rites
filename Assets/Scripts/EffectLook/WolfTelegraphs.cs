using UnityEngine;

/// <summary>
/// [역할] 늑대왕 새 범위 표시 3가지를 만들고 판정에 맞춰 번쩍 · 끝낸다 — 모래 회오리 원(늑대를 따라다님) · 두 번 연속 앞 부채꼴 · 암흑 구슬 띠 3줄.
///        WolfBoss 의 TornadoSkill · OnTornadoTransform · EndTornado · DoubleComboAttack · DarkShot · FireSpreadProjectiles 가 한 줄씩 부른다.
/// [이유] 용(DragonTelegraphs)과 같은 방식으로 WolfBoss(3000줄)를 덜 고치려고 따로 둠. 범위 표시 프리팹은 부분 2a 에서 이미 연결된 칸
///        (circleIndicatorPrefab = TG_Circle · slashIndicatorPrefab = TG_Sector · chargeIndicatorPrefab = TG_Rect)을 같이 써서 메뉴를 다시 누르지 않아도 됨.
/// [근거] 명세 3.3 · E16 · E18 · E19, 계획 부분 3c. 숫자는 EffectLookMeasured(재기 16:33 · 애니메이션 이벤트).
///        모래 회오리는 판정이 5초 이어져 남음(계획 B27 · E18), 두 번 연속은 한순간(E11), 암흑 구슬은 구슬이 날아가는 동안 남고 구슬이 지워지면 끝(E18).
///        회오리 원 · 두 번 연속 부채꼴은 늑대 자식으로 붙여 늑대를 따라 움직이고 돎(부모 크기 2.5 는 SetWorldSize 가 나눔).
/// </summary>
public class WolfTelegraphs
{
    private readonly Transform boss;
    private readonly GameObject circle, sector, rect;
    private Telegraph tornado;
    private readonly Telegraph[] dark = new Telegraph[3];

    public WolfTelegraphs(Transform boss, GameObject circle, GameObject sector, GameObject rect)
    {
        this.boss = boss; this.circle = circle; this.sector = sector; this.rect = rect;
    }

    private float BossYaw => boss.eulerAngles.y;

    private Telegraph Spawn(GameObject prefab, Vector3 pos, float yaw)
    {
        if (prefab == null) return null;
        var go = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, yaw, 0f));
        var tg = go.GetComponent<Telegraph>();
        if (tg == null) { Object.Destroy(go); return null; }   // 되돌리기(메뉴 2)로 옛 표시가 들어 있으면 그리지 않음
        tg.destroyWhenDone = true;
        return tg;
    }

    private static void Put(ref Telegraph slot, Telegraph t) { if (slot != null) slot.Finish(); slot = t; }
    private static void Pulse(Telegraph t) { if (t != null) t.Pulse(); }
    private static void End(ref Telegraph slot) { if (slot != null) slot.Finish(); slot = null; }

    // ── 모래 회오리: 늑대 자식 원(반지름 7.31 · 가운데 (−0.43, −0.18)), 변신(0.43초)까지 차오르고 회오리 동안(tornadoDuration) 남음 ──
    public void Tornado(float duration)
    {
        Vector3 pos = boss.position + Quaternion.Euler(0f, BossYaw, 0f) * new Vector3(EffectLookMeasured.WolfTornadoCenterX, 0f, EffectLookMeasured.WolfTornadoCenterZ);
        var t = Spawn(circle, pos, BossYaw);
        if (t == null) return;
        t.transform.SetParent(boss, true);
        float d = EffectLookMeasured.WolfTornadoRadius * 2f;
        t.SetWorldSize(d, d);
        t.Play(EffectLookMeasured.WolfTornadoForm, duration);
        Put(ref tornado, t);
    }
    public void TornadoStart() => Pulse(tornado);
    public void TornadoEnd() => End(ref tornado);

    // ── 두 번 연속(E16): 늑대 자식 앞 부채꼴(반지름 attackRange + 0.3 · 절반 각도 45.57°), 돌아보기 0.4초 + 판정까지 차오르고 그 순간 끝 ──
    public void Combo(float hitTime, float attackRange)
    {
        var t = Spawn(sector, boss.position, BossYaw);
        if (t == null) return;
        t.transform.SetParent(boss, true);
        t.Configure(EffectLookRules.Shape.Sector, 1f, EffectLookMeasured.ComboHalfAngle(0.7f), 0f);
        float r = EffectLookMeasured.ComboRadius(attackRange);
        t.SetWorldSize(r, r);
        t.Play(EffectLookMeasured.WolfComboRotate + hitTime);
    }

    // ── 암흑 구슬: 시전 시작에 정한 방향(dir)으로 쏘는 지점(정면 5.50 · 오른쪽 −0.53)에서 띠 3줄(가운데 · ±spread/2) ──
    public void DarkShot(Vector3 dir, float speed, float life, float spread)
    {
        float yaw0 = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Vector3 origin = boss.position + Quaternion.Euler(0f, yaw0, 0f) * new Vector3(EffectLookMeasured.WolfDarkShotFireX, 0f, EffectLookMeasured.WolfDarkShotFireZ);
        float[] offs = EffectLookMeasured.DarkShotYaws(spread);
        float len = EffectLookMeasured.DarkShotLength(speed, life);
        for (int i = 0; i < dark.Length && i < offs.Length; i++)
        {
            var t = Spawn(rect, origin, yaw0 + offs[i]);
            if (t == null) continue;
            t.SetWorldSize(EffectLookMeasured.WolfDarkShotHalfWidth * 2f, len);
            t.Play(EffectLookMeasured.WolfComboRotate + EffectLookMeasured.WolfDarkShotHit, life);   // 돌아보기 0.4초 + 쏨 0.32초 → 수명 동안 남음(안전 끝)
            Put(ref dark[i], t);
        }
    }
    /// 쏜 순간: 번쩍하고, 각 띠는 자기 구슬이 지워지면(맞거나 수명) 끝 — 순서 = 가운데 · 왼쪽 · 오른쪽(FireSpreadProjectiles)
    public void DarkShotFired(GameObject center, GameObject left, GameObject right)
    {
        var p = new[] { center, left, right };
        for (int i = 0; i < dark.Length; i++)
        {
            if (dark[i] == null) continue;
            dark[i].Pulse();
            if (p[i] != null) dark[i].FinishWhenGone(p[i]);
            dark[i] = null;
        }
    }
}
