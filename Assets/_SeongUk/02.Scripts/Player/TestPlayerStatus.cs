using UnityEngine;

public class TestPlayerStatus : MonoBehaviour, IDamageable
{
    [SerializeField] private int maxHp = 100;
    [SerializeField] private int currentHp;

    private void Awake()
    {
        currentHp = maxHp;
    }

    public void OnDamaged(int damage)
    {
        if (damage <= 0)
        {
            return;
        }

        currentHp -= damage;
        currentHp = Mathf.Max(currentHp, 0);

        Debug.Log($"[PlayerStatus] Damaged: {damage}, CurrentHp: {currentHp}");

        if (currentHp == 0)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log("[PlayerStatus] Player Died.");
    }
}
