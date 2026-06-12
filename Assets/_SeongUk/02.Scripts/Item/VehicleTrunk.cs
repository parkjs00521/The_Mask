using UnityEngine;

public class VehicleTrunk : MonoBehaviour, IInteractable
{
    [Header("Loaded Cash State")]
    [Tooltip("The number of cash bags currently loaded into this vehicle trunk.")]
    [SerializeField] private int loadedCashCount;

    [Header("Inventory Reference")]
    [Tooltip("The player inventory used to find and remove cash items. If empty, Inventory.Instance is used at runtime.")]
    [SerializeField] private Inventory inventory;

    [Header("Item Id")]
    [Tooltip("The item id used to identify cash items inside the inventory.")]
    [SerializeField] private string cashItemId = "item_cash";

    public int LoadedCashCount => loadedCashCount;

    private Outline outline;

    /// <summary>
    /// Called by Unity when this component is initialized.
    /// Use this method to cache optional components and reset the loaded cash count.
    /// </summary>
    private void Awake()
    {
        outline = GetComponent<Outline>();

        if (outline != null)
        {
            outline.OutlineColor = Color.clear;
        }

        loadedCashCount = 0;
    }

    /// <summary>
    /// Called by Unity before the first frame update.
    /// Use this method to resolve the Inventory reference after singleton objects have had time to initialize.
    /// </summary>
    private void Start()
    {
        EnsureInventory();
    }

    /// <summary>
    /// Ensures that this trunk has a valid Inventory reference.
    /// Call this before reading from or removing items from the inventory.
    /// </summary>
    /// <returns>True if the Inventory reference is valid; otherwise false.</returns>
    private bool EnsureInventory()
    {
        if (inventory != null)
            return true;

        inventory = Inventory.Instance;

        if (inventory == null)
        {
            Debug.LogWarning("[VehicleTrunk] Inventory is not available.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Returns the text shown to the player when this trunk is interactable.
    /// Player interaction UI can call this method when the trunk enters focus.
    /// </summary>
    /// <returns>A short interaction status message.</returns>
    public string GetInteractText()
    {
        return $"Loaded cash bags: {loadedCashCount}";
    }

    /// <summary>
    /// Called by the player interaction system when the player interacts with the trunk.
    /// This loads every cash item from the player's inventory into the vehicle trunk.
    /// </summary>
    public void Interact()
    {
        if (!EnsureInventory())
            return;

        int loadedCount = LoadAllCashFromInventory();

        if (loadedCount == 0)
        {
            Debug.Log("There is no cash in the inventory.");
            return;
        }

        loadedCashCount += loadedCount;

        Debug.Log($"Added cash bag Count: {loadedCount}");
        Debug.Log($"Loaded cash bags: {loadedCashCount}");
    }

    /// <summary>
    /// Called by the player interaction focus system.
    /// Use this method to visually highlight the trunk while the player is aiming at or standing near it.
    /// </summary>
    /// <param name="isFocused">True to show the outline highlight; false to hide it.</param>
    public void SetFocus(bool isFocused)
    {
        if (outline == null)
            return;

        outline.OutlineColor = isFocused ? Color.white : Color.clear;
    }

    /// <summary>
    /// Removes every cash item from the Inventory and returns how many were loaded.
    /// This method iterates backward so items can be safely removed from the list during the loop.
    /// </summary>
    /// <returns>The number of cash items removed from the Inventory.</returns>
    private int LoadAllCashFromInventory()
    {
        int cashCount = 0;

        for (int i = inventory.items.Count - 1; i >= 0; i--)
        {
            ItemData item = inventory.items[i];

            if (item == null)
                continue;

            if (item.itemId == cashItemId)
            {
                inventory.RemoveItem(item);
                cashCount++;
            }
        }

        return cashCount;
    }
}
