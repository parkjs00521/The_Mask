using UnityEngine;

public class CCTVBehaviorBridge : MonoBehaviour
{
    [Header("Data Reference")]
    [SerializeField] private CCTVConfig config;

    [Header("Reference Transform")]
    [SerializeField] private GameObject cctvHead;
    [SerializeField] private GameObject visionOrigin;
    [SerializeField] private Transform[] lookPoints;

    public CCTVConfig Config => config;
    public GameObject CctvHead => cctvHead;
    public GameObject VisionOrigin => visionOrigin;



    private void Awake()
    {
        if (config == null)
        {
            Debug.LogError("[CCTVBehaviorBridge] CCTVConfig is not Allocate");
        }

        if (lookPoints == null || lookPoints.Length == 0)
        {
            // CCTV 비활성화 
        }
    }
}
