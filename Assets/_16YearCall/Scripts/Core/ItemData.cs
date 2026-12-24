using UnityEngine;

public enum ItemType { KeyItem, Consumable, Document, Equipment }

[CreateAssetMenu(menuName = "16YearCall/Item Data", fileName = "NewItemData")]
public class ItemData : ScriptableObject
{
    public string itemId;
    public string itemName;
    [TextArea(2, 5)] public string description;
    public Sprite icon;
    public ItemType type;

    [Header("Quy tắc hành động")]
    public bool isStackable = false;
    public bool isDroppable = true;
    public GameObject worldPrefab;     // Prefab rơi ra đất khi vứt bỏ
    public GameObject inspectPrefab3D; // Prefab dùng cho Inspect 3D

    [Header("Tài liệu (Nếu type == Document)")]
    [TextArea(4, 10)] public string[] documentPages;

    [Header("Kết hợp (Combine)")]
    public string combinePartnerId;
    public ItemData combineResult;
}