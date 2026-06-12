using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Raycast 설정")]
    [SerializeField] private float interactionDistance = 5f;
    [SerializeField] private LayerMask interactionLayer;

    private IInteractable currentInteractable;

    private void Update()
    {
        CheckInteraction();
    }

    private void CheckInteraction()
    {
        if (Camera.main is not Camera mainCam) return;

        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactionLayer))
        {
            if (hit.collider.TryGetComponent<IInteractable>(out IInteractable interactable))
            {
                // 새로운 대상을 바라본 경우
                if (interactable != currentInteractable)
                {
                    // 1. 이전 대상에게 포커스 해제 신호 전달
                    currentInteractable?.SetFocus(false);

                    // 2. 새 대상에게 포커스 설정 신호 전달
                    currentInteractable = interactable;
                    currentInteractable.SetFocus(true);
                }

                // F키를 누르면 상호작용 실행
                if (Input.GetKeyDown(KeyCode.F))
                {
                    interactable.Interact();
                }
                return;
            }
        }

        // 아무것도 안 보거나 상호작용 불가능한 곳을 볼 때 완전 초기화
        if (currentInteractable != null)
        {
            currentInteractable.SetFocus(false); // 기존 타겟 포커스 꺼주기
            currentInteractable = null;
            
            // (상호작용가능 물체 없을시 UI 비활성화 코드 넣는 곳)
        }
    }
    // Ray 그리기
    private void OnDrawGizmos()
    {
        if (Camera.main is not Camera mainCam) return;

        Gizmos.color = Color.green;

        Vector3 rayOrigin = mainCam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, mainCam.nearClipPlane));
        
        // 카메라가 보는 방향으로 interactionDistance만큼 녹색 선 그리기
        Gizmos.DrawRay(rayOrigin, mainCam.transform.forward * interactionDistance);
    }
}