using System.Collections.Generic;
using UnityEngine;

public class InventoryUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject inventoryPanel; // 인벤토리 전체 패널
    [SerializeField] private Transform listParent;     // Scroll View -> Viewport -> Content 트랜스폼
    [SerializeField] private GameObject slotPrefab;    // InventorySlot 프리팹

    private bool isInventoryOpen = false;
    private List<GameObject> activeSlots = new List<GameObject>(); // 현재 생성된 슬롯들 관리

    void Start()
    {
        inventoryPanel.SetActive(false);
        Inventory.Instance.onInventoryChanged += UpdateUI;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleInventory();
        }
    }

    void ToggleInventory()
    {
        isInventoryOpen = !isInventoryOpen;
        inventoryPanel.SetActive(isInventoryOpen);

        if (isInventoryOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UpdateUI(); 
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void UpdateUI()
    {
        foreach (GameObject slot in activeSlots)
        {
            Destroy(slot);
        }
        activeSlots.Clear();

        foreach (ItemData item in Inventory.Instance.items)
        {
            GameObject newSlotObj = Instantiate(slotPrefab);
            newSlotObj.transform.SetParent(listParent, false);

            activeSlots.Add(newSlotObj);

            InventorySlot slotScript = newSlotObj.GetComponent<InventorySlot>();
            if (slotScript != null)
            {
                slotScript.Setup(item);
            }
        }
    }
}