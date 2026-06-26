using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "CCTV Rotate To Last Known Position",
    story: "[Self] rotates to [LastKnownPosition]",
    category: "Action/AI",
    id: "31531a4a0d966a1fe8e507ad92788baa")]
public partial class CctvRotateToLastKnownPositionAction : Action
{
    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    [Header("Last Known")]
    [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;

    [Header("Rotation Config")]
    [SerializeReference] public BlackboardVariable<float> TrackingRotateSpeed;
    [SerializeReference] public BlackboardVariable<float> MaxYawAngle;
    [SerializeReference] public BlackboardVariable<float> LookPointAngleTolerance;

    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
        {
            Debug.LogWarning("[CCTVAI][RotateLastKnown][FAIL] Self is null.");
            return Status.Failure;
        }

        if (LastKnownPosition == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateLastKnown][FAIL] LastKnownPosition is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        if (HasLastKnownPosition != null && !HasLastKnownPosition.Value)
        {
            return Status.Failure;
        }

        CCTVBehaviorBridge bridge = Self.Value.GetComponent<CCTVBehaviorBridge>();

        if (bridge == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateLastKnown][FAIL] CCTVBehaviorBridge is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        Transform head = bridge.CctvHead;

        if (head == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateLastKnown][FAIL] CCTV Head is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        Vector3 toLastKnown = LastKnownPosition.Value - head.position;
        toLastKnown.y = 0f;

        if (toLastKnown.sqrMagnitude <= 0.0001f)
        {
            return Status.Success;
        }

        float rotateSpeed = TrackingRotateSpeed != null
            ? Mathf.Max(0f, TrackingRotateSpeed.Value)
            : 120f;

        float maxYawAngle = MaxYawAngle != null
            ? Mathf.Clamp(MaxYawAngle.Value, 0f, 180f)
            : 75f;

        float angleTolerance = LookPointAngleTolerance != null
            ? Mathf.Max(0.1f, LookPointAngleTolerance.Value)
            : 2f;

        Quaternion desiredRotation = GetClampedYawRotation(
            root: Self.Value.transform,
            directionToTargetWorld: toLastKnown.normalized,
            maxYawAngle: maxYawAngle
        );

        head.rotation = Quaternion.RotateTowards(
            head.rotation,
            desiredRotation,
            rotateSpeed * Time.deltaTime
        );

        float remainingAngle = Quaternion.Angle(head.rotation, desiredRotation);

        if (remainingAngle <= angleTolerance)
        {
            return Status.Success;
        }

        return Status.Running;
    }

    private Quaternion GetClampedYawRotation(
        Transform root,
        Vector3 directionToTargetWorld,
        float maxYawAngle)
    {
        Vector3 localDirection = root.InverseTransformDirection(directionToTargetWorld);
        localDirection.y = 0f;

        if (localDirection.sqrMagnitude <= 0.0001f)
        {
            return root.rotation;
        }

        localDirection.Normalize();

        float targetYaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
        float clampedYaw = Mathf.Clamp(targetYaw, -maxYawAngle, maxYawAngle);

        Vector3 clampedLocalDirection =
            Quaternion.Euler(0f, clampedYaw, 0f) * Vector3.forward;

        Vector3 clampedWorldDirection =
            root.TransformDirection(clampedLocalDirection);

        return Quaternion.LookRotation(clampedWorldDirection, Vector3.up);
    }
}

