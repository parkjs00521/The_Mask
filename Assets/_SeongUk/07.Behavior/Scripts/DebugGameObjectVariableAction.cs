using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Debug GameObject Variable", story: "Log [Label] and [Target]", category: "Action/AI", id: "9cdebbca67716c5e1ea15caebb3ee87a")]
public partial class DebugGameObjectVariableAction : Action
{

    [SerializeReference] public BlackboardVariable<string> Label;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    protected override Status OnUpdate()
    {
        Debug.Log(
            $"[EnemyAI][DebugObject] " +
            $"label={(Label != null ? Label.Value : "NULL")}, " +
            $"targetVarAssigned={Target != null}, " +
            $"targetValue={(Target?.Value != null ? Target.Value.name : "NULL")}, " +
            $"time={Time.time:F2}"
        );

        return Status.Success;
    }
}

