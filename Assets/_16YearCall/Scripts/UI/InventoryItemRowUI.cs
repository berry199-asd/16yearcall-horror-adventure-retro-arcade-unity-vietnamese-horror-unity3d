using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class InventoryItemRowUI : MonoBehaviour, ISelectHandler, IPointerEnterHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private GameObject equippedBadge;
    [SerializeField] private GameObject unreadDot;
    [SerializeField] private GameObject questBadge;
    [SerializeField] private GameObject arrowIndicator;
    [SerializeField] private Graphic highlightBackground;

    [SerializeField] private Color normalTextColor = new Color32(0xD8, 0xD0, 0xBD, 0xFF);
    [SerializeField] private Color highlightBgColor = new Color32(0xA3, 0x26, 0x22, 0x99);

    public InventorySlot Slot { get; private set; }
    private Button _button;
    private Action<InventoryItemRowUI> _onSelected;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(() => _onSelected?.Invoke(this));
    }

    public void Bind(InventorySlot slot, bool isUnreadDoc, bool isSelected, Action<InventoryItemRowUI> onSelected)
    {
        Slot = slot;
        _onSelected = onSelected;

        if (iconImage != null)
        {
            iconImage.sprite = slot.item != null ? slot.item.icon : null;
            iconImage.enabled = iconImage.sprite != null;
        }

        if (nameText != null)
        {
            nameText.text = slot.item != null ? slot.item.itemName : "";
            nameText.color = normalTextColor;
        }

        if (quantityText != null)
        {
            quantityText.gameObject.SetActive(slot.quantity > 1);
            quantityText.text = $"x{slot.quantity}";
        }

        if (equippedBadge != null) equippedBadge.SetActive(slot.isEquipped);
        if (unreadDot != null) unreadDot.SetActive(isUnreadDoc);
        if (questBadge != null) questBadge.SetActive(slot.item != null && slot.item.type == ItemType.KeyItem);

        SetSelectedVisual(isSelected);
    }

    public void SetSelectedVisual(bool selected)
    {
        if (arrowIndicator != null) arrowIndicator.SetActive(selected);
        if (highlightBackground != null)
        {
            highlightBackground.gameObject.SetActive(selected);
            highlightBackground.color = highlightBgColor;
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        _onSelected?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button != null && _button.interactable && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
