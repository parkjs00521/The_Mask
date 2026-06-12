using UnityEngine;

[CreateAssetMenu(fileName = "CCTV_AI_new", menuName = "Enemy/AiConfig")]
public class CCTVConfig : ScriptableObject
{
    [Header("Rotation Maximum")]
    public float maxYawAngle;
    public float maxPitchUpAngle;
    public float maxPitchDownAngle;

    [Header("Rotate Speed")]
    public float scanRotateSpeed;
    public float trackingRotateSpeed;

    [Header("Sphere Cast")]
    public float sphereCastDistance;
    public float sphereCastRadius;

    [Header("Time")]
    public float lostTargetGraceTime;
    public float alarmReportInterval;
    public float lookPointAngleTolerance;
    public float waitAtLookPoint;

    [Header("LayerMask")]
    public LayerMask targetLayer;
    public LayerMask obstacleLayer;
}
