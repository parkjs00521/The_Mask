using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "NO BRANCH MATCHED Log", story: "Report decision fallback reached", category: "Action/AI", id: "27f3bd04c65248a7cdd882796627273a")]
public partial class NoBranchMatchedLogAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;
    [SerializeReference] public BlackboardVariable<float> DistanceToTarget;
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> IsTargetInAttackRange;
    [SerializeReference] public BlackboardVariable<bool> CanAttackTarget;
    [SerializeReference] public BlackboardVariable<bool> CanChaseTarget;
    [SerializeReference] public BlackboardVariable<bool> ShouldInvestigate;
    [SerializeReference] public BlackboardVariable<bool> ShouldPatrol;

    protected override Status OnUpdate()
    {
        EnemyAIConsoleMonitor.LogFallbackReached(
            Self?.Value,
            CanSeeTarget != null && CanSeeTarget.Value,
            DistanceToTarget != null ? DistanceToTarget.Value : -1f,
            HasLastKnownPosition != null && HasLastKnownPosition.Value,
            IsTargetInAttackRange != null && IsTargetInAttackRange.Value,
            CanAttackTarget != null && CanAttackTarget.Value,
            CanChaseTarget != null && CanChaseTarget.Value,
            ShouldInvestigate != null && ShouldInvestigate.Value,
            ShouldPatrol != null && ShouldPatrol.Value
        );

        return Status.Success;
    }
}

