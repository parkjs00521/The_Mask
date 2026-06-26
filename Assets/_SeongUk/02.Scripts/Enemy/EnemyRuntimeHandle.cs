using UnityEngine;

public class EnemyRuntimeHandle : MonoBehaviour
{
    [SerializeField] private bool unregisterOnDisable = true;

    private bool registered;

    private void OnEnable()
    {
        Register();
    }

    private void OnDisable()
    {
        if (unregisterOnDisable)
        {
            Unregister();
        }
    }

    public void Register()
    {
        if (registered)
            return;

        if (EnemyRuntimeManager.Instance != null)
        {
            EnemyRuntimeManager.Instance.RegisterEnemy(gameObject);
            registered = true;
        }
    }

    public void Unregister()
    {
        if (!registered)
            return;

        if (EnemyRuntimeManager.Instance != null)
        {
            EnemyRuntimeManager.Instance.UnregisterEnemy(gameObject);
        }

        registered = false;
    }
}
