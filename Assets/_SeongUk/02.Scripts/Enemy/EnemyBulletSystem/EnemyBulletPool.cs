using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBulletPool : MonoBehaviour
{
    public static EnemyBulletPool Instance { get; private set; }

    [Header("Pool Settings")]
    [SerializeField] private EnemyBullet enemyBulletPrefab;
    [SerializeField] private int startPoolSize = 50;

    private readonly Queue<EnemyBullet> pool = new Queue<EnemyBullet>();
    private readonly HashSet<EnemyBullet> pooledSet = new HashSet<EnemyBullet>();
    private bool isInitialized;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        InitializePool();
    }

    public EnemyBullet GetBullet(Vector3 position, Quaternion rotation)
    {

        if (enemyBulletPrefab == null)
        {
            Debug.LogError("[EnemyBulletPool] Enemy Bullet Prefab is missing.");
            return null;
        }

        EnemyBullet bullet = pool.Count > 0 ? pool.Dequeue() : CreateNewBullet();

        if (bullet == null)
        {
            Debug.LogError("[EnemyBulletPool] Failed to get bullet.");
            return null;
        }

        pooledSet.Remove(bullet);

        bullet.transform.SetParent(null);
        bullet.transform.SetPositionAndRotation(position, rotation);
        bullet.gameObject.SetActive(true);

        return bullet;
    }

    public void ReturnBullet(EnemyBullet bullet)
    {
        if (bullet == null)
            return;

        if (pooledSet.Contains(bullet))
            return;

        bullet.gameObject.SetActive(false);
        bullet.transform.SetParent(transform);

        pool.Enqueue(bullet);
        pooledSet.Add(bullet);
    }

    private void InitializePool()
    {
        if (isInitialized)
            return;

        if (enemyBulletPrefab == null)
        {
            Debug.LogError("[EnemyBulletPool] Enemy Bullet Prefab is missing.");
            return;
        }

        int safePoolSize = Mathf.Max(0, startPoolSize);

        for (int i = 0; i < safePoolSize; i++)
        {
            EnemyBullet bullet = CreateNewBullet();

            if (bullet != null)
            {
                pool.Enqueue(bullet);
                pooledSet.Add(bullet);
            }
        }

        isInitialized = true;
    }

    EnemyBullet CreateNewBullet()
    {
        if (enemyBulletPrefab == null)
            return null;

        EnemyBullet bullet = Instantiate(enemyBulletPrefab, transform);

        bullet.gameObject.SetActive(false);
        return bullet;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        startPoolSize = Mathf.Max(0, startPoolSize);
    }
#endif
}
