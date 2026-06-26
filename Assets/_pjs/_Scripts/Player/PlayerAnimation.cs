using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    private Animator animator;
    private PlayerController playerController;
    private PlayerStatus playerStatus;
    private Transform mainCameraTransform; 
    
    private readonly int hashHorizontal = Animator.StringToHash("Horizontal");
    private readonly int hashVertical = Animator.StringToHash("Vertical");
    private readonly int hashIsGrounded = Animator.StringToHash("IsGrounded");
    private readonly int hashJump = Animator.StringToHash("Jump");
    private readonly int hashIsArmed = Animator.StringToHash("IsArmed");
    private readonly int hashIsReloading = Animator.StringToHash("IsReloading"); 
    
    // ★ [애니메이션 해시 신규 추가]
    private readonly int hashHit = Animator.StringToHash("Hit");
    private readonly int hashDie = Animator.StringToHash("Die");

    [Header("제네릭 상체 실시간 조준 설정")]
    [SerializeField] private Transform spineBone;       

    [Header("상체 회전 제한 및 영점 설정")]
    [Range(0f, 1f)] [SerializeField] private float aimWeight = 0.5f;   
    [SerializeField] private float minPitchLimit = -30f;              
    [SerializeField] private float maxPitchLimit = 35f;               
    [SerializeField] private float aimOffsetY = 0f;                   
    [SerializeField] private float aimOffsetX = 0f;                   

    private void Awake()
    {
        animator = GetComponent<Animator>();
        playerController = GetComponent<PlayerController>() ?? GetComponentInParent<PlayerController>();
        playerStatus = GetComponent<PlayerStatus>(); // 캐싱

        if (Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
        }
    }

    private void Start()
    {
        BulletManager.OnReloadStarted += StartReloadAnim;
        BulletManager.OnReloadFinished += EndReloadAnim;
    }

    private void OnDestroy()
    {
        BulletManager.OnReloadStarted -= StartReloadAnim;
        BulletManager.OnReloadFinished -= EndReloadAnim;
    }

    private void LateUpdate()
    {
        if (playerController == null || spineBone == null || mainCameraTransform == null) return;

        // ★ [예외 처리] 플레이어가 사망 상태라면 상체 IK 조준 연산을 완전히 정지합니다.
        // (이 처리를 안 해주면 캐릭터가 시체 상태로 누워있는데 척추가 카메라를 따라 꺾이는 기괴한 버그가 생깁니다.)
        if (playerStatus != null && playerStatus.IsDead) return;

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

    private void StartReloadAnim()
    {
        animator?.SetBool(hashIsReloading, true);
    }

    private void EndReloadAnim()
    {
        animator?.SetBool(hashIsReloading, false);
    }

    // ★ [피격 애니메이션 발동]
    public void PlayHit()
    {
        animator?.SetTrigger(hashHit);
    }

    // ★ [사망 애니메이션 발동]
    public void PlayDie()
    {
        animator?.SetTrigger(hashDie);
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
        breakLine: animator.SetFloat(hashVertical, Mathf.Lerp(currentY, targetInputY, Time.deltaTime / smoothTime));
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