
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class GothicMenuButton : MonoBehaviour,
    ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Thành phần UI")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject arrowIndicator;   // Dấu '>' bên trái
    [SerializeField] private Graphic highlightBackground; // Nền nhấn #A32622
    [SerializeField] private Graphic goldBorder;          // Viền vàng đồng #92764A

    [Header("Bảng màu theo Spec")]
    [SerializeField] private Color normalTextColor = new Color32(0xD8, 0xD0, 0xBD, 0xFF);   // #D8D0BD
    [SerializeField] private Color selectedTextColor = new Color32(0xFF, 0xF5, 0xE6, 0xFF); // Chữ sáng khi chọn
    [SerializeField] private Color disabledTextColor = new Color32(0x4A, 0x48, 0x42, 0xFF); // #4A4842
    [SerializeField] private Color accentFillColor = new Color32(0xA3, 0x26, 0x22, 0x99);   // #A32622 (nền nhấn)

    [Header("Hiệu ứng nhấp nháy nhẹ (Mục 14)")]
    [SerializeField] private bool pulseWhenSelected = true;
    [SerializeField] private float pulseSpeed = 3.2f;
    [SerializeField] private float minPulseAlpha = 0.45f;

    [Header("Âm thanh UI (tùy chọn)")]
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip disabledClip;

    private Button button;
    private bool isSelected;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(PlayClickSound);
        RefreshVisual(false);
    }

    private void OnEnable()
    {
        RefreshVisual(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
    }

    private void Update()
    {
        if (!isSelected || !pulseWhenSelected || highlightBackground == null) return;

        // Dùng unscaledTime để chạy mượt cả khi Time.timeScale = 0 (Pause / Inventory)
        float t = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
        Color c = accentFillColor;
        c.a = Mathf.Lerp(minPulseAlpha, accentFillColor.a, t);
        highlightBackground.color = c;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;
        // Đồng bộ chuột với EventSystem để không xảy ra cảnh 1 nút hover chuột, 1 nút khác sáng phím
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Giữ trạng thái selected nếu đang được điều khiển bằng phím; hoặc bỏ chọn nếu muốn
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!button.interactable) return;
        RefreshVisual(true);
        if (uiAudioSource != null && hoverClip != null)
            uiAudioSource.PlayOneShot(hoverClip);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        RefreshVisual(false);
    }

    public void SetInteractable(bool canInteract)
    {
        if (button == null) button = GetComponent<Button>();
        button.interactable = canInteract;
        RefreshVisual(false);
    }

    private void PlayClickSound()
    {
        if (uiAudioSource == null) return;
        AudioClip clip = button.interactable ? clickClip : disabledClip;
        if (clip != null) uiAudioSource.PlayOneShot(clip);
    }

    private void RefreshVisual(bool selected)
    {
        isSelected = selected && (button == null || button.interactable);

        if (arrowIndicator != null) arrowIndicator.SetActive(isSelected);
        if (goldBorder != null) goldBorder.gameObject.SetActive(isSelected);
        if (highlightBackground != null)
        {
            highlightBackground.gameObject.SetActive(isSelected);
            highlightBackground.color = accentFillColor;
        }

        if (label != null)
        {
            if (button != null && !button.interactable)
                label.color = disabledTextColor;
            else
                label.color = isSelected ? selectedTextColor : normalTextColor;
        }
    }
}
