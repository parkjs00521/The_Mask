using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Select Next CCTV Look Position",
    story: "[Self] selects next CCTV look position",
    category: "Action/AI",
    id: "03cc6c4e86a6de8035f618b33dfd770c")]
public partial class SelectNextCctvLookPositionAction : Action
{
    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    [Header("Patrol Runtime")]
    [SerializeReference] public BlackboardVariable<int> CurrentLookPointIndex;
    [SerializeReference] public BlackboardVariable<Vector3> CurrentLookPointPosition;

    protected override Status OnStart()
    {
        if (Self?.Value == null)
        {
            Debug.LogWarning("[CCTVAI][SelectLookPoint][FAIL] Self is null.");
            return Status.Failure;
        }

        CCTVBehaviorBridge bridge = Self.Value.GetComponent<CCTVBehaviorBridge>();

        if (bridge == null)
        {
            Debug.LogWarning($"[CCTVAI][SelectLookPoint][FAIL] CCTVBehaviorBridge is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        if (!bridge.HasLookPoints)
        {
            Debug.LogWarning($"[CCTVAI][SelectLookPoint][FAIL] LookPoints are empty. self={Self.Value.name}");
            return Status.Failure;
        }

        if (CurrentLookPointIndex == null || CurrentLookPointPosition == null)
        {
            Debug.LogWarning($"[CCTVAI][SelectLookPoint][FAIL] Blackboard variable is missing. self={Self.Value.name}");
            return Status.Failure;
        }

        int safeIndex = bridge.GetSafeLookPointIndex(CurrentLookPointIndex.Value);
        Vector3 selectedPosition = bridge.GetLookPointPosition(safeIndex);

        CurrentLookPointPosition.Value = selectedPosition;

        CurrentLookPointIndex.Value = safeIndex + 1;

        //Debug.Log(
        //    $"[CCTVAI][SelectLookPoint][SUCCESS] " +
        //    $"self={Self.Value.name}, " +
        //    $"index={safeIndex}, " +
        //    $"position={selectedPosition}"
        //);

        //Debug.Log(
        //    $"[CCTVAI][SelectLookPoint][CHECK] " +
        //    $"self={Self.Value.name}, " +
        //    $"lookPointCount={bridge.LookPointCount}, " +
        //    $"rawIndex={CurrentLookPointIndex.Value}"
        //);
        //Debug.Log(
        //    $"[CCTVAI][SelectLookPoint][SELECTED] " +
        //    $"safeIndex={safeIndex}, " +
        //    $"selectedPosition={selectedPosition}, " +
        //    $"nextIndex={CurrentLookPointIndex.Value}"
        //);
        return Status.Success;
    }
}
