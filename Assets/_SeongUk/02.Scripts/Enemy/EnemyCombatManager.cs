using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyCombatManager : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private EnemyStatus enemyStatus;
    [SerializeField] private EnemyBulletPool bulletPool;
    [SerializeField] private Animator animator;

    [Header("Combat Data")]
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackFailSafeTime = 2.0f;

    private Coroutine attackFailSafeCoroutine;

    [Header("Melee Hit Setting")]
    [SerializeField] private bool useBoxHit = false;
    [SerializeField] private float meleeHitRadius = 0.8f;
    [SerializeField] private Vector3 meleeBoxHalfExtents = new Vector3(0.5f, 0.5f, 0.8f);

    [Header("Ranged Hit Setting")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private bool checkLineOfSightBeforeFire = true;

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;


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
    private int attackSequenceId = 0;

    private GameObject cachedAttackTarget;
    private Coroutine attackCooldownCoroutine;
    private Coroutine reloadCoroutine;

    private static readonly int AttackHash = Animator.StringToHash("Attack");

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
        if (enemyStatus != null)
        {
            SyncCombatData();
        }
    }

    /// <summary>
    /// 공격 가능한 상태인지 확인합니다.
    /// 실제 데미지를 주지는 않습니다.
    /// </summary>
    public bool CanAttack(GameObject target)
    {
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

        Debug.Log(
            $"[EnemyCombatManager][TryAttack][START] " +
            $"id={attackSequenceId}, " +
            $"time={Time.time:F2}, " +
            $"target={target.name}, " +
            $"isAttackingBefore={isAttacking}, " +
            $"isCooldownBefore={isAttackCooldown}"
        );


        cachedAttackTarget = target;

        isAttacking = true;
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

                Debug.Log(
                    $"[EnemyCombatManager][Animator] SetTrigger Attack | " +
                    $"id={attackSequenceId}, " +
                    $"currentState={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}, " +
                    $"normalizedTime={animator.GetCurrentAnimatorStateInfo(0).normalizedTime:F2}"
                );
            }
            else
            {
                // Animator가 없는 테스트 상황에서는 즉시 판정할 수도 있음.
                AnimEvent_ApplyMeleeHit();
                AnimEvent_EndAttack();
            }
        }

        return true;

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

        Debug.Log($"[EnemyCombatManager][Reload][START] time={Time.time:F2}, reloadTime={reloadTime:F2}");

        yield return new WaitForSeconds(reloadTime);

        currentAmmo = magazineSize;
        isReloading = false;
        reloadCoroutine = null;

        Debug.Log($"[EnemyCombatManager][Reload][END] currentAmmo={currentAmmo}");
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

        Debug.Log(
            $"[EnemyCombatManager][Cooldown][START] " +
            $"time={Time.time:F2}, interval={attackInterval:F2}"
        );

        yield return new WaitForSeconds(attackInterval);

        isAttackCooldown = false;
        attackCooldownCoroutine = null;

        Debug.Log(
            $"[EnemyCombatManager][Cooldown][END] " +
            $"time={Time.time:F2}");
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
        Debug.Log(
            $"[EnemyCombatManager][AnimEvent_ApplyMeleeHit] " +
            $"id={attackSequenceId}, " +
            $"time={Time.time:F2}, " +
            $"isAttacking={isAttacking}, " +
            $"isCooldown={isAttackCooldown}"
        );

        if (attackPoint == null)
        {
            Debug.LogWarning("[EnemyCombatManager][ApplyMeleeHit] AttackPoint is null.");
            return;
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
        if (!isRanged)
            return;

        if (cachedAttackTarget == null)
        {
            Debug.LogWarning("[EnemyCombatManager][FireRangedBullet] Cached target is null.");
            return;
        }

        if (attackPoint == null)
        {
            Debug.LogWarning("[EnemyCombatManager][FireRangedBullet] AttackPoint is null.");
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
            Debug.LogWarning("[EnemyCombatManager][FireRangedBullet] EnemyBulletPool is missing.");
            return;
        }

        Vector3 aimPoint = GetAimPoint(cachedAttackTarget);
        Vector3 direction = aimPoint - attackPoint.position;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning("[EnemyCombatManager][FireRangedBullet] Invalid fire direction.");
            return;
        }

        direction.Normalize();

        if (checkLineOfSightBeforeFire && IsBlockedByObstacle(aimPoint))
        {
            Debug.Log("[EnemyCombatManager][FireRangedBullet] Fire canceled. Line of sight blocked.");
            return;
        }

        Quaternion rotation = Quaternion.LookRotation(direction);
        EnemyBullet bullet = pool.GetBullet(attackPoint.position, rotation);

        if (bullet == null)
            return;

        bullet.Init(
            attackDamage,
            direction,
            targetLayer,
            obstacleLayer,
            gameObject
        );

        currentAmmo--;

        Debug.Log($"[EnemyCombatManager][Fire] Ammo: {currentAmmo}/{magazineSize}");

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
        isAttacking = false;
        cachedAttackTarget = null;

        if (attackFailSafeCoroutine != null)
        {
            StopCoroutine(attackFailSafeCoroutine);
            attackFailSafeCoroutine = null;
        }

        Debug.Log(
            $"[EnemyCombatManager][AnimEvent_EndAttack] Attack ended | " +
            $"id={attackSequenceId}, " +
            $"time={Time.time:F2}, " +
            $"isAttacking={isAttacking}, " +
            $"isCooldown={isAttackCooldown}"
        );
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

    private void OnDisable()
    {
        isAttacking = false;
        isAttackCooldown = false;
        isReloading = false;
        cachedAttackTarget = null;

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
