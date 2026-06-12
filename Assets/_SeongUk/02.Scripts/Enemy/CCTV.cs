using UnityEngine;

/*

*/
public enum CCTVState
{
    Scan,
    Tracking,
    Lost,
    Disabled
}

public class CCTV : MonoBehaviour
{
    [SerializeField] private Transform cctvHead;
    [SerializeField] private Transform visionOrigin;
    [SerializeField] private Transform[] lookPoints;

    [SerializeField] private float maxYawAngle = 75f;

    [SerializeField] private bool usePitchRotation = false;
    [SerializeField] private float maxPitchUpAngle = 30f;
    [SerializeField] private float maxPitchDownAngle = 20f;

    [SerializeField] private float scanRotateSpeed = 45f;
    [SerializeField] private float trackingRotateSpeed = 120f;
    [SerializeField] private float lookPointAngleTolerance = 2f;
    [SerializeField] private float waitAtLookPoint = 0.5f;

    [SerializeField] private float sphereCastDistance = 15f;
    [SerializeField] private float sphereCastRadius = 0.5f;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;
    [SerializeField] private float lostTargetGraceTime = 0.3f;
    [SerializeField] private float alarmReportInterval = 0.1f;
}
