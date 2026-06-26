using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    public delegate void OnInventoryChanged();
    public OnInventoryChanged onInventoryChanged;

    public List<ItemData> items = new List<ItemData>();
    
    [SerializeField] private int maxSpace = 20; 

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// F키를 눌러 아이템 1개 획득을 시도하는 함수
    /// </summary>
    public bool AddItem(ItemData newItem)
    {
        if (newItem == null) return false;

        // [조건 1] 겹칠 수 있는 아이템인 경우, 기존 인벤토리 목록을 먼저 뒤집니다.
        if (newItem.canStack)
        {
            foreach (ItemData existingItem in items)
            {
                // 인벤토리에 이미 동일한 아이템이 존재하는지 확인
                if (existingItem.itemId == newItem.itemId)
                {
                    // 해당 슬롯이 아직 최대 스택 개수 미만이라면 개수를 1개 올려줍니다.
                    if (existingItem.currentCount < existingItem.maxStackCount)
                    {
                        existingItem.currentCount++; // ★ 정직하게 딱 1개만 증가
                        onInventoryChanged?.Invoke();
                        return true;
                    }
                    else
                    {
                        // ★ [핵심 기획 사양] ID는 같으나 이미 maxStackCount를 채운 슬롯이라면
                        // 빈 슬롯이 남았든 말든 새 슬롯을 파지 않고 "획득 실패" 처리를 합니다.
                        Debug.Log($"{newItem.itemName}의 슬롯이 이미 가득 차서 더 이상 획득할 수 없습니다!");
                        return false;
                    }
                }
            }
        }

        if (items.Count >= maxSpace)
        {
            Debug.Log("인벤토리가 가득 찼습니다!");
            return false;
        }

        ItemData itemClone = Instantiate(newItem);
        itemClone.currentCount = 1; // 최초 획득이므로 개수를 1로 세팅

        items.Add(itemClone);
        onInventoryChanged?.Invoke();
        return true;
    }

    public void RemoveItem(ItemData item)
    {
        if (items.Contains(item))
        {
            items.Remove(item);
            onInventoryChanged?.Invoke();
        }
    }
}