using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;


[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Sync Config From Self",
    story: "[Self] updates config",
    category: "Action/AI",
    id: "d3a8d1a061ab2178a99b5a4550642ecb")]
public partial class SyncConfigFromSelfAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> SharedSelf;

    [SerializeReference] public BlackboardVariable<float> AttackRange;
    [SerializeReference] public BlackboardVariable<float> DetectRadius;
    [SerializeReference] public BlackboardVariable<float> ChaseSpeed;
    [SerializeReference] public BlackboardVariable<float> PatrolSpeed;
    [SerializeReference] public BlackboardVariable<float> AttackCooldown;
    [SerializeReference] public BlackboardVariable<float> WaitAtPatrolPoint;
    [SerializeReference] public BlackboardVariable<float> InvestigateTime;
    [SerializeReference] public BlackboardVariable<string> ObstacleLayer;

    [SerializeReference] public BlackboardVariable<bool> IsConfigSynced;

    [Header("Combat State Output")]
    [SerializeReference] public BlackboardVariable<bool> IsRangedEnemy;
    [SerializeReference] public BlackboardVariable<bool> IsCombatAttacking;
    [SerializeReference] public BlackboardVariable<bool> IsCombatCooldown;
    [SerializeReference] public BlackboardVariable<bool> IsCombatReloading;
    [SerializeReference] public BlackboardVariable<int> CurrentAmmo;
    [SerializeReference] public BlackboardVariable<int> MagazineSize;
    [SerializeReference] public BlackboardVariable<bool> HasAmmo;
    [SerializeReference] public BlackboardVariable<bool> IsCombatReady;

    protected override Status OnUpdate()
    {

        //Debug.Log(
        //    $"[EnemyAI][SyncConfig][TICK] " +
        //    $"time={Time.time:F2}, " +
        //    $"self={(Self?.Value != null ? Self.Value.name : "NULL")}, " +
        //    $"sharedSelfBefore={(SharedSelf?.Value != null ? SharedSelf.Value.name : "NULL")}"
        //);

        if (Self == null)
        {
            Debug.LogWarning("[EnemyAI][SyncConfig][FAIL] Self variable is not assigned");

            if (IsConfigSynced != null)
                IsConfigSynced.Value = false;

            return Status.Failure;
        }

        if (Self.Value == null)
        {
            Debug.LogWarning("[EnemyAI][SyncConfig][FAIL] Self.Value is null");

            if (IsConfigSynced != null)
                IsConfigSynced.Value = false;

            return Status.Failure;
        }

        if (SharedSelf == null)
        {
            Debug.LogWarning("[EnemyAI][SyncConfig][FAIL] SharedSelf variable is not assigned");
            return Status.Failure;
        }

        SharedSelf.Value = Self.Value;

        //Debug.Log(
        //    $"[EnemyAI][SyncConfig][CACHE_SELF] " +
        //    $"sharedSelf={(SharedSelf.Value != null ? SharedSelf.Value.name : "NULL")}"
        //);

        EnemyBehaviorBridge bridge = Self.Value.GetComponent<EnemyBehaviorBridge>();

        if (bridge == null)
        {
            Debug.LogWarning($"[EnemyAI][SyncConfig][FAIL] Bridge is null | self={Self.Value.name}");

            if (IsConfigSynced != null)
                IsConfigSynced.Value = false;

            return Status.Failure;
        }

        if (!bridge.HasConfig)
        {
            Debug.LogWarning($"[EnemyAI][SyncConfig][FAIL] Config is missing | self={Self.Value.name}");

            if (IsConfigSynced != null)
                IsConfigSynced.Value = false;

            return Status.Failure;
        }

        EnemyAIConfig config = bridge.Config;

        AttackRange.Value = config.attackRange;
        DetectRadius.Value = config.detectRadius;
        ChaseSpeed.Value = config.chaseSpeed;
        PatrolSpeed.Value = config.patrolSpeed;
        AttackCooldown.Value = config.attackCooldown;
        WaitAtPatrolPoint.Value = config.waitAtPatrolPoint;
        InvestigateTime.Value = config.investigateTime;


        if (IsConfigSynced != null)
            IsConfigSynced.Value = true;

        //Debug.Log(
        //    $"[EnemyAI][SyncConfig][SUCCESS] " +
        //    $"self={Self.Value.name}, " +
        //    $"sharedSelf={(SharedSelf?.Value != null ? SharedSelf.Value.name : "NULL")}, " +
        //    $"attackRange={AttackRange.Value:F2}, " +
        //    $"detectRadius={DetectRadius.Value:F2}, " +
        //    $"chaseSpeed={ChaseSpeed.Value:F2}, " +
        //    $"patrolSpeed={PatrolSpeed.Value:F2}, " +
        //    $"attackCooldown={AttackCooldown.Value:F2}, " +
        //    $"waitAtPatrolPoint={WaitAtPatrolPoint.Value:F2}, " +
        //    $"investigateTime={InvestigateTime.Value:F2}"
        //);

        EnemyCombatManager combatManager = Self.Value.GetComponent<EnemyCombatManager>();
        if (combatManager != null)
        {
            bool isRanged = combatManager.IsRanged;
            bool isAttacking = combatManager.IsAttacking;
            bool isCooldown = combatManager.IsAttackCooldown;
            bool isReloading = combatManager.IsReloading;

            int currentAmmo = combatManager.CurrentAmmo;
            int magazineSize = combatManager.MagazineSize;

            // 근접 Enemy는 탄약 개념이 없으므로 HasAmmo를 true로 둡니다.
            bool hasAmmo = !isRanged || currentAmmo > 0;

            // 공격 대상, 거리, IDamageable 여부는 SensorTargetAction에서 검사합니다.
            // 여기서는 순수 전투 상태만 동기화합니다.
            bool isCombatReady =
                !isAttacking &&
                !isCooldown &&
                (!isRanged || (!isReloading && hasAmmo));

            SetBool(IsRangedEnemy, isRanged);
            SetBool(IsCombatAttacking, isAttacking);
            SetBool(IsCombatCooldown, isCooldown);
            SetBool(IsCombatReloading, isReloading);
            SetInt(CurrentAmmo, currentAmmo);
            SetInt(MagazineSize, magazineSize);
            SetBool(HasAmmo, hasAmmo);
            SetBool(IsCombatReady, isCombatReady);
        }
        else
        {
            SetBool(IsRangedEnemy, false);
            SetBool(IsCombatAttacking, false);
            SetBool(IsCombatCooldown, false);
            SetBool(IsCombatReloading, false);
            SetInt(CurrentAmmo, 0);
            SetInt(MagazineSize, 0);
            SetBool(HasAmmo, false);
            SetBool(IsCombatReady, false);
        }

        return Status.Success;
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

    private void SetFloat(BlackboardVariable<float> variable, float value)
    {
        if (variable != null)
        {
            variable.Value = value;
        }
    }
}

