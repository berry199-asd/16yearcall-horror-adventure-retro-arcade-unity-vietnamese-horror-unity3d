using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int quantity;
    public bool isEquipped;
}

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [SerializeField] private int maxSlots = 12;
    [SerializeField] private ItemData[] itemDatabase; // Kéo toàn bộ ScriptableObject ItemData vào đây

    public List<InventorySlot> Slots { get; private set; } = new List<InventorySlot>();
    public HashSet<string> ReadDocumentIds { get; private set; } = new HashSet<string>();
    public bool SortAlphabetical { get; set; } = false;

    public event Action OnInventoryChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public ItemData FindItemById(string id)
    {
        foreach (var item in itemDatabase)
        {
            if (item != null && item.itemId == id) return item;
        }
        return null;
    }

    public bool TryAddItem(ItemData item, int amount = 1)
    {
        if (item == null) return false;

        if (item.isStackable)
        {
            var existing = Slots.Find(s => s.item == item);
            if (existing != null)
            {
                existing.quantity += amount;
                OnInventoryChanged?.Invoke();
                return true;
            }
        }

        if (Slots.Count >= maxSlots)
        {
            // UI hiển thị thông báo "Túi đồ đã đầy"
            return false;
        }

        Slots.Add(new InventorySlot { item = item, quantity = amount });
        OnInventoryChanged?.Invoke();
        return true;
    }

    public List<InventorySlot> GetDisplaySlots()
    {
        var list = new List<InventorySlot>(Slots);
        if (SortAlphabetical)
        {
            list.Sort((a, b) => string.Compare(
                a?.item != null ? a.item.itemName : "",
                b?.item != null ? b.item.itemName : "",
                StringComparison.OrdinalIgnoreCase));
        }
        return list;
    }

    public bool CanCombineItem(ItemData item)
    {
        if (item == null) return false;
        if (!string.IsNullOrEmpty(item.combinePartnerId) && item.combineResult != null) return true;
        if (itemDatabase == null) return false;
        foreach (var other in itemDatabase)
        {
            if (other != null && other.combinePartnerId == item.itemId && other.combineResult != null)
                return true;
        }
        return false;
    }

    public bool TryCombine(InventorySlot slotA, InventorySlot slotB, out string message)
    {
        if (slotA == null || slotB == null || slotA == slotB)
        {
            message = "Không thể kết hợp hai vật phẩm này.";
            return false;
        }

        if (slotA.isEquipped || slotB.isEquipped)
        {
            message = "Không thể kết hợp vật phẩm đang trang bị.";
            return false;
        }

        ItemData result = null;
        if (slotA.item != null && slotB.item != null)
        {
            if (slotA.item.combinePartnerId == slotB.item.itemId && slotA.item.combineResult != null)
                result = slotA.item.combineResult;
            else if (slotB.item.combinePartnerId == slotA.item.itemId && slotB.item.combineResult != null)
                result = slotB.item.combineResult;
        }

        if (result != null)
        {
            ConsumeSlot(slotA, 1);
            ConsumeSlot(slotB, 1);
            TryAddItem(result, 1);
            message = $"Đã kết hợp thành: {result.itemName}";
            return true;
        }

        bool hasAnyPartner = (slotA.item != null && !string.IsNullOrEmpty(slotA.item.combinePartnerId))
                          || (slotB.item != null && !string.IsNullOrEmpty(slotB.item.combinePartnerId));
        message = hasAnyPartner ? "Không thể kết hợp hai vật phẩm này." : "Vật phẩm này không thể kết hợp.";
        return false;
    }

    public bool ToggleEquip(InventorySlot slot)
    {
        if (slot == null || slot.item == null || slot.item.type != ItemType.Equipment) return false;

        bool newState = !slot.isEquipped;
        if (newState)
        {
            foreach (var s in Slots)
            {
                if (s != slot && s.item != null && s.item.type == ItemType.Equipment)
                    s.isEquipped = false;
            }
        }
        slot.isEquipped = newState;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool TryUseItem(InventorySlot slot, out string message)
    {
        if (slot == null || slot.item == null)
        {
            message = "Không có vật phẩm hợp lệ.";
            return false;
        }

        if (slot.item.type == ItemType.Equipment)
        {
            ToggleEquip(slot);
            message = slot.isEquipped ? $"Đã trang bị: {slot.item.itemName}" : $"Đã tháo: {slot.item.itemName}";
            return true;
        }

        if (slot.item.type == ItemType.Consumable)
        {
            string usedName = slot.item.itemName;
            ConsumeSlot(slot, 1);
            message = $"Đã sử dụng: {usedName}";
            return true;
        }

        message = "Không dùng được vật phẩm này ở đây.";
        return false;
    }

    public void ClearAll()
    {
        Slots.Clear();
        ReadDocumentIds.Clear();
        OnInventoryChanged?.Invoke();
    }

    public void DropItem(InventorySlot slot, Transform playerTransform)
    {
        if (slot == null || !slot.item.isDroppable) return;

        if (slot.item.worldPrefab != null && playerTransform != null)
        {
            Vector3 dropPos = playerTransform.position + playerTransform.forward * 0.8f + Vector3.up * 0.5f;
            Instantiate(slot.item.worldPrefab, dropPos, Quaternion.identity);
        }

        ConsumeSlot(slot, 1);
    }

    public void ConsumeSlot(InventorySlot slot, int amount = 1)
    {
        slot.quantity -= amount;
        if (slot.quantity <= 0) Slots.Remove(slot);
        OnInventoryChanged?.Invoke();
    }

    public void MarkDocumentRead(string itemId)
    {
        if (ReadDocumentIds.Add(itemId)) OnInventoryChanged?.Invoke();
    }

    public List<InventorySaveEntry> ExportToSave()
    {
        var list = new List<InventorySaveEntry>();
        foreach (var s in Slots)
            list.Add(new InventorySaveEntry { itemId = s.item.itemId, quantity = s.quantity, isEquipped = s.isEquipped });
        return list;
    }

    public List<string> ExportReadDocs() => new List<string>(ReadDocumentIds);

    public void ImportFromSave(List<InventorySaveEntry> saved, List<string> readDocs)
    {
        Slots.Clear();
        if (saved != null)
        {
            foreach (var e in saved)
            {
                ItemData data = FindItemById(e.itemId);
                if (data != null) Slots.Add(new InventorySlot { item = data, quantity = e.quantity, isEquipped = e.isEquipped });
            }
        }
        ReadDocumentIds = new HashSet<string>(readDocs ?? new List<string>());
        OnInventoryChanged?.Invoke();
    }
}