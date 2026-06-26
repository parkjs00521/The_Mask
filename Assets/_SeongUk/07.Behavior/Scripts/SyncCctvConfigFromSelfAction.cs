using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Sync CCTV Config From Self", story: "[Self] update cctv config", category: "Action/AI", id: "56962a908cc0beffd62dfd6af62cc32b")]
public partial class SyncCctvConfigFromSelfAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> SharedSelf;

    [SerializeReference] public BlackboardVariable<float> MaxYawAngle;
    [SerializeReference] public BlackboardVariable<float> MaxPitchUpAngle;
    [SerializeReference] public BlackboardVariable<float> MaxPitchDownAngle;
    [SerializeReference] public BlackboardVariable<bool> UsePitchRotation;
    [SerializeReference] public BlackboardVariable<float> ScanRotateSpeed;
    [SerializeReference] public BlackboardVariable<float> TrackingRotateSpeed;
    [SerializeReference] public BlackboardVariable<float> SphereCastDistance;
    [SerializeReference] public BlackboardVariable<float> SphereCastRadius;
    [SerializeReference] public BlackboardVariable<float> LostTargetGraceTime;
    [SerializeReference] public BlackboardVariable<float> AlarmReportInterval;
    [SerializeReference] public BlackboardVariable<float> LookPointAngleTolerance;
    [SerializeReference] public BlackboardVariable<float> WaitAtLookPoint;

    protected override Status OnUpdate()
    {

        if (Self == null)
        {
            Debug.LogWarning("[CCTVAI][SyncConfig][FAIL] Self variable is not assigned");

            return Status.Failure;
        }

        if (Self.Value == null)
        {
            Debug.LogWarning("[CCTVAI][SyncConfig][FAIL] Self.Value is null");

            return Status.Failure;
        }

        if (SharedSelf == null)
        {
            Debug.LogWarning("[CCTVAI][SyncConfig][FAIL] SharedSelf variable is not assigned");

            return Status.Failure;
        }

        SharedSelf.Value = Self.Value;

        CCTVBehaviorBridge bridge = Self.Value.GetComponent<CCTVBehaviorBridge>();

        if (bridge == null)
        {
            Debug.LogWarning($"[CCTVAI][SyncConfig][FAIL] Bridge is null | self={Self.Value.name}");

            return Status.Failure;
        }

        if (!bridge.HasConfig)
        {
            Debug.LogWarning($"[CCTVAI][SyncConfig][FAIL] Config is missing | self={Self.Value.name}");

            return Status.Failure;
        }

        CCTVConfig config = bridge.Config;

        if (MaxYawAngle != null)
            MaxYawAngle.Value = config.MaxYawAngle;

        if (UsePitchRotation != null)
            UsePitchRotation.Value = config.UsePitchRotation;

        if (MaxPitchUpAngle != null)
            MaxPitchUpAngle.Value = config.MaxPitchUpAngle;

        if (MaxPitchDownAngle != null)
            MaxPitchDownAngle.Value = config.MaxPitchDownAngle;

        if (ScanRotateSpeed != null)
            ScanRotateSpeed.Value = config.ScanRotateSpeed;

        if (TrackingRotateSpeed != null)
            TrackingRotateSpeed.Value = config.TrackingRotateSpeed;

        if (SphereCastDistance != null)
            SphereCastDistance.Value = config.SphereCastDistance;

        if (SphereCastRadius != null)
            SphereCastRadius.Value = config.SphereCastRadius;

        if (LostTargetGraceTime != null)
            LostTargetGraceTime.Value = config.LostTargetGraceTime;

        if (AlarmReportInterval != null)
            AlarmReportInterval.Value = config.AlarmReportInterval;

        if (LookPointAngleTolerance != null)
            LookPointAngleTolerance.Value = config.LookPointAngleTolerance;

        if (WaitAtLookPoint != null)
            WaitAtLookPoint.Value = config.WaitAtLookPoint;


        return Status.Success;
    }

}

