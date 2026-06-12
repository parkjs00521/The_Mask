using UnityEngine;

public class WorldSizeScaler : MonoBehaviour
{
    [SerializeField] private GameObject target;
    [SerializeField] private float targetWorldSize = 1f;

    private void Start()
    {
        ScaleToTargetWorldSize(target, targetWorldSize);
    }

    private void ScaleToTargetWorldSize(GameObject obj, float targetSize)
    {
        if (obj == null)
        {
            Debug.LogWarning("Target이 없습니다.");
            return;
        }

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning("Renderer가 없습니다.");
            return;
        }

        Bounds bounds = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        Vector3 currentSize = bounds.size;
        float currentMaxSize = Mathf.Max(currentSize.x, currentSize.y, currentSize.z);

        if (currentMaxSize <= 0f)
        {
            Debug.LogWarning("현재 크기가 0입니다.");
            return;
        }

        float scaleFactor = targetSize / currentMaxSize;

        obj.transform.localScale *= scaleFactor;

        Debug.Log($"Current Size: {currentSize}");
        Debug.Log($"Scale Factor: {scaleFactor}");
        Debug.Log($"New Local Scale: {obj.transform.localScale}");
    }
}