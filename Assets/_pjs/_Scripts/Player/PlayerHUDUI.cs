using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUDUI : MonoBehaviour
{
    // ★ [핵심 추가] 차량 스크립트들이 언제든 접근할 수 있도록 글로벌 싱글톤 개설
    public static PlayerHUDUI Instance { get; private set; }

    [Header("HP UI 설정")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TextMeshProUGUI hpText; 

    [Header("Ammo UI 설정")]
    [SerializeField] private TextMeshProUGUI ammoText; // "현재장탄수 / 남은탄약" (예: 20 / 60)

    // ★ [미션 및 탈출 UI 변수 추가]
    [Header("Mission & Escape UI 설정")]
    [SerializeField] private TextMeshProUGUI cashStatusText;   // 돈 적재 현황판 (예: "Cash: 2 / 5")
    [SerializeField] private TextMeshProUGUI countdownText;    // 화면 중앙 큼직한 카운트다운 (예: "5")

    private PlayerStatus playerStatus;

    private void Awake()
    {
        // 싱글톤 초기화 보호막 구동
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 게임 시작 시 카운트다운 텍스트는 안전하게 꺼둡니다.
        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(false);
        }
    }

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

        // 2. 탄약 변경 이벤트 구독 등록
        BulletManager.OnAmmoChanged += UpdateAmmoUI;

        // 초기 탄약 UI 세팅
        UpdateAmmoUI();
    }

    private void OnDestroy()
    {
        // 싱글톤 파괴 처리
        if (Instance == this) Instance = null;

        // 메모리 누수 방지를 위한 이벤트 구독 해제
        if (playerStatus != null)
        {
            playerStatus.OnHealthChanged -= UpdateHPUI;
        }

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

    // ====================================================================
    // ★ [새로 개설된 미션/탈출 연동 창구들]
    // ====================================================================

    /// <summary>
    /// 차량 트렁크에 돈을 실을 때마다 호출되어 HUD 현황을 실시간으로 반영합니다.
    /// </summary>
    /// <param name="current">현재 적재된 가방 수</param>
    /// <param name="target">목표 가방 수</param>
    public void UpdateCashHUD(int current, int target)
    {
        if (cashStatusText != null)
        {
            cashStatusText.text = $"{current} / {target}";
        }
    }

    /// <summary>
    /// 운전석 탈출 카운트다운을 제어합니다. (isActive가 true일 때만 화면에 출력)
    /// </summary>
    /// <param name="isActive">텍스트 UI 활성화 여부</param>
    /// <param name="timeText">화면에 띄울 문자열 (5, 4, 3, 2, 1 또는 GO! 등)</param>
    public void UpdateCountdownHUD(bool isActive, string timeText = "")
    {
        if (countdownText == null) return;

        countdownText.gameObject.SetActive(isActive);
        if (isActive)
        {
            countdownText.text = timeText;
        }
    }
}