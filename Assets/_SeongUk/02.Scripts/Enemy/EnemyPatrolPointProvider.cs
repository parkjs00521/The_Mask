using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnemyPatrolPointProvider : MonoBehaviour
{
    public static EnemyPatrolPointProvider Instance { get; private set; }

    [SerializeField] private EnemyPatrolPoint[] patrolPoints;

    private void Awake()
    {
        Instance = this;

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            patrolPoints = FindObjectsByType<EnemyPatrolPoint>(FindObjectsSortMode.None);
        }
    }

    public Transform[] GetNearestPatrolPoints(
       Vector3 origin,
       int count,
       float maxDistance = -1f,
       string areaId = null)
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return System.Array.Empty<Transform>();

        List<EnemyPatrolPoint> candidates = new List<EnemyPatrolPoint>();

        // 1. 조건에 맞는 PatrolPoint만 후보 리스트에 추가
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            EnemyPatrolPoint point = patrolPoints[i];

            if (point == null)
                continue;

            // areaId가 지정되어 있다면 같은 AreaId만 사용
            if (!string.IsNullOrEmpty(areaId) && point.AreaId != areaId)
                continue;

            float distance = Vector3.Distance(origin, point.Position);

            // maxDistance가 0보다 크면 거리 제한 적용
            if (maxDistance > 0f && distance > maxDistance)
                continue;

            candidates.Add(point);
        }

        List<Transform> result = new List<Transform>();

        // 2. 후보 중에서 가장 가까운 PatrolPoint를 count개만큼 선택
        for (int resultIndex = 0; resultIndex < count; resultIndex++)
        {
            EnemyPatrolPoint nearestPoint = null;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < candidates.Count; i++)
            {
                EnemyPatrolPoint point = candidates[i];

                float distance = Vector3.Distance(origin, point.Position);

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestPoint = point;
                }
            }

            // 더 이상 선택할 후보가 없으면 종료
            if (nearestPoint == null)
                break;

            result.Add(nearestPoint.transform);

            // 이미 선택한 PatrolPoint는 다시 선택되지 않도록 후보에서 제거
            candidates.Remove(nearestPoint);
        }

        return result.ToArray();
    }
}
