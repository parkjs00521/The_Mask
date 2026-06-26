using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BulletManager : MonoBehaviour
{
    public static BulletManager Instance { get; private set; }
    public static event Action OnAmmoChanged;
    public static event Action OnReloadStarted;  
    public static event Action OnReloadFinished;

    private GameObject currentBulletPrefab;
    private int magSize;
    private int totalAmmo;
    private float reloadTime;

    private int currentMag;
    private bool isReloading = false;

    private Dictionary<WeaponData, int> ammoInventory = new Dictionary<WeaponData, int>();
    private Dictionary<WeaponData, int> magInventory = new Dictionary<WeaponData, int>();
    private WeaponData currentWeaponData;

    private Queue<GameObject> pool = new Queue<GameObject>();

    public int CurrentMag => currentMag;
    public int TotalAmmo => totalAmmo;
    public bool IsReloading => isReloading;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) && !isReloading && currentMag < magSize && totalAmmo > 0)
        {
            StartCoroutine(Reload());
        }
    }

    public void ChangeWeaponSettings(WeaponData newWeapon)
    {
        if (newWeapon == null || newWeapon.bulletPrefab == null) return;

        if (currentWeaponData != null)
        {
            ammoInventory[currentWeaponData] = totalAmmo;
            magInventory[currentWeaponData] = currentMag;
        }

        if (isReloading)
        {
            OnReloadFinished?.Invoke();
            // 싱글톤 사운드로 넘어가면서 무기 교체 시 장전음을 강제 중단하고 싶다면 
            // SoundManager에 Stop 기능을 얹거나, 장전 애니메이션의 오디오 트리거로 연동하는 것이 좋습니다.
        }

        StopAllCoroutines();
        isReloading = false;

        currentWeaponData = newWeapon;
        currentBulletPrefab = newWeapon.bulletPrefab;
        magSize = newWeapon.magSize;
        reloadTime = newWeapon.reloadTime;

        if (!ammoInventory.ContainsKey(newWeapon))
        {
            ammoInventory[newWeapon] = newWeapon.defaultTotalAmmo;
            magInventory[newWeapon] = newWeapon.magSize;
        }

        totalAmmo = ammoInventory[newWeapon];
        currentMag = magInventory[newWeapon];

        ClearPool();
        InitializePool();
        OnAmmoChanged?.Invoke();
        Debug.Log($"무기 세팅 교체 완료: {newWeapon.weaponName} (탄창: {currentMag}/{magSize}, 예비: {totalAmmo})");
    }

    // ★ 사운드 요청을 위해 플레이어의 총구(firePoint) 좌표를 인자로 받아옵니다.
    public GameObject GetBullet(Vector3 firePointPosition)
    {
        if (isReloading || currentBulletPrefab == null) return null;

        // 1. 탄창이 비어있을 때 사격 버튼 예외 처리
        if (currentMag <= 0)
        {
            if (totalAmmo > 0)
            {
                StartCoroutine(Reload());
            }
            else
            {
                // 완전히 예비 탄창까지 없는 상태라면 화면 전체에 "딸각" 2D 사운드 요청
                if (currentWeaponData != null && SoundManager.Instance != null)
                {
                    SoundManager.Instance.Play2DSFX(currentWeaponData.emptyMagSound);
                }
            }
            return null;
        }

        currentMag--;
        OnAmmoChanged?.Invoke();
        magInventory[currentWeaponData] = currentMag; 

        // 2. 정상 사격 성공 시 총구 위치(3D)에서 고유 발사음 재생 요청
        if (currentWeaponData != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.Play3DSFX(currentWeaponData.fireSound, firePointPosition);
        }

        GameObject bullet = (pool.Count == 0) ? CreateNewBullet() : pool.Dequeue();

        bullet.transform.SetParent(null); 
        bullet.SetActive(true);
        return bullet;
    }

    private IEnumerator Reload()
    {
        isReloading = true;
        OnReloadStarted?.Invoke(); 
        OnAmmoChanged?.Invoke();   

        // 수정 필요
        if (currentWeaponData != null && SoundManager.Instance != null)
        {
            var player = FindFirstObjectByType<PlayerController>();
            Vector3 soundPosition = player != null ? player.transform.position : transform.position;

            SoundManager.Instance.Play3DSFX(currentWeaponData.reloadSound, soundPosition);
        }

        yield return new WaitForSeconds(reloadTime);

        int amountNeeded = magSize - currentMag;
        if (totalAmmo >= amountNeeded)
        {
            currentMag += amountNeeded;
            totalAmmo -= amountNeeded;
        }
        else
        {
            currentMag += totalAmmo;
            totalAmmo = 0;
        }

        magInventory[currentWeaponData] = currentMag;
        ammoInventory[currentWeaponData] = totalAmmo;

        isReloading = false;
        OnReloadFinished?.Invoke(); 
        OnAmmoChanged?.Invoke();
    }

    public void AddAmmo(int amount)
    {
        totalAmmo += amount;
        if(currentWeaponData != null) ammoInventory[currentWeaponData] = totalAmmo;
        OnAmmoChanged?.Invoke();   
    }

    public void ReturnBullet(GameObject bullet)
    {
        bullet.SetActive(false);
        bullet.transform.SetParent(transform); 
        pool.Enqueue(bullet);
    }

    void InitializePool()
    {
        for (int i = 0; i < magSize + 10; i++)
        {
            pool.Enqueue(CreateNewBullet());
        }
    }

    GameObject CreateNewBullet()
    {
        if (currentBulletPrefab == null) return null;
        GameObject bullet = Instantiate(currentBulletPrefab, transform);
        bullet.SetActive(false);
        return bullet;
    }

    private void ClearPool()
    {
        while (pool.Count > 0)
        {
            Destroy(pool.Dequeue());
        }
    }
}