using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Item_new", menuName = "Item")]

public class ItemData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] public string itemId;
    [SerializeField] public string itemName;
    [SerializeField] public string itemDescription;
    [SerializeField] public ItemType itemType;
    [SerializeField] public Sprite itemIcon;

    [Header("Utility")]
    [SerializeField] public bool canPickUp;
    [SerializeField] public bool canUse;
    [SerializeField] public bool canStack;
    [SerializeField] public int maxStackCount = 99;
    [SerializeField] public int currentCount = 1;
    [SerializeField] public bool canSell;

    [Header("Effects")]
    [SerializeField] public List<ItemEffect> effects = new List<ItemEffect>();

    [Header("Prefabs")]
    [SerializeField] public GameObject meshPrefab;
}
