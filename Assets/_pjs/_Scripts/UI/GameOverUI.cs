using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    [Header("UI Panel Reference")]
    [SerializeField] private GameObject gameOverPanel; // 게임오버 전체 패널

    // ★ [페이드인 핵심 추가] 패널에 부착해서 알파값을 스무스하게 조절할 컴포넌트
    [Header("Fade Settings")]
    [SerializeField] private CanvasGroup panelCanvasGroup; 
    [SerializeField] private float fadeDuration = 1.5f; // 화면이 완전히 암전될 때까지 걸리는 시간(초)

    [Header("UI 버튼 컴포넌트들")]
    [SerializeField] private Button retryButton; 
    [SerializeField] private Button quitButton;  

    private PlayerStatus playerStatus;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        // 시작할 때는 투명도를 0으로 초기화해 둡니다.
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
        }
    }

    private void Start()
    {
        playerStatus = FindFirstObjectByType<PlayerStatus>();
        if (playerStatus != null)
        {
            playerStatus.OnPlayerDead += ShowGameOverWindow;
        }

        if (retryButton != null) retryButton.onClick.AddListener(OnClickGoToTitle);
        if (quitButton != null) quitButton.onClick.AddListener(OnClickQuitGame);
    }

    private void OnDestroy()
    {
        if (playerStatus != null)
        {
            playerStatus.OnPlayerDead -= ShowGameOverWindow;
        }
    }

    private void ShowGameOverWindow()
    {
        if (gameOverPanel == null) return;

        // 1. 우선 패널은 즉시 켜되, 투명도가 0이므로 눈에는 보이지 않습니다.
        gameOverPanel.SetActive(true);

        // 2. 마우스 및 플레이어 조작 차단 (화면이 어두워지는 중에도 움직이거나 쏘는 버그 차단)
        PlayerController playerController = FindFirstObjectByType<PlayerController>();
        if (playerController != null)
        {
            playerController.SetMouseLookActive(false);
            playerController.SetMovementActive(false);
        }

        // 3. 버튼들을 잠시 비활성화했다가 페이드가 끝나면 클릭할 수 있게 유도합니다.
        SetButtonsInteractable(false);

        // 4. 스무스하게 화면을 어둡게 만드는 페이드 코루틴 가동
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeInRoutine());
    }

    /// <summary>
    /// 알파값을 0에서 1로 부드럽게 올려주는 페이드인 연출 코루틴
    /// </summary>
    private IEnumerator FadeInRoutine()
    {
        if (panelCanvasGroup == null) yield break;

        float elapsedTime = 0f;
        panelCanvasGroup.alpha = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            // 선형 보간을 통해 투명도를 부드럽게 상승시킵니다.
            panelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsedTime / fadeDuration);
            yield return null;
        }

        panelCanvasGroup.alpha = 1f;

        // 화면이 완전히 다 어두워진 순간 버튼들을 활성화해서 유저가 누를 수 있게 합니다.
        SetButtonsInteractable(true);
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (retryButton != null) retryButton.interactable = interactable;
        if (quitButton != null) quitButton.interactable = interactable;
    }

    public void OnClickGoToTitle()
    {
        if (RunFlowController.Instance != null)
        {
            Debug.Log("[GameOverUI] Title 씬으로 복귀합니다.");
            RunFlowController.Instance.GoToTitle(); 
        }
    }

    public void OnClickQuitGame()
    {
        if (RunFlowController.Instance != null)
        {
            Debug.Log("[GameOverUI] 게임을 종료합니다.");
            RunFlowController.Instance.QuitGame();
        }
    }
}