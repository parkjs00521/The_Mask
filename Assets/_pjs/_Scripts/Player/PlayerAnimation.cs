using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    private Animator animator;
    private PlayerController playerController;
    private Transform mainCameraTransform; 
    
    private readonly int hashHorizontal = Animator.StringToHash("Horizontal");
    private readonly int hashVertical = Animator.StringToHash("Vertical");
    private readonly int hashIsGrounded = Animator.StringToHash("IsGrounded");
    private readonly int hashJump = Animator.StringToHash("Jump");
    private readonly int hashIsArmed = Animator.StringToHash("IsArmed");
    private readonly int hashIsReloading = Animator.StringToHash("IsReloading"); // ★ 추가: 재장전 파라미터 해시

    [Header("제네릭 상체 실시간 조준 설정")]
    [SerializeField] private Transform spineBone;       // 캐릭터의 척추 뼈대 (mixamorig:Spine1 또는 Spine2)

    [Header("상체 회전 제한 및 영점 설정")]
    [Range(0f, 1f)] [SerializeField] private float aimWeight = 0.5f;   // 카메라를 따라갈 상체 가중치 (0.5 추천)
    [SerializeField] private float minPitchLimit = -30f;              // 위를 볼 때 제한 각도
    [SerializeField] private float maxPitchLimit = 35f;               // 아래를 볼 때 제한 각도
    [SerializeField] private float aimOffsetY = 0f;                   // 정면을 보게 만들 좌우 보정 수치
    [SerializeField] private float aimOffsetX = 0f;                   // 상하 보정 수치

    private void Awake()
    {
        animator = GetComponent<Animator>();
        playerController = GetComponent<PlayerController>() ?? GetComponentInParent<PlayerController>();

        if (Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
        }
    }

    private void Start()
    {
        // ★ [핵심 추가] BulletManager의 정적 이벤트를 구독합니다.
        // BulletManager가 전역으로 "장전 시작한다!", "끝났다!" 외치면 이 함수들이 실행됩니다.
        BulletManager.OnReloadStarted += StartReloadAnim;
        BulletManager.OnReloadFinished += EndReloadAnim;
    }

    private void OnDestroy()
    {
        // ★ [메모리 누수 방지] 오브젝트가 파괴될 때는 static 이벤트를 반드시 해제해야 에러가 안 납니다.
        BulletManager.OnReloadStarted -= StartReloadAnim;
        BulletManager.OnReloadFinished -= EndReloadAnim;
    }

    private void LateUpdate()
    {
        if (playerController == null || spineBone == null || mainCameraTransform == null) return;

        // 무장 상태일 때만 상체 뼈대 제어 제어
        if (playerController.IsArmedState)
        {
            float cameraPitch = mainCameraTransform.eulerAngles.x;
            if (cameraPitch > 180f) cameraPitch -= 360f;

            float finalPitch = cameraPitch * aimWeight + aimOffsetX;
            finalPitch = Mathf.Clamp(finalPitch, minPitchLimit, maxPitchLimit);

            Quaternion targetLocalRotation = Quaternion.Euler(finalPitch, aimOffsetY, 0f);
            spineBone.localRotation = targetLocalRotation;
        }
    }

    // ★ [이벤트 리스너 함수 구현]
    private void StartReloadAnim()
    {
        animator?.SetBool(hashIsReloading, true);
    }

    private void EndReloadAnim()
    {
        animator?.SetBool(hashIsReloading, false);
    }

    public void UpdateMoveAnimation(float horizontal, float vertical, bool isRunning, float smoothTime)
    {
        if (animator == null) return;

        float speedMultiplier = (isRunning && vertical > 0.1f) ? 2f : 1f;
        float targetInputX = horizontal * speedMultiplier;
        float targetInputY = vertical * speedMultiplier;

        float currentX = animator.GetFloat(hashHorizontal);
        float currentY = animator.GetFloat(hashVertical);

        animator.SetFloat(hashHorizontal, Mathf.Lerp(currentX, targetInputX, Time.deltaTime / smoothTime));
        animator.SetFloat(hashVertical, Mathf.Lerp(currentY, targetInputY, Time.deltaTime / smoothTime));
    }

    public void SetArmedState(bool isArmed)
    {
        animator?.SetBool(hashIsArmed, isArmed);
    }

    public void SetGrounded(bool isGrounded)
    {
        animator?.SetBool(hashIsGrounded, isGrounded);
    }

    public void PlayJump()
    {
        animator?.SetTrigger(hashJump);
    }
}