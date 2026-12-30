using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour, IUIScreen
{
    [Header("Root & Danh sách")]
    [SerializeField] private GameObject rootObject;
    [SerializeField] private Transform listContainer;
    [SerializeField] private InventoryItemRowUI rowPrefab;
    [SerializeField] private TMP_Text slotCounterText;
    [SerializeField] private TMP_Text emptyMessageText;
    [SerializeField] private Button sortToggleButton;
    [SerializeField] private TMP_Text sortButtonLabel;

    [Header("Bảng chi tiết bên phải")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private Image largeIcon;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text itemTypeText;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text combineHintText;

    [Header("Nút hành động")]
    [SerializeField] private Button readButton;
    [SerializeField] private Button inspectButton;
    [SerializeField] private Button combineButton;
    [SerializeField] private Button useOrEquipButton;
    [SerializeField] private TMP_Text useOrEquipLabel;
    [SerializeField] private Button dropButton;

    [Header("Màn hình phụ & Popup")]
    [SerializeField] private DocumentReaderUI documentReaderUI;
    [SerializeField] private Inspect3DScreen inspect3DScreen;
    [SerializeField] private CombineUI combineUI;
    [SerializeField] private UIPopup popup;
    [SerializeField] private UIToast toast;
    [SerializeField] private int maxSlotsDisplay = 12;

    public GameObject RootObject => rootObject != null ? rootObject : gameObject;
    public GameObject FirstSelected => _spawnedRows.Count > 0 ? _spawnedRows[0].gameObject : (sortToggleButton != null ? sortToggleButton.gameObject : null);

    private readonly List<InventoryItemRowUI> _spawnedRows = new List<InventoryItemRowUI>();
    private InventorySlot _selectedSlot;

    private void Awake()
    {
        if (sortToggleButton != null) sortToggleButton.onClick.AddListener(OnToggleSort);
        if (readButton != null) readButton.onClick.AddListener(OnClickRead);
        if (inspectButton != null) inspectButton.onClick.AddListener(OnClickInspect);
        if (combineButton != null) combineButton.onClick.AddListener(OnClickCombine);
        if (useOrEquipButton != null) useOrEquipButton.onClick.AddListener(OnClickUseOrEquip);
        if (dropButton != null) dropButton.onClick.AddListener(OnClickDrop);
    }

    public void OnOpen()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged += RefreshAll;

        RefreshAll();
    }

    public void OnClose()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= RefreshAll;
    }

    public void RequestClose()
    {
        if (popup != null && popup.gameObject.activeSelf)
        {
            popup.Close();
            return;
        }
        UIStackManager.Instance?.PopScreen();
    }

    public void RefreshAll()
    {
        if (InventoryManager.Instance == null) return;

        var slots = InventoryManager.Instance.GetDisplaySlots();

        if (_selectedSlot == null || !slots.Contains(_selectedSlot))
        {
            _selectedSlot = slots.Count > 0 ? slots[0] : null;
        }

        foreach (var r in _spawnedRows)
            if (r != null) Destroy(r.gameObject);
        _spawnedRows.Clear();

        if (slotCounterText != null)
            slotCounterText.text = $"{slots.Count} / {maxSlotsDisplay}";

        if (sortButtonLabel != null)
            sortButtonLabel.text = InventoryManager.Instance.SortAlphabetical ? "Sắp xếp: A-Z" : "Sắp xếp: Mặc định";

        bool isEmpty = slots.Count == 0;
        if (emptyMessageText != null) emptyMessageText.gameObject.SetActive(isEmpty);
        if (detailPanel != null) detailPanel.SetActive(!isEmpty && _selectedSlot != null);

        if (rowPrefab != null && listContainer != null)
        {
            foreach (var s in slots)
            {
                bool unread = s.item != null && s.item.type == ItemType.Document &&
                              !InventoryManager.Instance.ReadDocumentIds.Contains(s.item.itemId);
                var row = Instantiate(rowPrefab, listContainer);
                row.Bind(s, unread, s == _selectedSlot, OnSelectRow);
                _spawnedRows.Add(row);
            }
        }

        RefreshDetailPanel();

        if (EventSystem.current != null && FirstSelected != null)
            EventSystem.current.SetSelectedGameObject(FirstSelected);
    }

    private void OnSelectRow(InventoryItemRowUI row)
    {
        if (row == null) return;
        _selectedSlot = row.Slot;
        foreach (var r in _spawnedRows)
        {
            if (r != null) r.SetSelectedVisual(r.Slot == _selectedSlot);
        }
        RefreshDetailPanel();
    }

    private void RefreshDetailPanel()
    {
        if (_selectedSlot == null || _selectedSlot.item == null)
        {
            if (detailPanel != null) detailPanel.SetActive(false);
            return;
        }

        if (detailPanel != null) detailPanel.SetActive(true);
        ItemData item = _selectedSlot.item;

        if (largeIcon != null)
        {
            largeIcon.sprite = item.icon;
            largeIcon.enabled = item.icon != null;
        }
        if (itemNameText != null) itemNameText.text = item.itemName;
        if (itemTypeText != null) itemTypeText.text = GetTypeLabel(item.type, _selectedSlot.isEquipped);
        if (quantityText != null) quantityText.text = $"Số lượng: {_selectedSlot.quantity}";
        if (descriptionText != null) descriptionText.text = item.description;
        bool canCombine = InventoryManager.Instance != null && InventoryManager.Instance.CanCombineItem(item);
        if (combineHintText != null)
            combineHintText.text = canCombine ? "Có thể kết hợp với vật phẩm khác." : "Không thể kết hợp.";

        if (readButton != null) readButton.gameObject.SetActive(item.type == ItemType.Document);
        if (inspectButton != null) inspectButton.gameObject.SetActive(item.inspectPrefab3D != null);
        if (combineButton != null) combineButton.gameObject.SetActive(canCombine);

        bool canUseOrEquip = item.type == ItemType.Consumable || item.type == ItemType.Equipment;
        if (useOrEquipButton != null) useOrEquipButton.gameObject.SetActive(canUseOrEquip);
        if (useOrEquipLabel != null)
            useOrEquipLabel.text = item.type == ItemType.Equipment ? (_selectedSlot.isEquipped ? "Tháo trang bị" : "Trang bị") : "Sử dụng";

        if (dropButton != null) dropButton.gameObject.SetActive(item.isDroppable);
    }

    private string GetTypeLabel(ItemType type, bool equipped)
    {
        string baseName = type switch
        {
            ItemType.KeyItem => "Vật phẩm quan trọng",
            ItemType.Key => "Chìa khóa",
            ItemType.QuestItem => "Vật phẩm nhiệm vụ",
            ItemType.Collectible => "Vật phẩm sưu tầm",
            ItemType.Document => "Tài liệu / Ghi chú",
            ItemType.Equipment => "Trang bị",
            ItemType.Consumable => "Tiêu hao",
            _ => "Khác"
        };
        return equipped ? $"{baseName} (Đang trang bị)" : baseName;
    }

    private void OnToggleSort()
    {
        if (InventoryManager.Instance == null) return;
        InventoryManager.Instance.SortAlphabetical = !InventoryManager.Instance.SortAlphabetical;
        RefreshAll();
    }

    private void OnClickRead()
    {
        if (_selectedSlot?.item != null && documentReaderUI != null)
            documentReaderUI.OpenDocument(_selectedSlot.item);
    }

    private void OnClickInspect()
    {
        if (_selectedSlot?.item?.inspectPrefab3D != null && inspect3DScreen != null)
            inspect3DScreen.OpenInspect(_selectedSlot.item.inspectPrefab3D);
    }

    private void OnClickCombine()
    {
        if (_selectedSlot != null && combineUI != null)
            combineUI.OpenWithFirstItem(_selectedSlot);
    }

    private void OnClickUseOrEquip()
    {
        if (_selectedSlot == null || InventoryManager.Instance == null) return;
        InventoryManager.Instance.TryUseItem(_selectedSlot, out string msg);
        if (toast != null) toast.Show(msg);
    }

    private void OnClickDrop()
    {
        if (_selectedSlot?.item == null || popup == null) return;
        ItemData item = _selectedSlot.item;
        string warning = item.IsQuestImportant
            ? $"CẢNH BÁO: '{item.itemName}' là vật phẩm quan trọng! Bạn có chắc muốn vứt bỏ không?"
            : $"Bạn có chắc muốn vứt bỏ '{item.itemName}' không?";

        InventorySlot targetSlot = _selectedSlot;
        popup.ShowTwoButtons(
            "Vứt bỏ vật phẩm?",
            warning,
            "Xác nhận", () =>
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                InventoryManager.Instance?.DropItem(targetSlot, player != null ? player.transform : null);
            },
            "Hủy", null);
    }
}
