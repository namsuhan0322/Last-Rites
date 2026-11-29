using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Dragon Face Player",
    story: "[Self] faces player",
    category: "Action/Dragon",
    id: "dragon_face_player_action")]
public partial class DragonFacePlayerAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    private DragonBoss boss;

    protected override Status OnStart()
    {
        boss = Self.Value.GetComponent<DragonBoss>();

        if (boss == null)
            return Status.Failure;

        // 플레이어가 감지/락온되지 않으면 실패
        if (!boss.HasPlayerInRange())
            return Status.Failure;

        boss.StopMove();

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (boss == null)
            return Status.Failure;

        // 락온이 완전히 끊겼을 때만 실패
        if (!boss.HasLockedTarget())
            return Status.Failure;

        // 쿨타임 중이면 Patrol로 빠지지 말고 전투 Idle로 대기
        if (!boss.CanFacePlayer())
        {
            boss.Idle();
            return Status.Running;
        }

        Transform target = boss.GetLockedTarget();

        if (target == null)
            return Status.Failure;

        Vector3 dir = target.position - boss.transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.01f)
        {
            boss.Idle();
            return Status.Running;
        }

        float signedAngle = Vector3.SignedAngle(
            boss.transform.forward,
            dir.normalized,
            Vector3.up
        );

        if (Mathf.Abs(signedAngle) <= boss.faceFinishAngle)
        {
            boss.Idle();
            boss.StartFaceCooldown();

            return Status.Running;
        }

        if (signedAngle > 0f)
            boss.SetMoveType(3);
        else
            boss.SetMoveType(2);

        Quaternion targetRot = Quaternion.LookRotation(dir.normalized);

        boss.transform.rotation = Quaternion.RotateTowards(
            boss.transform.rotation,
            targetRot,
            boss.turnSpeed * Time.deltaTime
        );

        return Status.Running;
    }
}

