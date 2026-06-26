using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Stop Agent", 
    story: "Stop [Self] Agent", 
    category: "Action/AI", 
    id: "1ba77614911ba75f16e98171854019b1")]
public partial class StopAgentAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
        {
            EnemyAIConsoleMonitor.LogFailure(null, "StopAgent", "Self is null");
            return Status.Failure;
        }

        if (!Self.Value.TryGetComponent(out NavMeshAgent agent))
        {
            EnemyAIConsoleMonitor.LogFailure(Self.Value, "StopAgent", "NavMeshAgent is missing");
            return Status.Failure;
        }

        if (!agent.isOnNavMesh)
        {
            EnemyAIConsoleMonitor.LogFailure(Self.Value, "StopAgent", "Agent is not on NavMesh");
            return Status.Failure;
        }
        agent.ResetPath();
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        EnemyAIConsoleMonitor.LogAgentState(Self.Value, "StopAgent", agent);

        return Status.Success;
    }
}

