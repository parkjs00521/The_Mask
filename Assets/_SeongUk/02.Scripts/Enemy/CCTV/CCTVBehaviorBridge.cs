using UnityEngine;

public class CCTVBehaviorBridge : MonoBehaviour
{
    [Header("Data Reference")]
    [SerializeField] private CCTVConfig config;
    [SerializeField] private CCTV cctv;

    public CCTVConfig Config => config;
    public CCTV CCTV => cctv;

    public Transform CctvHead => cctv != null ? cctv.CctvHead : transform;
    public Transform VisionOrigin => cctv != null ? cctv.VisionOrigin : transform;
    public Transform[] LookPoints => cctv != null ? cctv.LookPoints : null;
    public int LookPointCount => LookPoints != null ? LookPoints.Length : 0;

    public bool HasConfig => config != null;
    public bool HasCCTV => cctv != null;
    public bool HasLookPoints => cctv != null && cctv.HasLookPoints;

    private void Awake()
    {
        if (cctv == null)
        {
            cctv = GetComponent<CCTV>();
        }

        if (config == null)
        {
            Debug.LogError($"[CCTVBehaviorBridge] CCTVConfig is missing. object={name}");
        }

        if (cctv == null)
        {
            Debug.LogError($"[CCTVBehaviorBridge] CCTV component is missing. object={name}");
        }

        if (cctv != null && !cctv.HasLookPoints)
        {
            Debug.LogWarning($"[CCTVBehaviorBridge] LookPoints are empty. CCTV will not scan by look points. object={name}");
        }
    }

    public Transform GetLookPoint(int index)
    {
        if (cctv == null)
            return null;

        return cctv.GetLookPoint(index);
    }

    public void SetState(CCTVState state)
    {
        if (cctv != null)
            cctv.SetState(state);
    }

    public Vector3 GetLookPointPosition(int index)
    {
        if (!HasLookPoints)
            return transform.position;

        Transform point = GetLookPoint(index);

        if (point == null)
            return transform.position;

        return point.position;
    }

    public int GetSafeLookPointIndex(int index)
    {
        if (!HasLookPoints)
            return 0;

        int count = LookPointCount;
        return ((index % count) + count) % count;
    }
}
