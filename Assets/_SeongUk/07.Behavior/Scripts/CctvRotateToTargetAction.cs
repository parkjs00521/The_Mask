using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "CCTV Rotate To Target",
    story: "[Self] rotates to [TargetPosition]",
    category: "Action/AI",
    id: "548a363b0913583143a5122d141e6da7")]
public partial class CctvRotateToTargetAction : Action
{
    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    [Header("Target")]
    [SerializeReference] public BlackboardVariable<GameObject> Target;
    [SerializeReference] public BlackboardVariable<Vector3> TargetPosition;

    [Header("Rotation Config")]
    [SerializeReference] public BlackboardVariable<float> TrackingRotateSpeed;
    [SerializeReference] public BlackboardVariable<float> MaxYawAngle;

    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
        {
            Debug.LogWarning("[CCTVAI][RotateToTarget][FAIL] Self is null.");
            return Status.Failure;
        }

        CCTVBehaviorBridge bridge = Self.Value.GetComponent<CCTVBehaviorBridge>();

        if (bridge == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateToTarget][FAIL] CCTVBehaviorBridge is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        Transform head = bridge.CctvHead;

        if (head == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateToTarget][FAIL] CCTV Head is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        Vector3 targetPosition = ResolveTargetPosition();

        Vector3 toTarget = targetPosition - head.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return Status.Success;
        }

        float rotateSpeed = TrackingRotateSpeed != null
            ? Mathf.Max(0f, TrackingRotateSpeed.Value)
            : 120f;

        float maxYawAngle = MaxYawAngle != null
            ? Mathf.Clamp(MaxYawAngle.Value, 0f, 180f)
            : 75f;

        Quaternion desiredRotation = GetClampedYawRotation(
            root: Self.Value.transform,
            directionToTargetWorld: toTarget.normalized,
            maxYawAngle: maxYawAngle
        );

        head.rotation = Quaternion.RotateTowards(
            head.rotation,
            desiredRotation,
            rotateSpeed * Time.deltaTime
        );

        return Status.Success;
    }

    private Vector3 ResolveTargetPosition()
    {
        if (Target?.Value != null)
        {
            return Target.Value.transform.position;
        }

        if (TargetPosition != null)
        {
            return TargetPosition.Value;
        }

        return Vector3.zero;
    }

    private Quaternion GetClampedYawRotation(
        Transform root,
        Vector3 directionToTargetWorld,
        float maxYawAngle)
    {
        /*
         * CCTV 루트의 forward를 기준 방향으로 사용합니다.
         * 즉, CCTV Prefab을 설치할 때 바라보는 방향이 회전 제한의 중심이 됩니다.
         */

        Vector3 localDirection = root.InverseTransformDirection(directionToTargetWorld);
        localDirection.y = 0f;

        if (localDirection.sqrMagnitude <= 0.0001f)
        {
            return root.rotation;
        }

        localDirection.Normalize();

        float targetYaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
        float clampedYaw = Mathf.Clamp(targetYaw, -maxYawAngle, maxYawAngle);

        Vector3 clampedLocalDirection = Quaternion.Euler(0f, clampedYaw, 0f) * Vector3.forward;
        Vector3 clampedWorldDirection = root.TransformDirection(clampedLocalDirection);

        return Quaternion.LookRotation(clampedWorldDirection, Vector3.up);
    }
}
