using UnityEngine;

public class VehicleTrunk : MonoBehaviour, IInteractable
{
    [Header("Loaded Cash State")]
    [SerializeField] private int loadedCashCount;

    [Header("Inventory Reference")]
    [SerializeField] private Inventory inventory;

    [Header("Item Id")]
    [SerializeField] private string cashItemId = "item_cash";

    public int LoadedCashCount => loadedCashCount;
    private Outline outline;
    private DriverSeat driverSeat;

    private void Awake()
    {
        outline = GetComponent<Outline>();
        if (outline != null) outline.OutlineColor = Color.clear;
        loadedCashCount = 0;
    }

    private void Start()
    {
        EnsureInventory();
        EnsureDriverSeat();
        if (PlayerHUDUI.Instance != null) PlayerHUDUI.Instance.UpdateCashHUD(loadedCashCount, GetTargetCashCount());
    }
    
    private bool EnsureInventory()
    {
        if (inventory != null) return true;
        inventory = Inventory.Instance;
        return inventory != null;
    }

    private bool EnsureDriverSeat()
    {
        if (driverSeat != null) return true;

        driverSeat = GetComponentInParent<DriverSeat>() ?? GetComponentInChildren<DriverSeat>();
        if (driverSeat == null && transform.root != null)
        {
            driverSeat = transform.root.GetComponentInChildren<DriverSeat>();
        }

        return driverSeat != null;
    }

    private int GetTargetCashCount()
    {
        if (EnsureDriverSeat())
        {
            return driverSeat.DesireCashCount;
        }
        return 5; // 운전석 컴포넌트를 끝내 못 찾았을 때 유령 에러 방지용 기본 예비 수치
    }

    public string GetInteractText()
    {
        return $"Loaded cash bags: {loadedCashCount}";
    }

    public void Interact()
    {
        if (!EnsureInventory()) return;

        // 인벤토리에서 실시간으로 개수를 깎으며 적재한 총 개수를 가져옵니다.
        int loadedCount = LoadAllCashFromInventory();

        if (loadedCount == 0)
        {
            Debug.Log("인벤토리에 적재할 Cash 아이템이 없습니다.");
            return;
        }

        loadedCashCount += loadedCount;

        if (PlayerHUDUI.Instance != null)
        {
            PlayerHUDUI.Instance.UpdateCashHUD(loadedCashCount, GetTargetCashCount());
        }

        Debug.Log($"적재된 Cash 개수: {loadedCount} | 총 트렁크 Cash: {loadedCashCount}");
    }

    public void SetFocus(bool isFocused)
    {
        if (outline == null) return;
        outline.OutlineColor = isFocused ? Color.white : Color.clear;
    }

    /// <summary>
    /// 인벤토리를 역순으로 뒤지며 Cash 아이템의 '개수(currentCount)'를 차감시키고 적재한 총 수량을 반환합니다.
    /// </summary>
    private int LoadAllCashFromInventory()
    {
        int totalLoadedFromThisInteraction = 0;

        // 리스트 파괴 방지를 위해 역순(뒤에서부터) 순회 유지
        for (int i = inventory.items.Count - 1; i >= 0; i--)
        {
            ItemData item = inventory.items[i];
            if (item == null) continue;

            if (item.itemId == cashItemId)
            {
                // 이 슬롯이 가지고 있는 Cash의 양만큼 반복해서 차감 및 트렁크 적재 진행
                while (item.currentCount > 0)
                {
                    item.currentCount--;       // 인벤토리 슬롯 내부 개수 감소
                    totalLoadedFromThisInteraction++; // 적재 카운트 증가
                }

                // 개수가 0이 되었다면 인벤토리 리스트에서 슬롯 자체를 지워 해제합니다.
                if (item.currentCount <= 0)
                {
                    inventory.RemoveItem(item);
                }
            }
        }

        // 개수 변동 사항이 생겼으므로 인벤토리 UI 갱신 델리게이트 호출
        if (totalLoadedFromThisInteraction > 0)
        {
            inventory.onInventoryChanged?.Invoke();
        }

        return totalLoadedFromThisInteraction;
    }
}