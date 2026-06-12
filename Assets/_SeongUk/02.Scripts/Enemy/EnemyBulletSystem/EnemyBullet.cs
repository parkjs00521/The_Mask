using UnityEngine;
using System.Collections;

public class EnemyBullet : MonoBehaviour
{
    [SerializeField] private float speed = 15f;
    [SerializeField] private float lifeTime = 3f;

    private int damage;
    private LayerMask targetLayer;
    private LayerMask obstacleLayer;
    private GameObject owner;

    private Coroutine deactivateCoroutine;
    private TrailRenderer trail;
    private bool isReturned;

    void Awake()
    {
        trail = GetComponent<TrailRenderer>();
    }

    //void OnEnable()
    //{
    //    if (deactivateCoroutine != null)
    //    {
    //        StopCoroutine(deactivateCoroutine);
    //    }

    //    deactivateCoroutine = StartCoroutine(DeactivateAfterTime());
    //}
    private void OnDisable()
    {
        StopLifeTimer();
        owner = null;
        isReturned = true;
    }

    public void Init(
        int damage,
        Vector3 direction,
        LayerMask targetLayer,
        LayerMask obstacleLayer,
        GameObject owner)
    {
        this.damage = damage;
        this.targetLayer = targetLayer;
        this.obstacleLayer = obstacleLayer;
        this.owner = owner;
        isReturned = false;

        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        ResetTrail();
        RestartLifeTimer();
    }

    void FixedUpdate()
    {
        transform.Translate(Vector3.forward * speed * Time.fixedDeltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isReturned)
            return;

        if (IsOwnerCollider(other))
            return;

        if (TryGetValidDamageable(other, out IDamageable damageable))
        {
            damageable.OnDamaged(damage);
            ReturnToPool();
            return;
        }

        if (IsInLayerMask(other.gameObject.layer, obstacleLayer))
        {
            ReturnToPool();
        }
    }

    private bool TryGetValidDamageable(Collider other, out IDamageable damageable)
    {
        damageable = other.GetComponentInParent<IDamageable>();

        if (damageable == null)
            return false;

        // Child Collider의 Layer가 Default이고,
        // PlayerStatus가 붙은 Root만 Player Layer인 경우까지 대응.
        Component damageableComponent = damageable as Component;

        if (IsInLayerMask(other.gameObject.layer, targetLayer))
            return true;

        if (damageableComponent != null &&
            IsInLayerMask(damageableComponent.gameObject.layer, targetLayer))
            return true;

        return false;
    }

    private bool IsOwnerCollider(Collider other)
    {
        if (owner == null)
            return false;

        if (other.gameObject == owner)
            return true;

        return other.transform.IsChildOf(owner.transform);
    }

    private bool IsInLayerMask(int layer, LayerMask layerMask)
    {
        return (layerMask.value & (1 << layer)) != 0;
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

    private IEnumerator DeactivateAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);
        ReturnToPool();
    }


    public void ResetTrail()
    {
        if (trail == null)
            return;

        trail.enabled = false;
        trail.Clear();
        trail.enabled = true;
    }

    private void ReturnToPool()
    {
        if (isReturned)
            return;

        isReturned = true;
        StopLifeTimer();
        owner = null;

        if (EnemyBulletPool.Instance != null)
        {
            EnemyBulletPool.Instance.ReturnBullet(this);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
