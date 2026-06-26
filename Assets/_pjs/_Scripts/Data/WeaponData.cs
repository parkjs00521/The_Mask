using UnityEngine;

[CreateAssetMenu(fileName = "NewWeaponData", menuName = "ScriptableObjects/WeaponData", order = 1)]
public class WeaponData : ScriptableObject
{
    [Header("무기 정보")]
    public string weaponName;
    public GameObject weaponPrefab;

    [Header("전투 능력치")]
    public float fireRate = 0.2f;
    public float maxDistance = 100f;
    public int damage = 10;

    [Header("카메라 설정")]
    public float aimWalkSpeed = 2.5f;

    // ★ [추가] 무기별 탄약 및 탄창 데이터 생성
    [Header("탄약 설정")]
    public GameObject bulletPrefab;      // 이 무기가 발사할 총알 프리팹
    public int magSize = 20;             // 탄창 크기
    public int defaultTotalAmmo = 60;    // 처음 획득 시 기본 소지 예비 탄약
    public float reloadTime = 2f;        // 재장전 걸리는 시간

    [Header("SFX 설정")]
    public AudioClip fireSound;
    public AudioClip reloadSound;
    public AudioClip emptyMagSound;

}