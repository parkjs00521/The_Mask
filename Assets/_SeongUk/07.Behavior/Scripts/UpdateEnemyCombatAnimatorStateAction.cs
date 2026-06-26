using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Update Enemy Combat Animator State",
    story: "Update [Self] animator combat state",
    category: "Action/AI",
    id: "e203df95592a411bf76ac18ab2222e89")]
public partial class UpdateEnemyCombatAnimatorStateAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;

    [Header("Sensor / Decision Flags")]
    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> IsTargetInAttackRange;

    [Header("Combat Flags")]
    [SerializeReference] public BlackboardVariable<bool> IsCombatAttacking;
    [SerializeReference] public BlackboardVariable<bool> IsCombatCooldown;

    private static readonly int IsCombatModeHash = Animator.StringToHash("IsCombatMode");

    protected override Status OnUpdate()
    {
        if (Self?.Value == null)
            return Status.Failure;

        Animator animator = Self.Value.GetComponent<Animator>();

        if (animator == null)
            return Status.Failure;

        bool canSeeTarget = CanSeeTarget != null && CanSeeTarget.Value;
        bool hasLastKnownPosition = HasLastKnownPosition != null && HasLastKnownPosition.Value;
        bool isTargetInAttackRange = IsTargetInAttackRange != null && IsTargetInAttackRange.Value;
        bool isCombatAttacking = IsCombatAttacking != null && IsCombatAttacking.Value;
        bool isCombatCooldown = IsCombatCooldown != null && IsCombatCooldown.Value;

        bool isCombatMode =
            canSeeTarget ||
            hasLastKnownPosition ||
            isTargetInAttackRange ||
            isCombatAttacking ||
            isCombatCooldown;

        animator.SetBool(IsCombatModeHash, isCombatMode);

        return Status.Success;
    }
}

