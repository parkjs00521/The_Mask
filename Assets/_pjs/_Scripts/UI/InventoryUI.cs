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

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            // 인벤토리가 열리면(true) 마우스 회전과 이동은 꺼져야(false) 하므로 반대로(!) 주입합니다.
            player.SetMouseLookActive(!isInventoryOpen);
            player.SetMovementActive(!isInventoryOpen);
        }
        else
        {
            // [방어 코드] 만약 플레이어를 못 찾았을 때를 대비한 기존 마우스 해제 백업
            if (isInventoryOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // 인벤토리가 열릴 때만 UI를 새로고침합니다.
        if (isInventoryOpen)
        {
            UpdateUI(); 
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