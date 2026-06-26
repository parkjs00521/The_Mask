using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "CCTV Rotate To Look Point",
    story: "[Self] rotates to [LookPointPosition]",
    category: "Action/AI",
    id: "7dd7aa748c0bcad08e153c49f804854c")]
public partial class RotateToLookPointAction : Action
{
    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    [Header("Target Position")]
    [SerializeReference] public BlackboardVariable<Vector3> LookPointPosition;

    [Header("Rotation Config")]
    [SerializeReference] public BlackboardVariable<float> ScanRotateSpeed;
    [SerializeReference] public BlackboardVariable<float> MaxYawAngle;
    [SerializeReference] public BlackboardVariable<float> LookPointAngleTolerance;

    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
        {
            Debug.LogWarning("[CCTVAI][RotateToLookPoint][FAIL] Self is null.");
            return Status.Failure;
        }

        CCTVBehaviorBridge bridge = Self.Value.GetComponent<CCTVBehaviorBridge>();

        if (bridge == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateToLookPoint][FAIL] CCTVBehaviorBridge is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        Transform head = bridge.CctvHead;

        if (head == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateToLookPoint][FAIL] CCTV Head is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        if (LookPointPosition == null)
        {
            Debug.LogWarning($"[CCTVAI][RotateToLookPoint][FAIL] LookPointPosition is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        Vector3 toLookPoint = LookPointPosition.Value - head.position;
        toLookPoint.y = 0f;

        if (toLookPoint.sqrMagnitude <= 0.0001f)
        {
            return Status.Success;
        }

        float scanRotateSpeed = ScanRotateSpeed != null
            ? Mathf.Max(0f, ScanRotateSpeed.Value)
            : 45f;

        float maxYawAngle = MaxYawAngle != null
            ? Mathf.Clamp(MaxYawAngle.Value, 0f, 180f)
            : 75f;

        float angleTolerance = LookPointAngleTolerance != null
            ? Mathf.Max(0.1f, LookPointAngleTolerance.Value)
            : 2f;


        Vector3 localDirection = Self.Value.transform.InverseTransformDirection(toLookPoint.normalized);
        localDirection.y = 0f;

        float rawYaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;

        //Debug.Log(
        //    $"[CCTVAI][RotateToLookPoint][CHECK] " +
        //    $"self={Self.Value.name}, " +
        //    $"head={head.name}, " +
        //    $"lookPos={LookPointPosition.Value}, " +
        //    $"headPos={head.position}, " +
        //    $"rawYaw={rawYaw:F2}, " +
        //    $"maxYaw={maxYawAngle:F2}, " +
        //    $"rootForward={Self.Value.transform.forward}, " +
        //    $"headForward={head.forward}"
        //);


        Quaternion desiredRotation = GetClampedYawRotation(
            root: Self.Value.transform,
            directionToTargetWorld: toLookPoint.normalized,
            maxYawAngle: maxYawAngle
        );

        float clampedYaw = Mathf.Clamp(rawYaw, -maxYawAngle, maxYawAngle);

        //Debug.Log(
        //    $"[CCTVAI][RotateToLookPoint][YAW] " +
        //    $"rawYaw={rawYaw:F2}, " +
        //    $"clampedYaw={clampedYaw:F2}, " +
        //    $"maxYaw={maxYawAngle:F2}"
        //);

        head.rotation = Quaternion.RotateTowards(
            head.rotation,
            desiredRotation,
            scanRotateSpeed * Time.deltaTime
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
