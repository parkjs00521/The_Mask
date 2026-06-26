using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class GameResultUI : MonoBehaviour
{
    public static GameResultUI Instance { get; private set; }

    [Header("점수 슬롯 텍스트 컴포넌트")]
    [SerializeField] private Text cashScoreText;   // 적재된 Cash 점수 표시
    [SerializeField] private Text timeScoreText;   // 남은 시간 점수 표시
    [SerializeField] private Text totalScoreText;  // 최종 합산 점수 표시

    [Header("점수 등록 UI 요소")]
    [SerializeField] private TMP_InputField nameInputField; // 플레이어 이름 입력창
    [SerializeField] private Button submitButton;           // 등록 버튼

    [Header("클리어 검증 플래그")]
    private bool isCleared = false;

    private void OnEnable()
    {
        if(LeaderboardManager.Instance != null)
        {
            isCleared = LeaderboardManager.Instance.IsCleared;
        }

        // 결과창 패널이 켜질 때 화면에 점수를 갱신하고 버튼 상태를 세팅합니다.
        UpdateScoreDisplay();
        UpdateButtonState();
    }

    private void UpdateScoreDisplay()
    {
        if (GameManager.Instance == null) return;

        // 천 단위 콤마(#,##0) 포맷팅 적용
        if (cashScoreText != null) 
            cashScoreText.text = $"{GameManager.Instance.FinalCashScore:#,##0}";

        if (timeScoreText != null) 
            timeScoreText.text = $"{GameManager.Instance.FinalGameScore:#,##0}";

        if (totalScoreText != null) 
            totalScoreText.text = $"{GameManager.Instance.TotalScore:#,##0}";
    }

    public void SetGameCleared()
    {
        isCleared = true;
        UpdateButtonState();
        Debug.Log("[결과창 UI] 스테이지 클리어 확인! 점수 등록 권한이 활성화되었습니다.");
    }

    public void OnClickSubmitScore()
    {
        // 1. 안전장치 검사: 클리어 상태가 아니거나 이미 등록을 마쳤다면 실행 차단
        if (!isCleared)
        {
            Debug.LogWarning("[등록 거부] 게임을 클리어하지 않았거나, 이미 점수를 등록했습니다.");
            return;
        }

        // 2. 이름 입력 예외 처리
        if (nameInputField == null || string.IsNullOrWhiteSpace(nameInputField.text))
        {
            Debug.LogWarning("이름을 입력해야 등록할 수 있습니다.");
            return;
        }

        string pName = nameInputField.text.Trim();
        int finalScore = GameManager.Instance != null ? GameManager.Instance.TotalScore : 0;

        if (LeaderboardManager.Instance != null)
        {
            LeaderboardManager.Instance.SubmitScore(pName, finalScore);
            Debug.Log($"[리더보드 등록 성공] {pName} - {finalScore} PTS");
        }

        isCleared = false;
        if (LeaderboardManager.Instance != null)
        {
            LeaderboardManager.Instance.SetGameCleared(false);
        }

        UpdateButtonState();

        FindFirstObjectByType<LeaderboardViewUI>()?.DisplayLeaderboard();
    }

    private void UpdateButtonState()
    {
        if (submitButton != null)
        {
            // isCleared가 true일 때만 버튼이 클릭 가능해집니다.
            submitButton.interactable = isCleared;
        }
    }
}