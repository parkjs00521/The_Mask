using UnityEngine;
using System.Collections;

public class EnemyStatus : MonoBehaviour, IDamageable
{
    [Header("Scriptable Object Asset")]
    [SerializeField] private EnemyData enemyData;
    public EnemyData EnemyData => enemyData;

    [Header("Runtime Data")]
    [SerializeField] private int currentHp;
    [SerializeField] private int currentBullet;

    [Header("Death Effect")]
    [SerializeField] private float deathDelay = 1f;
    public int CurrentBullet => currentBullet;

    private bool isDied = false;

    private Renderer enemyRenderer;
    private Collider enemyCollider;

    private void Awake()
    {
        if (enemyData == null)
        {
            Debug.LogError("[Enemy Status] Enemy Data Not Available");
            enabled = false;
            return;
        }

        enemyRenderer = GetComponentInChildren<Renderer>();
        enemyCollider = GetComponent<Collider>();

        InitStatus();
    }

    private void Start()
    {
        Debug.Log("[Enemy] In Start");
    }

    public void OnDamaged(int damage)
    {
        // �������� 0 �����̰ų� �̹� ���� ���¶�� ����
        if (damage <= 0 || isDied)
            return;

        currentHp -= damage;

        currentHp = Mathf.Max(currentHp, 0);

        Debug.Log($"[EnemyStatus] Damaged: {damage}, Current HP: {currentHp}");

        if (currentHp <= 0)
        {
            OnDied();
        }
    }

    private void OnDied()
    {
        if (isDied)
            return;

        // TODO : Die Event

        isDied = true;

        // ���� �� �߰� �浹 ����
        if (enemyCollider != null)
        {
            enemyCollider.enabled = false;
        }

        StartCoroutine(DieRoutine());

    }

    private IEnumerator DieRoutine()
    {
        // ���� ����
        if (enemyRenderer != null)
        {
            enemyRenderer.material.color = Color.red;
        }

        yield return new WaitForSeconds(deathDelay);


        Destroy(gameObject);
    }

    private void InitStatus()
    {
        currentHp = enemyData.maxHp;
        currentBullet = enemyData.magazineSize;
        isDied = false;

        Debug.Log($"[EnemyStatus] Init - HP: {currentHp}, Bullet: {currentBullet}");
    }
}
