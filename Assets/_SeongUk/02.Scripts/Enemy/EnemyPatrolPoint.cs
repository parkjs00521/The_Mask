using UnityEngine;

public class EnemyPatrolPoint : MonoBehaviour
{
    [SerializeField] private string areaId;

    public string AreaId => areaId;
    public Vector3 Position => transform.position;
}
