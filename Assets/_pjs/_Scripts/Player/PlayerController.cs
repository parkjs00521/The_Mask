using Unity.Cinemachine;
using UnityEngine;

public class PlayerController : MonoBehaviour
{   
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 9f;

    [Header("Camera")]
    [SerializeField] private Transform mainCameraTransform;

    [Header("Weapon Settings")]
    [SerializeField] private Transform firePoint;

    [Header("Aim Settings")]
    [SerializeField] private CinemachineCamera regularCamera;
    [SerializeField] private CinemachineCamera aimCamera;

    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckRadius = 0.2f;

    [Header("조준/발사 정밀 설정")]
    [SerializeField] private LayerMask excludeLayers;

    [Header("Animation Settings")]
    [SerializeField] private float animationSmoothTime = 0.1f;

    [Header("루프형 사운드 에셋")]
    [SerializeField] private AudioClip continuousFootstepSound;

    // ★ [최신 Cinemachine 인풋 컴포넌트 슬롯 추가]
    [Header("Cinemachine v3 인풋 제어")]
    [SerializeField] private CinemachineInputAxisController inputAxisController;

    public float rotationSpeed = 10f;
    
    private Rigidbody rb;
    private PlayerAnimation playerAnim; 
    private PlayerEquipment playerEquipment; 
    
    private float horizontalInput;
    private float verticalInput;
    private bool isRunning;
    private float currentMoveSpeed;
    private float nextFireTime = 0f;
    private bool isAiming = false;
    private bool canMove = true;
    private bool isGrounded;

    // ★ [마우스 룩 제어용 플래그 내부 변수]
    private bool isMouseLookActive = true;
    public bool IsMouseLookActive => isMouseLookActive;

    private Vector3 currentAimTargetPoint;
    public Vector3 CurrentAimTargetPoint => currentAimTargetPoint;
    public bool IsArmedState => playerEquipment != null && playerEquipment.IsArmed;
    public WeaponData CurrentWeapon => playerEquipment != null ? playerEquipment.CurrentWeapon : null;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerAnim = GetComponent<PlayerAnimation>(); 
        playerEquipment = GetComponent<PlayerEquipment>(); 
        rb.freezeRotation = true;

        if (mainCameraTransform == null && Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
        }
    }

    void Start()
    {
        SetCursorState(true);
        if (playerEquipment != null && playerAnim != null)
        {
            playerAnim.SetArmedState(playerEquipment.IsArmed);
        }
    }

    void Update()
    {
        if (canMove) 
        {
            HandleWeaponToggle(); 
            HandleMoveInput();
            
            UpdateAimTargetPoint();

            if (playerEquipment.IsArmed)
            {
                CheckFire();
                HandleAimInput();
            }
            else if (isAiming)
            {
                ForceReleaseAim();
            }

            HandleJump(); 
        }
        else
        {
            // 움직일 수 없을 때(인벤토리 오픈 등)는 사격과 조준 풀기 예외처리 유도
            if (isAiming) ForceReleaseAim();
            playerAnim.UpdateMoveAnimation(0f, 0f, false, animationSmoothTime);
        }
    }

    void FixedUpdate()
    {
        CheckGroundStatus();
        HandleMovement();
        HandleRotate();
        HandleWeaponPitch();
    }

   private void UpdateAimTargetPoint()
    {
        if (mainCameraTransform == null) return;

        float distance = playerEquipment.CurrentWeapon != null ? playerEquipment.CurrentWeapon.maxDistance : 100f;
        Ray cameraRay = new Ray(mainCameraTransform.position, mainCameraTransform.forward);

        if (Physics.Raycast(cameraRay, out RaycastHit hit, distance, ~excludeLayers))
        {
            Vector3 playerToHitDir = (hit.point - transform.position).normalized;
            float dotProduct = Vector3.Dot(transform.forward, playerToHitDir);

            if (dotProduct > 0.1f)
            {
                currentAimTargetPoint = hit.point;
            }
            else
            {
                currentAimTargetPoint = transform.position + (transform.forward * distance);
            }
        }
        else
        {
            currentAimTargetPoint = cameraRay.GetPoint(distance);
        }
    }

    private void HandleWeaponToggle()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            bool isArmed = playerEquipment.ToggleWeapon();
            playerAnim.SetArmedState(isArmed);
        }
    }

    private void HandleMoveInput()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");
        isRunning = Input.GetKey(KeyCode.LeftShift);
    }

    private void HandleMovement()
    {
        if (!canMove)
        {
            if (rb != null)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
            playerAnim.UpdateMoveAnimation(0f, 0f, false, animationSmoothTime);

            if (SoundManager.Instance != null && continuousFootstepSound != null)
            {
                SoundManager.Instance.ToggleLoopingSFX(continuousFootstepSound, false, transform, 0f);
            }
            return;
        }

        float currentAimWalkSpeed = playerEquipment.CurrentWeapon != null ? playerEquipment.CurrentWeapon.aimWalkSpeed : 2.5f;
        currentMoveSpeed = isAiming ? currentAimWalkSpeed : (isRunning && verticalInput > 0 ? runSpeed : walkSpeed);

        if (!IsArmedState)
        {
            currentMoveSpeed *= 1.3f;
        }

        bool hasInput = Mathf.Abs(horizontalInput) > 0.01f || Mathf.Abs(verticalInput) > 0.01f;
        Vector3 moveDir = Vector3.zero;

        if (hasInput)
        {
            moveDir = (transform.forward * verticalInput + transform.right * horizontalInput).normalized;
        }
        else
        {
            currentMoveSpeed = 0f;
        }
        
        rb.linearVelocity = new Vector3(moveDir.x * currentMoveSpeed, rb.linearVelocity.y, moveDir.z * currentMoveSpeed);

        if (canMove)
            playerAnim.UpdateMoveAnimation(horizontalInput, verticalInput, isRunning, animationSmoothTime);
        else
            playerAnim.UpdateMoveAnimation(0f, 0f, false, animationSmoothTime);
            
        if (SoundManager.Instance != null && continuousFootstepSound != null)
        {
            bool shouldPlaySound = hasInput && isGrounded && canMove;
            float volumeMul = isRunning ? 0.7f : 0.4f;
            SoundManager.Instance.ToggleLoopingSFX(continuousFootstepSound, shouldPlaySound, transform, volumeMul);
        }
    }

    private void HandleRotate()
    {
        // ★ 마우스 룩 기능이 잠겨있다면 물리 캐릭터 회전 연산도 패스합니다.
        if (mainCameraTransform == null || !isMouseLookActive) return;

        Vector3 cameraForward = mainCameraTransform.forward;
        cameraForward.y = 0f;

        if (cameraForward.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(cameraForward);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.fixedDeltaTime * rotationSpeed);
        }
    }

    private void HandleWeaponPitch()
    {
        // ★ 마우스 룩 기능이 꺼졌을 땐 총구 각도가 카메라에 끌려다니지 않게 정지시킵니다.
        if (firePoint == null || mainCameraTransform == null || !isMouseLookActive) return;

        float cameraPitch = mainCameraTransform.eulerAngles.x;
        if (cameraPitch > 180f) cameraPitch -= 360f;

        firePoint.localRotation = Quaternion.Euler(cameraPitch, firePoint.localRotation.eulerAngles.y, firePoint.localRotation.eulerAngles.z);
    }
 
    private void HandleAimInput()
    {
        // ★ [방어 코드] 마우스 조준 활성화 상태가 아니거나 화면 잠금이 풀렸다면 조준 동작 차단
        if (!isMouseLookActive || Cursor.lockState != CursorLockMode.Locked) return;

        if (Input.GetMouseButton(1))
        {
            if (!isAiming)
            {
                isAiming = true;
                regularCamera.Priority = 10;
                aimCamera.Priority = 15; 
            }
        }
        else
        {
            if (isAiming) ForceReleaseAim();
        }
    }

    private void ForceReleaseAim()
    {
        isAiming = false;
        regularCamera.Priority = 15;
        aimCamera.Priority = 10;
    }

    private void CheckGroundStatus()
    {
        if (groundCheckPoint == null) return;
        isGrounded = Physics.CheckSphere(groundCheckPoint.position, groundCheckRadius, groundLayer);
        playerAnim.SetGrounded(isGrounded);
    }

    private void HandleJump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            if (BulletManager.Instance != null && BulletManager.Instance.IsReloading)
            {
                return; 
            }

            rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
            playerAnim.PlayJump();
        }
    }

    private void CheckFire()
    {
        // ★ [방어 코드] 인벤토리 등이 켜져서 마우스 입력이 잠겨있다면 사격 로직을 원천 봉쇄합니다.
        if (!isMouseLookActive) return;

        WeaponData weapon = playerEquipment.CurrentWeapon;
        if (weapon == null) return; 

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            if (firePoint == null) return;

            GameObject bullet = BulletManager.Instance.GetBullet(firePoint.position);
            if (bullet == null) return;

            if (bullet.TryGetComponent<Bullet_Test>(out var bulletScript))
            {
                bulletScript.ResetTrail();
                bulletScript.SetWeaponData(CurrentWeapon);
            }
            bullet.transform.position = firePoint.position;
            bullet.transform.rotation = Quaternion.LookRotation((currentAimTargetPoint - firePoint.position).normalized);

            nextFireTime = Time.time + weapon.fireRate;

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.ChangeBGMState(true);
            }
        }
    }

    // ★ [신규 핵심 대리인 함수] 인벤토리, 설정창, 사망 시 외부에서 통제할 마우스 입력 스위치
    public void SetMouseLookActive(bool isActive)
    {
        isMouseLookActive = isActive;

        // 1. 마우스 커서의 중앙 고정 상태 해제 및 가시성 제어
        SetCursorState(isActive);

        // 2. 가상 카메라에 붙어있는 Cinemachine Input Axis Controller 컴포넌트를 직접 껐다 켭니다.
        if (inputAxisController != null)
        {
            inputAxisController.enabled = isActive;
        }
        
        Debug.Log($"[PlayerController] 시네머신 마우스 회전 제어 활성화: {isActive}");
    }

    private void SetCursorState(bool lockCursor)
    {
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;
    }

    public void SetMovementActive(bool active)
    {
        canMove = active;
        if (!active && rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    public void UpdateCursorStateFromOptions(bool isLocked)
    {
        // 기존 옵션 연동 함수도 확장된 입력 제어 로직을 타도록 업데이트
        SetMouseLookActive(isLocked);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheckPoint == null) return;
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
    }
}