using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("타이머 설정 (10분 = 600초)")]
    [SerializeField] private float maxStageTime = 600f;
    private float currentRemainingTime;

    [Header("최종 정산 데이터")]
    public int FinalCashScore { get; private set; }
    public int FinalGameScore { get; private set; }
    public int TotalScore { get; private set; }

    public float CurrentRemainingTime => currentRemainingTime;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 씬이 넘어가도 점수판 결과창 출력을 위해 파괴 방지
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 타이머 초기화
        currentRemainingTime = maxStageTime;
    }

    private void Update()
    {
        // 게임 진행 중에만 타이머 감소 (필요 시 일시정지 상태 예외처리 가능)
        if (currentRemainingTime > 0f)
        {
            currentRemainingTime -= Time.deltaTime;
            if (currentRemainingTime < 0f) currentRemainingTime = 0f;
        }
    }

    /// <summary>
    /// 운전석 탈출 성공 시 호출되어 최종 점수를 산출하는 공식 함수
    /// </summary>
    public void CalculateFinalScore(int loadedCashCount)
    {
        // 1. Cash 점수 계산 : 개당 1,000점
        FinalCashScore = loadedCashCount * 1000;

        // 2. 남은 시간 점수 계산 : 초당 10점 (소수점 버림 처리)
        int remainingSeconds = Mathf.FloorToInt(currentRemainingTime);
        FinalGameScore = remainingSeconds * 10 + KillNotificationUI.Instance.GetTotalKill() * 100;

        // 3. 총합 점수
        TotalScore = FinalCashScore + FinalGameScore;

        Debug.Log($"=== 탈출 성공! 결과 정산 ===");
        Debug.Log($"적재된 Cash: {loadedCashCount}개 ➡️ {FinalCashScore}점");
        Debug.Log($"남은 시간: {remainingSeconds}초 킬 : {KillNotificationUI.Instance.GetTotalKill()} ➡️ {FinalGameScore}점");
        Debug.Log($"총 획득 점수: {TotalScore}점");

        if(LeaderboardManager.Instance != null) {
            LeaderboardManager.Instance.SetGameCleared(true);
        }
    }
}