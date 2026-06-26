using UnityEngine;

public class EnemyAttackReaction : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private EnemyStatus enemyStatus;

    [Header("Ranged VFX")]
    [SerializeField] private GameObject fireVfxPrefab;
    [SerializeField] private Transform muzzlePoint;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] rangedFireClips;
    [SerializeField] private AudioClip[] meleeAttackClips;

    [Header("Audio Option")]
    [SerializeField, Range(0f, 1f)] private float volume = 1.0f;
    [SerializeField] private bool configureAs3DSound = true;
    [SerializeField] private float minDistance = 2.0f;
    [SerializeField] private float maxDistance = 20.0f;
    [SerializeField] private AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

    [Header("Spawn Option")]
    [SerializeField] private float destroyDelay = 1.0f;

    private bool isRange;

    private void Awake()
    {
        if (enemyStatus == null)
        {
            enemyStatus = GetComponent<EnemyStatus>();
        }

        if (enemyStatus != null && enemyStatus.EnemyData != null)
        {
            isRange = enemyStatus.EnemyData.isRange;
        }
        else
        {
            Debug.LogWarning("[EnemyAttackReaction] EnemyStatus or EnemyData is missing.");
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource != null && configureAs3DSound)
        {
            Configure3DAudioSource();
        }
    }

    /// <summary>
    /// 원거리 공격에서 실제 탄환이 발사되는 Animation Event 시점에 호출합니다.
    /// </summary>
    public void PlayRangedFireReaction()
    {
        PlayRangedFireVfx();
        PlayRandomClip(rangedFireClips);
    }

    /// <summary>
    /// 근거리 공격에서 무기를 휘두르는 Animation Event 시점에 호출합니다.
    /// </summary>
    public void PlayMeleeAttackReaction()
    {
        PlayRandomClip(meleeAttackClips);
    }

    private void PlayRangedFireVfx()
    {
        if (!isRange)
            return;

        if (muzzlePoint == null)
        {
            Debug.LogWarning("[EnemyAttackReaction] MuzzlePoint is null.");
            return;
        }

        if (fireVfxPrefab == null)
        {
            Debug.LogWarning("[EnemyAttackReaction] FireVfxPrefab is null.");
            return;
        }

        Quaternion rotation = Quaternion.LookRotation(muzzlePoint.forward);

        GameObject vfx = Instantiate(
            fireVfxPrefab,
            muzzlePoint.position,
            rotation
        );

        Destroy(vfx, destroyDelay);
    }

    private void PlayRandomClip(AudioClip[] clips)
    {
        if (audioSource == null)
            return;

        if (clips == null || clips.Length == 0)
            return;

        int randomIndex = Random.Range(0, clips.Length);
        AudioClip clip = clips[randomIndex];

        if (clip == null)
            return;

        audioSource.PlayOneShot(clip, volume);
    }

    private void Configure3DAudioSource()
    {
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1.0f;
        audioSource.rolloffMode = rolloffMode;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = maxDistance;
        audioSource.dopplerLevel = 0.0f;
    }
}
