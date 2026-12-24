using System.Collections.Generic;
using UnityEngine;

public class WorldItemPickup : MonoBehaviour
{
    private static readonly HashSet<string> CollectedIds = new HashSet<string>();

    [Header("Thông tin vật phẩm")]
    public ItemData itemData;
    public int amount = 1;
    [Tooltip("ID duy nhất để lưu trạng thái đã nhặt khi Save/Load")]
    public string pickupId;

    private void Start()
    {
        if (!string.IsNullOrEmpty(pickupId) && CollectedIds.Contains(pickupId))
        {
            gameObject.SetActive(false);
        }
    }

    public bool TryPickup()
    {
        if (itemData == null || InventoryManager.Instance == null) return false;

        if (!InventoryManager.Instance.TryAddItem(itemData, amount))
            return false;

        if (!string.IsNullOrEmpty(pickupId))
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
