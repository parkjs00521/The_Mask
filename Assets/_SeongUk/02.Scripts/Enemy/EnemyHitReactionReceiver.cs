using UnityEngine;

public class EnemyHitReactionReceiver : MonoBehaviour, IHitReactionReceiver
{
    [Header("Hit Reaction Components")]
    [SerializeField] private EnemyHitVfxPlayer vfxPlayer;
    [SerializeField] private EnemyHitSoundPlayer soundPlayer;
    [SerializeField] private EnemyKnockbackReaction knockbackReaction;

    private EnemyStatus enemyStatus;

    private void Awake()
    {
        enemyStatus = GetComponent<EnemyStatus>();

        if (vfxPlayer == null)
            vfxPlayer = GetComponent<EnemyHitVfxPlayer>();

        if (soundPlayer == null)
            soundPlayer = GetComponent<EnemyHitSoundPlayer>();

        if (knockbackReaction == null)
            knockbackReaction = GetComponent<EnemyKnockbackReaction>();
    }

    public void ReceiveHitReaction(HitReactionInfo hitInfo)
    {
        // 죽는 타격에서도 VFX와 사운드는 재생
        vfxPlayer?.Play(hitInfo);
        soundPlayer?.Play(hitInfo);

        // 이미 죽은 적은 위치 밀림 방지
        if (enemyStatus != null && enemyStatus.IsDead)
            return;

        knockbackReaction?.Play(hitInfo);
    }
}
