using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;


public class EnemyCombatManager : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private EnemyStatus enemyStatus;
    [SerializeField] private EnemyBulletPool bulletPool;
    [SerializeField] private EnemyAttackReaction enemyAttackReaction;
    [SerializeField] private Animator animator;


    [Header("Combat Data")]
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackFailSafeTime = 4.0f;

    private Coroutine attackFailSafeCoroutine;

    [Header("Death Control")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Behaviour aiController;
    [SerializeField] private Rigidbody rigidbodyToStop;

    [Header("Melee Hit Setting")]
    [SerializeField] private bool useBoxHit = false;
    [SerializeField] private float meleeHitRadius = 0.8f;
    [SerializeField] private Vector3 meleeBoxHalfExtents = new Vector3(0.5f, 0.5f, 0.8f);

    [Header("Ranged Hit Setting")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private bool checkLineOfSightBeforeFire = true;

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;
    [SerializeField] private bool logIgnoredAnimationEvents = false;

    private int firedAttackSequenceId = -1;
    private int lastFireEventFrame = -1;

    private bool isRanged;
    private int attackDamage;
    private float attackRange;
    private int magazineSize;
    private int currentAmmo;
    private float attackInterval;
    private float reloadTime;
    // private GameObject projectile;

    private bool isAttacking = false;
    private bool isReloading = false;
    private bool isAttackCooldown = false;
    private bool hasFiredThisAttack = false;
    private int attackSequenceId = 0;

    private bool isDying = false;

    private GameObject cachedAttackTarget;
    private Coroutine attackCooldownCoroutine;
    private Coroutine reloadCoroutine;

    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private static readonly int IsCombatModeHash = Animator.StringToHash("IsCombatMode");

    private static readonly int DieTriggerHash = Animator.StringToHash("Died");

    public bool IsAttacking => isAttacking;
    public bool IsAttackCooldown => isAttackCooldown;
    public bool IsRanged => isRanged;
    public bool IsReloading => isReloading;
    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => magazineSize;

    private void Awake()
    {
        if (enemyStatus == null)
        {
            enemyStatus = GetComponent<EnemyStatus>();
        }
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
        if (bulletPool == null)
        {
            bulletPool = EnemyBulletPool.Instance;
        }
        if ( enemyAttackReaction == null)
        {
            enemyAttackReaction = GetComponent<EnemyAttackReaction>();
        }
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }
        if (rigidbodyToStop == null)
        {
            rigidbodyToStop = GetComponent<Rigidbody>();
        }
        if (enemyStatus != null)
        {
            SyncCombatData();
        }
    }

    private void OnEnable()
    {
        if (enemyStatus == null)
        {
            enemyStatus = GetComponent<EnemyStatus>();
        }

        if (enemyStatus != null)
        {
            enemyStatus.DeathStarted += Dying;
        }
        else
        {
            Debug.LogWarning("[EnemyCombatManager] EnemyStatus is missing. Cannot subscribe death event.");
        }
    }

    private void OnDisable()
    {
        isAttacking = false;
        isAttackCooldown = false;
        isReloading = false;
        cachedAttackTarget = null;

        hasFiredThisAttack = false;
        firedAttackSequenceId = -1;
        lastFireEventFrame = -1;

        if (logIgnoredAnimationEvents)
        {
            Debug.Log(
                $"[EnemyCombatManager][ON_DISABLE_CLEAR] " +
                $"owner={name}, instance={GetInstanceID()}, " +
                $"id={attackSequenceId}, " +
                $"cached={(cachedAttackTarget != null ? cachedAttackTarget.name : "NULL")}"
            );
        }
        if (attackCooldownCoroutine != null)
        {
            StopCoroutine(attackCooldownCoroutine);
            attackCooldownCoroutine = null;
        }

        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

        if (attackFailSafeCoroutine != null)
        {
            StopCoroutine(attackFailSafeCoroutine);
            attackFailSafeCoroutine = null;
        }

        isReloading = false;

        if (enemyStatus != null)
        {
            enemyStatus.DeathStarted -= Dying;
        }

        ClearCombatState();
        StopAllCombatCoroutines();
    }

    /// <summary>
    /// 공격 가능한 상태인지 확인합니다.
    /// 실제 데미지를 주지는 않습니다.
    /// </summary>
    public bool CanAttack(GameObject target)
    {
        if (isDying)
        {
            return false;
        }
        if (enemyStatus != null && enemyStatus.IsDead)
        {
            return false;
        }

        if (target == null)
        {
            Debug.Log("[EnemyCombatManager][CanAttack][FAIL] Target is null.");
            return false;
        }

        if (attackPoint == null)
        {
            Debug.LogWarning("[EnemyCombatManager][CanAttack][FAIL] AttackPoint is null.");
            return false;
        }

        if (isAttacking)
        {
            Debug.Log("[EnemyCombatManager][CanAttack][FAIL] Already attacking.");
            return false;
        }

        if (isAttackCooldown)
        {
            Debug.Log("[EnemyCombatManager][CanAttack][FAIL] Attack cooldown.");
            return false;
        }

        if (isRanged)
        {
            if (isReloading)
            {
                Debug.Log("[EnemyCombatManager][CanAttack][FAIL] Reloading.");
                return false;
            }

            if (currentAmmo <= 0)
            {
                Debug.Log("[EnemyCombatManager][CanAttack][FAIL] No ammo.");
                TryStartReload();
                return false;
            }

            if (GetBulletPool() == null)
            {
                Debug.LogWarning("[EnemyCombatManager][CanAttack][FAIL] EnemyBulletPool is missing.");
                return false;
            }
        }

        // float distanceToTarget = Vector3.Distance(attackPoint.position, GetAimPoint(target));
        Vector3 aimPoint = GetAimPoint(target);
        float distanceToTarget = GetPlanarDistance(attackPoint.position, aimPoint);

        if (distanceToTarget > attackRange)
        {
            Debug.Log($"[EnemyCombatManager][CanAttack][FAIL] Out of range. distance={distanceToTarget:F2}, range={attackRange:F2}");
            return false;
        }

        IDamageable damageable = target.GetComponentInParent<IDamageable>();

        if (damageable == null)
        {
            Debug.Log("[EnemyCombatManager][CanAttack][FAIL] Target has no IDamageable.");
            return false;
        }

        return true;
    }


    /// <summary>
    /// 공격을 시도합니다.
    /// 이 메서드는 공격을 시작만 하고, 실제 타격 판정은 Animation Event에서 처리합니다.
    /// </summary>
    public bool TryAttack(GameObject target)
    {
        if (!CanAttack(target))
        {
            return false;
        }

        attackSequenceId++;


        if (logIgnoredAnimationEvents)
        {
            Debug.Log(
                $"[EnemyCombatManager][TryAttack][START] " +
                $"id={attackSequenceId}, " +
                $"time={Time.time:F2}, " +
                $"target={target.name}, " +
                $"isAttackingBefore={isAttacking}, " +
                $"isCooldownBefore={isAttackCooldown}"
            );
        }

        cachedAttackTarget = target;


        if (logIgnoredAnimationEvents)
        {
            Debug.Log(
                $"[EnemyCombatManager][CACHE_SET] " +
                $"owner={name}, instance={GetInstanceID()}, " +
                $"id={attackSequenceId}, target={target.name}, " +
                $"{GetAnimatorDebugInfo()}"
            );
        }
        isAttacking = true;

        // 공격 시작 시점에 이번 공격의 발사 처리 상태를 초기화합니다.
        hasFiredThisAttack = false;

        firedAttackSequenceId = -1;
        lastFireEventFrame = -1;

        StartAttackCooldown();
        StartAttackFailSafe();


        if (isRanged)
        {
            if (animator != null)
            {
                animator.ResetTrigger(AttackHash);
                animator.SetTrigger(AttackHash);
            }
            else
            {
                AnimEvent_FireRangedBullet();
                AnimEvent_EndAttack();
            }
        }
        else
        {
            if (animator != null)
            {
                animator.ResetTrigger(AttackHash);
                animator.SetTrigger(AttackHash);
            }
            else
            {
                AnimEvent_ApplyMeleeHit();
                AnimEvent_EndAttack();
            }
        }

        return true;

    }

    private string GetAnimatorDebugInfo()
    {
        if (animator == null)
            return "animator=null";

        AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
        AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);

        string clipName = "no-clip";

        if (clips != null && clips.Length > 0 && clips[0].clip != null)
        {
            clipName = clips[0].clip.name;
        }

        return
            $"stateHash={current.shortNameHash}, " +
            $"normalizedTime={current.normalizedTime:F3}, " +
            $"isInTransition={animator.IsInTransition(0)}, " +
            $"clip={clipName}";
    }

    private void TryStartReload()
    {
        if (!isRanged) return;

        if (isReloading) return;

        if (magazineSize <= 0) return;


        // 재장전은 BulletPool과 관련이 없습니다. 
        // if (GetBulletPool() == null) return;


        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
        }

        reloadCoroutine = StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;

        //Debug.Log($"[EnemyCombatManager][Reload][START] time={Time.time:F2}, reloadTime={reloadTime:F2}");

        yield return new WaitForSeconds(reloadTime);

        currentAmmo = magazineSize;
        isReloading = false;
        reloadCoroutine = null;

        //Debug.Log($"[EnemyCombatManager][Reload][END] currentAmmo={currentAmmo}");
    }

    /// <summary>
    /// 공격 쿨타임 Coroutine 시작.
    /// </summary>
    private void StartAttackCooldown()
    {
        if (attackCooldownCoroutine != null)
        {
            StopCoroutine(attackCooldownCoroutine);
        }

        attackCooldownCoroutine = StartCoroutine(AttackCooldownRoutine());
    }

    /// <summary>
    /// 공격 쿨타임 관리 Coroutine.
    /// attackInterval 동안 다음 공격을 막습니다.
    /// </summary>
    private IEnumerator AttackCooldownRoutine()
    {
        isAttackCooldown = true;

        //Debug.Log(
        //    $"[EnemyCombatManager][Cooldown][START] " +
        //    $"time={Time.time:F2}, interval={attackInterval:F2}"
        //);

        yield return new WaitForSeconds(attackInterval);

        isAttackCooldown = false;
        attackCooldownCoroutine = null;

        //Debug.Log(
        //    $"[EnemyCombatManager][Cooldown][END] " +
        //    $"time={Time.time:F2}");
    }

    private void StartAttackFailSafe()
    {
        if (attackFailSafeCoroutine != null)
        {
            StopCoroutine(attackFailSafeCoroutine);
        }

        int sequenceId = attackSequenceId;
        attackFailSafeCoroutine = StartCoroutine(AttackFailSafeRoutine(sequenceId));
    }

    private IEnumerator AttackFailSafeRoutine(int sequenceId)
    {
        yield return new WaitForSeconds(attackFailSafeTime);

        if (isAttacking && attackSequenceId == sequenceId)
        {
            Debug.LogWarning(
                $"[EnemyCombatManager][FailSafe] Attack was not ended by Animation Event. Force ending. id={sequenceId}"
            );

            AnimEvent_EndAttack();
        }
    }

    /// <summary>
    /// Animation Event에서 호출할 메서드.
    /// Attack Animation의 실제 타격 프레임에 이벤트로 연결합니다.
    /// </summary>
    public void AnimEvent_ApplyMeleeHit()
    {

        if (logIgnoredAnimationEvents)
        {
            Debug.Log(
                $"[EnemyCombatManager][AnimEvent_ApplyMeleeHit] " +
                $"id={attackSequenceId}, " +
                $"time={Time.time:F2}, " +
                $"isAttacking={isAttacking}, " +
                $"isCooldown={isAttackCooldown}"
            );
        }

        if (isDying || enemyStatus != null && enemyStatus.IsDead)
            return;

        if (attackPoint == null)
        {
            Debug.LogWarning("[EnemyCombatManager][ApplyMeleeHit] AttackPoint is null.");
            return;
        }

        if (enemyAttackReaction != null)
        {
            enemyAttackReaction.PlayMeleeAttackReaction();
        }

        if (useBoxHit)
        {
            ApplyMeleeHitByBox();
        }
        else
        {
            ApplyMeleeHitBySphere();
        }
    }

    public void AnimEvent_FireRangedBullet()
    {

        //Debug.LogError(
        //    $"[TEST] AnimEvent_FireRangedBullet was called. owner={name}, frame={Time.frameCount}\n" +
        //    System.Environment.StackTrace
        //);

        //return;

        if (logIgnoredAnimationEvents)
        {
            Debug.Log(
                $"[EnemyCombatManager][FIRE_EVENT_ENTER] " +
                $"owner={name}, instance={GetInstanceID()}, " +
                $"id={attackSequenceId}, " +
                $"cached={(cachedAttackTarget != null ? cachedAttackTarget.name : "NULL")}, " +
                $"isAttacking={isAttacking}, isCooldown={isAttackCooldown}, " +
                $"{GetAnimatorDebugInfo()}"
            );
        }

        if (isDying || enemyStatus != null && enemyStatus.IsDead)
            return;

        if (!isRanged)
            return;

        Debug.Log(
            $"[EnemyCombatManager][FireEvent] " +
            $"id={attackSequenceId}, frame={Time.frameCount}, " +
            $"isAttacking={isAttacking}, firedId={firedAttackSequenceId}, " +
            $"{GetAnimatorDebugInfo()}"
        );

        // 공격이 이미 끝난 뒤 들어온 Animation Event는 무시합니다.
        // EndAttack 이후 Fire 이벤트가 다시 호출되는 현재 문제를 방어합니다.
        if (!isAttacking)
        {
            if (logIgnoredAnimationEvents)
            {
                Debug.Log(
                    $"[EnemyCombatManager][FireRangedBullet][IGNORED] " +
                    $"Event called while not attacking. " +
                    $"id={attackSequenceId}, owner={name}, {GetAnimatorDebugInfo()}"
                );
            }
            return;
        }

        // 같은 프레임에 중복 호출되는 이벤트 방어
        if (lastFireEventFrame == Time.frameCount)
        {
            Debug.Log(
                $"[EnemyCombatManager][FireRangedBullet][IGNORED] " +
                $"Duplicate fire event in same frame. " +
                $"id={attackSequenceId}, owner={name}, frame={Time.frameCount}"
            );
            return;
        }

        // 같은 공격 시퀀스에서 Fire 이벤트가 2번 이상 들어오는 상황 방어
        if (firedAttackSequenceId == attackSequenceId)
        {
            Debug.Log(
                $"[EnemyCombatManager][FireRangedBullet][IGNORED] " +
                $"Already processed fire event for this attack. " +
                $"id={attackSequenceId}, owner={name}, frame={Time.frameCount}, " +
                $"{GetAnimatorDebugInfo()}"
            );
            return;
        }

        // 공격 1회당 탄환 1발만 허용합니다.
        // 짧은 클립, 전이 재진입, 이벤트 중복 호출로 인한 중복 발사를 막습니다.
        if (hasFiredThisAttack)
        {
            if (logIgnoredAnimationEvents)
            {
                Debug.Log(
                    $"[EnemyCombatManager][FireRangedBullet][IGNORED] " +
                    $"Already fired this attack. " +
                    $"id={attackSequenceId}, owner={name}, {GetAnimatorDebugInfo()}"
                );
            }
            return;
        }

        if (cachedAttackTarget == null)
        {
            Debug.LogWarning(
                $"[EnemyCombatManager][FireRangedBullet][FAIL] Cached target is null. " +
                $"id={attackSequenceId}, owner={name}"
            );
            return;
        }

        if (attackPoint == null)
        {
            Debug.LogWarning(
                $"[EnemyCombatManager][FireRangedBullet][FAIL] AttackPoint is null. " +
                $"id={attackSequenceId}, owner={name}"
            );
            return;
        }

        if (currentAmmo <= 0)
        {
            TryStartReload();
            return;
        }

        EnemyBulletPool pool = GetBulletPool();

        if (pool == null)
        {
            Debug.LogWarning(
                $"[EnemyCombatManager][FireRangedBullet][FAIL] EnemyBulletPool is missing. " +
                $"id={attackSequenceId}, owner={name}");
            return;
        }

        Vector3 aimPoint = GetAimPoint(cachedAttackTarget);
        Vector3 direction = aimPoint - attackPoint.position;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning(
                $"[EnemyCombatManager][FireRangedBullet][FAIL] Invalid fire direction. " +
                $"id={attackSequenceId}, owner={name}");
            return;
        }

        direction.Normalize();

        // 여기서부터는 이번 공격의 Fire 이벤트를 처리한 것으로 봅니다.
        // 장애물에 막혀도 같은 공격 애니메이션 안에서 재발사를 허용하지 않습니다.
        firedAttackSequenceId = attackSequenceId;
        lastFireEventFrame = Time.frameCount;
        hasFiredThisAttack = true;

        if (checkLineOfSightBeforeFire && IsBlockedByObstacle(aimPoint))
        {
            Debug.Log(
                $"[EnemyCombatManager][FireRangedBullet][CANCELED] " +
                $"Line of sight blocked. id={attackSequenceId}, owner={name}"
            );
            return;
        }

        Quaternion rotation = Quaternion.LookRotation(direction);
        EnemyBullet bullet = pool.GetBullet(attackPoint.position, rotation);

        if (bullet == null)
        {
            Debug.LogWarning(
                $"[EnemyCombatManager][FireRangedBullet][FAIL] Pool returned null bullet. " +
                $"id={attackSequenceId}, owner={name}"
            );
            return;
        }

        // 실제 발사 성공 직전에 true로 바꿉니다.
        hasFiredThisAttack = true;

        // 실제 발사 연출
        if (enemyAttackReaction != null)
        {
            enemyAttackReaction.PlayRangedFireReaction();
        }

        bullet.Init(
            attackDamage,
            direction,
            targetLayer,
            obstacleLayer,
            gameObject
        );

        currentAmmo--;

        Debug.Log(
            $"[EnemyCombatManager][FireRangedBullet][SUCCESS] " +
            $"id={attackSequenceId}, owner={name}, ammo={currentAmmo}/{magazineSize}"
        );

        if (logIgnoredAnimationEvents)
        {
            Debug.Log($"[EnemyCombatManager][Fire] Ammo: {currentAmmo}/{magazineSize}");
        }
        if (currentAmmo <= 0)
        {
            TryStartReload();
        }
    }

    private Vector3 GetAimPoint(GameObject target)
    {
        Collider[] colliders = target.GetComponentsInChildren<Collider>();

        foreach (Collider col in colliders)
        {
            if (col == null)
                continue;

            if (col.isTrigger)
                continue;

            return col.bounds.center;
        }

        return target.transform.position + Vector3.up * 1.0f;
    }

    private bool IsBlockedByObstacle(Vector3 aimPoint)
    {
        if (obstacleLayer.value == 0)
            return false;

        Vector3 origin = attackPoint.position;
        Vector3 direction = aimPoint - origin;
        float distance = direction.magnitude;

        if (distance <= 0.0001f)
            return true;

        return Physics.Raycast(
            origin,
            direction.normalized,
            distance,
            obstacleLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    /// <summary>
    /// Animation Event에서 호출할 메서드.
    /// Attack Animation이 끝나는 지점에 이벤트로 연결합니다.
    /// </summary>
    public void AnimEvent_EndAttack()
    {


        //Debug.Log(
        //    $"[EnemyCombatManager][EndEvent] " +
        //    $"id={attackSequenceId}, frame={Time.frameCount}, " +
        //    $"isAttacking={isAttacking}, firedId={firedAttackSequenceId}, " +
        //    $"{GetAnimatorDebugInfo()}"
        //);

        if (!isAttacking)
        {
            if (logIgnoredAnimationEvents)
            {
                Debug.Log(
                    $"[EnemyCombatManager][EndAttack][IGNORED] " +
                    $"Event called while already ended. id={attackSequenceId}, owner={name}"
                );
            }
            return;
        }

        isAttacking = false;
        cachedAttackTarget = null;
        hasFiredThisAttack = false;
        firedAttackSequenceId = -1;
        lastFireEventFrame = -1;

        if (animator != null)
        {
            animator.ResetTrigger(AttackHash);
        }

        if (attackFailSafeCoroutine != null)
        {
            StopCoroutine(attackFailSafeCoroutine);
            attackFailSafeCoroutine = null;
        }

        if (logIgnoredAnimationEvents)
        {
            Debug.Log(
                $"[EnemyCombatManager][AnimEvent_EndAttack] Attack ended | " +
                $"id={attackSequenceId}, isAttacking={isAttacking}, isCooldown={isAttackCooldown}"
            );
        }
    }

    public void Dying()
    {
        if (isDying)
            return;

        if (enemyStatus == null)
        {
            Debug.LogWarning("[EnemyCombatManager][Dying] EnemyStatus is null.");
            return;
        }

        if (!enemyStatus.IsDead)
            return;


        isDying = true;

        Debug.Log($"[EnemyCombatManager][Dying] Death sequence started. owner={name}");

        // 1. 공격/재장전/쿨타임/타겟 상태 초기화
        ClearCombatState();

        // 2. 전투 관련 코루틴 중지
        StopAllCombatCoroutines();

        // 3. 이동 중지
        StopMovement();

        // 4. AI 판단 루프 중지
        StopAIController();

        // 5. 사망 애니메이션 실행
        PlayDeathAnimation();
    }
    private void ClearCombatState()
    {
        isAttacking = false;
        isAttackCooldown = false;
        isReloading = false;

        cachedAttackTarget = null;

        hasFiredThisAttack = false;
        firedAttackSequenceId = -1;
        lastFireEventFrame = -1;
    }
    private void StopAllCombatCoroutines()
    {
        if (attackCooldownCoroutine != null)
        {
            StopCoroutine(attackCooldownCoroutine);
            attackCooldownCoroutine = null;
        }

        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

        if (attackFailSafeCoroutine != null)
        {
            StopCoroutine(attackFailSafeCoroutine);
            attackFailSafeCoroutine = null;
        }
    }
    private void StopMovement()
    {
        // 1. NavMeshAgent 이동 중지
        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;

            // 사망 후 AI/BehaviorGraph가 다시 SetDestination 하는 것 방지
            agent.enabled = false;
        }

        // 2. Rigidbody 물리 영향 차단
        if (rigidbodyToStop != null)
        {
            if (!rigidbodyToStop.isKinematic)
            {
                rigidbodyToStop.linearVelocity = Vector3.zero;
                rigidbodyToStop.angularVelocity = Vector3.zero;
            }

            rigidbodyToStop.isKinematic = true;
            rigidbodyToStop.useGravity = false;
        }
    }

    private void StopAIController()
    {
        if (aiController != null)
        {
            aiController.enabled = false;
        }
    }
    private void PlayDeathAnimation()
    {
        if (animator == null)
        {
            Debug.LogWarning("[EnemyCombatManager][Dying] Animator is null. Complete death immediately.");

            if (enemyStatus != null)
            {
                enemyStatus.CompleteDeath();
            }
            else
            {
                Destroy(gameObject);
            }

            return;
        }

        animator.ResetTrigger(AttackHash);
        animator.SetBool(IsCombatModeHash, false);

        // 혹시 이전 프레임에 같은 Trigger가 남아있는 경우 방어
        animator.ResetTrigger(DieTriggerHash);
        animator.SetTrigger(DieTriggerHash);
    }

    public void AnimEvent_Die()
    {
        if (!isDying)
        {
            if (logIgnoredAnimationEvents)
            {
                Debug.Log($"[EnemyCombatManager][AnimEvent_Die][IGNORED] Not dying. owner={name}");
            }

            return;
        }

        Debug.Log($"[EnemyCombatManager][AnimEvent_Die] Death animation ended. owner={name}");

        // 죽음 애니메이션이 끝났으므로 최종 제거 요청
        if (enemyStatus != null)
        {
            enemyStatus.CompleteDeath();
        }
        else
        {
            Destroy(gameObject);
        }
    }


    public void SetCombatMode(bool value)
    {
        if (animator == null)
            return;

        animator.SetBool(IsCombatModeHash, value);
    }

    private void ApplyMeleeHitBySphere()
    {
        Collider[] hits = Physics.OverlapSphere(
            attackPoint.position,
            meleeHitRadius,
            targetLayer
        );

        ApplyDamageToHits(hits);
    }

    private void ApplyMeleeHitByBox()
    {
        Collider[] hits = Physics.OverlapBox(
            attackPoint.position,
            meleeBoxHalfExtents,
            attackPoint.rotation,
            targetLayer
        );

        ApplyDamageToHits(hits);
    }

    private void ApplyDamageToHits(Collider[] hits)
    {
        if (hits == null || hits.Length == 0)
        {
            Debug.Log("[EnemyCombatManager][ApplyDamageToHits] No target hit.");
            return;
        }

        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

        foreach (Collider hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();

            if (damageable == null)
            {
                Debug.Log($"[EnemyCombatManager] IDamageable is null");
                continue;
            }

            // 같은 대상이 여러 Collider를 가지고 있을 수 있으므로 중복 데미지 방지
            if (damagedTargets.Contains(damageable))
            {
                Debug.Log($"[EnemyCombatManager] IDamageable is Contained");
                continue;
            }

            damageable.OnDamaged(attackDamage);
            damagedTargets.Add(damageable);

            Debug.Log($"[EnemyCombatManager][Hit] Damaged target: {hit.name}, Damage: {attackDamage}");
        }
    }

    private void SyncCombatData()
    {
        if (enemyStatus == null)
        {
            Debug.LogWarning("[EnemyCombatManager] EnemyStatus is not available.");
            return;
        }

        EnemyData enemyData = enemyStatus.EnemyData;

        if (enemyData == null)
        {
            Debug.LogWarning("[EnemyCombatManager] EnemyData is not available.");
            return;
        }

        isRanged = enemyData.isRange;
        attackDamage = enemyData.attackDamage;
        attackRange = enemyData.attackRange;
        magazineSize = enemyData.magazineSize;
        currentAmmo = magazineSize;
        attackInterval = enemyData.attackInterval;
        reloadTime = enemyData.reloadTime;
        // projectile = enemyData.projectilePrefab;
    }
    private EnemyBulletPool GetBulletPool()
    {
        if (bulletPool == null)
        {
            bulletPool = EnemyBulletPool.Instance;
        }

        return bulletPool;
    }

    // 평면 거리 계산용
    private float GetPlanarDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }


    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos || attackPoint == null)
        {
            return;
        }

        if (useBoxHit)
        {
            Gizmos.matrix = Matrix4x4.TRS(
                attackPoint.position,
                attackPoint.rotation,
                Vector3.one
            );

            Gizmos.DrawWireCube(Vector3.zero, meleeBoxHalfExtents * 2f);
        }
        else
        {
            Gizmos.DrawWireSphere(attackPoint.position, meleeHitRadius);
        }
    }
}
