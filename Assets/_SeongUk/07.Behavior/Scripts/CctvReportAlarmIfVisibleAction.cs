using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Cctv Repor Alarm If Visible",
    story: "[Self] reports alarm for [Target]",
    category: "Action/AI",
    id: "6337501fa9856720a6a5f792cb846f0b")]
public partial class CctvReportAlarmIfVisibleAction : Action
{
    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    [Header("Condition")]
    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;

    [Header("Config")]
    [SerializeReference] public BlackboardVariable<float> AlarmReportInterval;

    private float nextReportTime;

    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
        {
            Debug.LogWarning("[CCTVAI][ReportAlarm][FAIL] Self is null.");
            return Status.Failure;
        }

        if (Target?.Value == null)
        {
            Debug.LogWarning($"[CCTVAI][ReportAlarm][FAIL] Target is null. self={Self.Value.name}");
            return Status.Failure;
        }

        if (CanSeeTarget != null && !CanSeeTarget.Value)
        {
            return Status.Success;
        }

        if (CombatAlarmManager.Instance == null)
        {
            Debug.LogWarning($"[CCTVAI][ReportAlarm][FAIL] CombatAlarmManager.Instance is null. self={Self.Value.name}");
            return Status.Failure;
        }

        float interval = AlarmReportInterval != null
            ? Mathf.Max(0.01f, AlarmReportInterval.Value)
            : 0.1f;

        if (Time.time < nextReportTime)
        {
            return Status.Success;
        }

        nextReportTime = Time.time + interval;

        CombatAlarmManager.Instance.RaiseAlarmImmediately(
            Self.Value,
            Target.Value
        );


        return Status.Success;
    }
}

