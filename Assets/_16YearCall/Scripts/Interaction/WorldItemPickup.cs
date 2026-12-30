using System.Collections.Generic;
using UnityEngine;

public class WorldItemPickup : MonoBehaviour
{
    private static readonly HashSet<string> CollectedIds = new HashSet<string>();

    [Header("Thông tin vật phẩm")]
    public ItemData itemData;
    [Min(1)] public int amount = 1;
    [Tooltip("ID duy nhất để lưu trạng thái đã nhặt khi Save/Load và chống đếm trùng Quest")]
    public string pickupId;

    private bool _isCollected;
    private bool _isDroppedFromInventory;

    private void Start()
    {
        if (!_isDroppedFromInventory && !string.IsNullOrEmpty(pickupId) && CollectedIds.Contains(pickupId))
        {
            _isCollected = true;
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Đánh dấu vật phẩm này vừa được người chơi vứt từ túi đồ ra để nhặt lại không cộng trùng tiến độ Quest.
    /// </summary>
    public void MarkAsDroppedItem()
    {
        _isDroppedFromInventory = true;
        _isCollected = false;
        pickupId = string.Empty;
    }

    public bool TryPickup()
    {
        if (_isCollected || itemData == null || InventoryManager.Instance == null) return false;

        int safeAmount = Mathf.Max(1, amount);
        string effectiveSourceId = !string.IsNullOrEmpty(pickupId)
            ? $"pickup:{pickupId}"
            : $"pickup_inst:{gameObject.scene.name}:{GetEntityId()}";

        bool notifyQuest = !_isDroppedFromInventory;
        if (!InventoryManager.Instance.TryAddItem(itemData, safeAmount, effectiveSourceId, notifyQuest))
            return false;

        _isCollected = true;
        if (!_isDroppedFromInventory && !string.IsNullOrEmpty(pickupId))
            CollectedIds.Add(pickupId);

        gameObject.SetActive(false);
        return true;
    }

    public static List<string> ExportCollectedIds() => new List<string>(CollectedIds);

    public static void ImportCollectedIds(List<string> ids)
    {
        CollectedIds.Clear();
        if (ids == null) return;
        foreach (string id in ids)
        {
            if (!string.IsNullOrEmpty(id)) CollectedIds.Add(id);
        }
    }

    public static void ClearCollectedCache() => CollectedIds.Clear();
}
