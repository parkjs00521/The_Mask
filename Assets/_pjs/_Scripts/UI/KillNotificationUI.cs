using UnityEngine;
using TMPro;
using System.Collections;

public class KillNotificationUI : MonoBehaviour
{
    // 싱글톤처럼 편하게 어디서든 부를 수 있도록 개설
    public static KillNotificationUI Instance { get; private set; }

    [Header("UI 컴포넌트")]
    [SerializeField] private TMP_Text killText;          // 킬 문구를 출력할 텍스트
    [SerializeField] private CanvasGroup canvasGroup;    // 부드러운 페이드인/아웃을 위한 컴포넌트

    [Header("출력 설정")]
    [SerializeField] private float displayDuration = 3f; // 화면에 머무는 시간
    [SerializeField] private float fadeSpeed = 2f;       // 페이드 아웃 속도

    private Coroutine fadeCoroutine;
    private int totalKills = 0; 

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // 시작할 때는 UI를 안 보이게 숨깁니다.
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    public void ShowKillNotification()
    {
        totalKills++; // 처치 수 누적

        if (killText != null)
        {
            killText.text = $"<color=red>{totalKills} KILL</color>";
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        fadeCoroutine = StartCoroutine(NotificationRoutine());
    }
    public int GetTotalKill()
    {
        return totalKills;
    }
    private IEnumerator NotificationRoutine()
    {
        if (canvasGroup != null) canvasGroup.alpha = 1f;

        yield return new WaitForSeconds(displayDuration);

        while (canvasGroup != null && canvasGroup.alpha > 0f)
        {
            canvasGroup.alpha -= Time.deltaTime * fadeSpeed;
            yield return null;
        }

        fadeCoroutine = null;
    }
}