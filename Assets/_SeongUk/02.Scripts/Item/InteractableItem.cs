using UnityEngine;
using static Safe;

public class InteractableItem : MonoBehaviour, IInteractable
{
    [Header("Item Data")]
    [SerializeField] private ItemData itemData;

    private Outline outline;

    void Awake()
    {
        outline = GetComponent<Outline>();

        if (outline != null)
        {
            outline.OutlineColor = Color.clear;
        }
    }

    public string GetInteractText()
    {
        if (itemData == null)
        {
            Debug.LogWarning("[InteractableItem] ItemDataSO is not available.");
            return string.Empty;
        }

        string result = $"Name : {itemData.itemName} / Description : {itemData.itemDescription}";



        return result;
    }

    public string GetId()
    {
        if (itemData == null)
            return string.Empty;

        return itemData.itemId;
    }

    public ItemData GetItemData()
    {
        return itemData;
    }

    public string GetItemName()
    {
        if (itemData == null)
            return string.Empty;

        return itemData.itemName;
    }
    
    public void Interact()
    {
        if (itemData == null)
        {
            Debug.LogWarning("[InteractableItem] ItemDataSO is not available.");
            return;
        }

        if (Inventory.Instance == null)
        {
            Debug.LogWarning("[InteractableItem] Inventory is not available.");
            return;
        }

        bool addResult = Inventory.Instance.AddItem(itemData);

        if (!addResult)
        {
            Debug.LogWarning($"[InteractableItem] Inventory add failure: {itemData.itemName}");
            return;
        }

        Debug.Log($"[InteractableItem] Get Item : {itemData.itemName}");

        Destroy(gameObject);
    }

    public void SetFocus(bool isFocused)
    {
        if (isFocused)
        {
            outline.OutlineColor = Color.white;
        }
        else
        {
            outline.OutlineColor = Color.red;
        }
    }
}
