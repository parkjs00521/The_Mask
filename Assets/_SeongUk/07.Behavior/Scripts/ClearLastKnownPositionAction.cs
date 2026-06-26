using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: " Clear Last Known Position",
    story: "Clear Last Known Position",
    category: "Action/AI",
    id: "4a53bf1dfb052fcb8bd59b416d9e268e")]
public partial class ClearLastKnownPositionAction : Action
{
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;
    [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> ShouldInvestigate;
    [SerializeReference] public BlackboardVariable<bool> ShouldPatrol;

    protected override Status OnStart()
    {
        // 
        if (LastKnownPosition != null)
            LastKnownPosition.Value = Vector3.zero;

        if (HasLastKnownPosition != null)
            HasLastKnownPosition.Value = false;

        if (ShouldInvestigate != null)
            ShouldInvestigate.Value = false;

        if (ShouldPatrol != null)
            ShouldPatrol.Value = true;

        return Status.Success;
    }
}

