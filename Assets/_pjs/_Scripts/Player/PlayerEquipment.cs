using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    [Header("현재 장착 데이터")]
    [SerializeField] private WeaponData currentWeaponData;

    [Header("무기 부착 위치")]
    [SerializeField] private Transform handMountPoint;   
    [SerializeField] private Transform backMountPoint;   

    public bool IsArmed { get; private set; } = false;
    public WeaponData CurrentWeapon => currentWeaponData;

    private GameObject spawnedWeapon;

    private void Start()
    {
        InitializeWeapon();
    }

    public void InitializeWeapon()
    {
        if (spawnedWeapon != null) Destroy(spawnedWeapon);

        if (currentWeaponData != null && currentWeaponData.weaponPrefab != null && backMountPoint != null)
        {
            spawnedWeapon = Instantiate(currentWeaponData.weaponPrefab, backMountPoint.position, backMountPoint.rotation);
            spawnedWeapon.transform.SetParent(backMountPoint);
            spawnedWeapon.transform.localPosition = Vector3.zero;
            spawnedWeapon.transform.localRotation = Quaternion.identity;

            // ★ [추가] 초기 무기가 설정되었을 때 BulletManager에 전달
            if (BulletManager.Instance != null)
            {
                BulletManager.Instance.ChangeWeaponSettings(currentWeaponData);
            }
        }
    }

    public bool ToggleWeapon()
    {
        if (spawnedWeapon == null) return false;

        IsArmed = !IsArmed;
        Transform targetParent = IsArmed ? handMountPoint : backMountPoint;

        if (targetParent != null)
        {
            spawnedWeapon.transform.SetParent(targetParent);
            spawnedWeapon.transform.localPosition = Vector3.zero;
            spawnedWeapon.transform.localRotation = Quaternion.identity;
        }

        return IsArmed;
    }

    public void ChangeWeapon(WeaponData newWeaponData)
    {
        currentWeaponData = newWeaponData;
        InitializeWeapon();
    }
}