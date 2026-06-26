using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Set Agent Speed", 
    story: "Set [Self] agent speed to [Speed]", 
    category: "Action/AI", 
    id: "ed1b817fce8742424eaf9de213a352fa")]
public partial class SetAgentSpeedAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<float> Speed;


    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
        {
            EnemyAIConsoleMonitor.LogFailure(null, "SetAgentSpeed", "Self is null");
            return Status.Failure;
        }

        if (Speed == null)
        {
            EnemyAIConsoleMonitor.LogFailure(Self.Value, "SetAgentSpeed", "Speed variable is not assigned");
            return Status.Failure;
        }

        if (!Self.Value.TryGetComponent(out NavMeshAgent agent))
        {
            EnemyAIConsoleMonitor.LogFailure(Self.Value, "SetAgentSpeed", "NavMeshAgent is missing");
            return Status.Failure;
        }

        if (!agent.isOnNavMesh)
        {
            EnemyAIConsoleMonitor.LogFailure(Self.Value, "SetAgentSpeed", "Agent is not on NavMesh");
            return Status.Failure;
        }

        bool beforeStopped = agent.isStopped;

        agent.isStopped = false;
        agent.speed = Speed.Value;

        EnemyAIConsoleMonitor.LogAgentState(
            Self.Value,
            "SetAgentSpeed",
            agent,
            $"speedSet={Speed.Value:F2}, wasStopped={beforeStopped}"
        );

        return Status.Success;
    }
}

