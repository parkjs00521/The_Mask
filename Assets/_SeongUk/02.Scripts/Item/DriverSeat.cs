using System.Collections;
using UnityEngine;

public class DriverSeat : MonoBehaviour, IInteractable
{
    [Header("Scene Flow Reference")]
    [Tooltip("The controller used to move to another scene. If empty, RunFlowController.Instance is used at runtime.")]
    [SerializeField] private RunFlowController controller;

    [Header("Vehicle Cash Reference")]
    [Tooltip("The vehicle trunk that stores loaded cash bags. The driver seat checks this trunk before escape.")]
    [SerializeField] private VehicleTrunk trunk;

    [Header("Cash Requirement")]
    [Tooltip("The minimum number of loaded cash bags required before the player can escape.")]
    [SerializeField] private int desireCashCount = 5;

    [Header("Remain Area Requirement")]
    [Tooltip("The radius around the driver seat where the player must stay to complete the escape interaction.")]
    [SerializeField] private float remainRadius = 4f;

    [Tooltip("The required time in seconds that the player must stay inside the remain radius.")]
    [SerializeField] private float remainTime = 4f;

    [Tooltip("The layer mask used by OverlapSphere to find the player. Assign the Player layer here.")]
    [SerializeField] private LayerMask playerLayerMask;

    [Tooltip("The tag used to confirm that an overlapped collider belongs to the player.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Destination Scene")]
    [Tooltip("The scene name loaded after the escape condition is completed. This name must exist in Build Settings.")]
    [SerializeField] private string desireSceneName = "";

    [Header("Debug Gizmos")]
    [Tooltip("If enabled, draws the remain radius in the Scene view when this object is selected.")]
    [SerializeField] private bool drawGizmos = true;

    private Coroutine remainCoroutine;
    private Outline outline;

    /// <summary>
    /// Called by Unity when this component is initialized.
    /// Use this method to cache optional components and hide the outline at startup.
    /// </summary>
    private void Awake()
    {
        outline = GetComponent<Outline>();

        if (outline != null)
        {
            outline.OutlineColor = Color.clear;
        }
    }

    /// <summary>
    /// Returns the text shown to the player when the driver seat is interactable.
    /// Player interaction UI can call this method to show whether the escape condition is ready.
    /// </summary>
    /// <returns>A short interaction status message. Returns an empty string if required references are missing.</returns>
    public string GetInteractText()
    {
        if (!EnsureReference())
            return string.Empty;

        int loadedCashCount = trunk.LoadedCashCount;

        if (loadedCashCount >= desireCashCount)
        {
            return $"Ready to escape. Loaded cash: {loadedCashCount} / {desireCashCount}";
        }

        return $"Not enough loaded cash. Loaded cash: {loadedCashCount} / {desireCashCount}";
    }

    /// <summary>
    /// Called by the player interaction system when the player interacts with the driver seat.
    /// This starts the remain-area check only if the vehicle has enough loaded cash.
    /// </summary>
    public void Interact()
    {
        if (!EnsureReference())
            return;

        int loadedCashCount = trunk.LoadedCashCount;

        if (loadedCashCount < desireCashCount)
        {
            Debug.Log($"[DriverSeat] Not enough loaded cash. Loaded cash: {loadedCashCount} / {desireCashCount}");
            return;
        }

        if (remainCoroutine != null)
        {
            Debug.Log("[DriverSeat] Remain check is already running.");
            return;
        }

        Vector3 remainCenter = transform.position;

        remainCoroutine = StartCoroutine(CheckPlayerRemainRoutine(remainCenter));
    }

    /// <summary>
    /// Checks whether the player stays inside the escape radius for the required time.
    /// Start this coroutine from Interact() after the cash requirement has been satisfied.
    /// </summary>
    /// <param name="remainCenter">The center position of the escape remain area.</param>
    private IEnumerator CheckPlayerRemainRoutine(Vector3 remainCenter)
    {
        float elapsedTime = 0f;

        Debug.Log($"[DriverSeat] Stay within radius {remainRadius} for {remainTime} seconds.");

        while (elapsedTime < remainTime)
        {
            if (!EnsureReference())
            {
                remainCoroutine = null;
                yield break;
            }

            int loadedCashCount = trunk.LoadedCashCount;

            if (loadedCashCount < desireCashCount)
            {
                Debug.Log($"[DriverSeat] Escape cancelled. Loaded cash became insufficient: {loadedCashCount} / {desireCashCount}");
                remainCoroutine = null;
                yield break;
            }

            if (!IsPlayerInsideRemainRadius(remainCenter))
            {
                Debug.Log("[DriverSeat] Escape cancelled. Player left the remain radius.");
                remainCoroutine = null;
                yield break;
            }

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        Debug.Log($"[DriverSeat] Escape condition completed. Move to scene: {desireSceneName}");

        remainCoroutine = null;
        controller.LoadSceneByName(desireSceneName);
    }

    /// <summary>
    /// Checks whether the player is currently inside the remain radius.
    /// Use this method inside the remain coroutine to cancel escape if the player leaves the area.
    /// </summary>
    /// <param name="center">The center position of the remain area.</param>
    /// <returns>True if a collider with the player tag is found inside the radius; otherwise false.</returns>
    private bool IsPlayerInsideRemainRadius(Vector3 center)
    {
        Collider[] hits = Physics.OverlapSphere(
            center,
            remainRadius,
            playerLayerMask,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < hits.Length; i++)
        {
            Collider hit = hits[i];

            if (hit == null)
                continue;

            if (hit.CompareTag(playerTag))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Ensures that the driver seat has all references required for escape.
    /// Call this method before showing interaction text, starting escape, or loading the destination scene.
    /// </summary>
    /// <returns>True if all required references and settings are valid; otherwise false.</returns>
    private bool EnsureReference()
    {
        bool result = true;

        if (controller == null)
        {
            controller = RunFlowController.Instance;
        }

        if (trunk == null)
        {
            trunk = GetComponentInParent<VehicleTrunk>();

            if (trunk == null)
            {
                trunk = GetComponentInChildren<VehicleTrunk>();
            }

            if (trunk == null && transform.root != null)
            {
                trunk = transform.root.GetComponentInChildren<VehicleTrunk>();
            }
        }

        if (controller == null)
        {
            Debug.LogWarning("[DriverSeat] RunFlowController is not available.");
            result = false;
        }

        if (trunk == null)
        {
            Debug.LogWarning("[DriverSeat] VehicleTrunk is not available.");
            result = false;
        }

        if (string.IsNullOrWhiteSpace(desireSceneName))
        {
            Debug.LogWarning("[DriverSeat] Desire scene name is empty.");
            result = false;
        }

        return result;
    }

    /// <summary>
    /// Called by the player interaction focus system.
    /// Use this method to visually highlight the driver seat while the player can interact with it.
    /// </summary>
    /// <param name="isFocused">True to show the outline highlight; false to hide it.</param>
    public void SetFocus(bool isFocused)
    {
        if (outline == null)
            return;

        outline.OutlineColor = isFocused ? Color.white : Color.clear;
    }

    /// <summary>
    /// Called by Unity when this component becomes disabled.
    /// Use this method to stop the remain check so it does not keep running on a disabled object.
    /// </summary>
    private void OnDisable()
    {
        if (remainCoroutine != null)
        {
            StopCoroutine(remainCoroutine);
            remainCoroutine = null;
        }
    }

    /// <summary>
    /// Called by Unity in the Scene view when this object is selected.
    /// Use this method to visualize the remain radius while editing the escape area.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos)
            return;

        Gizmos.DrawWireSphere(transform.position, remainRadius);
    }
}
