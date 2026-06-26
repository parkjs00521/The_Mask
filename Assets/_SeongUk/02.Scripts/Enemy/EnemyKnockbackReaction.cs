using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyKnockbackReaction : MonoBehaviour
{
    [Header("Knockback")]
    [SerializeField] private float knockbackDistance = 0.25f;
    [SerializeField] private float knockbackDuration = 0.08f;

    [Header("Option")]
    [SerializeField] private bool ignoreY = true;
    [SerializeField] private bool stopAgentDuringKnockback = false;

    private NavMeshAgent agent;
    private Coroutine knockbackCoroutine;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    public void Play(HitReactionInfo hitInfo)
    {
        Vector3 direction = hitInfo.HitDirection;

        if (ignoreY)
        {
            direction.y = 0f;
        }

        if (direction.sqrMagnitude < 0.0001f)
            return;

        direction.Normalize();

        if (knockbackCoroutine != null)
        {
            StopCoroutine(knockbackCoroutine);
        }

        knockbackCoroutine = StartCoroutine(KnockbackRoutine(direction));
    }

    private IEnumerator KnockbackRoutine(Vector3 direction)
    {
        bool hadAgent = agent != null && agent.enabled;

        bool previousIsStopped = false;

        if (hadAgent && stopAgentDuringKnockback)
        {
            previousIsStopped = agent.isStopped;
            agent.isStopped = true;
        }

        float elapsed = 0f;

        while (elapsed < knockbackDuration)
        {
            float deltaTime = Time.deltaTime;
            elapsed += deltaTime;

            float moveRatio = deltaTime / knockbackDuration;
            Vector3 movement = direction * knockbackDistance * moveRatio;

            if (hadAgent)
            {
                agent.Move(movement);
            }
            else
            {
                transform.position += movement;
            }

            yield return null;
        }

        if (hadAgent && stopAgentDuringKnockback)
        {
            agent.isStopped = previousIsStopped;
        }

        knockbackCoroutine = null;
    }
}
