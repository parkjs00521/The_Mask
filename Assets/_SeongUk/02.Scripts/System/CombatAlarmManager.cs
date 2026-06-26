using System;
using System.Collections;
using UnityEngine;

/*
- 필드에 있는 Enemy, cctv 등에 시야에 걸리거나 공격을 받았을 시 일정 시간동안 발각 유지시 필드에 모든 Enemy가 LastKnownPosition으로
Investigate

- 필드 : 알람 이벤트, 전투 상태 확인용 불리언, 전투 돌입 지연시간 코루틴
지연시간, 
 */
public class CombatAlarmManager : MonoBehaviour
{
    public static CombatAlarmManager Instance { get; private set; }

    [Header("Alarm Settings")]
    [SerializeField] private float combatDelayTime = 2.0f;

    [Tooltip("Sensor가 매 프레임이 아니라 0.1~0.2초마다 보고할 수 있으므로 약간의 유예 시간을 둡니다.")]
    [SerializeField] private float sightReportGraceTime = 0.35f;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLog = true;

    private bool isInBattle;
    private Coroutine combatDelayCoroutine;

    private GameObject currentAlarmSource;
    private GameObject currentAlarmTarget;
    private Vector3 latestKnownPosition;

    private float firstDetectedTime;
    private float lastDetectedReportTime;

    private int alarmId;

    public bool IsInBattle => isInBattle;
    public int AlarmId => alarmId;
    public Vector3 LatestKnownPosition => latestKnownPosition;
    public GameObject CurrentAlarmTarget => currentAlarmTarget;

    public event Action<CombatAlarmContext> OnAlarmRaised;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Enemy, CCTV, SensorTargetAction 등에서 Player가 보이는 동안 반복 호출합니다.
    /// combatDelayTime 동안 호출이 유지되면 전투 경보가 확정됩니다.
    /// </summary>
    public void ReportPlayerVisible(GameObject source, GameObject target)
    {
        if (isInBattle)
        {
            // 이미 전투 상태라면 최신 위치만 갱신할 수 있습니다.
            if (target != null)
            {
                latestKnownPosition = target.transform.position;
                currentAlarmTarget = target;
            }

            return;
        }

        if (target == null)
            return;

        currentAlarmSource = source;
        currentAlarmTarget = target;
        latestKnownPosition = target.transform.position;
        lastDetectedReportTime = Time.time;

        if (combatDelayCoroutine == null)
        {
            firstDetectedTime = Time.time;
            combatDelayCoroutine = StartCoroutine(CombatDelayRoutine());

            if (enableDebugLog)
            {
                GameObject logOwner = ResolveLogOwner(source, target);

                EnemyAIConsoleMonitor.LogCombat(
                    logOwner,
                    "SuspicionStart",
                    $"source={(source != null ? source.name : "null")}, " +
                    $"target={target.name}, " +
                    $"delay={combatDelayTime:F2}",
                    true
                );
            }
        }
    }


    /// <summary>
    /// 명시적으로 경보를 즉시 발생시키고 싶을 때 사용합니다.
    /// 예: 플레이어 총성, CCTV 즉시 발각, 스크립트 이벤트.
    /// </summary>
    public void RaiseAlarmImmediately(GameObject source, GameObject target)
    {
        if (target == null)
            return;

        if (combatDelayCoroutine != null)
        {
            StopCoroutine(combatDelayCoroutine);
            combatDelayCoroutine = null;
        }

        currentAlarmSource = source;
        currentAlarmTarget = target;
        latestKnownPosition = target.transform.position;

        firstDetectedTime = Time.time;
        lastDetectedReportTime = Time.time;

        RaiseAlarmInternal();
        // RaiseAlarm();
    }

    private void RaiseAlarmInternal()
    {
        isInBattle = true;
        combatDelayCoroutine = null;

        // 중요:
        // 새 AlarmId를 발급해야 기존 Enemy들도 같은 알람이 아니라
        // 새로운 LastKnownPosition 알람으로 다시 소비할 수 있습니다.
        alarmId++;

        CombatAlarmContext context = new CombatAlarmContext(
            alarmId,
            currentAlarmSource,
            currentAlarmTarget,
            latestKnownPosition,
            Time.time
        );

        BroadcastAlarm(context);
    }

    private void BroadcastAlarm(CombatAlarmContext context)
    {
        // 기존 이벤트를 다른 시스템이 쓰고 있을 수 있으므로 유지합니다.
        // 단, EnemyCombatAlarmReceiver가 이벤트도 구독하고 RuntimeManager로도 받으면
        // 같은 AlarmId를 두 번 받을 수 있습니다.
        // 기능상 문제는 작지만 로그가 중복될 수 있습니다.
        OnAlarmRaised?.Invoke(context);

        if (EnemyRuntimeManager.Instance != null)
        {
            int count = EnemyRuntimeManager.Instance.BroadcastCombatAlarm(context);

            if (enableDebugLog)
            {
                Debug.Log(
                    $"[CombatAlarmManager] Runtime alarm broadcast. " +
                    $"alarmId={context.AlarmId}, " +
                    $"target={context.Target?.name}, " +
                    $"position={context.LastKnownPosition}, " +
                    $"receiverCount={count}"
                );
            }

            return;
        }

        // RuntimeManager가 없는 테스트 씬용 fallback
        EnemyCombatAlarmReceiver[] receivers =
            FindObjectsByType<EnemyCombatAlarmReceiver>(FindObjectsSortMode.None);

        foreach (EnemyCombatAlarmReceiver receiver in receivers)
        {
            if (receiver == null)
                continue;

            receiver.ReceiveCombatAlarm(context);
        }
    }

private IEnumerator CombatDelayRoutine()
    {
        while (true)
        {
            if (currentAlarmTarget == null)
            {
                CancelSuspicion("[TARGET_NULL]");
                yield break;
            }

            // Player의 현재 위치를 계속 최신화합니다.
            latestKnownPosition = currentAlarmTarget.transform.position;

            float visibleDuration = Time.time - firstDetectedTime;
            float timeSinceLastReport = Time.time - lastDetectedReportTime;

            // Sensor가 일정 시간 이상 보고하지 않으면 시야에서 벗어난 것으로 보고 취소합니다.
            if (timeSinceLastReport > sightReportGraceTime)
            {
                CancelSuspicion("[LOST_SIGHT]");
                yield break;
            }

            if (visibleDuration >= combatDelayTime)
            {
                RaiseAlarm();
                yield break;
            }

            yield return null;
        }
    }

    private void RaiseAlarm()
    {
        if (isInBattle)
            return;

        isInBattle = true;
        combatDelayCoroutine = null;
        alarmId++;

        CombatAlarmContext context = new CombatAlarmContext(
            alarmId,
            currentAlarmSource,
            currentAlarmTarget,
            latestKnownPosition,
            Time.time
        );

        if (enableDebugLog)
        {
            Debug.Log(
                $"[CombatAlarm][RAISED] " +
                $"alarmId={context.AlarmId}, " +
                $"source={(context.Source != null ? context.Source.name : "null")}, " +
                $"target={(context.Target != null ? context.Target.name : "null")}, " +
                $"lastKnown={context.LastKnownPosition}"
            );
        }

        // 이벤트 구독 방식.
        OnAlarmRaised?.Invoke(context);

        // 필드에 이미 존재하는 모든 Enemy에게 직접 전달.
        // Unity 2022+ / Unity 6 기준.
        EnemyCombatAlarmReceiver[] receivers =
            FindObjectsByType<EnemyCombatAlarmReceiver>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

        foreach (EnemyCombatAlarmReceiver receiver in receivers)
        {
            if (receiver == null)
                continue;

            receiver.ReceiveCombatAlarm(context);
        }
    }

    private void CancelSuspicion(string reason)
    {
        if (enableDebugLog)
        {
            GameObject logOwner = ResolveLogOwner(currentAlarmSource, currentAlarmTarget);

            EnemyAIConsoleMonitor.LogCombat(
                logOwner,
                "SuspicionCancel",
                $"reason={reason}, " +
                $"source={(currentAlarmSource != null ? currentAlarmSource.name : "null")}, " +
                $"target={(currentAlarmTarget != null ? currentAlarmTarget.name : "null")}",
                true
            );
        }

        combatDelayCoroutine = null;
        currentAlarmSource = null;
        currentAlarmTarget = null;
        firstDetectedTime = 0f;
        lastDetectedReportTime = 0f;
    }

    private GameObject ResolveLogOwner(GameObject source, GameObject target)
    {
        if (source != null)
            return source;

        if (target != null)
            return target;

        return gameObject;
    }
}

public readonly struct CombatAlarmContext
{
    public readonly int AlarmId;
    public readonly GameObject Source;
    public readonly GameObject Target;
    public readonly Vector3 LastKnownPosition;
    public readonly float AlarmTime;

    public CombatAlarmContext(
        int alarmId,
        GameObject source,
        GameObject target,
        Vector3 lastKnownPosition,
        float alarmTime)
    {
        AlarmId = alarmId;
        Source = source;
        Target = target;
        LastKnownPosition = lastKnownPosition;
        AlarmTime = alarmTime;
    }
}
