using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Debug Log AI", story: "[Self] logs [Message]", category: "Action/AI", id: "e22db8e74b9e6f21dd25c0c0caa71c95")]
public partial class DebugLogAiAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<string> Message;

    protected override Status OnUpdate()
    {
        string message = Message != null ? Message.Value : "NULL";

        EnemyAIConsoleMonitor.LogAction(
            Self?.Value,
            "Graph",
            $"frame={Time.frameCount}, message={message}",
            false
        );

        return Status.Success;
    }
}

