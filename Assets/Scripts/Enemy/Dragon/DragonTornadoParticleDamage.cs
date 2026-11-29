using System.Collections.Generic;
using UnityEngine;

public class DragonTornadoParticleDamage : MonoBehaviour
{
    [Header("데미지")]
    [SerializeField] private int damage = 30;
    [SerializeField] private float damageRadius = 3f;
    [SerializeField] private float damageCooldown = 0.5f;
    [SerializeField] private LayerMask targetLayer;

    [Header("디버그")]
    [SerializeField] private bool showDebugGizmos = true;

    private DragonBoss owner;
    private ParticleSystem ps;

    private readonly List<ParticleSystem.Particle> enterParticles =
        new List<ParticleSystem.Particle>();

    private readonly List<Vector3> debugPositions =
        new List<Vector3>();

    private readonly Dictionary<Actor, float> lastHitTime =
        new Dictionary<Actor, float>();

    // ===== 임시 진단 (5갈래 회오리 피해 조사용, 원인 확정 뒤 지움) =====
    private Collider diagCol;
    private float diagStartTime;
    private float diagNextTime;
    private float diagNextTriggerLog;
    private ParticleSystem.Particle[] diagBuf;

    // [진단] 발사 뒤 3초 동안 0.2초마다: 살아 있는 파티클 중 플레이어 충돌체에 가장 가까운 것과의 틈(0 이하면 겹침)
    private void LateUpdate()
    {
        if (ps == null || diagCol == null || Time.time > diagStartTime + 3f || Time.time < diagNextTime)
            return;
        diagNextTime = Time.time + 0.2f;

        ParticleSystem.MainModule main = ps.main;
        if (diagBuf == null)
            diagBuf = new ParticleSystem.Particle[main.maxParticles];

        int n = ps.GetParticles(diagBuf);
        float scale = main.scalingMode == ParticleSystemScalingMode.Hierarchy ? transform.lossyScale.x : 1f;
        float best = float.MaxValue;
        Vector3 bestPos = Vector3.zero;
        float bestRadius = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = main.simulationSpace == ParticleSystemSimulationSpace.Local ? transform.TransformPoint(diagBuf[i].position) : diagBuf[i].position;
            float r = diagBuf[i].GetCurrentSize(ps) * 0.5f * ps.trigger.radiusScale * scale;
            float d = Vector3.Distance(diagCol.bounds.ClosestPoint(p), p) - r;
            if (d < best) { best = d; bestPos = p; bestRadius = r; }
        }

        Debug.Log($"[DragonTornadoParticleDamage][진단] {Time.time - diagStartTime:F1}초 파티클={n} 가장가까운틈={(n > 0 ? best.ToString("F2") : "-")}(0 이하면 겹침) 파티클위치={bestPos} 반지름={bestRadius:F2} 플레이어중심={diagCol.bounds.center} 켜짐={diagCol.enabled}");
    }

    public void Init(DragonBoss owner, int damage, LayerMask targetLayer)
    {
        this.owner = owner;
        this.damage = damage;
        this.targetLayer = targetLayer;

        ps = GetComponent<ParticleSystem>();
        RegisterPlayerCollider();
    }

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
    }

    private void RegisterPlayerCollider()
    {
        if (ps == null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("Player 태그 오브젝트를 못 찾음");
            return;
        }

        Collider col = player.GetComponentInChildren<Collider>();

        if (col == null)
        {
            CharacterController controller =
                player.GetComponentInChildren<CharacterController>();

            if (controller != null)
                col = controller;
        }

        if (col == null)
        {
            Debug.LogWarning("Player Collider 또는 CharacterController를 못 찾음");
            return;
        }

        ParticleSystem.TriggerModule trigger = ps.trigger;
        trigger.enabled = true;
        trigger.SetCollider(0, col);

        trigger.inside = ParticleSystemOverlapAction.Ignore;
        trigger.outside = ParticleSystemOverlapAction.Ignore;
        trigger.enter = ParticleSystemOverlapAction.Callback;
        trigger.exit = ParticleSystemOverlapAction.Ignore;

        Debug.Log("토네이도 Trigger Player 등록 완료: " + col.name);

        // [진단] 등록한 충돌체와 트리거 설정
        diagCol = col;
        diagStartTime = Time.time;
        diagNextTime = 0f;
        ParticleSystem.MainModule diagMain = ps.main;
        Debug.Log($"[DragonTornadoParticleDamage][진단] 등록: 충돌체종류={col.GetType().Name} 켜짐={col.enabled} 크기={col.bounds.size} 플레이어레이어={col.gameObject.layer} 피해레이어에포함={((1 << col.gameObject.layer) & targetLayer.value) != 0} 트리거켜짐={trigger.enabled} 충돌체수={trigger.colliderCount} 반지름배율={trigger.radiusScale} 공간={diagMain.simulationSpace} 크기모드={diagMain.scalingMode} 배율={transform.lossyScale} 판정반지름={damageRadius}");
    }

    private void OnParticleTrigger()
    {
        if (ps == null)
            return;

        int count = ps.GetTriggerParticles(
            ParticleSystemTriggerEventType.Enter,
            enterParticles
        );

        if (Time.time >= diagNextTriggerLog)   // [진단] 트리거 콜백이 불리는지(0.2초에 한 번만 기록)
        {
            diagNextTriggerLog = Time.time + 0.2f;
            Debug.Log($"[DragonTornadoParticleDamage][진단] OnParticleTrigger 불림 들어온파티클={count}");
        }

        if (count <= 0)
            return;

        Debug.Log("토네이도 파티클 감지: " + count);

        debugPositions.Clear();

        for (int i = 0; i < count; i++)
        {
            Vector3 particlePos = enterParticles[i].position;
            debugPositions.Add(particlePos);

            Collider[] hits = Physics.OverlapSphere(
                particlePos,
                damageRadius,
                targetLayer
            );

            // [진단] 감지된 파티클 자리에서 찾은 충돌체
            string diagHitNames = "";
            foreach (Collider dh in hits) diagHitNames += $"{dh.name}({dh.GetType().Name}, 레이어{dh.gameObject.layer}) ";
            Debug.Log($"[DragonTornadoParticleDamage][진단] 감지 자리={particlePos} 반지름={damageRadius} 레이어값={targetLayer.value} 찾은충돌체={hits.Length}개: {diagHitNames}");

            foreach (Collider hit in hits)
            {
                Actor actor = hit.GetComponentInParent<Actor>();

                if (actor == null || actor == owner)
                {
                    Debug.Log($"[DragonTornadoParticleDamage][진단] 건너뜀: {hit.name} 대상={(actor == null ? "Actor 없음" : "용 자신")}");   // [진단]
                    continue;
                }

                if (lastHitTime.TryGetValue(actor, out float lastTime))
                {
                    if (Time.time - lastTime < damageCooldown)
                    {
                        Debug.Log($"[DragonTornadoParticleDamage][진단] 건너뜀: {actor.name} 재피해 대기 중({Time.time - lastTime:F2}초 < {damageCooldown})");   // [진단]
                        continue;
                    }
                }

                lastHitTime[actor] = Time.time;
                int diagHpBefore = actor.CurrentHP;   // [진단]
                actor.TakeDamage(damage);
                Debug.Log($"[DragonTornadoParticleDamage][진단] 피해 줌: {actor.name}({actor.GetType().Name}) 피해={damage} 체력 {diagHpBefore} -> {actor.CurrentHP}");   // [진단]
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (!showDebugGizmos)
            return;

        Gizmos.color = Color.red;

        foreach (Vector3 pos in debugPositions)
        {
            Gizmos.DrawWireSphere(pos, damageRadius);
        }
    }
}