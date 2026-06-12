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

    // ★ [PlayerAnimation 연동을 위한 필수 프로퍼티 및 전역 변수 추가]
    private Vector3 currentAimTargetPoint;
    public Vector3 CurrentAimTargetPoint => currentAimTargetPoint;
    public bool IsArmedState => playerEquipment != null && playerEquipment.IsArmed;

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
            
            // ★ [핵심 추가] 상체 영점 보정을 위해 매 프레임 크로스헤어가 가리키는 3D 지점을 실시간 갱신합니다.
            UpdateAimTargetPoint();

            // 무장 상태일 때만 사격/조준 가능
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

    // ★ [핵심 추가] 카메라 레이가 부딪히는 월드 좌표를 실시간으로 연산하여 저장하는 함수
   private void UpdateAimTargetPoint()
    {
        if (mainCameraTransform == null) return;

        float distance = playerEquipment.CurrentWeapon != null ? playerEquipment.CurrentWeapon.maxDistance : 100f;
        Ray cameraRay = new Ray(mainCameraTransform.position, mainCameraTransform.forward);

        if (Physics.Raycast(cameraRay, out RaycastHit hit, distance, ~excludeLayers))
        {
            // ★ [역주행 방지 핵심 전처리]
            // 플레이어 위치에서 레이캐스트가 맞은 지점(hit.point)을 바라보는 방향 벡터를 구합니다.
            Vector3 playerToHitDir = (hit.point - transform.position).normalized;

            // 플레이어의 정면(transform.forward)과 타겟 방향을 내적(Dot)합니다.
            // 값이 0보다 크면 앞쪽(90도 이내), 0보다 작으면 뒤쪽(등 뒤)을 의미합니다.
            float dotProduct = Vector3.Dot(transform.forward, playerToHitDir);

            if (dotProduct > 0.1f)
            {
                // 정상 상태: 타겟이 플레이어 앞쪽에 있으므로 그대로 조준점으로 인정
                currentAimTargetPoint = hit.point;
            }
            else
            {
                // 이상 상태: 카메라가 벽을 뚫어 등 뒤의 벽을 맞춘 경우!
                // 강제로 플레이어 정면을 향해 무기의 최대 사거리만큼 뻗은 가상의 정면 포인트를 조준점으로 지정합니다.
                currentAimTargetPoint = transform.position + (transform.forward * distance);
            }
        }
        else
        {
            // 아무것도 안 부딪혔을 때는 카메라 정면 멀리 지정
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
        float currentAimWalkSpeed = playerEquipment.CurrentWeapon != null ? playerEquipment.CurrentWeapon.aimWalkSpeed : 2.5f;
        currentMoveSpeed = isAiming ? currentAimWalkSpeed : (isRunning && verticalInput > 0 ? runSpeed : walkSpeed);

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
    }

    private void HandleRotate()
    {
        if (mainCameraTransform == null) return;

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
        if (firePoint == null || mainCameraTransform == null) return;

        float cameraPitch = mainCameraTransform.eulerAngles.x;
        if (cameraPitch > 180f) cameraPitch -= 360f;

        firePoint.localRotation = Quaternion.Euler(cameraPitch, firePoint.localRotation.eulerAngles.y, firePoint.localRotation.eulerAngles.z);
    }
 
    private void HandleAimInput()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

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
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
            playerAnim.PlayJump();
        }
    }

    private void CheckFire()
    {
        WeaponData weapon = playerEquipment.CurrentWeapon;
        if (weapon == null) return; 

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            if (firePoint == null) return;

            GameObject bullet = BulletManager.Instance.GetBullet();
            if (bullet == null) return;

            bullet.transform.position = firePoint.position;
            
            // ★ [최적화] 매 프레임 연산되는 전역 조준점(currentAimTargetPoint) 방향으로 총알을 정렬해 발사합니다.
            bullet.transform.rotation = Quaternion.LookRotation((currentAimTargetPoint - firePoint.position).normalized);

            if (bullet.TryGetComponent<Bullet>(out var bulletScript))
            {
                bulletScript.ResetTrail();
                bulletScript.SetDamage(weapon.damage);
            }

            nextFireTime = Time.time + weapon.fireRate;
        }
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

    private void OnDrawGizmosSelected()
    {
        if (groundCheckPoint == null) return;
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
    }
}