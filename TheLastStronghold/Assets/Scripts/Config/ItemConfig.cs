
using UnityEngine;

[CreateAssetMenu(fileName = "ItemConfig_", menuName = "Configs/ItemConfig", order = 3)]
public class ItemConfig : ScriptableObject
{
    [Header("Unique ID (Bắt buộc)")]
    public string uniqueID;

    [Header("Item Name")]
    public string itemName;

    public enum ItemType { Consumable, Equipment, Quest }
    [Header("Item Type")]
    public ItemType itemType;

    [Header("Stats / Effects")]
    public int restoreHP;
    public int attackBonus;
    public int defenseBonus;

    [Header("Prefab Reference")]
    public GameObject itemPrefab;
}
