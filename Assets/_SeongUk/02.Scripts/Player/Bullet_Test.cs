using UnityEngine;
using System.Collections;

public class Bullet_Test : MonoBehaviour
{
    [Header("Bullet Data")]
    [SerializeField] private float speed = 15f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private int damage = 10;

    [Header("SphereCast Hit Detection")]
    [Tooltip("Enemy, Wall, Obstacle 등 총알이 맞아야 하는 Layer를 포함합니다.")]
    [SerializeField] private LayerMask hitMask;

    [Tooltip("Wall, Ground, Obstacle 등 맞으면 사라질 Layer를 포함합니다.")]
    [SerializeField] private LayerMask obstacleMask;

    [Tooltip("총알 판정 두께입니다.")]
    [SerializeField] private float sphereCastRadius = 0.05f;

    [Tooltip("Trigger Collider도 SphereCast에 포함할지 여부입니다.")]
    [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;

    [Header("Bullet Visual")]
    [SerializeField] private bool bulletVisible = false;
    [SerializeField] private bool delayReturnForTrail = true;
    [SerializeField] private float trailReturnDelay = 0.05f;

    [Tooltip("피격 후 탄환 Mesh를 숨기고 Trail만 남길지 여부입니다. 테스트 중에는 false 권장.")]
    [SerializeField] private bool hideVisualOnHit = false;

    [Header("Fallback Trigger")]
    [Tooltip("SphereCast가 주 판정입니다. Trigger는 예외 상황 보조용입니다.")]
    [SerializeField] private bool useTriggerFallback = false;

    [Header("Debug")]
    [SerializeField] private bool debugLog = false;
    [SerializeField] private bool debugDrawMoveLine = false;

    private const int HitBufferSize = 16;

    private readonly RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];

    private Coroutine deactivateCoroutine;
    private Coroutine returnAfterTrailCoroutine;

    private TrailRenderer trail;
    private Collider bulletCollider;
    private Renderer[] renderers;

    private Vector3 previousPosition;
    private Vector3 moveDirection;

    private WeaponData currentWeaponData;

    private bool isArmed;
    private bool isReturning;
    private bool isHitProcessed;

    private void Awake()
    {
        trail = GetComponent<TrailRenderer>();
        bulletCollider = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void OnEnable()
    {
        isArmed = false;
        isReturning = false;
        isHitProcessed = false;

        SetColliderEnabled(true);
        SetVisualVisible(bulletVisible);

        // 중요:
        // BulletManager는 SetActive(true)를 먼저 호출합니다.
        // 그 뒤 외부 발사 코드가 위치/회전을 세팅할 수 있으므로,
        // 여기서는 previousPosition을 최종 확정하지 않습니다.
        previousPosition = transform.position;
        moveDirection = transform.forward;

        PrepareTrailBeforeArmed();
        RestartLifeTimer();
    }
    public void SetWeaponData(WeaponData weaponData)
    {
        if (weaponData == null) return;

        this.currentWeaponData = weaponData;

        // 무기 데이터에 선언되어 있는 스펙들을 총알 물리 엔진에 동기화합니다.
        this.damage = weaponData.damage;
    }
    private void OnDisable()
    {
        StopLifeTimer();
        StopReturnAfterTrailRoutine();

        isArmed = false;
        isReturning = false;
        isHitProcessed = false;
    }

    private void FixedUpdate()
    {
        if (isReturning || isHitProcessed)
            return;

        // 첫 FixedUpdate에서 현재 transform 기준으로 발사 기준점을 확정합니다.
        // BulletManager가 SetActive(true)를 먼저 하고,
        // 발사 코드가 그 뒤 position/rotation을 세팅하는 구조를 보정하기 위한 처리입니다.
        if (!isArmed)
        {
            ArmFromCurrentTransform();
        }

        float moveDistance = speed * Time.fixedDeltaTime;

        if (moveDistance <= 0f)
            return;

        if (debugDrawMoveLine)
        {
            Debug.DrawLine(
                previousPosition,
                previousPosition + moveDirection * moveDistance,
                Color.yellow,
                0.1f
            );
        }

        if (TryFindValidHit(moveDistance, out RaycastHit validHit))
        {
            ProcessHit(validHit);
            return;
        }

        MoveForward(moveDistance);
    }

    private void ArmFromCurrentTransform()
    {
        isArmed = true;

        previousPosition = transform.position;

        moveDirection = transform.forward;

        if (moveDirection.sqrMagnitude <= 0.0001f)
        {
            moveDirection = Vector3.forward;
        }

        moveDirection.Normalize();

        ResetTrailAtCurrentPosition();

        if (debugLog)
        {
            Debug.Log(
                $"[Bullet_Test][ARMED] " +
                $"name={name}, " +
                $"pos={previousPosition}, " +
                $"dir={moveDirection}, " +
                $"speed={speed}, " +
                $"damage={damage}, " +
                $"hitMask={hitMask.value}, " +
                $"obstacleMask={obstacleMask.value}"
            );
        }
    }

    private bool TryFindValidHit(float moveDistance, out RaycastHit selectedHit)
    {
        selectedHit = default;

        int hitCount = Physics.SphereCastNonAlloc(
            previousPosition,
            sphereCastRadius,
            moveDirection,
            hitBuffer,
            moveDistance,
            hitMask,
            triggerInteraction
        );

        if (hitCount <= 0)
            return false;

        bool found = false;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = hitBuffer[i];
            Collider hitCollider = hit.collider;

            if (ShouldIgnoreCollider(hitCollider))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                selectedHit = hit;
                found = true;
            }
        }

        return found;
    }

    private bool ShouldIgnoreCollider(Collider targetCollider)
    {
        if (targetCollider == null)
            return true;

        // 자기 자신의 Collider는 무시합니다.
        if (targetCollider == bulletCollider)
            return true;

        // Bullet 자식 Collider도 무시합니다.
        if (targetCollider.transform.IsChildOf(transform))
            return true;

        // Player 태그를 hitMask에 실수로 넣었을 때 바로 사라지는 것을 막습니다.
        // 가능하면 Layer Collision Matrix / hitMask에서 Player를 빼는 것이 더 좋습니다.
        if (targetCollider.CompareTag("Player"))
            return true;

        return false;
    }

    private void MoveForward(float moveDistance)
    {
        Vector3 nextPosition = previousPosition + moveDirection * moveDistance;

        transform.position = nextPosition;
        previousPosition = nextPosition;
    }

    private void ProcessHit(RaycastHit hit)
    {
        if (isReturning || isHitProcessed)
            return;

        isHitProcessed = true;

        Collider other = hit.collider;

        if (other == null)
        {
            StartReturnToPool();
            return;
        }

        Vector3 hitPoint = hit.point;
        Vector3 hitNormal = hit.normal;

        // SphereCast가 간혹 유효하지 않은 normal을 줄 경우 방어합니다.
        if (hitNormal.sqrMagnitude <= 0.0001f)
        {
            hitNormal = -moveDirection;
        }

        // VFX가 탄환 진행 반대 방향을 향하도록 보정합니다.
        if (Vector3.Dot(hitNormal, moveDirection) > 0f)
        {
            hitNormal = -hitNormal;
        }

        // Trail이 피격 지점까지 이어지도록 위치를 먼저 이동합니다.
        transform.position = hitPoint;
        previousPosition = hitPoint;

        if (debugLog)
        {
            Debug.Log(
                $"[Bullet_Test][HIT] " +
                $"hit={other.name}, " +
                $"root={other.transform.root.name}, " +
                $"layer={LayerMask.LayerToName(other.gameObject.layer)}, " +
                $"hasDamageable={other.GetComponentInParent<IDamageable>() != null}, " +
                $"point={hitPoint}"
            );
        }

        bool damaged = TryApplyDamageAndReaction(
            other,
            hitPoint,
            moveDirection,
            hitNormal
        );

        if (damaged)
        {
            StartReturnToPool();
            return;
        }

        if (IsInLayerMask(other.gameObject.layer, obstacleMask) || other.CompareTag("Wall"))
        {
            StartReturnToPool();
            return;
        }

        // hitMask에 포함된 비데미지 대상도 기본적으로 총알을 멈추게 합니다.
        StartReturnToPool();
    }

    private bool TryApplyDamageAndReaction(
        Collider other,
        Vector3 hitPoint,
        Vector3 bulletDirection,
        Vector3 hitNormal)
    {
        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        if (damageable == null)
            return false;

        Component damageableComponent = damageable as Component;

        GameObject targetObject = damageableComponent != null
            ? damageableComponent.gameObject
            : other.gameObject;

        HitReactionInfo hitInfo = new HitReactionInfo(
            hitPoint,
            bulletDirection,
            hitNormal,
            damage,
            gameObject,
            targetObject
        );

        damageable.OnDamaged(damage);

        IHitReactionReceiver reactionReceiver =
            other.GetComponentInParent<IHitReactionReceiver>();

        reactionReceiver?.ReceiveHitReaction(hitInfo);

        if (debugLog)
        {
            Debug.Log(
                $"[Bullet_Test][DAMAGE] " +
                $"target={targetObject.name}, " +
                $"damage={damage}"
            );
        }

        return true;
    }

    /// <summary>
    /// SphereCast가 주 판정입니다.
    /// 이 Trigger는 총알이 Collider 내부에서 시작하는 예외 상황 보조용입니다.
    /// 기본적으로 useTriggerFallback=false를 권장합니다.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (!useTriggerFallback)
            return;

        if (isReturning || isHitProcessed)
            return;

        if (ShouldIgnoreCollider(other))
            return;

        Vector3 hitPoint = other.ClosestPoint(transform.position);

        if ((hitPoint - transform.position).sqrMagnitude < 0.0001f)
        {
            hitPoint = transform.position - moveDirection * 0.05f;
        }

        Vector3 hitNormal = -moveDirection;

        isHitProcessed = true;

        bool damaged = TryApplyDamageAndReaction(
            other,
            hitPoint,
            moveDirection,
            hitNormal
        );

        if (damaged || IsInLayerMask(other.gameObject.layer, obstacleMask) || other.CompareTag("Wall"))
        {
            transform.position = hitPoint;
            previousPosition = hitPoint;
            StartReturnToPool();
        }
    }

    private IEnumerator DeactivateAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);
        ReturnToPoolImmediate();
    }

    private void StartReturnToPool()
    {
        if (isReturning)
            return;

        isReturning = true;

        StopLifeTimer();

        // 충돌 후 추가 판정 방지.
        SetColliderEnabled(false);

        if (hideVisualOnHit)
        {
            SetVisualVisible(false);
        }

        if (delayReturnForTrail && trailReturnDelay > 0f)
        {
            StopReturnAfterTrailRoutine();
            returnAfterTrailCoroutine = StartCoroutine(ReturnAfterTrailDelay());
        }
        else
        {
            ReturnToPoolImmediate();
        }
    }

    private IEnumerator ReturnAfterTrailDelay()
    {
        yield return new WaitForSeconds(trailReturnDelay);
        ReturnToPoolImmediate();
    }

    private void ReturnToPoolImmediate()
    {
        StopLifeTimer();
        StopReturnAfterTrailRoutine();

        isReturning = true;
        isHitProcessed = true;
        isArmed = false;

        if (BulletManager.Instance != null)
        {
            BulletManager.Instance.ReturnBullet(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void RestartLifeTimer()
    {
        StopLifeTimer();
        deactivateCoroutine = StartCoroutine(DeactivateAfterTime());
    }

    private void StopLifeTimer()
    {
        if (deactivateCoroutine != null)
        {
            StopCoroutine(deactivateCoroutine);
            deactivateCoroutine = null;
        }
    }

    private void StopReturnAfterTrailRoutine()
    {
        if (returnAfterTrailCoroutine != null)
        {
            StopCoroutine(returnAfterTrailCoroutine);
            returnAfterTrailCoroutine = null;
        }
    }

    private void PrepareTrailBeforeArmed()
    {
        if (trail == null)
            return;

        trail.emitting = false;
        trail.Clear();
    }

    private void ResetTrailAtCurrentPosition()
    {
        if (trail == null)
            return;

        trail.emitting = false;
        trail.Clear();
        trail.emitting = true;
    }

    /// <summary>
    /// 기존 외부 호출 호환용.
    /// 기존 발사 코드에서 bullet.ResetTrail()을 호출해도 문제 없도록 유지합니다.
    /// </summary>
    public void ResetTrail()
    {
        if (trail == null)
            return;

        trail.emitting = false;
        trail.Clear();

        if (isArmed && !isReturning)
        {
            trail.emitting = true;
        }
    }

    private void SetColliderEnabled(bool enabled)
    {
        if (bulletCollider != null)
        {
            bulletCollider.enabled = enabled;
        }
    }

    private void SetVisualVisible(bool visible)
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];

            if (targetRenderer == null)
                continue;

            // TrailRenderer는 꺼버리면 피격 후 궤적이 바로 사라집니다.
            if (targetRenderer is TrailRenderer)
                continue;

            targetRenderer.enabled = visible;
        }
    }

    private bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 direction = Application.isPlaying && moveDirection.sqrMagnitude > 0.0001f
            ? moveDirection.normalized
            : transform.forward;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sphereCastRadius);
        Gizmos.DrawLine(transform.position, transform.position + direction * 1.0f);
    }
#endif
}
