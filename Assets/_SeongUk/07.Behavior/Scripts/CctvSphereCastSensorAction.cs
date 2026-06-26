using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "CCTV Sphere Cast Sensor", story: "[Self] CCTV Sensor [Target]", category: "Action/AI", id: "c1653af330c9c5131c0354685acf8fc2")]
public partial class CctvSphereCastSensorAction : Action
{
    // Player tag 자동 탐색에 사용할 상수입니다.
    private const string PlayerTag = "Player";

    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    [Header("Sensor Output")]
    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;
    [SerializeReference] public BlackboardVariable<float> DistanceToTarget;
    [SerializeReference] public BlackboardVariable<Vector3> TargetPosition;
    [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;

    [Header("Decision Output")]
    [SerializeReference] public BlackboardVariable<bool> ShouldTrackTarget;
    [SerializeReference] public BlackboardVariable<bool> ShouldInvestigate;
    [SerializeReference] public BlackboardVariable<bool> ShouldPatrolRotation;

    [SerializeReference] public BlackboardVariable<bool> HasRecentLastKnownPosition;
    [SerializeReference] public BlackboardVariable<float> LastSeenTime;

    protected override Status OnUpdate()
    {
        TryBindTargetByTag();

        if (Self?.Value == null)
        {
            SetNoSight();
            return Status.Success;
        }

        CCTVBehaviorBridge bridge = Self.Value.GetComponent<CCTVBehaviorBridge>();

        if (bridge == null)
        {
            SetNoSight();
            Debug.LogWarning($"[CCTVSensor] CCTVBehaviorBridge is missing. self={Self.Value.name}");
            return Status.Success;
        }

        CCTVConfig config = bridge.Config;

        if (config == null)
        {
            SetNoSight();
            Debug.LogWarning($"[CCTVSensor] CCTVConfig is missing. self={Self.Value.name}");
            return Status.Success;
        }

        Transform visionOrigin = bridge.VisionOrigin;

        if (visionOrigin == null)
        {
            SetNoSight();
            Debug.LogWarning($"[CCTVSensor] VisionOrigin is missing. self={Self.Value.name}");
            return Status.Success;
        }

        float now = Time.time;

        bool visible = EvaluateSphereCast(
            visionOrigin,
            config,
            out GameObject detectedTarget,
            out Vector3 detectedPosition,
            out float planarDistance,
            out bool blockedByObstacle
        );

        if (DistanceToTarget != null)
        {
            DistanceToTarget.Value = planarDistance;
        }

        if (TargetPosition != null)
        {
            TargetPosition.Value = detectedPosition;
        }


        if (visible && detectedTarget != null)
        {
            Target.Value = detectedTarget;

            if (CanSeeTarget != null)
            {
                CanSeeTarget.Value = true;
            }

            if (LastKnownPosition != null)
            {
                LastKnownPosition.Value = detectedTarget.transform.position;
            }

            if (HasLastKnownPosition != null)
            {
                HasLastKnownPosition.Value = true;
            }

            if (LastSeenTime != null)
                LastSeenTime.Value = now;

            SetDecisionFlags(
                canSeeTarget: true,
                hasRecentLastKnownPosition: true
            );

            return Status.Success;
        }

        if (CanSeeTarget != null)
        {
            CanSeeTarget.Value = false;
        }

        bool hasRecentLastKnownPosition = HasRecentLastKnownPositionByTime(
            now,
            config.LostTargetGraceTime
        );

        SetDecisionFlags(
            canSeeTarget: false,
            hasRecentLastKnownPosition: hasRecentLastKnownPosition
        );

        hasRecentLastKnownPosition = HasLastKnownPosition.Value &&
        Time.time - LastSeenTime.Value <= config.LostTargetGraceTime;

        ShouldTrackTarget.Value = visible;
        ShouldInvestigate.Value = !visible && hasRecentLastKnownPosition;
        ShouldPatrolRotation.Value = !visible && !hasRecentLastKnownPosition;

        /*
         * 여기서 HasLastKnownPosition을 바로 false로 만들지는 않는 것을 추천합니다.
         * Lost 상태에서 마지막 위치를 잠깐 바라보는 기능은
         * 별도의 CCTVUpdateStateAction에서 처리하는 편이 좋습니다.
         */

        return Status.Success;
    }

    private bool EvaluateSphereCast(
        Transform visionOrigin,
        CCTVConfig config,
        out GameObject detectedTarget,
        out Vector3 detectedPosition,
        out float planarDistance,
        out bool blockedByObstacle)
    {
        detectedTarget = null;
        detectedPosition = Vector3.zero;
        planarDistance = 9999f;
        blockedByObstacle = false;

        Vector3 origin = visionOrigin.position;
        Vector3 direction = visionOrigin.forward;

        int targetMask = config.TargetLayer.value;
        int obstacleMask = config.ObstacleLayer.value;

        if (targetMask == 0)
        {
            Debug.LogWarning("[CCTVSensor] TargetLayer is empty. SphereCast cannot detect Player.");
            return false;
        }

        bool hitTarget = Physics.SphereCast(
            origin,
            config.SphereCastRadius,
            direction,
            out RaycastHit hit,
            config.SphereCastDistance,
            targetMask,
            config.TriggerInteraction
        );

        if (!hitTarget)
        {
            return false;
        }

        detectedTarget = ResolveTargetFromHit(hit.collider);
        detectedPosition = hit.collider.bounds.center;
        planarDistance = GetPlanarDistance(origin, detectedPosition);

        if (detectedTarget == null)
        {
            return false;
        }

        if (obstacleMask != 0)
        {
            blockedByObstacle = IsBlockedByObstacle(
                origin,
                detectedPosition,
                obstacleMask
            );
        }

        return !blockedByObstacle;
    }

    private GameObject ResolveTargetFromHit(Collider hitCollider)
    {
        if (hitCollider == null)
            return null;

        if (Target?.Value != null)
        {
            Transform hitTransform = hitCollider.transform;

            if (hitTransform == Target.Value.transform ||
                hitTransform.IsChildOf(Target.Value.transform))
            {
                return Target.Value;
            }
        }

        Transform root = hitCollider.transform.root;

        if (root != null && root.CompareTag(PlayerTag))
        {
            return root.gameObject;
        }

        if (hitCollider.CompareTag(PlayerTag))
        {
            return hitCollider.gameObject;
        }

        return root != null ? root.gameObject : hitCollider.gameObject;
    }

    private bool IsBlockedByObstacle(Vector3 origin, Vector3 targetPosition, int obstacleMask)
    {
        Vector3 direction = targetPosition - origin;
        float distance = direction.magnitude;

        if (distance <= 0.01f)
            return false;

        return Physics.Raycast(
            origin,
            direction.normalized,
            distance,
            obstacleMask,
            QueryTriggerInteraction.Ignore
        );
    }

    private float GetPlanarDistance(Vector3 from, Vector3 to)
    {
        from.y = 0f;
        to.y = 0f;
        return Vector3.Distance(from, to);
    }

    private void SetNoSight()
    {
        if (CanSeeTarget != null)
            CanSeeTarget.Value = false;

        if (DistanceToTarget != null)
            DistanceToTarget.Value = 9999f;

        if (HasRecentLastKnownPosition != null)
            HasRecentLastKnownPosition.Value = false;

        if (ShouldTrackTarget != null)
            ShouldTrackTarget.Value = false;

        if (ShouldInvestigate != null)
            ShouldInvestigate.Value = false;

        if (ShouldPatrolRotation != null)
            ShouldPatrolRotation.Value = true;
    }

    private bool HasRecentLastKnownPositionByTime(float now, float lostTargetGraceTime)
    {
        if (HasLastKnownPosition == null || !HasLastKnownPosition.Value)
            return false;

        if (LastSeenTime == null)
            return false;

        return now - LastSeenTime.Value <= lostTargetGraceTime;
    }

    private void SetDecisionFlags(bool canSeeTarget, bool hasRecentLastKnownPosition)
    {
        if (HasRecentLastKnownPosition != null)
        {
            HasRecentLastKnownPosition.Value = hasRecentLastKnownPosition;
        }

        if (ShouldTrackTarget != null)
        {
            ShouldTrackTarget.Value = canSeeTarget;
        }

        if (ShouldInvestigate != null)
        {
            ShouldInvestigate.Value = !canSeeTarget && hasRecentLastKnownPosition;
        }

        if (ShouldPatrolRotation != null)
        {
            ShouldPatrolRotation.Value = !canSeeTarget && !hasRecentLastKnownPosition;
        }
    }

    private void TryBindTargetByTag()
    {
        if (Target == null || Target.Value != null)
        {
            return;
        }

        try
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag(PlayerTag);

            if (playerObject != null)
            {
                Target.Value = playerObject;
            }
        }
        catch (UnityException)
        {
            // Player 태그가 없는 프로젝트 상태에서도 BehaviorGraph 실행이 끊기지 않게 방어합니다.
        }
    }
}

