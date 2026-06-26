using UnityEngine;
using System;
using System.Collections; // ★ 코루틴(IEnumerator) 사용을 위해 추가

public class PlayerStatus : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [Header("Auto Heal Settings (자동 회복)")]
    [Tooltip("피격 후 자동 회복이 시작될 때까지 대기하는 시간 (초)")]
    [SerializeField] private float healDelay = 5f;
    [Tooltip("자동 회복 발동 시 몇 초 주기로 피가 차오를지 설정")]
    [SerializeField] private float healInterval = 0.5f;
    [Tooltip("주기(healInterval)마다 회복될 체력 양")]
    [SerializeField] private int healAmountTick = 5;

    [Header("State Flags")]
    private bool isDead = false;

    public event Action<int, int> OnHealthChanged; // (현재 체력, 최대 체력)
    public event Action OnPlayerDead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    private PlayerController playerController;
    private PlayerAnimation playerAnim;

    // 타이머 및 자동 회복 제어용 코루틴 컴포넌트 변수
    private Coroutine autoHealCoroutine;
    private float lastDamageTime;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerAnim = GetComponent<PlayerAnimation>();
    }

    private void Start()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void OnDamaged(int damage)
    {
        if (isDead) return;

        // ★ [핵심] 마지막으로 피해를 입은 실시간 시간을 기록합니다.
        lastDamageTime = Time.time;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);
        Debug.Log($"플레이어가 피격당했습니다! [대미지: {damage} / 남은 체력: {currentHealth}]");

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (playerAnim != null && currentHealth > 0)
        {
            playerAnim.PlayHit();
        }

        // ★ 피격을 입었으므로 가동 중이던 자동 회복 스케줄을 초기화하고 새로 대기열을 짭니다.
        if (autoHealCoroutine != null)
        {
            StopCoroutine(autoHealCoroutine);
        }

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            // 아직 살아있다면 자동 회복 추적 코루틴을 재시작합니다.
            autoHealCoroutine = StartCoroutine(AutoHealRoutine());
        }
    }

    private IEnumerator AutoHealRoutine()
    {
        while (Time.time - lastDamageTime < healDelay)
        {
            yield return null; // 대기
        }

        // 2. 안전 시간에 무사히 도달했다면 체력이 풀피가 될 때까지 지속 회복 루프 가동
        while (currentHealth < maxHealth && !isDead)
        {
            yield return new WaitForSeconds(healInterval);

            if (currentHealth < maxHealth && !isDead)
            {
                currentHealth = Mathf.Clamp(currentHealth + healAmountTick, 0, maxHealth);
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
                Debug.Log($"[자동 회복] 체력이 서서히 차오릅니다... (+{healAmountTick}) / 현재: {currentHealth}");
            }
        }

        autoHealCoroutine = null;
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("플레이어가 사망했습니다.");

        if (autoHealCoroutine != null)
        {
            StopCoroutine(autoHealCoroutine);
            autoHealCoroutine = null;
        }

        if (playerController != null)
        {
            playerController.SetMovementActive(false);
            playerController.UpdateCursorStateFromOptions(false);
        }

        if (playerAnim != null)
        {
            playerAnim.PlayDie();
        }

        OnPlayerDead?.Invoke();
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        
        Debug.Log($"플레이어 복구됨! [회복량: {amount} / 현재 체력: {currentHealth}]");
        
        // 아이템 먹어서 즉시 힐을 받았을 때도 풀피가 아니라면 회복 루틴 트리거를 열어줍니다.
        if (currentHealth < maxHealth && autoHealCoroutine == null)
        {
            autoHealCoroutine = StartCoroutine(AutoHealRoutine());
        }
    }
}