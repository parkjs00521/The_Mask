using UnityEngine;
using System.Collections;
using System;

public class EnemyStatus : MonoBehaviour, IDamageable
{
    [Header("Scriptable Object Asset")]
    [SerializeField] private EnemyData enemyData;
    public EnemyData EnemyData => enemyData;

    [Header("Runtime Data")]
    [SerializeField] private int currentHp;
    [SerializeField] private int currentBullet;

    [Header("Combat Alarm")]
    [SerializeField] private bool raiseAlarmOnDamaged = true;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float damageAlarmCooldown = 0.2f;

    private float nextDamageAlarmTime;
    private GameObject cachedAlarmTarget;

    [Header("Death")]
    [SerializeField] private float deathFallbackDelay = 5f;

    private bool isDead = false;
    private bool isDeathCompleted = false;

    private Collider enemyCollider;
    private Coroutine deathFallbackCoroutine;

    public bool IsDead => isDead;
    public int CurrentBullet => currentBullet;

    // HP가 0이 되어 사망 처리가 시작되는 시점
    public event Action DeathStarted;

    private void Awake()
    {
        if (enemyData == null)
        {
            Debug.LogError("[EnemyStatus] EnemyData is not assigned.");
            enabled = false;
            return;
        }

        enemyCollider = GetComponent<Collider>();

        InitStatus();
    }


    public void OnDamaged(int damage)
    {
        if (damage <= 0)
            return;

        if (isDead)
            return;

        currentHp -= damage;

        currentHp = Mathf.Max(currentHp, 0);

        RaiseCombatAlarmOnDamaged();

        Debug.Log($"[EnemyStatus] Damaged: {damage}, Current HP: {currentHp}");

        if (currentHp <= 0)
        {
            Die();
        }
    }
    private void RaiseCombatAlarmOnDamaged()
    {
        if (!raiseAlarmOnDamaged)
            return;

        if (Time.time < nextDamageAlarmTime)
            return;

        nextDamageAlarmTime = Time.time + damageAlarmCooldown;

        if (CombatAlarmManager.Instance == null)
            return;

        if (cachedAlarmTarget == null)
        {
            cachedAlarmTarget = GameObject.FindGameObjectWithTag(playerTag);
        }

        if (cachedAlarmTarget == null)
            return;

        CombatAlarmManager.Instance.RaiseAlarmImmediately(
            gameObject,
            cachedAlarmTarget
        );
    }

    private void Die()
    {
        if (isDead)
            return;


        // TODO : Die Event

        isDead = true;
        KillNotificationUI.Instance.ShowKillNotification();

        // 죽은 적은 즉시 추가 피격/충돌 판정에서 제외
        if (enemyCollider != null)
        {
            enemyCollider.enabled = false;
        }

        // EnemyCombatManager 등 구독자에게 사망 시작 알림
        DeathStarted?.Invoke();

        // 애니메이션 이벤트가 누락되었을 때를 대비한 보험
        if (deathFallbackCoroutine != null)
        {
            StopCoroutine(deathFallbackCoroutine);
        }

        deathFallbackCoroutine = StartCoroutine(DeathFallbackRoutine());
    }

    private IEnumerator DeathFallbackRoutine()
    {
        yield return new WaitForSeconds(deathFallbackDelay);

        CompleteDeath();
    }

    public void CompleteDeath()
    {
        if (isDeathCompleted)
            return;

        isDeathCompleted = true;

        if (deathFallbackCoroutine != null)
        {
            StopCoroutine(deathFallbackCoroutine);
            deathFallbackCoroutine = null;
        }

        Destroy(gameObject);
    }

    private void InitStatus()
    {
        currentHp = enemyData.maxHp;
        currentBullet = enemyData.magazineSize;

        isDead = false;
        isDeathCompleted = false;

        Debug.Log($"[EnemyStatus] Init - HP: {currentHp}, Bullet: {currentBullet}");
    }
}
