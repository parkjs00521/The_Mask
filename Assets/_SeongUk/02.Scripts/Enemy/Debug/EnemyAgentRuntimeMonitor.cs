using UnityEngine;
using UnityEngine.AI;

public class EnemyAgentRuntimeMonitor : MonoBehaviour
{
    [SerializeField] private float logInterval = 0.5f;

    private NavMeshAgent agent;
    private EnemyCombatManager combatManager;
    private float nextLogTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        combatManager = GetComponent<EnemyCombatManager>();
    }

    private void Update()
    {
        if (Time.time < nextLogTime)
        {
            return;
        }

        nextLogTime = Time.time + logInterval;

        if (agent == null)
        {
            Debug.LogWarning("[EnemyAgentMonitor] Agent is null.");
            return;
        }

        Debug.Log(
            $"[EnemyAgentMonitor] " +
            $"time={Time.time:F2}, " +
            $"pos={transform.position}, " +
            $"isOnNavMesh={agent.isOnNavMesh}, " +
            $"isStopped={agent.isStopped}, " +
            $"speed={agent.speed:F2}, " +
            $"velocity={agent.velocity.magnitude:F2}, " +
            $"desiredVelocity={agent.desiredVelocity.magnitude:F2}, " +
            $"hasPath={agent.hasPath}, " +
            $"pathPending={agent.pathPending}, " +
            $"remainingDistance={agent.remainingDistance:F2}, " +
            $"destination={agent.destination}, " +
            $"isAttacking={(combatManager != null && combatManager.IsAttacking)}, " +
            $"isCooldown={(combatManager != null && combatManager.IsAttackCooldown)}"
        );
    }
}
