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

    // 아이템 추가 함수
    public bool AddItem(ItemData newItem)
    {
        if (newItem == null) return false;

        // [중요] 겹칠 수 있는 아이템(canStack)인 경우, 인벤토리에 이미 같은 종류가 있는지 먼저 찾습니다.
        if (newItem.canStack)
        {
            foreach (ItemData existingItem in items)
            {
                // ID가 같고, 아직 최대 개수(maxStackCount) 미만으로 채워진 슬롯이 있다면
                if (existingItem.itemId == newItem.itemId && existingItem.currentCount < existingItem.maxStackCount)
                {
                    // 현재 슬롯에 더 채울 수 있는 여유 공간 계산
                    int availableSpace = existingItem.maxStackCount - existingItem.currentCount;

                    if (newItem.currentCount <= availableSpace)
                    {
                        // 새로 먹은 아이템이 여유 공간에 쏙 다 들어가는 경우
                        existingItem.currentCount += newItem.currentCount;
                        onInventoryChanged?.Invoke();
                        return true;
                    }
                    else
                    {
                        // 여유 공간을 꽉 채우고도 남는 경우 (예: 95개 쌓인 곳에 10개를 더 넣으려 할 때)
                        existingItem.currentCount = existingItem.maxStackCount;
                        newItem.currentCount -= availableSpace; // 남은 개수를 들고 다음 슬롯을 찾거나 새로 생성하도록 유도
                        
                        // 루프를 계속 돌며 남은 개수를 채울 수 있는 또 다른 같은 아이템 슬롯이 있는지 확인합니다.
                        continue; 
                    }
                }
            }
        }

        // 인벤토리 공간이 꽉 찼는지 확인
        if (items.Count >= maxSpace)
        {
            Debug.Log("인벤토리가 가득 찼습니다!");
            return false;
        }

        ItemData itemClone = Instantiate(newItem);
        itemClone.currentCount = newItem.currentCount; // 들고 들어온 개수 유지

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