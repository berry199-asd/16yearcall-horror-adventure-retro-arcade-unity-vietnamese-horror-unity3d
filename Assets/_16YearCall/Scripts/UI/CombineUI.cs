using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombineUI : MonoBehaviour, IUIScreen
{
    [SerializeField] private GameObject rootObject;
    [SerializeField] private GameObject firstSelected;
    [SerializeField] private Transform listContainer;
    [SerializeField] private InventoryItemRowUI rowPrefab;

    [Header("2 Ô Ghép & Kết quả")]
    [SerializeField] private Image slotAIcon;
    [SerializeField] private TMP_Text slotALabel;
    [SerializeField] private Image slotBIcon;
    [SerializeField] private TMP_Text slotBLabel;
    [SerializeField] private TMP_Text resultMessageText;
    [SerializeField] private Button combineButton;
    [SerializeField] private Button cancelButton;

    public GameObject RootObject => rootObject != null ? rootObject : gameObject;
    public GameObject FirstSelected => firstSelected != null ? firstSelected : (cancelButton != null ? cancelButton.gameObject : null);

    private readonly List<InventoryItemRowUI> _spawnedRows = new List<InventoryItemRowUI>();
    private InventorySlot _slotA;
    private InventorySlot _slotB;

    private void Awake()
    {
        if (combineButton != null) combineButton.onClick.AddListener(OnClickCombine);
        if (cancelButton != null) cancelButton.onClick.AddListener(RequestClose);
    }

    public void OpenWithFirstItem(InventorySlot initialSlot)
    {
        _slotA = initialSlot;
        _slotB = null;
        if (UIStackManager.Instance != null)
            UIStackManager.Instance.PushScreen(this);
        else
        {
            RootObject.SetActive(true);
            OnOpen();
        }
    }

    public void OnOpen()
    {
        if (resultMessageText != null) resultMessageText.text = "";
        RefreshSlotsAndList();
    }

    public void OnClose()
    {
        _slotA = null;
        _slotB = null;
    }

    public void RequestClose()
    {
        if (UIStackManager.Instance != null)
            UIStackManager.Instance.PopScreen();
        else
        {
            OnClose();
            RootObject.SetActive(false);
        }
    }

    private void RefreshSlotsAndList()
    {
        if (slotAIcon != null)
        {
            slotAIcon.sprite = (_slotA != null && _slotA.item != null) ? _slotA.item.icon : null;
            slotAIcon.enabled = slotAIcon.sprite != null;
        }
        if (slotALabel != null) slotALabel.text = (_slotA != null && _slotA.item != null) ? _slotA.item.itemName : "Ô A";

        if (slotBIcon != null)
        {
            slotBIcon.sprite = (_slotB != null && _slotB.item != null) ? _slotB.item.icon : null;
            slotBIcon.enabled = slotBIcon.sprite != null;
        }
        if (slotBLabel != null) slotBLabel.text = (_slotB != null && _slotB.item != null) ? _slotB.item.itemName : "Ô B";

        if (combineButton != null) combineButton.interactable = (_slotA != null && _slotB != null);

        foreach (var row in _spawnedRows)
            if (row != null) Destroy(row.gameObject);
        _spawnedRows.Clear();

        if (InventoryManager.Instance == null || listContainer == null || rowPrefab == null) return;

        var slots = InventoryManager.Instance.GetDisplaySlots();
        int candidateCount = 0;
        foreach (var s in slots)
        {
            if (s == null || s.item == null || s == _slotA) continue;
            if (_slotA != null && !IsPotentialPartner(_slotA.item, s.item)) continue;

            candidateCount++;
            var row = Instantiate(rowPrefab, listContainer);
            row.Bind(s, false, s == _slotB, OnSelectRow);
            _spawnedRows.Add(row);
        }

        if (_slotA != null && candidateCount == 0 && resultMessageText != null)
        {
            resultMessageText.text = string.IsNullOrEmpty(_slotA.item.combinePartnerId)
                ? "Vật phẩm này không thể kết hợp."
                : "Không có vật phẩm phù hợp.";
        }
    }

    private bool IsPotentialPartner(ItemData a, ItemData b)
    {
        if (a == null || b == null) return false;
        return a.combinePartnerId == b.itemId || b.combinePartnerId == a.itemId;
    }

    private void OnSelectRow(InventoryItemRowUI row)
    {
        if (row == null || row.Slot == null) return;
        if (_slotA == null) _slotA = row.Slot;
        else _slotB = row.Slot;
        RefreshSlotsAndList();
    }

    private void OnClickCombine()
    {
        if (InventoryManager.Instance == null) return;
        bool success = InventoryManager.Instance.TryCombine(_slotA, _slotB, out string msg);
        if (resultMessageText != null) resultMessageText.text = msg;

        if (success)
        {
            _slotA = null;
            _slotB = null;
        }
        RefreshSlotsAndList();
    }
}
