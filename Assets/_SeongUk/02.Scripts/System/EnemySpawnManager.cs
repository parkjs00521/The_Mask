using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
전체 흐름

1. Inspector에서 Enemy 프리팹 목록과 Enemy 스폰 포인트 목록을 등록합니다.
   - enemyPrefabs에는 Enemy_Melee, Enemy_Range 같은 적 프리팹을 넣습니다.
   - enemySpawnPoints에는 씬 안의 SpawnPoint Transform들을 넣습니다.

2. Awake에서 필수 참조와 설정값을 검사합니다.
   - 프리팹 목록이 비어 있으면 스폰 불가.
   - 스폰 포인트 목록이 비어 있으면 스폰 불가.
   - 스폰 주기 값이 너무 작거나 잘못된 경우 보정합니다.

3. Start에서 자동 스폰이 켜져 있으면 SpawnLoopRoutine 코루틴을 시작합니다.

4. SpawnLoopRoutine은 현재 스폰 주기(currentSpawnTime)만큼 기다린 뒤 적을 1마리 스폰합니다.

5. SpawnRandomSpawnPoint는 다음 과정을 수행합니다.
   - enemyPrefabs 목록에서 null이 아닌 프리팹을 랜덤 선택합니다.
   - enemySpawnPoints 목록에서 null이 아닌 스폰 포인트를 랜덤 선택합니다.
   - 선택된 스폰 포인트의 위치와 회전값으로 Enemy를 Instantiate합니다.

6. Enemy가 스폰되면 CombatAlarmManager.RaiseAlarmImmediately를 호출합니다.
   - source: 방금 스폰된 Enemy
   - target: Player
   - 이 호출로 전투 경보가 즉시 발생합니다.

7. 일정 스폰 수마다 스폰 주기를 감소시킵니다.
   - 예: spawnUpdateCount가 10이면 10마리 스폰될 때마다 주기 감소.
   - currentSpawnTime은 minSpawnTime보다 작아지지 않도록 제한합니다.

주의
- 스폰된 Enemy 프리팹에 EnemyCombatAlarmReceiver가 붙어 있어야 전투 경보를 정상 수신할 수 있습니다.
- 이미 전투 중인 상태에서 새 Enemy가 스폰되면 기존 경보 이벤트를 놓칠 수 있으므로,
  새로 스폰된 Enemy에게 현재 전투 경보를 직접 한 번 전달하는 보정 로직을 포함했습니다.
*/

public class EnemySpawnManager : MonoBehaviour
{
    [Header("Reference")]
    [Tooltip("스폰할 Enemy 프리팹 목록입니다. 예: Enemy_Melee, Enemy_Range")]
    [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();

    [Tooltip("Enemy가 생성될 위치 목록입니다. 씬에 빈 GameObject를 SpawnPoint로 배치한 뒤 등록합니다.")]
    [SerializeField] private List<Transform> enemySpawnPoints = new List<Transform>();

    [Tooltip("생성된 Enemy들을 정리해서 넣을 부모 Transform입니다. 비워두면 루트에 생성됩니다.")]
    [SerializeField] private Transform spawnedEnemyParent;

    [Tooltip("전투 경보의 Target으로 전달할 Player입니다. 비워두면 playerTag로 자동 탐색합니다.")]
    [SerializeField] private GameObject alarmTarget;

    [Tooltip("alarmTarget이 비어 있을 때 찾을 Player 태그입니다.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Spawn Settings")]
    [Tooltip("초기 스폰 주기입니다. 단위는 초입니다.")]
    [SerializeField] private float initSpawnTime = 5.0f;

    [Tooltip("몇 마리 스폰할 때마다 스폰 주기를 감소시킬지 설정합니다.")]
    [SerializeField] private int spawnUpdateCount = 10;

    [Tooltip("스폰 주기를 감소시킬 값입니다. 단위는 초입니다.")]
    [SerializeField] private float decreaseSpawnTime = 0.5f;

    [Tooltip("스폰 주기가 이 값보다 작아지지 않도록 제한합니다.")]
    [SerializeField] private float minSpawnTime = 1.0f;

    [Tooltip("Start 시점에 자동으로 스폰 루프를 시작할지 여부입니다.")]
    [SerializeField] private bool spawnOnStart = true;

    [Tooltip("Enemy가 스폰될 때 즉시 CombatAlarmManager로 전투 경보를 발생시킬지 여부입니다.")]
    [SerializeField] private bool raiseAlarmOnSpawn = true;

    [Tooltip("Enemy가 스폰될 때 자동 순찰 지점설정에 대한 변수입니다.")]
    [SerializeField] private int autoPatrolPointCount = 3;
    [SerializeField] private float autoPatrolPointSearchRadius = 25f;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLog = true;

    private Coroutine spawnCoroutine;

    // 현재 사용 중인 스폰 주기입니다.
    // initSpawnTime에서 시작하고, 일정 스폰 수마다 감소합니다.
    private float currentSpawnTime;

    // 지금까지 스폰한 Enemy 수입니다.
    // 이 값을 기준으로 spawnUpdateCount마다 스폰 주기를 줄입니다.
    private int totalSpawnCount;

    private void Awake()
    {
        // 초기 스폰 주기를 최소 스폰 주기보다 작지 않게 보정합니다.
        currentSpawnTime = Mathf.Max(initSpawnTime, minSpawnTime);

        // Inspector 설정값을 검사합니다.
        ValidateSettings();
    }

    private void Start()
    {
        // Player 참조가 Inspector에 없으면 태그로 한 번 찾아둡니다.
        ResolveAlarmTarget();

        if (spawnOnStart)
        {
            StartSpawning();
        }
    }

    private void OnDisable()
    {
        // 오브젝트가 비활성화되면 코루틴이 남아 있지 않도록 정리합니다.
        StopSpawning();
    }

    /// <summary>
    /// 외부에서 스폰 루프를 시작할 때 사용할 수 있는 API입니다.
    /// 예: 웨이브 시작 시 EnemySpawnManager.StartSpawning() 호출.
    /// </summary>
    public void StartSpawning()
    {
        if (!ValidateSettings())
            return;

        if (spawnCoroutine != null)
            return;

        spawnCoroutine = StartCoroutine(SpawnLoopRoutine());

        if (enableDebugLog)
        {
            Debug.Log($"[EnemySpawnManager][START] spawnTime={currentSpawnTime:F2}");
        }
    }

    /// <summary>
    /// 외부에서 스폰 루프를 중지할 때 사용할 수 있는 API입니다.
    /// 예: ResultScene 이동 전, 전투 종료 시 호출.
    /// </summary>
    public void StopSpawning()
    {
        if (spawnCoroutine == null)
            return;

        StopCoroutine(spawnCoroutine);
        spawnCoroutine = null;

        if (enableDebugLog)
        {
            Debug.Log("[EnemySpawnManager][STOP]");
        }
    }

    /// <summary>
    /// 현재 스폰 주기만큼 대기한 뒤 Enemy를 반복 스폰합니다.
    /// currentSpawnTime은 스폰 횟수에 따라 점점 감소할 수 있습니다.
    /// </summary>
    private IEnumerator SpawnLoopRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(currentSpawnTime);

            if (!CanSpawn())
            {
                continue;
            }

            SpawnRandomSpawnPoint();
        }
    }

    /// <summary>
    /// 랜덤 Enemy 프리팹과 랜덤 스폰 포인트를 선택해 Enemy를 생성합니다.
    /// 생성 후 즉시 전투 경보를 발생시키고, 필요하면 스폰 주기를 감소시킵니다.
    /// </summary>
    private GameObject SpawnRandomSpawnPoint()
    {
        if (!ValidateSettings())
            return null;

        // null이 아닌 Enemy 프리팹 중 하나를 랜덤 선택합니다.
        if (!TryGetRandomElement(enemyPrefabs, out GameObject enemyPrefab))
        {
            Debug.LogError("[EnemySpawnManager][SPAWN_FAIL] Valid enemy prefab not found.");
            return null;
        }

        // null이 아닌 스폰 포인트 중 하나를 랜덤 선택합니다.
        if (!TryGetRandomElement(enemySpawnPoints, out Transform spawnPoint))
        {
            Debug.LogError("[EnemySpawnManager][SPAWN_FAIL] Valid spawn point not found.");
            return null;
        }

        // 선택된 스폰 포인트의 위치와 회전값을 기준으로 Enemy를 생성합니다.
        GameObject spawnedEnemy = Instantiate(
            enemyPrefab,
            spawnPoint.position,
            spawnPoint.rotation,
            spawnedEnemyParent
        );

        totalSpawnCount++;

        if (enableDebugLog)
        {
            Debug.Log(
                $"[EnemySpawnManager][SPAWN] " +
                $"enemy={spawnedEnemy.name}, " +
                $"spawnPoint={spawnPoint.name}, " +
                $"totalSpawnCount={totalSpawnCount}, " +
                $"currentSpawnTime={currentSpawnTime:F2}"
            );
        }

        EnemyRuntimeManager.Instance?.RegisterEnemy(spawnedEnemy);

        AssignPatrolPointsToSpawnedEnemy(spawnedEnemy, spawnPoint.position);


        // Enemy가 스폰되면 즉시 전투 경보를 발생시킵니다.
        RaiseAlarmForSpawnedEnemy(spawnedEnemy);

        // 일정 스폰 수마다 스폰 주기를 감소시킵니다.
        TryDecreaseSpawnTime();

        return spawnedEnemy;
    }

    private void AssignPatrolPointsToSpawnedEnemy(GameObject spawnedEnemy, Vector3 spawnPosition)
    {
        if (spawnedEnemy == null)
            return;

        if (EnemyPatrolPointProvider.Instance == null)
            return;

        Transform[] patrolPoints = EnemyPatrolPointProvider.Instance.GetNearestPatrolPoints(
            spawnPosition,
            autoPatrolPointCount,
            autoPatrolPointSearchRadius
        );

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            Debug.LogWarning($"[EnemySpawnManager] No patrol points found near {spawnedEnemy.name}");
            return;
        }

        EnemyBehaviorBridge bridge = spawnedEnemy.GetComponent<EnemyBehaviorBridge>();

        if (bridge == null)
        {
            Debug.LogWarning($"[EnemySpawnManager] EnemyBehaviorBridge missing on {spawnedEnemy.name}");
            return;
        }

        bridge.SetPatrolPoints(patrolPoints);
    }

    /// <summary>
    /// 스폰된 Enemy를 source로, Player를 target으로 전달해 즉시 전투 경보를 발생시킵니다.
    /// </summary>
    private void RaiseAlarmForSpawnedEnemy(GameObject spawnedEnemy)
    {
        if (!raiseAlarmOnSpawn)
            return;

        if (spawnedEnemy == null)
            return;

        CombatAlarmManager alarmManager = CombatAlarmManager.Instance;

        if (alarmManager == null)
        {
            Debug.LogWarning("[EnemySpawnManager][ALARM_FAIL] CombatAlarmManager.Instance is null.");
            return;
        }

        GameObject target = ResolveAlarmTarget();

        if (target == null)
        {
            Debug.LogWarning("[EnemySpawnManager][ALARM_FAIL] Alarm target is null. Player를 찾을 수 없습니다.");
            return;
        }

        // 이미 전투 중이었다면 RaiseAlarmImmediately 내부의 RaiseAlarm()이 return될 수 있습니다.
        // 그러면 새로 스폰된 Enemy가 기존 경보 이벤트를 받지 못할 수 있으므로 상태를 미리 저장합니다.
        bool wasAlreadyInBattle = alarmManager.IsInBattle;

        // CombatAlarmManager에 즉시 경보 발생 요청.
        // source = 방금 스폰된 Enemy
        // target = Player
        alarmManager.RaiseAlarmImmediately(spawnedEnemy, target);

        // 전투가 이미 진행 중이던 상태에서 새 Enemy가 스폰된 경우,
        // 새 Enemy에게만 현재 전투 경보를 직접 전달합니다.
        if (wasAlreadyInBattle)
        {
            NotifySpawnedEnemyAboutCurrentAlarm(spawnedEnemy, target, alarmManager);
        }
    }

    /// <summary>
    /// 이미 전투 중일 때 새로 스폰된 Enemy가 기존 OnAlarmRaised 이벤트를 놓치는 문제를 보정합니다.
    /// Enemy 프리팹에 EnemyCombatAlarmReceiver가 있어야 동작합니다.
    /// </summary>
    private void NotifySpawnedEnemyAboutCurrentAlarm(
        GameObject spawnedEnemy,
        GameObject target,
        CombatAlarmManager alarmManager)
    {
        if (spawnedEnemy == null || target == null || alarmManager == null)
            return;

        EnemyCombatAlarmReceiver receiver =
            spawnedEnemy.GetComponentInChildren<EnemyCombatAlarmReceiver>();

        if (receiver == null)
        {
            if (enableDebugLog)
            {
                Debug.LogWarning(
                    $"[EnemySpawnManager][ALARM_RECEIVER_MISSING] " +
                    $"spawnedEnemy={spawnedEnemy.name}"
                );
            }

            return;
        }

        CombatAlarmContext context = new CombatAlarmContext(
            alarmManager.AlarmId,
            spawnedEnemy,
            target,
            target.transform.position,
            Time.time
        );

        receiver.ReceiveCombatAlarm(context);

        if (enableDebugLog)
        {
            Debug.Log(
                $"[EnemySpawnManager][ALARM_NOTIFY_SPAWNED] " +
                $"enemy={spawnedEnemy.name}, " +
                $"target={target.name}, " +
                $"lastKnown={target.transform.position}"
            );
        }
    }

    /// <summary>
    /// totalSpawnCount가 spawnUpdateCount의 배수일 때 currentSpawnTime을 감소시킵니다.
    /// 단, minSpawnTime보다 작아지지 않도록 제한합니다.
    /// </summary>
    private void TryDecreaseSpawnTime()
    {
        if (spawnUpdateCount <= 0)
            return;

        if (decreaseSpawnTime <= 0f)
            return;

        if (totalSpawnCount % spawnUpdateCount != 0)
            return;

        float beforeSpawnTime = currentSpawnTime;

        currentSpawnTime = Mathf.Max(
            minSpawnTime,
            currentSpawnTime - decreaseSpawnTime
        );

        if (enableDebugLog)
        {
            Debug.Log(
                $"[EnemySpawnManager][SPAWN_TIME_DECREASE] " +
                $"before={beforeSpawnTime:F2}, " +
                $"after={currentSpawnTime:F2}, " +
                $"totalSpawnCount={totalSpawnCount}"
            );
        }
    }

    /// <summary>
    /// Inspector에 alarmTarget이 없으면 playerTag를 사용해 Player를 찾습니다.
    /// Player 태그가 프로젝트에 없으면 UnityException이 발생할 수 있으므로 try-catch로 보호합니다.
    /// </summary>
    private GameObject ResolveAlarmTarget()
    {
        if (alarmTarget != null)
            return alarmTarget;

        if (string.IsNullOrWhiteSpace(playerTag))
            return null;

        try
        {
            alarmTarget = GameObject.FindGameObjectWithTag(playerTag);
        }
        catch (UnityException)
        {
            Debug.LogWarning(
                $"[EnemySpawnManager][TARGET_FIND_FAIL] " +
                $"Tag '{playerTag}' does not exist. Player 태그를 확인하세요."
            );
        }

        return alarmTarget;
    }

    /// <summary>
    /// List 안에서 null이 아닌 요소만 대상으로 랜덤 선택합니다.
    /// UnityEngine.Object는 Destroy된 오브젝트가 null처럼 동작하므로 UnityEngine.Object 제약을 사용합니다.
    /// </summary>
    private bool TryGetRandomElement<T>(IList<T> list, out T result)
        where T : UnityEngine.Object
    {
        result = null;

        if (list == null || list.Count <= 0)
            return false;

        int validCount = 0;

        // 먼저 null이 아닌 요소 개수를 셉니다.
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
            {
                validCount++;
            }
        }

        if (validCount <= 0)
            return false;

        // null이 아닌 요소들 중 몇 번째 요소를 뽑을지 결정합니다.
        int selectedValidIndex = Random.Range(0, validCount);

        // null이 아닌 요소만 세면서 selectedValidIndex에 해당하는 요소를 반환합니다.
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null)
                continue;

            if (selectedValidIndex == 0)
            {
                result = list[i];
                return true;
            }

            selectedValidIndex--;
        }

        return false;
    }

    /// <summary>
    /// Inspector 설정값을 검사합니다.
    /// 원본 코드의 Count < 0 검사는 List.Count가 음수가 될 수 없어서 의미가 없습니다.
    /// Count <= 0으로 검사해야 빈 리스트를 잡을 수 있습니다.
    /// </summary>
    private bool ValidateSettings()
    {
        bool isValid = true;

        if (enemyPrefabs == null || enemyPrefabs.Count <= 0)
        {
            Debug.LogError("[EnemySpawnManager] Enemy Prefabs list is null or empty.");
            isValid = false;
        }

        if (enemySpawnPoints == null || enemySpawnPoints.Count <= 0)
        {
            Debug.LogError("[EnemySpawnManager] Enemy Spawn Points list is null or empty.");
            isValid = false;
        }

        if (initSpawnTime <= 0f)
        {
            Debug.LogWarning("[EnemySpawnManager] initSpawnTime must be greater than 0. It will be clamped.");
            initSpawnTime = minSpawnTime;
        }

        if (minSpawnTime <= 0f)
        {
            Debug.LogWarning("[EnemySpawnManager] minSpawnTime must be greater than 0. It will be set to 0.1.");
            minSpawnTime = 0.1f;
        }

        if (currentSpawnTime < minSpawnTime)
        {
            currentSpawnTime = minSpawnTime;
        }

        if (spawnUpdateCount <= 0)
        {
            Debug.LogWarning("[EnemySpawnManager] spawnUpdateCount must be greater than 0. It will be set to 1.");
            spawnUpdateCount = 1;
        }

        if (decreaseSpawnTime < 0f)
        {
            Debug.LogWarning("[EnemySpawnManager] decreaseSpawnTime cannot be negative. It will be set to 0.");
            decreaseSpawnTime = 0f;
        }

        return isValid;
    }
    private bool CanSpawn()
    {
        if (EnemyRuntimeManager.Instance == null)
            return true;

        return EnemyRuntimeManager.Instance.CanSpawnEnemy;
    }
}
