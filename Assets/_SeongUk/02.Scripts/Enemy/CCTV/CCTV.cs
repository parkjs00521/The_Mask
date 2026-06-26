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
    [Header("Transform References")]
    [SerializeField] private Transform cctvHead;
    [SerializeField] private Transform visionOrigin;
    [SerializeField] private Transform[] lookPoints;

    [Header("Runtime State")]
    [SerializeField] private CCTVState currentState = CCTVState.Scan;

    private Quaternion baseHeadLocalRotation;
    private Vector3 baseHeadForward;
    public Transform CctvHead => cctvHead != null ? cctvHead : transform;
    public Transform VisionOrigin => visionOrigin != null ? visionOrigin : CctvHead;
    public Transform[] LookPoints => lookPoints;
    public CCTVState CurrentState => currentState;

    public bool HasLookPoints => lookPoints != null && lookPoints.Length > 0;

    public Quaternion BaseHeadLocalRotation => baseHeadLocalRotation;
    public Vector3 BaseHeadForward => baseHeadForward;

    public void SetState(CCTVState state)
    {
        currentState = state;
    }

    public Transform GetLookPoint(int index)
    {
        if (!HasLookPoints)
            return null;

        int safeIndex = Mathf.Abs(index) % lookPoints.Length;
        return lookPoints[safeIndex];
    }

    public void CacheBaseRotation()
    {
        if (cctvHead == null)
            return;

        baseHeadLocalRotation = cctvHead.localRotation;
        baseHeadForward = cctvHead.forward;
    }
}
