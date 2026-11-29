using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Dragon Meteor Attack",
    story: "[Self] flies up, casts meteors, then lands with jump attack",
    category: "Action/Dragon",
    id: "dragon_meteor_attack_action")]
public partial class DragonMeteorAttackAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    private DragonBoss boss;

    private float timer;
    private int phase;

    private Vector3 fallStartPos;
    private Vector3 landPos;

    private GameObject warningObj;
    private bool damageDone;
    private bool fallAnimPlayed;
    private float groundY;

    // ===== 임시 진단 (용 2페이즈 끼임 조사용, 원인 확정 뒤 지움) =====
    private Animator diagAnim;
    private float diagNextLogTime;

    // [진단] 지금 재생 중인 클립 · 남아 있는 날기 트리거 · 땅에서 높이 · 에이전트 설정을 한 줄로 만든다
    internal static string DiagState(DragonBoss b, Animator a, float baseY)
    {
        if (b == null || a == null)
            return "boss 또는 animator 없음";

        AnimatorClipInfo[] cur = a.GetCurrentAnimatorClipInfo(0);
        string clip = cur.Length > 0 ? cur[0].clip.name : "-";
        string next = "-";
        if (a.IsInTransition(0))
        {
            AnimatorClipInfo[] nx = a.GetNextAnimatorClipInfo(0);
            next = nx.Length > 0 ? nx[0].clip.name : "?";
        }

        return $"클립={clip} 넘어가는중={next} 남은트리거(SkyLoop={a.GetBool("SkyLoop")}, JumpFall={a.GetBool("JumpFall")}, FlyUp={a.GetBool("FlyUp")}, JumpStart={a.GetBool("JumpStart")}) "
             + $"높이차={b.transform.position.y - baseY:F2} updatePosition={(b.agent != null && b.agent.updatePosition)} rootMotion={a.applyRootMotion} 시각={Time.time:F2}";
    }

    protected override Status OnStart()
    {
        boss = Self.Value.GetComponent<DragonBoss>();

        if (boss == null)
            return Status.Failure;

        if (!boss.CanUseAnyAttack())
            return Status.Failure;

        if (!boss.CanMeteor())
            return Status.Failure;

        if (!boss.HasLockedTarget())
            return Status.Failure;

        timer = 0f;
        phase = 0;
        damageDone = false;
        fallAnimPlayed = false;
        groundY = boss.transform.position.y;

        diagAnim = boss.GetComponent<Animator>();   // [진단]
        diagNextLogTime = 0.5f;                     // [진단] 0.5 · 1.5 · 3초에 기록
        Debug.Log($"[DragonMeteorAttackAction][진단] 메테오 시작 직전(2페이즈={boss.IsPhase2()}) {DiagState(boss, diagAnim, groundY)}");

        boss.SetBTActionPlaying(true);
        boss.StopMove();
        boss.SetManualMoveMode(true);

        boss.ClearPhase2FirstMeteorRequest();

        boss.PlayFlyUp();
        boss.PlayJumpStartDustEffect();

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (boss == null)
            return Status.Failure;

        timer += Time.deltaTime;

        if (phase == 0)
        {
            if (timer >= diagNextLogTime)   // [진단] 날아오르는 동안 클립과 높이 기록
            {
                Debug.Log($"[DragonMeteorAttackAction][진단] 날아오르기 {timer:F1}초 {DiagState(boss, diagAnim, groundY)}");
                diagNextLogTime = diagNextLogTime < 1f ? 1.5f : (diagNextLogTime < 2f ? 3f : 999f);
            }

            if (timer >= boss.meteorDuration)
            {
                phase = 1;
                timer = 0f;
                Debug.Log($"[DragonMeteorAttackAction][진단] 하늘 반복으로 넘김 직전 {DiagState(boss, diagAnim, groundY)}");   // [진단]
                boss.PlaySkyLoop();
            }

            return Status.Running;
        }

        if (phase == 1)
        {
            if (timer >= boss.skyLoopTime)
            {
                phase = 2;
                timer = 0f;

                Transform target = boss.GetLockedTarget();
                if (target == null)
                    return Status.Failure;

                landPos = target.position;
                landPos.y = groundY;

                warningObj = boss.CreateJumpWarning(landPos);
            }

            return Status.Running;
        }

        if (phase == 2)
        {
            if (timer >= boss.warningShowTime)
            {
                if (warningObj != null)
                    GameObject.Destroy(warningObj, EffectLookRules.FlashTime);   // 범위 표시 통일: 번쩍이 보이게

                phase = 3;
                timer = 0f;
            }

            return Status.Running;
        }

        if (phase == 3)
        {
            if (timer >= boss.afterWarningDelay)
            {
                phase = 4;
                timer = 0f;

                fallAnimPlayed = false;
                damageDone = false;

                fallStartPos = boss.transform.position;
            }

            return Status.Running;
        }

        if (phase == 4)
        {
            if (!fallAnimPlayed && timer >= boss.fallAnimDelay)
            {
                fallAnimPlayed = true;
                boss.PlayJumpFall();
            }

            float t = timer / boss.fallTime;
            t = Mathf.Clamp01(t);

            boss.transform.position = Vector3.Lerp(fallStartPos, landPos, t);

            if (!damageDone && t >= 0.85f)
            {
                damageDone = true;
                boss.StartJumpImpactWave(landPos);
            }

            if (t >= 1f)
            {
                boss.transform.position = landPos;

                boss.SetManualMoveMode(false);

                boss.StartMeteorCooldown();
                boss.StartMeteorRecovery();

                boss.Idle();
                boss.SetBTActionPlaying(false);

                Debug.Log($"[DragonMeteorAttackAction][진단] 메테오 끝 {DiagState(boss, diagAnim, groundY)}");   // [진단]

                return Status.Success;
            }

            return Status.Running;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        if (warningObj != null)
            GameObject.Destroy(warningObj, EffectLookRules.FlashTime);   // 범위 표시 통일: 번쩍이 보이게

        if (boss != null)
        {
            boss.SetManualMoveMode(false);
            boss.Idle();
            boss.SetBTActionPlaying(false);
        }
    }
}