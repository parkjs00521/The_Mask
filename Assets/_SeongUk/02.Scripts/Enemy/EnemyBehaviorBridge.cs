using UnityEngine;
public class EnemyBehaviorBridge : MonoBehaviour
{
    [SerializeField] private EnemyAIConfig config;
    [SerializeField] private Transform[] patrolPoints;

    public EnemyAIConfig Config => config;
    public Transform[] PatrolPoints => patrolPoints;

    public bool HasConfig => config != null;
    public bool HasPatrolPoints => patrolPoints != null && patrolPoints.Length > 0;

    public int PatrolPointCount => HasPatrolPoints ? patrolPoints.Length : 0;


    private void Awake()
    {
        TryPopulatePatrolPointsFromScene();
    }

    private void TryPopulatePatrolPointsFromScene()
    {
        // Inspector에서 직접 할당했거나,
        // 외부 매니저가 먼저 할당한 경우 자동 수집하지 않는다.
        if (HasPatrolPoints)
            return;

        // 수동 할당이 비어 있으면 Scene의 PatrolPoint 루트를 기준으로 자동 수집한다.
        GameObject patrolRootObject = GameObject.Find("PatrolPoint");
        if (patrolRootObject == null)
            return;

        Transform patrolRoot = patrolRootObject.transform;
        int childCount = patrolRoot.childCount;

        if (childCount <= 0)
            return;

        Transform[] discoveredPoints = new Transform[childCount];

        for (int childIndex = 0; childIndex < childCount; childIndex++)
        {
            discoveredPoints[childIndex] = patrolRoot.GetChild(childIndex);
        }

        SetPatrolPoints(discoveredPoints);
    }

    /// <summary>
    /// 외부 매니저가 PatrolPoint를 자동 할당할 때 사용한다.
    /// 예: EnemySpawnManager 또는 EnemyManager에서 가까운 PatrolPoint들을 계산한 뒤 전달.
    /// </summary>
    public void SetPatrolPoints(Transform[] newPatrolPoints)
    {
        patrolPoints = newPatrolPoints;
    }

    /// <summary>
    /// PatrolPoint 위치를 안전하게 가져온다.
    /// PatrolPoint가 없거나 해당 인덱스의 Transform이 null이면 false를 반환한다.
    /// </summary>
    public bool TryGetPatrolPoint(int index, out Vector3 position)
    {
        position = transform.position;

        if (!HasPatrolPoints)
            return false;

        int safeIndex = WrapIndex(index, patrolPoints.Length);
        Transform point = patrolPoints[safeIndex];

        if (point == null)
            return false;

        position = point.position;
        return true;
    }

    /// <summary>
    /// 기존 코드 호환용 메서드.
    /// 내부적으로 TryGetPatrolPoint를 사용해 중복 로직을 제거한다.
    /// </summary>
    public Vector3 GetPatrolPosition(int index)
    {
        if (TryGetPatrolPoint(index, out Vector3 position))
            return position;

        return transform.position;
    }

    private int WrapIndex(int index, int count)
    {
        if (count <= 0)
            return 0;

        return ((index % count) + count) % count;
    }
}
