using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Sensor Target",
    story: "[Self] Senses [Target] and updates",
    category: "Action/AI", id: "55fcb235dbb6e583f865a12c01c06517")]
public partial class SensorTargetAction : Action
{
    // Player tag 자동 탐색에 사용할 상수입니다.
    private const string PlayerTag = "Player";

    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;


    [Header("Sensor Output")]
    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;
    [SerializeReference] public BlackboardVariable<float> DistanceToTarget;
    [SerializeReference] public BlackboardVariable<float> LastAttackTime;
    [SerializeReference] public BlackboardVariable<float> AttackCooldown;
    [SerializeReference] public BlackboardVariable<float> ReloadTime;
    [SerializeReference] public BlackboardVariable<float> DetectRadius;
    [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> CanAttack;
    [SerializeReference] public BlackboardVariable<bool> CanAttackTarget;

    [Header("Combat State Output")]
    [SerializeReference] public BlackboardVariable<bool> IsRangedEnemy;
    [SerializeReference] public BlackboardVariable<bool> IsCombatAttacking;
    [SerializeReference] public BlackboardVariable<bool> IsCombatCooldown;
    [SerializeReference] public BlackboardVariable<bool> IsCombatReloading;
    [SerializeReference] public BlackboardVariable<int> CurrentAmmo;
    [SerializeReference] public BlackboardVariable<int> MagazineSize;
    [SerializeReference] public BlackboardVariable<bool> HasAmmo;
    [SerializeReference] public BlackboardVariable<bool> IsCombatReady;

    [Header("Decision Output")]
    [SerializeReference] public BlackboardVariable<bool> IsTargetInAttackRange;
    [SerializeReference] public BlackboardVariable<bool> CanChaseTarget;
    [SerializeReference] public BlackboardVariable<bool> ShouldInvestigate;
    [SerializeReference] public BlackboardVariable<bool> ShouldPatrol;
    [SerializeReference] public BlackboardVariable<Vector3> TargetPosition;

    [Header("Config Input")]
    [SerializeReference] public BlackboardVariable<float> AttackRange;

    private EnemyCombatManager enemyCombatManager;

    private float nextDecisionLogTime;
    private const float DecisionLogInterval = 0.25f;

    protected override Status OnStart()
    {
        CacheCombatManager();
        return Status.Running;
    }


    protected override Status OnUpdate()
    {
        EnemyAIDebugVisualizer debugVisualizer = Self?.Value != null
            ? Self.Value.GetComponent<EnemyAIDebugVisualizer>()
            : null;
        EnemyAIConsoleMonitor consoleMonitor = Self?.Value != null
            ? Self.Value.GetComponent<EnemyAIConsoleMonitor>()
            : null;

        TryBindTargetByTag();

        if (Self?.Value == null || Target?.Value == null)
        {
            SetTargetMissingState();
            return Status.Success;
        }

        CacheCombatManager();

        Transform self = Self.Value.transform;
        Transform target = Target.Value.transform;


        EnemyBehaviorBridge bridge = Self.Value.GetComponent<EnemyBehaviorBridge>();
        EnemyAIConfig config = bridge != null ? bridge.Config : null;

        float detectRadius = config != null && config.detectRadius > 0f
            ? config.detectRadius
            : 10f;

        float viewAngle = config != null && config.viewAngle > 0f
            ? config.viewAngle
            : 120f;

        float attackRange = GetAttackRange(config);

        LayerMask obstacleLayer = config != null
            ? config.obstacleLayer
            : ~0;

        Vector3 toTarget = target.position - self.position;
        Vector3 flatDirection = toTarget;
        flatDirection.y = 0f;

        float planarDistance = flatDirection.magnitude;

        SetFloat(DistanceToTarget, planarDistance);
        SetVector3(TargetPosition, target.position);

        bool inRadius = false;
        bool inFov = false;
        bool blocked = false;
        bool visible = false;

        // 1. 감지 반경 검사
        if (planarDistance <= detectRadius)
        {
            inRadius = true;

            // flatDirection이 거의 0이면 Vector3.Angle 계산이 의미 없으므로,
            // 이미 매우 가까운 대상으로 보고 시야각 검사를 통과시킵니다.
            if (flatDirection.sqrMagnitude <= 0.0001f)
            {
                inFov = true;
            }
            else
            {
                float angle = Vector3.Angle(self.forward, flatDirection.normalized);
                inFov = angle <= viewAngle * 0.5f;
            }

            // 2. 시야각 검사 통과 시 장애물 검사
            if (inFov)
            {
                Vector3 origin = self.position + Vector3.up * 1.5f;
                Vector3 targetPoint = target.position + Vector3.up * 1.0f;
                Vector3 direction = (targetPoint - origin).normalized;
                float rayDistance = Vector3.Distance(origin, targetPoint);

                blocked = Physics.Raycast(origin, direction, rayDistance, obstacleLayer);

                visible = !blocked;
            }
        }

        SetBool(CanSeeTarget, visible);

        if (visible)
        {
            SetVector3(LastKnownPosition, target.position);
            SetBool(HasLastKnownPosition, true);

            CombatAlarmManager.Instance?.ReportPlayerVisible(Self.Value, Target.Value);
        }

        bool hasLastKnown = HasLastKnownPosition != null && HasLastKnownPosition.Value;

        bool isInAttackRange =
            visible &&
            planarDistance <= attackRange;

        bool hasCombatManager = enemyCombatManager != null;

        bool isRangedEnemy = hasCombatManager && enemyCombatManager.IsRanged;
        bool isCombatAttacking = hasCombatManager && enemyCombatManager.IsAttacking;
        bool isCombatCooldown = hasCombatManager && enemyCombatManager.IsAttackCooldown;
        bool isCombatReloading = hasCombatManager && enemyCombatManager.IsReloading;

        int currentAmmo = hasCombatManager ? enemyCombatManager.CurrentAmmo : 0;
        int magazineSize = hasCombatManager ? enemyCombatManager.MagazineSize : 0;

        // 근접 Enemy는 탄약을 쓰지 않으므로 true.
        // 원거리 Enemy는 currentAmmo > 0 이어야 true.
        bool hasAmmo =
            hasCombatManager &&
            (!isRangedEnemy || currentAmmo > 0);

        // 순수 전투 상태 기준 공격 가능 여부.
        // 여기에는 거리, 시야, Target IDamageable 여부는 아직 포함하지 않습니다.
        bool combatReady =
            hasCombatManager &&
            !isCombatAttacking &&
            !isCombatCooldown &&
            (!isRangedEnemy || (!isCombatReloading && hasAmmo));

        // 실제 Target에게 공격 가능한지.
        // EnemyCombatManager.CanAttack()은 attackPoint, 탄약, 재장전, Pool, 거리, IDamageable까지 최종 검사합니다.
        bool canAttackByCombatManager = false;

        if (isInAttackRange && combatReady)
        {
            canAttackByCombatManager = enemyCombatManager.CanAttack(Target.Value);
        }

        bool canAttackTarget =
            isInAttackRange &&
            combatReady &&
            canAttackByCombatManager;

        bool canChaseTarget =
            inRadius &&
            inFov &&
            !blocked &&
            planarDistance > attackRange;

        bool shouldInvestigate =
            !visible &&
            hasLastKnown;

        bool shouldPatrol =
            !visible &&
            !hasLastKnown;

        SetBool(CanAttack, combatReady);
        SetBool(IsTargetInAttackRange, isInAttackRange);
        SetBool(CanAttackTarget, canAttackTarget);
        SetBool(CanChaseTarget, canChaseTarget);
        SetBool(ShouldInvestigate, shouldInvestigate);
        SetBool(ShouldPatrol, shouldPatrol);

        SetBool(IsRangedEnemy, isRangedEnemy);
        SetBool(IsCombatAttacking, isCombatAttacking);
        SetBool(IsCombatCooldown, isCombatCooldown);
        SetBool(IsCombatReloading, isCombatReloading);
        SetInt(CurrentAmmo, currentAmmo);
        SetInt(MagazineSize, magazineSize);
        SetBool(HasAmmo, hasAmmo);
        SetBool(IsCombatReady, combatReady);

        ReportDebug(
            detectRadius,
            viewAngle,
            attackRange,
            inRadius,
            inFov,
            blocked,
            visible,
            planarDistance,
            isInAttackRange,
            canAttackTarget,
            canChaseTarget,
            shouldInvestigate,
            shouldPatrol
        );

        return Status.Success;
    }

    private void CacheCombatManager()
    {
        if (Self?.Value == null)
        {
            enemyCombatManager = null;
            return;
        }

        if (enemyCombatManager == null)
        {
            enemyCombatManager = Self.Value.GetComponent<EnemyCombatManager>();
        }
    }


    private void TryBindTargetByTag()
    {
        if (Target == null || Target.Value != null)
        {
            return;
        }

        try
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag(PlayerTag);

            if (playerObject != null)
            {
                Target.Value = playerObject;
            }
        }
        catch (UnityException)
        {
            // Player 태그가 없는 프로젝트 상태에서도 BehaviorGraph 실행이 끊기지 않게 방어합니다.
        }
    }

    private float GetAttackRange(EnemyAIConfig config)
    {
        if (AttackRange != null && AttackRange.Value > 0f)
        {
            return AttackRange.Value;
        }

        if (config != null && config.attackRange > 0f)
        {
            return config.attackRange;
        }

        return 2f;
    }

    private void SetTargetMissingState()
    {
        bool hasLastKnown = HasLastKnownPosition != null && HasLastKnownPosition.Value;

        SetBool(CanSeeTarget, false);
        SetFloat(DistanceToTarget, 9999f);

        SetBool(CanAttack, false);
        SetBool(IsTargetInAttackRange, false);
        SetBool(CanAttackTarget, false);
        SetBool(CanChaseTarget, false);
        SetBool(ShouldInvestigate, hasLastKnown);
        SetBool(ShouldPatrol, !hasLastKnown);

        SetBool(IsRangedEnemy, false);
        SetBool(IsCombatAttacking, false);
        SetBool(IsCombatCooldown, false);
        SetBool(IsCombatReloading, false);
        SetInt(CurrentAmmo, 0);
        SetInt(MagazineSize, 0);
        SetBool(HasAmmo, false);
        SetBool(IsCombatReady, false);

        if (Self?.Value != null)
        {
            EnemyAIDebugVisualizer debugVisualizer = Self.Value.GetComponent<EnemyAIDebugVisualizer>();
            EnemyAIConsoleMonitor consoleMonitor = Self.Value.GetComponent<EnemyAIConsoleMonitor>();

            Vector3 lastKnown = LastKnownPosition != null ? LastKnownPosition.Value : Vector3.zero;

            if (debugVisualizer != null)
            {
                debugVisualizer.ReportSense(false, 9999f, hasLastKnown, lastKnown, Vector3.zero);
                debugVisualizer.ReportSenseHint(
                    hasLastKnown ? "Investigate" : "Patrol",
                    "Sense failed: target missing"
                );
            }

            if (consoleMonitor != null)
            {
                consoleMonitor.ReportFailure("SenseTargetAction", "Self or Target is null");
                consoleMonitor.ReportSenseEvaluation(
                    false,
                    9999f,
                    hasLastKnown,
                    hasLastKnown ? "Investigate" : "Patrol"
                );
            }
        }
    }

    private void ReportDebug(
        float detectRadius,
        float viewAngle,
        float attackRange,
        bool inRadius,
        bool inFov,
        bool blocked,
        bool visible,
        float planarDistance,
        bool isInAttackRange,
        bool canAttackTarget,
        bool canChaseTarget,
        bool shouldInvestigate,
        bool shouldPatrol)
    {
        if (Self?.Value == null || Target?.Value == null)
        {
            return;
        }

        EnemyAIDebugVisualizer debugVisualizer = Self.Value.GetComponent<EnemyAIDebugVisualizer>();
        EnemyAIConsoleMonitor consoleMonitor = Self.Value.GetComponent<EnemyAIConsoleMonitor>();

        bool hasLastKnown = HasLastKnownPosition != null && HasLastKnownPosition.Value;
        Vector3 lastKnown = LastKnownPosition != null ? LastKnownPosition.Value : Vector3.zero;
        Vector3 targetPosition = TargetPosition != null ? TargetPosition.Value : Vector3.zero;

        string suggestedBranch = GetSuggestedBranch(
            canAttackTarget,
            isInAttackRange,
            canChaseTarget,
            shouldInvestigate,
            shouldPatrol
        );

        if (debugVisualizer != null)
        {
            debugVisualizer.ReportSense(visible, planarDistance, hasLastKnown, lastKnown, targetPosition);
            debugVisualizer.ReportSenseHint(
                suggestedBranch,
                $"inRadius={inRadius}, inFov={inFov}, blocked={blocked}"
            );
        }

        if (consoleMonitor != null)
        {
            consoleMonitor.ReportSenseEvaluation(
                visible,
                planarDistance,
                hasLastKnown,
                suggestedBranch
            );
        }

        if (Time.time < nextDecisionLogTime)
        {
            return;
        }

        nextDecisionLogTime = Time.time + DecisionLogInterval;

        NavMeshAgent agent = Self.Value.GetComponent<NavMeshAgent>();

        string detail =
            $"self={Self.Value.name}, " +
            $"target={Target.Value.name}, " +
            $"inRadius={inRadius}, " +
            $"inFov={inFov}, " +
            $"blocked={blocked}, " +
            $"canSee={visible}, " +
            $"dist={planarDistance:F2}, " +
            $"detectRadius={detectRadius:F2}, " +
            $"viewAngle={viewAngle:F2}, " +
            $"attackRange={attackRange:F2}, " +
            $"hasLastKnown={hasLastKnown}, " +
            $"lastKnown={lastKnown}, " +
            $"inAttackRange={isInAttackRange}, " +
            $"canAttackTarget={canAttackTarget}, " +
            $"canChaseTarget={canChaseTarget}, " +
            $"shouldInvestigate={shouldInvestigate}, " +
            $"shouldPatrol={shouldPatrol}, " +
            $"combat.isAttacking={(enemyCombatManager != null && enemyCombatManager.IsAttacking)}, " +
            $"combat.isCooldown={(enemyCombatManager != null && enemyCombatManager.IsAttackCooldown)}, " +
            $"agent.isStopped={(agent != null && agent.isStopped)}, " +
            $"agent.hasPath={(agent != null && agent.hasPath)}, " +
            $"agent.pathPending={(agent != null && agent.pathPending)}, " +
            $"agent.remainingDistance={(agent != null ? agent.remainingDistance.ToString("F2") : "NULL")}, " +
            $"agent.velocity={(agent != null ? agent.velocity.magnitude.ToString("F2") : "NULL")}, " +
            $"combat.isRanged={(enemyCombatManager != null && enemyCombatManager.IsRanged)}, " +
            $"combat.isReloading={(enemyCombatManager != null && enemyCombatManager.IsReloading)}, " +
            $"combat.ammo={(enemyCombatManager != null ? enemyCombatManager.CurrentAmmo.ToString() : "NULL")}/" +
            $"{(enemyCombatManager != null ? enemyCombatManager.MagazineSize.ToString() : "NULL")}, " +
            $"combatReady={(CanAttack != null && CanAttack.Value)}, " +
            $"suggestedBranch={suggestedBranch}";

        if (consoleMonitor != null)
        {
            consoleMonitor.ReportDecisionFlags(detail);
        }
    }

    private string GetSuggestedBranch(
        bool canAttackTarget,
        bool isInAttackRange,
        bool canChaseTarget,
        bool shouldInvestigate,
        bool shouldPatrol)
    {
        if (canAttackTarget)
        {
            return "Attack";
        }

        if (isInAttackRange)
        {
            return "CombatIdle";
        }

        if (canChaseTarget)
        {
            return "Chase";
        }

        if (shouldInvestigate)
        {
            return "Investigate";
        }

        if (shouldPatrol)
        {
            return "Patrol";
        }

        return "None";
    }

    private void SetBool(BlackboardVariable<bool> variable, bool value)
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

    private void SetInt(BlackboardVariable<int> variable, int value)
    {
        if (variable != null)
        {
            variable.Value = value;
        }
    }
    private void SetVector3(BlackboardVariable<Vector3> variable, Vector3 value)
    {
        if (variable != null)
        {
            variable.Value = value;
        }
    }
}

