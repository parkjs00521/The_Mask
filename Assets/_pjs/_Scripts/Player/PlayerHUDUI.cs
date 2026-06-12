using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUDUI : MonoBehaviour
{
    [Header("HP UI 설정")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TextMeshProUGUI hpText; 

    [Header("Ammo UI 설정")]
    [SerializeField] private TextMeshProUGUI ammoText; // "현재장탄수 / 남은탄약" (예: 20 / 60)

    private PlayerStatus playerStatus;

    private void Start()
    {
        // 1. 체력 변경 이벤트 구독 등록
        playerStatus = FindFirstObjectByType<PlayerStatus>();
        if (playerStatus != null)
        {
            playerStatus.OnHealthChanged += UpdateHPUI;
            
            // 초기 체력 UI 세팅
            UpdateHPUI(playerStatus.CurrentHealth, playerStatus.MaxHealth);
        }

        // 2. 탄약 변경 이벤트 구독 등록 (★ 핵심 수정: 정적 이벤트 구독)
        BulletManager.OnAmmoChanged += UpdateAmmoUI;

        // 초기 탄약 UI 세팅
        UpdateAmmoUI();
    }

    // ★ [최적화] Update() 내부를 완전히 비웠습니다. 
    // 이제 매 프레임 텍스트를 연산하지 않아 CPU 자원을 소모하지 않습니다.

    private void OnDestroy()
    {
        // 메모리 누수 방지를 위한 이벤트 구독 해제 (매우 중요)
        if (playerStatus != null)
        {
            playerStatus.OnHealthChanged -= UpdateHPUI;
        }

        // 정적(static) 이벤트는 오브젝트가 파괴될 때 반드시 구독을 해제해야 버그가 안 생깁니다.
        BulletManager.OnAmmoChanged -= UpdateAmmoUI;
    }

    /// <summary>
    /// PlayerStatus의 OnHealthChanged 이벤트에 의해 호출되는 체력 갱신 함수
    /// </summary>
    private void UpdateHPUI(int currentHp, int maxHp)
    {
        if (hpSlider != null)
        {
            hpSlider.value = (float)currentHp / maxHp;
        }

        if (hpText != null)
        {
            hpText.text = $"{currentHp} / {maxHp}";
        }
    }

    /// <summary>
    /// BulletManager의 OnAmmoChanged 이벤트에 의해 동적으로 호출되는 탄약 갱신 함수
    /// </summary>
    private void UpdateAmmoUI()
    {
        if (BulletManager.Instance == null || ammoText == null) return;

        
        ammoText.text = $"{BulletManager.Instance.CurrentMag} / {BulletManager.Instance.TotalAmmo}";
        
    }
}