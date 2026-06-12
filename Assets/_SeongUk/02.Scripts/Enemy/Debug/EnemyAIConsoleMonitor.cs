using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAIConsoleMonitor : MonoBehaviour
{
    [Header("Console Monitor")]
    [SerializeField] private bool enableLogs = true;
    [SerializeField] private bool verboseLogs = true;

    [Header("Channels")]
    [SerializeField] private bool logHeartbeat = true;
    [SerializeField] private bool logSense = true;
    [SerializeField] private bool logDecision = true;
    [SerializeField] private bool logActions = true;
    [SerializeField] private bool logAgent = true;
    [SerializeField] private bool logCombat = true;
    
    [Header("Throttle")]
    [SerializeField] private float throttleSeconds = 0.3f;
    [SerializeField] private float heartbeatInterval = 1.0f;
    [SerializeField] private bool throttleImportantLogs = true;

    private readonly Dictionary<string, float> lastLogTimeByKey = new Dictionary<string, float>();

    private float lastHeartbeatTime;
    private string lastBranch = "Unknown";
    private string lastReason = "None";

    private EnemyBehaviorBridge bridge;
    private NavMeshAgent navMeshAgent;
    private Animator animator;
    private BehaviorGraphAgent graphAgent;
    private EnemyAIDebugVisualizer visualizer;

    private void Awake()
    {
        bridge = GetComponent<EnemyBehaviorBridge>();
        navMeshAgent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        graphAgent = GetComponent<BehaviorGraphAgent>();
        visualizer = GetComponent<EnemyAIDebugVisualizer>();

        if (!enableLogs)
            return;

        // 초기 구성 누락을 바로 확인할 수 있도록 시작 시점 진단 로그를 출력한다.
        if (graphAgent == null)
            Debug.LogError($"[EnemyAI][{name}] BehaviorGraphAgent missing.");
        if (bridge == null)
            Debug.LogError($"[EnemyAI][{name}] EnemyBehaviorBridge missing.");
        if (navMeshAgent == null)
            Debug.LogError($"[EnemyAI][{name}] NavMeshAgent missing.");
        if (animator == null)
            Debug.LogError($"[EnemyAI][{name}] Animator missing.");
    }

    private void Start()
    {
        if (!enableLogs)
        {
            return;
        }

        int patrolCount = bridge != null && bridge.PatrolPoints != null ? bridge.PatrolPoints.Length : 0;
        bool hasConfig = bridge != null && bridge.HasConfig;

        Log(
            LogType.Log,
            "START",
            "Monitor",
            $"graph={graphAgent != null} config={hasConfig} patrolCount={patrolCount}",
            true
        );
    }

    private void Update()
    {
        if (!enableLogs || !logHeartbeat)
            return;

        if (Time.time - lastHeartbeatTime < heartbeatInterval)
            return;

        lastHeartbeatTime = Time.time;

        float speed = navMeshAgent != null ? navMeshAgent.speed : -1f;
        bool stopped = navMeshAgent != null && navMeshAgent.isStopped;
        bool hasPath = navMeshAgent != null && navMeshAgent.hasPath;

        Log(
            LogType.Log,
            "HEARTBEAT",
            "Heartbeat",
            $"branch={lastBranch} reason={lastReason} speed={speed:F2} stopped={stopped} hasPath={hasPath}",
            false
        );
    }

    // ----------------------------------------------------------------------
    // Static wrappers
    // ----------------------------------------------------------------------
    public static void LogAction(GameObject owner, string actionName, string detail, bool important = false)
    {
        EnemyAIConsoleMonitor monitor = Resolve(owner);

        if (monitor != null)
        {
            monitor.ReportAction(actionName, detail, important);
            return;
        }

        Debug.Log($"[EnemyAI][{GetOwnerName(owner)}] {actionName} | {detail}");
    }

    public static void LogFailure(GameObject owner, string actionName, string reason)
    {
        EnemyAIConsoleMonitor monitor = Resolve(owner);

        if (monitor != null)
        {
            monitor.ReportFailure(actionName, reason);
            return;
        }

        Debug.LogWarning($"[EnemyAI][{GetOwnerName(owner)}] {actionName} FAILED | {reason}");
    }

    public static void LogBranch(GameObject owner, string branch, string reason)
    {
        EnemyAIConsoleMonitor monitor = Resolve(owner);

        if (monitor != null)
        {
            monitor.ReportBranch(branch, reason);
            return;
        }

        Debug.Log($"[EnemyAI][{GetOwnerName(owner)}] Branch -> {branch} | {reason}");
    }

    public static void LogFallbackReached(
        GameObject owner,
        bool canSeeTarget,
        float distanceToTarget,
        bool hasLastKnownPosition,
        bool isTargetInAttackRange,
        bool canAttackTarget,
        bool canChaseTarget,
        bool shouldInvestigate,
        bool shouldPatrol)
    {
        EnemyAIConsoleMonitor monitor = Resolve(owner);

        string detail =
            $"canSee={canSeeTarget}, " +
            $"dist={distanceToTarget:F2}, " +
            $"hasLastKnown={hasLastKnownPosition}, " +
            $"inAttackRange={isTargetInAttackRange}, " +
            $"canAttackTarget={canAttackTarget}, " +
            $"canChaseTarget={canChaseTarget}, " +
            $"shouldInvestigate={shouldInvestigate}, " +
            $"shouldPatrol={shouldPatrol}";

        if (monitor != null)
        {
            monitor.ReportFallbackReached(detail);
            return;
        }

        Debug.LogWarning($"[EnemyAI][{GetOwnerName(owner)}] Decision FallbackReached | {detail}");
    }

    public static void LogAgentState(GameObject owner, string actionName, NavMeshAgent agent, string extra = "")
    {
        EnemyAIConsoleMonitor monitor = Resolve(owner);

        if (agent == null)
        {
            LogFailure(owner, actionName, "NavMeshAgent is null");
            return;
        }

        string detail =
            $"isOnNavMesh={agent.isOnNavMesh}, " +
            $"isStopped={agent.isStopped}, " +
            $"speed={agent.speed:F2}, " +
            $"velocity={agent.velocity.magnitude:F2}, " +
            $"hasPath={agent.hasPath}, " +
            $"pathPending={agent.pathPending}, " +
            $"remainingDistance={agent.remainingDistance:F2}, " +
            $"destination={agent.destination}";

        if (!string.IsNullOrWhiteSpace(extra))
        {
            detail += $", {extra}";
        }

        if (monitor != null)
        {
            monitor.ReportAgent(actionName, detail);
            return;
        }

        Debug.Log($"[EnemyAI][{GetOwnerName(owner)}] {actionName} Agent | {detail}");
    }

    private static EnemyAIConsoleMonitor Resolve(GameObject owner)
    {
        if (owner == null)
            return null;

        owner.TryGetComponent(out EnemyAIConsoleMonitor monitor);
        return monitor;
    }

    private static string GetOwnerName(GameObject owner)
    {
        return owner != null ? owner.name : "Unknown";
    }

    // ----------------------------------------------------------------------
    // Instance report methods
    // ----------------------------------------------------------------------

    public void ReportAction(string actionName, string detail, bool important = false)
    {
        if (!enableLogs || !logActions)
            return;

        if (!important && !verboseLogs)
            return;

        Log(LogType.Log, $"ACTION:{actionName}:{detail}", actionName, detail, important);
    }

    public void ReportFailure(string actionName, string reason)
    {
        if (!enableLogs)
            return;

        Log(LogType.Warning, $"FAIL:{actionName}:{reason}", $"{actionName} FAILED", reason, true);
    }

    public void ReportBranch(string branch, string reason)
    {
        if (!enableLogs)
            return;

        lastBranch = branch;
        lastReason = reason;

        if (visualizer != null)
        {
            visualizer.ReportBranch(branch, reason);
        }

        Log(LogType.Log, $"BRANCH:{branch}:{reason}", $"Branch -> {branch}", reason, true);
    }

    public void ReportSenseEvaluation(bool visible, float distance, bool hasLastKnownPosition, string suggestedBranch)
    {
        if (!enableLogs || !logSense)
            return;

        string detail =
            $"visible={visible} " +
            $"distance={distance:F2} " +
            $"hasLastKnown={hasLastKnownPosition} " +
            $"suggested={suggestedBranch}";

        Log(LogType.Log, $"SENSE:{detail}", "SenseEval", detail, false);
    }

    public void ReportSenseBreakdown(
        bool visible,
        float planarDistance,
        float detectRadius,
        float attackRange,
        bool inRadius,
        bool inFov,
        bool blocked,
        bool hasLastKnownPosition,
        string suggestedBranch)
    {
        if (!enableLogs || !verboseLogs || !logSense)
            return;

        string reason;

        if (visible)
            reason = planarDistance <= attackRange ? "attack-window" : "chase-window";
        else if (!inRadius)
            reason = "out-of-radius";
        else if (!inFov)
            reason = "out-of-fov";
        else if (blocked)
            reason = "los-blocked";
        else
            reason = "unknown";

        string detail =
            $"visible={visible} " +
            $"planar={planarDistance:F2} " +
            $"detect={detectRadius:F2} " +
            $"attack={attackRange:F2} " +
            $"inRadius={inRadius} " +
            $"inFov={inFov} " +
            $"blocked={blocked} " +
            $"hasLastKnown={hasLastKnownPosition} " +
            $"suggested={suggestedBranch} " +
            $"reason={reason}";

        Log(LogType.Log, $"SENSE_BREAKDOWN:{detail}", "SenseBreakdown", detail, false);
    }

    public void ReportDecisionFlags(string detail)
    {
        if (!enableLogs || !verboseLogs || !logDecision)
            return;

        Log(LogType.Log, $"DECISION:{detail}", "DecisionFlags", detail, false);
    }

    public void ReportFallbackReached(string detail)
    {
        if (!enableLogs || !logDecision)
            return;

        Log(LogType.Warning, $"FALLBACK:{detail}", "Decision FallbackReached", detail, true);
    }

    public void ReportAgent(string actionName, string detail)
    {
        if (!enableLogs || !verboseLogs || !logAgent)
            return;

        Log(LogType.Log, $"AGENT:{actionName}:{detail}", $"{actionName} Agent", detail, false);
    }

    public void ReportCombat(string phase, string detail, bool important = false)
    {
        if (!enableLogs || !logCombat)
            return;

        if (!important && !verboseLogs)
            return;

        Log(LogType.Log, $"COMBAT:{phase}:{detail}", $"Combat {phase}", detail, important);
    }

    // ----------------------------------------------------------------------

    private void Log(LogType type, string key, string title, string detail, bool important)
    {
        if (!ShouldLog(key, important))
            return;

        string message = $"[EnemyAI][{name}] {title} | {detail}";

        switch (type)
        {
            case LogType.Warning:
                Debug.LogWarning(message);
                break;

            case LogType.Error:
            case LogType.Exception:
                Debug.LogError(message);
                break;

            default:
                Debug.Log(message);
                break;
        }
    }

    private void LogError(string title, string detail)
    {
        Log(LogType.Error, $"ERROR:{title}:{detail}", title, detail, true);
    }

    private bool ShouldLog(string key, bool important)
    {
        if (important && !throttleImportantLogs)
            return true;

        if (!lastLogTimeByKey.TryGetValue(key, out float lastTime))
        {
            lastLogTimeByKey[key] = Time.time;
            return true;
        }

        if (Time.time - lastTime < throttleSeconds)
            return false;

        lastLogTimeByKey[key] = Time.time;
        return true;
    }
    public static void LogCombat(GameObject owner, string phase, string detail, bool important = false)
    {
        EnemyAIConsoleMonitor monitor = Resolve(owner);

        if (monitor != null)
        {
            monitor.ReportCombat(phase, detail, important);
            return;
        }

        Debug.Log($"[EnemyAI][{GetOwnerName(owner)}] Combat {phase} | {detail}");
    }
}
