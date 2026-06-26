using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class AmmoBox : MonoBehaviour, IInteractable
{
    [Header("보급 탄약 설정")]
    [Tooltip("상호작용 시 플레이어에게 지급할 탄약 수량")]
    [SerializeField] private int ammoAmount = 60;
    [Tooltip("탄약을 획득하는 데 걸리는 시간 (초)")]
    [SerializeField] private float lootTime = 2f; 

    [Header("진행률 UI 설정")]
    [SerializeField] private GameObject progressCanvas;   // 진행률 UI 전체 부모 (Canvas)
    [SerializeField] private Image progressCircleImage;   // 도넛 모양 Filled 이미지

    private Outline outline;
    
    private Coroutine lootCoroutine;
    private PlayerController interactingPlayer;
    private int startFrameCount;
    private Transform mainCameraTransform;

    void Awake()
    {
        outline = GetComponent<Outline>();
        if (outline != null)
        {
            outline.OutlineColor = Color.clear;
        }

        if (progressCanvas != null) progressCanvas.SetActive(false);

        if (Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
        }
    }

    public void Interact()
    {
        // 중복 프레임 입력 방지 및 현재 루팅 중이면 중복 실행 차단
        if (lootCoroutine != null) return;
        
        startFrameCount = Time.frameCount;

        interactingPlayer = FindFirstObjectByType<PlayerController>();
        if (interactingPlayer != null)
        {
            interactingPlayer.SetMovementActive(false); 
        }

        lootCoroutine = StartCoroutine(LootRoutine());
    }

    private void Update()
    {
        if (progressCanvas != null && progressCanvas.activeSelf && mainCameraTransform != null)
        {
            progressCanvas.transform.rotation = mainCameraTransform.rotation;
        }
        // 파밍 중인 상태에서 F키를 다시 누르면 취소 처리
        if (lootCoroutine != null && Time.frameCount > startFrameCount)
        {
            if (Input.GetKeyDown(KeyCode.F))
            {
                CancelLooting();
            }
        }
    }

    private IEnumerator LootRoutine()
    {
        Debug.Log("보급품을 루팅 중입니다... [F]를 누르면 취소됩니다.");

        if (progressCanvas != null) progressCanvas.SetActive(true);
        if (progressCircleImage != null) progressCircleImage.fillAmount = 0f;

        float elapsedTime = 0f;
        while (elapsedTime < lootTime)
        {
            elapsedTime += Time.deltaTime;

            if (progressCircleImage != null)
            {
                progressCircleImage.fillAmount = elapsedTime / lootTime;
            }

            yield return null;
        }

        // --- 루팅 완료 시점 ---
        if (progressCanvas != null) progressCanvas.SetActive(false);

        if (BulletManager.Instance != null)
        {
            BulletManager.Instance.AddAmmo(ammoAmount);
            Debug.Log($"탄약 보급 완료! (+{ammoAmount}발)");
        }
        else
        {
            Debug.LogWarning("BulletManager Instance 가 존재하지 않습니다.");
        }

        // 플레이어 조작 봉인 해제
        if (interactingPlayer != null)
        {
            interactingPlayer.SetMovementActive(true);
            interactingPlayer = null;
        }

        // ★ [중요] 루틴이 끝났으므로 코루틴 참조를 비워주어 다음 상호작용이 가능하게 만듭니다.
        lootCoroutine = null;
    }

    private void CancelLooting()
    {
        Debug.Log("탄약 보급이 취소되었습니다.");

        if (progressCanvas != null) progressCanvas.SetActive(false);

        if (lootCoroutine != null)
        {
            StopCoroutine(lootCoroutine);
            lootCoroutine = null;
        }

        if (interactingPlayer != null)
        {
            interactingPlayer.SetMovementActive(true);
            interactingPlayer = null;
        }
    }

    public string GetInteractText()
    {
        // 현재 진행 루틴이 돌고 있다면 가이드 텍스트 변경
        if (lootCoroutine != null) return "Taking Ammo... (Cancel: F)";

        return $"Take Ammo {ammoAmount}";
    }

    public void SetFocus(bool isFocused)
    {
        if (outline == null) return;
        
        // 언제나 파밍 가능하므로 조건문 없이 노란색 테두리 활성화
        outline.OutlineColor = isFocused ? Color.yellow : Color.clear;   
    }
}