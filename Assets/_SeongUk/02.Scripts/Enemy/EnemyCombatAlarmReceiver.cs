using UnityEngine;

public class EnemyCombatAlarmReceiver : MonoBehaviour
{
    [Header("Runtime Alarm Data")]
    [SerializeField] private bool hasExternalAlarm;
    [SerializeField] private Vector3 alarmLastKnownPosition;
    [SerializeField] private GameObject alarmTarget;
    [SerializeField] private int receivedAlarmId = -1;

    private int consumedAlarmId = -1;

    public bool HasExternalAlarm => hasExternalAlarm;
    public Vector3 AlarmLastKnownPosition => alarmLastKnownPosition;
    public GameObject AlarmTarget => alarmTarget;
    public int ReceivedAlarmId => receivedAlarmId;

    private void OnEnable()
    {
        if (CombatAlarmManager.Instance != null)
        {
            CombatAlarmManager.Instance.OnAlarmRaised += ReceiveCombatAlarm;

            // 이미 경보가 울린 뒤 스폰된 Enemy도 현재 경보 상태를 받을 수 있게 처리.
            if (CombatAlarmManager.Instance.IsInBattle)
            {
                ReceiveCombatAlarm(
                    new CombatAlarmContext(
                        CombatAlarmManager.Instance.AlarmId,
                        null,
                        CombatAlarmManager.Instance.CurrentAlarmTarget,
                        CombatAlarmManager.Instance.LatestKnownPosition,
                        Time.time
                    )
                );
            }
        }
    }

    private void OnDisable()
    {
        if (CombatAlarmManager.Instance != null)
        {
            CombatAlarmManager.Instance.OnAlarmRaised -= ReceiveCombatAlarm;
        }
    }

    public void ReceiveCombatAlarm(CombatAlarmContext context)
    {
        if (context.Target == gameObject)
            return;

        hasExternalAlarm = true;
        alarmTarget = context.Target;
        alarmLastKnownPosition = context.LastKnownPosition;
        receivedAlarmId = context.AlarmId;

        EnemyAIConsoleMonitor.LogCombat(
            gameObject,
            "AlarmReceived",
            $"self={name}, " +
            $"alarmId={receivedAlarmId}, " +
            $"target={(alarmTarget != null ? alarmTarget.name : "null")}, " +
            $"lastKnown={alarmLastKnownPosition}",
            true
        );

    }

    /// <summary>
    /// BehaviorGraph Action에서 한 번만 소비하기 위한 메서드입니다.
    /// 같은 AlarmId를 매 프레임 반복 적용하지 않게 막습니다.
    /// </summary>
    public bool TryConsumeLatestAlarm(
        out Vector3 lastKnownPosition,
        out GameObject target)
    {
        lastKnownPosition = alarmLastKnownPosition;
        target = alarmTarget;

        if (!hasExternalAlarm)
            return false;

        if (receivedAlarmId == consumedAlarmId)
            return false;

        consumedAlarmId = receivedAlarmId;
        return true;
    }
}
