using System;
using Unity.Properties;
using UnityEngine;

namespace Unity.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Look At Target Position Yaw Only",
        description: "Rotates the owner toward the target position only on the Y axis.",
        story: "[Self] looks at [TargetPosition] on yaw only",
        category: "Action/AI",
    id: "3b10d785578e5f76e48f02ff035f8174")]
    public partial class LookAtTargetYawOnlyAction : Action
    {
        [SerializeReference] public BlackboardVariable<GameObject> Self;
        [SerializeReference] public BlackboardVariable<Vector3> TargetPosition;

        [Header("Rotation")]
        [SerializeReference]
        public BlackboardVariable<float> RotateSpeed =
            new BlackboardVariable<float>(540f);

        [SerializeReference]
        public BlackboardVariable<float> AngleTolerance =
            new BlackboardVariable<float>(3f);

        [SerializeReference]
        public BlackboardVariable<float> MinPlanarDistance =
            new BlackboardVariable<float>(0.35f);

        [Header("Behavior")]
        [Tooltip("True: instantly face target position. Use carefully, usually only before attack.")]
        [SerializeReference]
        public BlackboardVariable<bool> SnapImmediately =
            new BlackboardVariable<bool>(false);

        [Tooltip("True: keep running until aligned or timeout. Useful before attack.")]
        [SerializeReference]
        public BlackboardVariable<bool> WaitUntilAligned =
            new BlackboardVariable<bool>(false);

        [SerializeReference]
        public BlackboardVariable<float> MaxWaitTime =
            new BlackboardVariable<float>(0.15f);

        private Transform selfTransform;
        private float startTime;

        protected override Status OnStart()
        {
            if (Self?.Value == null)
            {
                LogFailure("Self is null.");
                return Status.Failure;
            }

            if (TargetPosition == null)
            {
                LogFailure("TargetPosition variable is null.");
                return Status.Failure;
            }

            selfTransform = Self.Value.transform;
            startTime = Time.time;

            return RotateAndGetStatus();
        }

        protected override Status OnUpdate()
        {
            if (!WaitUntilAligned.Value)
                return Status.Success;

            return RotateAndGetStatus();
        }

        private Status RotateAndGetStatus()
        {
            if (selfTransform == null)
                return Status.Failure;

            Vector3 direction = TargetPosition.Value - selfTransform.position;
            direction.y = 0f;

            float minDistance = Mathf.Max(0.01f, MinPlanarDistance.Value);

            // If the target position is too close, the horizontal direction becomes unstable.
            // In melee range this prevents left/right rotation jitter.
            if (direction.sqrMagnitude <= minDistance * minDistance)
                return Status.Success;

            Quaternion targetRotation = Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );

            float angle = Quaternion.Angle(selfTransform.rotation, targetRotation);
            float tolerance = Mathf.Max(0.1f, AngleTolerance.Value);

            if (angle <= tolerance)
                return Status.Success;

            if (SnapImmediately.Value)
            {
                selfTransform.rotation = targetRotation;
                return Status.Success;
            }

            float rotateSpeed = Mathf.Max(0f, RotateSpeed.Value);

            selfTransform.rotation = Quaternion.RotateTowards(
                selfTransform.rotation,
                targetRotation,
                rotateSpeed * Time.deltaTime
            );

            if (!WaitUntilAligned.Value)
                return Status.Success;

            if (Time.time - startTime >= Mathf.Max(0.01f, MaxWaitTime.Value))
                return Status.Success;

            float remainingAngle = Quaternion.Angle(selfTransform.rotation, targetRotation);

            return remainingAngle <= tolerance
                ? Status.Success
                : Status.Running;
        }
    }
}
