using UnityEngine;

public readonly struct HitReactionInfo
{
    public readonly Vector3 HitPoint;
    public readonly Vector3 HitDirection;
    public readonly Vector3 HitNormal;
    public readonly int Damage;
    public readonly GameObject Attacker;
    public readonly GameObject HitObject;

    public HitReactionInfo(
        Vector3 hitPoint,
        Vector3 hitDirection,
        Vector3 hitNormal,
        int damage,
        GameObject attacker,
        GameObject hitObject)
    {
        HitPoint = hitPoint;
        HitDirection = hitDirection.normalized;
        HitNormal = hitNormal.normalized;
        Damage = damage;
        Attacker = attacker;
        HitObject = hitObject;
    }
}
