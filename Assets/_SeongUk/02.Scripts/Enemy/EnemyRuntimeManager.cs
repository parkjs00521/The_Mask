using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyRuntimeManager : MonoBehaviour
{
    public static EnemyRuntimeManager Instance { get; private set; }

    [Header("Enemy Count Limit")]
    [SerializeField] private int initialMaxEnemyCount = 8;
    [SerializeField] private int absoluteMaxEnemyCount = 25;

    [Header("Time Scaling")]
    [SerializeField] private bool increaseLimitOverTime = true;
    [SerializeField] private float increaseInterval = 60f;
    [SerializeField] private int increaseAmount = 2;

    private readonly HashSet<GameObject> aliveEnemies = new();

    public int CurrentMaxEnemyCount { get; private set; }
    public int AliveEnemyCount => aliveEnemies.Count;

    public bool CanSpawnEnemy => AliveEnemyCount < CurrentMaxEnemyCount;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CurrentMaxEnemyCount = initialMaxEnemyCount;
    }

    private void Start()
    {
        RegisterPrePlacedEnemies();

        if (increaseLimitOverTime)
        {
            StartCoroutine(IncreaseLimitRoutine());
        }
    }

    private void RegisterPrePlacedEnemies()
    {
        EnemyRuntimeHandle[] enemies = FindObjectsByType<EnemyRuntimeHandle>(FindObjectsSortMode.None);

        foreach (EnemyRuntimeHandle enemy in enemies)
        {
            RegisterEnemy(enemy.gameObject);
        }
    }

    public void RegisterEnemy(GameObject enemy)
    {
        if (enemy == null)
            return;

        aliveEnemies.Add(enemy);
    }

    public void UnregisterEnemy(GameObject enemy)
    {
        if (enemy == null)
            return;

        aliveEnemies.Remove(enemy);
    }

    private IEnumerator IncreaseLimitRoutine()
    {
        while (CurrentMaxEnemyCount < absoluteMaxEnemyCount)
        {
            yield return new WaitForSeconds(increaseInterval);

            CurrentMaxEnemyCount = Mathf.Min(
                CurrentMaxEnemyCount + increaseAmount,
                absoluteMaxEnemyCount
            );
        }
    }
    public int BroadcastCombatAlarm(CombatAlarmContext context)
    {
        // HashSet에 있는 원소들중 괄호 안의 조건문에 해당하는 원소들을 제거
        aliveEnemies.RemoveWhere(enemy => enemy == null);

        int notifiedCount = 0;

        foreach (GameObject enemy in aliveEnemies)
        {
            if (enemy == null)
                continue;

            if (!enemy.activeInHierarchy)
                continue;

            EnemyCombatAlarmReceiver receiver =
                enemy.GetComponentInChildren<EnemyCombatAlarmReceiver>(true);

            if (receiver == null)
                continue;

            receiver.ReceiveCombatAlarm(context);
            notifiedCount++;
        }

        return notifiedCount;
    }

}
