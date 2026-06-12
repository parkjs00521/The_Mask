using UnityEngine;
using System;

public class PlayerStatus : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [Header("State Flags")]
    private bool isDead = false;

    public event Action<int, int> OnHealthChanged; // (현재 체력, 최대 체력)
    public event Action OnPlayerDead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    private PlayerController playerController;
    private PlayerAnimation playerAnim;

    private void Awake()
    {
        // 동일 컴포넌트 내의 컨트롤러와 애니메이션 참조 캐싱
        playerController = GetComponent<PlayerController>();
        playerAnim = GetComponent<PlayerAnimation>();
    }

    private void Start()
    {
        // 게임 시작 시 최대 체력으로 초기화
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void OnDamaged(int damage)
    {
        // 이미 사망한 상태라면 연산을 스킵합니다.
        if (isDead) return;

        // 체력 차감 및 음수 방지 제한
        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);
        
        Debug.Log($"플레이어가 피격당했습니다! [대미지: {damage} / 남은 체력: {currentHealth}]");

        // 체력 변경 이벤트 방송 (UI 업데이트용)
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        // 체력이 0이 되면 사망 처리
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("플레이어가 사망했습니다.");

        // 1. 플레이어 컨트롤러 조작 차단 (이동 및 사격 불가)
        if (playerController != null)
        {
            playerController.SetMovementActive(false);
            // 만약 죽었을 때 마우스 커서를 다시 보여줘야 한다면 컨트롤러 내부 상태 해제 유도 필요
        }

        // 2. 애니메이션 클래스에 사망 트리거 신호 전달
        if (playerAnim != null)
        {
            // playerAnim.PlayDie(); // 사망 애니메이션 함수 (추후 필요시 구현)
        }

        // 3. 사망 이벤트 방송 (게임 오버 UI 출력, 리스폰 매니저 작동용)
        OnPlayerDead?.Invoke();
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        
        Debug.Log($"플레이어 복구됨! [회복량: {amount} / 현재 체력: {currentHealth}]");
    }
}