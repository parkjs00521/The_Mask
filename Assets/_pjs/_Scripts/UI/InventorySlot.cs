using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventorySlot : MonoBehaviour
{
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI infoText;
    

    private ItemData currentItem;

    public void Setup(ItemData newItem)
    {
        currentItem = newItem;
        nameText.text = currentItem.itemName;
        infoText.text = currentItem.currentCount.ToString();
        if (itemIcon != null) itemIcon.sprite = currentItem.itemIcon;
    }

    public void OnSlotClicked()
    {
        if (currentItem != null)
        {
            Debug.Log($"{currentItem.itemName} 슬롯 클릭됨");
        }
    }
}