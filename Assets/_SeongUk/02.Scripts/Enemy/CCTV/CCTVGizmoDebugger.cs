using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class CCTVGizmoDebugger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CCTVBehaviorBridge bridge;

    [Header("Draw Options")]
    [SerializeField] private bool drawVisionRay = true;
    [SerializeField] private bool drawSphereCast = true;
    [SerializeField] private bool drawYawLimit = true;
    [SerializeField] private bool drawLookPoints = true;
    [SerializeField] private bool drawLabels = true;

    [Header("Fallback Values")]
    [SerializeField] private float fallbackVisionDistance = 10f;
    [SerializeField] private float fallbackSphereRadius = 0.5f;
    [SerializeField] private float fallbackMaxYawAngle = 75f;

    private void Reset()
    {
        bridge = GetComponent<CCTVBehaviorBridge>();
    }

    private void OnValidate()
    {
        if (bridge == null)
        {
            bridge = GetComponent<CCTVBehaviorBridge>();
        }
    }

    private void OnDrawGizmos()
    {
        if (bridge == null)
        {
            bridge = GetComponent<CCTVBehaviorBridge>();
        }

        if (bridge == null)
            return;

        DrawRootForward();
        DrawHeadForward();

        if (drawVisionRay)
            DrawVisionRay();

        if (drawSphereCast)
            DrawSphereCast();

        if (drawYawLimit)
            DrawYawLimit();

        if (drawLookPoints)
            DrawLookPoints();
    }

    private void DrawRootForward()
    {
        Vector3 origin = transform.position + Vector3.up * 0.25f;
        Vector3 direction = transform.forward;

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(origin, origin + direction * 2f);

#if UNITY_EDITOR
        if (drawLabels)
        {
            Handles.Label(origin + direction * 2f, "Root Forward");
        }
#endif
    }

    private void DrawHeadForward()
    {
        Transform head = bridge.CctvHead;

        if (head == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(head.position, head.position + head.forward * 2f);

#if UNITY_EDITOR
        if (drawLabels)
        {
            Handles.Label(head.position + head.forward * 2f, "Head Forward");
        }
#endif
    }

    private void DrawVisionRay()
    {
        Transform visionOrigin = bridge.VisionOrigin;

        if (visionOrigin == null)
            return;

        float distance = GetVisionDistance();

        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            visionOrigin.position,
            visionOrigin.position + visionOrigin.forward * distance
        );

#if UNITY_EDITOR
        if (drawLabels)
        {
            Handles.Label(
                visionOrigin.position + visionOrigin.forward * distance,
                "Vision Direction"
            );
        }
#endif
    }

    private void DrawSphereCast()
    {
        Transform visionOrigin = bridge.VisionOrigin;

        if (visionOrigin == null)
            return;

        float distance = GetVisionDistance();
        float radius = GetSphereRadius();

        Vector3 start = visionOrigin.position;
        Vector3 end = start + visionOrigin.forward * distance;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(start, radius);
        Gizmos.DrawWireSphere(end, radius);

        Vector3 right = visionOrigin.right * radius;
        Vector3 up = visionOrigin.up * radius;

        Gizmos.DrawLine(start + right, end + right);
        Gizmos.DrawLine(start - right, end - right);
        Gizmos.DrawLine(start + up, end + up);
        Gizmos.DrawLine(start - up, end - up);

#if UNITY_EDITOR
        if (drawLabels)
        {
            Handles.Label(start, "SphereCast Start");
            Handles.Label(end, "SphereCast End");
        }
#endif
    }

    private void DrawYawLimit()
    {
        float distance = GetVisionDistance();
        float maxYawAngle = GetMaxYawAngle();

        Vector3 origin = transform.position + Vector3.up * 0.1f;

        Vector3 centerDirection = transform.forward;
        Vector3 leftLimitDirection =
            Quaternion.AngleAxis(-maxYawAngle, Vector3.up) * centerDirection;
        Vector3 rightLimitDirection =
            Quaternion.AngleAxis(maxYawAngle, Vector3.up) * centerDirection;

        Gizmos.color = Color.green;

        Gizmos.DrawLine(origin, origin + centerDirection * distance);
        Gizmos.DrawLine(origin, origin + leftLimitDirection * distance);
        Gizmos.DrawLine(origin, origin + rightLimitDirection * distance);

#if UNITY_EDITOR
        if (drawLabels)
        {
            Handles.Label(origin + centerDirection * distance, "Yaw Center");
            Handles.Label(origin + leftLimitDirection * distance, $"-{maxYawAngle:0}°");
            Handles.Label(origin + rightLimitDirection * distance, $"+{maxYawAngle:0}°");
        }
#endif
    }

    private void DrawLookPoints()
    {
        if (!bridge.HasLookPoints)
            return;

        Transform head = bridge.CctvHead;

        if (head == null)
            return;

        Gizmos.color = Color.magenta;

        for (int i = 0; i < bridge.LookPointCount; i++)
        {
            Transform point = bridge.GetLookPoint(i);

            if (point == null)
                continue;

            Gizmos.DrawSphere(point.position, 0.15f);
            Gizmos.DrawLine(head.position, point.position);

#if UNITY_EDITOR
            if (drawLabels)
            {
                Handles.Label(point.position + Vector3.up * 0.2f, $"LookPoint {i}");
            }
#endif
        }
    }

    private float GetVisionDistance()
    {
        if (bridge != null && bridge.Config != null)
            return bridge.Config.SphereCastDistance;

        return fallbackVisionDistance;
    }

    private float GetSphereRadius()
    {
        if (bridge != null && bridge.Config != null)
            return bridge.Config.SphereCastRadius;

        return fallbackSphereRadius;
    }

    private float GetMaxYawAngle()
    {
        if (bridge != null && bridge.Config != null)
            return bridge.Config.MaxYawAngle;

        return fallbackMaxYawAngle;
    }
}
