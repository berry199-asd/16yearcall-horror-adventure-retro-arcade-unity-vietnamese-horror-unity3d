using UnityEngine;

public enum ItemType
{
    KeyItem = 0,
    Consumable = 1,
    Document = 2,
    Equipment = 3,
    Key = 4,
    Collectible = 5,
    QuestItem = 6,
    Miscellaneous = 7
}

[CreateAssetMenu(menuName = "16YearCall/Item Data", fileName = "NewItemData")]
public class ItemData : ScriptableObject
{
    [Header("Thông tin cơ bản")]
    public string itemId;
    public string itemName;
    [TextArea(2, 5)] public string description;
    public Sprite icon;
    public ItemType type = ItemType.Miscellaneous;

    [Header("Quy tắc xếp chồng & hành động")]
    public bool isStackable = false;
    [Min(1)] public int maxStackSize = 1;
    public bool isDroppable = true;
    public GameObject worldPrefab;     // Prefab rơi ra đất khi vứt bỏ
    public GameObject inspectPrefab3D; // Prefab dùng cho Inspect 3D

    [Header("Tài liệu (Nếu type == Document)")]
    [TextArea(4, 10)] public string[] documentPages;

    [Header("Kết hợp (Combine)")]
    public string combinePartnerId;
    public ItemData combineResult;

    /// <summary>
    /// Số lượng tối đa trong 1 ô túi đồ. Giữ tương thích với asset cũ chỉ bật isStackable = true.
    /// </summary>
    public int EffectiveMaxStackSize
    {
        get
        {
            if (maxStackSize > 1) return maxStackSize;
            return isStackable ? 99 : 1;
        }
    }

    public bool IsQuestImportant =>
        type == ItemType.KeyItem || type == ItemType.Key || type == ItemType.QuestItem;

    private void OnValidate()
    {
        if (maxStackSize < 1) maxStackSize = 1;
        if (maxStackSize > 1) isStackable = true;

        if (string.IsNullOrWhiteSpace(itemId) && !string.IsNullOrWhiteSpace(name))
        {
            itemId = name.Trim().ToLowerInvariant().Replace(" ", "_");
        }
    }
}