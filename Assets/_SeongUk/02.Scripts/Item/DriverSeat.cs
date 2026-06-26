using System.Collections;
using UnityEngine;

public class DriverSeat : MonoBehaviour, IInteractable
{
    [Header("Scene Flow Reference")]
    [Tooltip("The controller used to move to another scene. If empty, RunFlowController.Instance is used at runtime.")]
    [SerializeField] private RunFlowController controller;

    [Header("Vehicle Cash Reference")]
    [Tooltip("The vehicle trunk that stores loaded cash bags. The driver seat checks this trunk before escape.")]
    [SerializeField] private VehicleTrunk trunk;

    [Header("Cash Requirement")]
    [Tooltip("The minimum number of loaded cash bags required before the player can escape.")]
    [SerializeField] private int desireCashCount = 5;

    [Header("Remain Area Requirement")]
    [Tooltip("The radius around the driver seat where the player must stay to complete the escape interaction.")]
    [SerializeField] private float remainRadius = 4f;

    [Tooltip("The required time in seconds that the player must stay inside the remain radius.")]
    [SerializeField] private float remainTime = 4f;

    [Tooltip("The layer mask used by OverlapSphere to find the player. Assign the Player layer here.")]
    [SerializeField] private LayerMask playerLayerMask;

    [Tooltip("The tag used to confirm that an overlapped collider belongs to the player.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Destination Scene")]
    [Tooltip("The scene name loaded after the escape condition is completed. This name must exist in Build Settings.")]
    [SerializeField] private string desireSceneName = "";

    [Header("Debug Gizmos")]
    [Tooltip("If enabled, draws the remain radius in the Scene view when this object is selected.")]
    [SerializeField] private bool drawGizmos = true;

    public int DesireCashCount => desireCashCount;

    private Coroutine remainCoroutine;
    private Outline outline;

    private void Awake()
    {
        outline = GetComponent<Outline>();

        if (outline != null)
        {
            outline.OutlineColor = Color.clear;
        }
    }

    // ★ [누락 항목 추가] 게임이 켜지자마자 참조 관계를 동기화하고 HUD UI에 목표 수치를 처음 찍어줍니다.
    private void Start()
    {
        if (EnsureReference())
        {
            UpdateEscapeStatusUI();
        }
    }

    public string GetInteractText()
    {
        if (!EnsureReference())
            return string.Empty;

        int loadedCashCount = trunk.LoadedCashCount;

        if (loadedCashCount >= desireCashCount)
        {
            return $"Ready to escape. Loaded cash: {loadedCashCount} / {desireCashCount}";
        }

        return $"Not enough loaded cash. Loaded cash: {loadedCashCount} / {desireCashCount}";
    }

    public void Interact()
    {
        if (!EnsureReference())
            return;

        int loadedCashCount = trunk.LoadedCashCount;

        if (loadedCashCount < desireCashCount)
        {
            Debug.Log($"[DriverSeat] Not enough loaded cash. Loaded cash: {loadedCashCount} / {desireCashCount}");
            return;
        }

        if (remainCoroutine != null)
        {
            Debug.Log("[DriverSeat] Remain check is already running.");
            return;
        }

        Vector3 remainCenter = transform.position;
        remainCoroutine = StartCoroutine(CheckPlayerRemainRoutine(remainCenter));
    }

    private IEnumerator CheckPlayerRemainRoutine(Vector3 remainCenter)
    {
        float elapsedTime = 0f;

        while (elapsedTime < remainTime)
        {
            if (!EnsureReference()) { ResetEscapeUI(); yield break; }
            
            int loadedCashCount = trunk.LoadedCashCount;
            if (loadedCashCount < desireCashCount || !IsPlayerInsideRemainRadius(remainCenter)) { ResetEscapeUI(); yield break; }

            elapsedTime += Time.deltaTime;
            float remainingTime = remainTime - elapsedTime;
            
            if (PlayerHUDUI.Instance != null)
            {
                int displaySeconds = Mathf.CeilToInt(remainingTime);
                PlayerHUDUI.Instance.UpdateCountdownHUD(true, displaySeconds.ToString());
            }

            yield return null;
        }

        // 점프 제한 때와 마찬가지로 안전하게 싱글톤 스택 체크 후 점프 누적 연산 진행
        if (GameManager.Instance != null && trunk != null)
        {
            GameManager.Instance.CalculateFinalScore(trunk.LoadedCashCount);
        }

        if (PlayerHUDUI.Instance != null) PlayerHUDUI.Instance.UpdateCountdownHUD(true, "0");
        remainCoroutine = null;
        
        controller.LoadSceneByName(desireSceneName);
    }

    private void ResetEscapeUI()
    {
        if (PlayerHUDUI.Instance != null)
        {
            PlayerHUDUI.Instance.UpdateCountdownHUD(false);
        }
        remainCoroutine = null;
        UpdateEscapeStatusUI();
    }

    // ★ 안전한 UI 업데이트 함수 (EnsureReference를 빼서 무한 루프를 원천 분쇄)
    public void UpdateEscapeStatusUI()
    {
        if (PlayerHUDUI.Instance != null && trunk != null)
        {
            PlayerHUDUI.Instance.UpdateCashHUD(trunk.LoadedCashCount, desireCashCount);
        }
    }

    private bool IsPlayerInsideRemainRadius(Vector3 center)
    {
        Collider[] hits = Physics.OverlapSphere(
            center,
            remainRadius,
            playerLayerMask,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < hits.Length; i++)
        {
            Collider hit = hits[i];
            if (hit == null) continue;

            if (hit.CompareTag(playerTag))
                return true;
        }

        return false;
    }

    private bool EnsureReference()
    {
        if (controller == null)
        {
            controller = RunFlowController.Instance;
        }

        if (trunk == null)
        {
            trunk = GetComponentInParent<VehicleTrunk>() ?? GetComponentInChildren<VehicleTrunk>();

            if (trunk == null && transform.root != null)
            {
                trunk = transform.root.GetComponentInChildren<VehicleTrunk>();
            }
        }

        if (controller == null)
        {
            Debug.LogWarning("[DriverSeat] RunFlowController is not available.");
            return false;
        }

        if (trunk == null)
        {
            Debug.LogWarning("[DriverSeat] VehicleTrunk is not available.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(desireSceneName))
        {
            Debug.LogWarning("[DriverSeat] Desire scene name is empty.");
            return false;
        }

        // ★ [가장 중요] 기존에 무한 재귀 루프를 발생시키던 맨 밑줄의 "UpdateEscapeStatusUI();" 호출 코드를 완전 삭제했습니다!
        return true;
    }

    public void SetFocus(bool isFocused)
    {
        if (outline == null) return;
        outline.OutlineColor = isFocused ? Color.white : Color.clear;
    }

    private void OnDisable()
    {
        if (remainCoroutine != null)
        {
            StopCoroutine(remainCoroutine);
            remainCoroutine = null;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;
        Gizmos.DrawWireSphere(transform.position, remainRadius);
    }
}