using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BulletManager : MonoBehaviour
{
    public static BulletManager Instance { get; private set; }
    public static event Action OnAmmoChanged;
    public static event Action OnReloadStarted;  // ★ 추가: 재장전 시작 이벤트
    public static event Action OnReloadFinished;

    // 인스펙터 고정 변수 제거 (WeaponData에서 동적으로 받아옴)
    private GameObject currentBulletPrefab;
    private int magSize;
    private int totalAmmo;
    private float reloadTime;

    private int currentMag;
    private bool isReloading = false;

    // 무기별 실시간 탄약 상태를 추적하기 위한 딕셔너리 (무기 바꿨을 때 남은 탄약 보존용)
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

    /// <summary>
    /// ★ [핵심 추가] 무기가 바뀔 때 PlayerEquipment에 의해 호출되어 데이터를 교체하는 함수
    /// </summary>
    public void ChangeWeaponSettings(WeaponData newWeapon)
    {
        if (newWeapon == null || newWeapon.bulletPrefab == null) return;

        // 1. 현재 무기 상태 저장 (이전 무기가 있었다면 탄약 백업)
        if (currentWeaponData != null)
        {
            ammoInventory[currentWeaponData] = totalAmmo;
            magInventory[currentWeaponData] = currentMag;
        }

        if (isReloading)
        {
            OnReloadFinished?.Invoke();
        }
        // 재장전 중 무기 교체 시 코루틴 정지
        StopAllCoroutines();
        isReloading = false;

        currentWeaponData = newWeapon;
        currentBulletPrefab = newWeapon.bulletPrefab;
        magSize = newWeapon.magSize;
        reloadTime = newWeapon.reloadTime;

        // 2. 이 무기를 처음 쓰는 거라면 초기 데이터 설정, 써본 무기라면 저장된 탄약 데이터 불러오기
        if (!ammoInventory.ContainsKey(newWeapon))
        {
            ammoInventory[newWeapon] = newWeapon.defaultTotalAmmo;
            magInventory[newWeapon] = newWeapon.magSize;
        }

        totalAmmo = ammoInventory[newWeapon];
        currentMag = magInventory[newWeapon];

        // 3. 무기가 바뀌었으므로 기존 오브젝트 풀을 비우고 새 총알 풀 생성
        ClearPool();
        InitializePool();
        OnAmmoChanged?.Invoke();
        Debug.Log($"무기 세팅 교체 완료: {newWeapon.weaponName} (탄창: {currentMag}/{magSize}, 예비: {totalAmmo})");
    }

    public GameObject GetBullet()
    {
        if (isReloading || currentBulletPrefab == null) return null;

        if (currentMag <= 0)
        {
            if (totalAmmo > 0)
            {
                StartCoroutine(Reload());
            }
            return null;
        }

        currentMag--;
        OnAmmoChanged?.Invoke();
        magInventory[currentWeaponData] = currentMag; // 실시간 백업

        GameObject bullet = (pool.Count == 0) ? CreateNewBullet() : pool.Dequeue();

        bullet.transform.SetParent(null); 
        bullet.SetActive(true);
        return bullet;
    }

    private IEnumerator Reload()
    {
        isReloading = true;
        OnReloadStarted?.Invoke(); // ★ 추가: 재장전 애니메이션 시작 신호 보냄
        OnAmmoChanged?.Invoke();   // UI에 "RELOADING..." 띄우기용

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
        OnReloadFinished?.Invoke(); // ★ 추가: 재장전 완료 신호 보냄 (애니메이션 종료)
        OnAmmoChanged?.Invoke();
    }

    public void AddAmmo(int amount)
    {
        totalAmmo += amount;
        if(currentWeaponData != null) ammoInventory[currentWeaponData] = totalAmmo;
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

    // 풀 초기화 함수
    private void ClearPool()
    {
        while (pool.Count > 0)
        {
            Destroy(pool.Dequeue());
        }
    }
}