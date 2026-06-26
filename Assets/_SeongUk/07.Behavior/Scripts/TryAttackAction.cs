using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "TryAttack", story: "[Self] tries to attack [Target]", category: "Action/AI", id: "c3d50ab6cf22d4f25d6dbe1683f7d11c")]
public partial class TryAttackWithAnimationAction : Action
{
    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    [Header("Optional Debug Blackboard")]
    [SerializeReference] public BlackboardVariable<bool> IsCombatAttacking;
    [SerializeReference] public BlackboardVariable<bool> IsCombatCooldown;
    [SerializeReference] public BlackboardVariable<bool> IsCombatReloading;
    [SerializeReference] public BlackboardVariable<int> CurrentAmmo;
    [SerializeReference] public BlackboardVariable<int> MagazineSize;

    [Header("Safety")]
    [SerializeField] private float actionTimeout = 3.0f;

    private EnemyCombatManager enemyCombatManager;
    private bool attackRequested;
    private float startedTime;
    private GameObject cachedSelf;
    private GameObject cachedTarget;

    protected override Status OnStart()
    {
        attackRequested = false;
        enemyCombatManager = null;
        cachedSelf = null;
        cachedTarget = null;
        startedTime = Time.time;

        if (Self?.Value == null)
        {
            EnemyAIConsoleMonitor.LogFailure(null, "TryAttack", "Self is null");
            return Status.Failure;
        }

        if (Target?.Value == null)
        {
            EnemyAIConsoleMonitor.LogFailure(Self.Value, "TryAttack", "Target is null");
            return Status.Failure;
        }

        cachedSelf = Self.Value;
        cachedTarget = Target.Value;

        if (!cachedSelf.TryGetComponent(out enemyCombatManager))
        {
            EnemyAIConsoleMonitor.LogFailure(
                cachedSelf,
                "TryAttack",
                "EnemyCombatManager is missing"
            );

            return Status.Failure;
        }

        // SensorTargetAction의 CanAttackTarget이 true여도,
        // 프레임 차이로 상태가 바뀔 수 있으므로 최종 방어로 다시 검사합니다.
        if (!enemyCombatManager.CanAttack(cachedTarget))
        {
            EnemyAIConsoleMonitor.LogAction(
                cachedSelf,
                "TryAttack",
                $"Blocked by CanAttack. " +
                $"target={cachedTarget.name}, " +
                $"isRanged={enemyCombatManager.IsRanged}, " +
                $"isAttacking={enemyCombatManager.IsAttacking}, " +
                $"isCooldown={enemyCombatManager.IsAttackCooldown}, " +
                $"isReloading={enemyCombatManager.IsReloading}, " +
                $"ammo={enemyCombatManager.CurrentAmmo}/{enemyCombatManager.MagazineSize}",
                false
            );

            SyncDebugBlackboard();
            return Status.Failure;
        }

        bool attackStarted = enemyCombatManager.TryAttack(cachedTarget);

        if (!attackStarted)
        {
            EnemyAIConsoleMonitor.LogFailure(
                cachedSelf,
                "TryAttack",
                $"TryAttack returned false. " +
                $"target={cachedTarget.name}, " +
                $"isRanged={enemyCombatManager.IsRanged}, " +
                $"isAttacking={enemyCombatManager.IsAttacking}, " +
                $"isCooldown={enemyCombatManager.IsAttackCooldown}, " +
                $"isReloading={enemyCombatManager.IsReloading}, " +
                $"ammo={enemyCombatManager.CurrentAmmo}/{enemyCombatManager.MagazineSize}"
            );

            SyncDebugBlackboard();
            return Status.Failure;
        }

        attackRequested = true;
        SyncDebugBlackboard();

        EnemyAIConsoleMonitor.LogAction(
            cachedSelf,
            "TryAttack",
            $"started target={cachedTarget.name}, " +
            $"isRanged={enemyCombatManager.IsRanged}, " +
            $"ammo={enemyCombatManager.CurrentAmmo}/{enemyCombatManager.MagazineSize}",
            true
        );

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (!attackRequested || enemyCombatManager == null)
        {
            return Status.Failure;
        }

        SyncDebugBlackboard();

        // EnemyCombatManager 쪽의 AttackFailSafe가 정상 작동하면 보통 여기까지 오지 않습니다.
        // 그래도 BehaviorGraph Action이 영구 Running 되는 것을 막기 위한 2차 방어입니다.
        if (actionTimeout > 0f && Time.time - startedTime >= actionTimeout)
        {
            EnemyAIConsoleMonitor.LogFailure(
                 cachedSelf,
                 "TryAttack",
                 $"timeout target={(cachedTarget != null ? cachedTarget.name : "NULL")}, " +
                 $"isRanged={enemyCombatManager.IsRanged}, " +
                 $"isAttacking={enemyCombatManager.IsAttacking}, " +
                 $"isCooldown={enemyCombatManager.IsAttackCooldown}, " +
                 $"isReloading={enemyCombatManager.IsReloading}, " +
                 $"ammo={enemyCombatManager.CurrentAmmo}/{enemyCombatManager.MagazineSize}"
             );

            // 여기서 EnemyCombatManager 상태를 직접 바꾸지는 않습니다.
            // 공격 강제 종료는 EnemyCombatManager의 AttackFailSafe가 담당하는 것이 책임 분리에 맞습니다.
            return Status.Success;
        }

        if (enemyCombatManager.IsAttacking)
        {
            return Status.Running;
        }

        EnemyAIConsoleMonitor.LogAction(
            cachedSelf,
            "TryAttack",
            $"success target={(cachedTarget != null ? cachedTarget.name : "NULL")}, " +
            $"isRanged={enemyCombatManager.IsRanged}, " +
            $"isCooldown={enemyCombatManager.IsAttackCooldown}, " +
            $"isReloading={enemyCombatManager.IsReloading}, " +
            $"ammo={enemyCombatManager.CurrentAmmo}/{enemyCombatManager.MagazineSize}",
            true
        );

        return Status.Success;
    }

    protected override void OnEnd()
    {
        attackRequested = false;
        enemyCombatManager = null;
        cachedSelf = null;
        cachedTarget = null;
        startedTime = 0f;
    }

    private void SyncDebugBlackboard()
    {
        if (enemyCombatManager == null)
        {
            SetBool(IsCombatAttacking, false);
            SetBool(IsCombatCooldown, false);
            SetBool(IsCombatReloading, false);
            SetInt(CurrentAmmo, 0);
            SetInt(MagazineSize, 0);
            return;
        }

        SetBool(IsCombatAttacking, enemyCombatManager.IsAttacking);
        SetBool(IsCombatCooldown, enemyCombatManager.IsAttackCooldown);
        SetBool(IsCombatReloading, enemyCombatManager.IsReloading);
        SetInt(CurrentAmmo, enemyCombatManager.CurrentAmmo);
        SetInt(MagazineSize, enemyCombatManager.MagazineSize);
    }

    private void SetBool(BlackboardVariable<bool> variable, bool value)
    {
        if (variable != null)
        {
            variable.Value = value;
        }
    }

    private void SetInt(BlackboardVariable<int> variable, int value)
    {
        if (variable != null)
        {
            variable.Value = value;
        }
    }
}

