using UnityEngine;

[CreateAssetMenu(fileName = "CCTV_AI_new", menuName = "CCTV/AI Config")]
public class CCTVConfig : ScriptableObject
{
    [Header("Rotation Limit")]
    [SerializeField] private float maxYawAngle = 75f;
    [SerializeField] private bool usePitchRotation = false;
    [SerializeField] private float maxPitchUpAngle = 30f;
    [SerializeField] private float maxPitchDownAngle = 20f;

    [Header("Rotate Speed")]
    [SerializeField] private float scanRotateSpeed = 45f;
    [SerializeField] private float trackingRotateSpeed = 120f;

    [Header("Sphere Cast")]
    [SerializeField] private float sphereCastDistance = 15f;
    [SerializeField] private float sphereCastRadius = 0.5f;
    [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Header("Time")]
    [SerializeField] private float lostTargetGraceTime = 0.3f;
    [SerializeField] private float alarmReportInterval = 0.1f;
    [SerializeField] private float lookPointAngleTolerance = 2f;
    [SerializeField] private float waitAtLookPoint = 0.5f;

    [Header("LayerMask")]
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private LayerMask obstacleLayer;

    public float MaxYawAngle => maxYawAngle;
    public bool UsePitchRotation => usePitchRotation;
    public float MaxPitchUpAngle => maxPitchUpAngle;
    public float MaxPitchDownAngle => maxPitchDownAngle;

    public float ScanRotateSpeed => scanRotateSpeed;
    public float TrackingRotateSpeed => trackingRotateSpeed;

    public float SphereCastDistance => sphereCastDistance;
    public float SphereCastRadius => sphereCastRadius;
    public QueryTriggerInteraction TriggerInteraction => triggerInteraction;

    public float LostTargetGraceTime => lostTargetGraceTime;
    public float AlarmReportInterval => alarmReportInterval;
    public float LookPointAngleTolerance => lookPointAngleTolerance;
    public float WaitAtLookPoint => waitAtLookPoint;

    public LayerMask TargetLayer => targetLayer;
    public LayerMask ObstacleLayer => obstacleLayer;

    private void OnValidate()
    {
        maxYawAngle = Mathf.Clamp(maxYawAngle, 0f, 180f);
        maxPitchUpAngle = Mathf.Clamp(maxPitchUpAngle, 0f, 89f);
        maxPitchDownAngle = Mathf.Clamp(maxPitchDownAngle, 0f, 89f);

        scanRotateSpeed = Mathf.Max(0f, scanRotateSpeed);
        trackingRotateSpeed = Mathf.Max(0f, trackingRotateSpeed);

        sphereCastDistance = Mathf.Max(0.01f, sphereCastDistance);
        sphereCastRadius = Mathf.Max(0.01f, sphereCastRadius);

        lostTargetGraceTime = Mathf.Max(0f, lostTargetGraceTime);
        alarmReportInterval = Mathf.Max(0.01f, alarmReportInterval);
        lookPointAngleTolerance = Mathf.Max(0.1f, lookPointAngleTolerance);
        waitAtLookPoint = Mathf.Max(0f, waitAtLookPoint);
    }
}
