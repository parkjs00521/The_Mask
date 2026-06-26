using UnityEngine;

public class EnemyHitSoundPlayer : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] hitClips;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float volume = 1.0f;
    [SerializeField] private float minInterval = 0.05f;

    [Header("3D Sound Settings")]
    [SerializeField] private bool configureAs3DSound = true;

    [Tooltip("Maximum volume in this distance.")]
    [SerializeField] private float minDistance = 2.0f;

    [Tooltip("Minimum volume or no volume in this distance.")]
    [SerializeField] private float maxDistance = 20.0f;

    [SerializeField] private AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

    private float lastPlayTime = -999f;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (configureAs3DSound)
            Configure3DAudioSource();
    }

    private void Configure3DAudioSource()
    {
        audioSource.playOnAwake = false;

        // 0 = 2D Sound, 1 = 3D Sound
        audioSource.spatialBlend = 1.0f;

        // 거리 감쇠 방식
        audioSource.rolloffMode = rolloffMode;

        // 가까운 거리 / 먼 거리 기준
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = maxDistance;

        // 피격음에는 도플러 효과가 보통 불필요합니다.
        audioSource.dopplerLevel = 0.0f;
    }

    public void Play(HitReactionInfo hitInfo)
    {
        if (audioSource == null)
            return;

        if (hitClips == null || hitClips.Length == 0)
            return;

        // 너무 짧은 시간에 여러 번 맞을 때 사운드가 겹쳐 터지는 것 방지
        if (Time.time - lastPlayTime < minInterval)
            return;

        lastPlayTime = Time.time;

        int randomIndex = Random.Range(0, hitClips.Length);
        AudioClip clip = hitClips[randomIndex];

        audioSource.PlayOneShot(clip, volume);
    }
}
