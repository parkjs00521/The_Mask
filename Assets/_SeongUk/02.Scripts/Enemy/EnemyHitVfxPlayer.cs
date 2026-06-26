using UnityEngine;

public class EnemyHitVfxPlayer : MonoBehaviour
{
    [Header("VFX")]
    [SerializeField] private GameObject HitVfxPrefab;

    [Header("Spawn Option")]
    [SerializeField] private float surfaceOffset = 0.03f;
    [SerializeField] private float destroyDelay = 1.0f;

    public void Play(HitReactionInfo hitInfo)
    {
        if (HitVfxPrefab == null)
            return;

        Vector3 spawnPosition = hitInfo.HitPoint + hitInfo.HitNormal * surfaceOffset;

        Quaternion rotation;

        if (hitInfo.HitNormal.sqrMagnitude > 0.0001f)
        {
            rotation = Quaternion.LookRotation(hitInfo.HitNormal);
        }
        else
        {
            rotation = Quaternion.LookRotation(-hitInfo.HitDirection);
        }

        GameObject vfx = Instantiate(
            HitVfxPrefab,
            spawnPosition,
            rotation
        );

        Destroy(vfx, destroyDelay);
    }
}
