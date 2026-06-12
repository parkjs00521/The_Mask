using UnityEngine;

[CreateAssetMenu(fileName = "Enemy_new", menuName = "Enemy/Data")]

public class EnemyData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] public string enemyId;
    [SerializeField] public string enemyName;
    [SerializeField] public EnemyType enemyType;

    [Header("Status")]
    [SerializeField] public int maxHp;
    [SerializeField] public int attackDamage;
    [SerializeField] public int deffence;

    [Header("Battle Data")]
    //[SerializeField] public bool isRange;
    public bool isRange => enemyType == EnemyType.Range;
    [SerializeField] public float attackRange;
    [SerializeField] public int magazineSize;
    [SerializeField] public float attackInterval;
    [SerializeField] public float reloadTime;
    [SerializeField] public float attackStopDistanceRate = 0.85f;


    [Header("Prefabs")]
    [SerializeField] public GameObject meshPrefab;
    [SerializeField] public GameObject projectilePrefab;
}
