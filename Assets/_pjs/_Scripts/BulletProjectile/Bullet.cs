using UnityEngine;
using System.Collections;

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 15f;          // 총알 속도
    [SerializeField] private float lifeTime = 3f;       // 비활성화될 때까지의 시간
    private int damage;

    private WeaponData currentWeaponData;
    private Coroutine deactivateCoroutine;
    private TrailRenderer trail;

    void Awake()
    {
        trail = GetComponent<TrailRenderer>();
    }

    void OnEnable()
    {   
        // 지정된 시간(lifeTime) 후에 비활성화하는 코루틴 시작
        if (deactivateCoroutine != null) StopCoroutine(deactivateCoroutine);
        deactivateCoroutine = StartCoroutine(DeactivateAfterTime());
    }
    public void SetWeaponData(WeaponData weaponData)
    {
        if (weaponData == null) return;

        this.currentWeaponData = weaponData;

        // 무기 데이터에 선언되어 있는 스펙들을 총알 물리 엔진에 동기화합니다.
        this.damage = weaponData.damage;
    }
    void FixedUpdate()
    {
        transform.Translate(Vector3.forward * speed * Time.fixedDeltaTime);
    }

    private IEnumerator DeactivateAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);
        
        if (BulletManager.Instance != null)
        {
            BulletManager.Instance.ReturnBullet(gameObject);
        }
        else
        {
            // 만약 매니저가 씬에 없다면 본인만 비활성화
            gameObject.SetActive(false); 
        }
    }
    public void ResetTrail()
    {
        if (trail != null)
        {
            trail.enabled = false; // 트레일을 잠시 껐다가
            trail.Clear();         // 잔상을 깨끗하게 지우고
            trail.enabled = true;  // 다시 켭니다.
        }
    }
    private void OnTriggerEnter(Collider other)
    {        
        //     데미지 처리 예시
        if (other.CompareTag("Enemy"))
        {
            if (other.TryGetComponent<IDamageable>(out var target))
            {
                target.OnDamaged(damage);
            }
            ReturnToPool();
        }
        else if (other.CompareTag("Wall"))
        {
            ReturnToPool();
        }
    }
    private void ReturnToPool()
    {
        currentWeaponData = null;
        if (BulletManager.Instance != null)
        {
            BulletManager.Instance.ReturnBullet(gameObject);
        }
        else
        {
            gameObject.SetActive(false); 
        }
    }
}