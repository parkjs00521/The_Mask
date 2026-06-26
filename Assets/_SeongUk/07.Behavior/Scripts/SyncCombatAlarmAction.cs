using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Sync Combat Alarm",
    story: "[Self] syncs combat alarm to blackboard",
    category: "Action/AI",
    id: "afad0d4f06fcb4b2eac9f682e0f2c996")]
public partial class SyncCombatAlarmAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;

    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;
    [SerializeReference] public BlackboardVariable<Vector3> TargetPosition;

    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
            return Status.Success;

        EnemyCombatAlarmReceiver receiver =
            Self.Value.GetComponent<EnemyCombatAlarmReceiver>();

        if (receiver == null)
            return Status.Success;

        if (!receiver.TryConsumeLatestAlarm(
                out Vector3 alarmLastKnownPosition,
                out GameObject alarmTarget))
        {
            return Status.Success;
        }

        if (Target != null && alarmTarget != null)
            Target.Value = alarmTarget;

        if (LastKnownPosition != null)
            LastKnownPosition.Value = alarmLastKnownPosition;

        if (TargetPosition != null)
            TargetPosition.Value = alarmLastKnownPosition;

        if (HasLastKnownPosition != null)
            HasLastKnownPosition.Value = true;

        // 이 값을 false로 둬야 즉시 Chase/Attack이 아니라 Investigate 조건으로 들어가기 쉽습니다.
        // 단, 다음 SensorTargetAction Tick에서 실제로 Player가 보이면 다시 true가 될 수 있습니다.
        if (CanSeeTarget != null)
            CanSeeTarget.Value = false;

        EnemyAIConsoleMonitor.LogCombat(
            Self.Value,
            "SyncCombatAlarmApplied",
            $"target={(alarmTarget != null ? alarmTarget.name : "null")}, " +
            $"lastKnown={alarmLastKnownPosition}, " +
            $"hasLastKnown=true, " +
            $"canSee=false",
            true
        );

        return Status.Success;
    }
}

