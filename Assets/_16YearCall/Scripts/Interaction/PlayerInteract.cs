using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerInteract : MonoBehaviour
{
    [Header("Cài đặt tia nhìn")]
    public float interactRange = 2.5f;
    public KeyCode interactKey = KeyCode.E;

    [Header("Hiệu ứng tâm nhìn (Tùy chọn)")]
    public Image crosshairImage;
    public Color normalColor = Color.white;
    public Color highlightColor = Color.red;

    [Header("HUD Nhặt đồ / Tương tác (Tùy chọn)")]
    public TMP_Text interactPromptText;
    public UIToast toastNotification;

    private Camera _cam;

    void Start()
    {
        _cam = GetComponent<Camera>();
    }

    void Update()
    {
        if (_cam == null) return;

        KeyCode activeKey = SettingsManager.Instance != null
            ? SettingsManager.Instance.GetKey("Interact", interactKey)
            : interactKey;

        // Bắn một tia vô hình từ chính giữa màn hình (0.5, 0.5) về phía trước
        Ray ray = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit hit;

        DoorInteraction targetDoor = null;
        WorldItemPickup targetPickup = null;
        PowerBreakerInteract targetBreaker = null;
        QuestInteractable targetQuestObj = null;

        if (Physics.Raycast(ray, out hit, interactRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            targetDoor = hit.collider.GetComponentInParent<DoorInteraction>();
            if (targetDoor == null)
                targetPickup = hit.collider.GetComponentInParent<WorldItemPickup>();
            if (targetDoor == null && targetPickup == null)
                targetBreaker = hit.collider.GetComponentInParent<PowerBreakerInteract>();
            if (targetDoor == null && targetPickup == null && targetBreaker == null)
            {
                var questInteractable = hit.collider.GetComponentInParent<QuestInteractable>();
                if (questInteractable != null && questInteractable.CanInteract)
                    targetQuestObj = questInteractable;
            }
        }

        bool hasTarget = targetDoor != null || targetPickup != null || targetBreaker != null || targetQuestObj != null;

        // Đổi màu tâm nhìn khi chỉ đúng vào vật có thể tương tác
        if (crosshairImage != null)
        {
            crosshairImage.color = hasTarget ? highlightColor : normalColor;
        }

        if (interactPromptText != null)
        {
            if (targetPickup != null && targetPickup.itemData != null)
            {
                interactPromptText.gameObject.SetActive(true);
                interactPromptText.text = $"{activeKey}: Nhặt {targetPickup.itemData.itemName}";
            }
            else if (targetDoor != null)
            {
                interactPromptText.gameObject.SetActive(true);
                interactPromptText.text = $"{activeKey}: {(targetDoor.isOpen ? "Đóng cửa" : "Mở cửa")}";

            }
            else if (targetBreaker != null)
            {
                interactPromptText.gameObject.SetActive(true);
                interactPromptText.text = $"{activeKey}: {targetBreaker.GetPromptText()}";
            }
            else if (targetQuestObj != null)
            {
                interactPromptText.gameObject.SetActive(true);
                string label = string.IsNullOrWhiteSpace(targetQuestObj.promptText) ? "Tương tác" : targetQuestObj.promptText;
                interactPromptText.text = $"{activeKey}: {label}";
            }
            else
            {
                interactPromptText.gameObject.SetActive(false);
            }
        }

        if (Input.GetKeyDown(activeKey))
        {
            if (targetDoor != null)
            {
                targetDoor.Interact();
                if (QuestManager.Instance != null && !string.IsNullOrEmpty(targetDoor.doorId))
                {
                    QuestManager.Instance.NotifyInteract(targetDoor.doorId, $"door:{targetDoor.doorId}");
                }
            }
            else if (targetPickup != null && targetPickup.itemData != null)
            {
                string itemName = targetPickup.itemData.itemName;
                if (targetPickup.TryPickup())
                {
                    if (toastNotification != null)
                        toastNotification.Show($"Đã nhận: {itemName}");
                }
                else
                {
                    if (toastNotification != null)
                        toastNotification.Show("Túi đồ đã đầy", new Color32(0xD9, 0xA4, 0x41, 0xFF));
                }
            }
            else if (targetBreaker != null)
            {
                targetBreaker.Interact();
                if (toastNotification != null && !targetBreaker.isPowerOn)
                    toastNotification.Show("Đã ngắt toàn bộ điện và camera!");
            }
            else if (targetQuestObj != null)
            {
                string msg = targetQuestObj.toastMessage;
                targetQuestObj.Interact();
                if (toastNotification != null && !string.IsNullOrWhiteSpace(msg))
                    toastNotification.Show(msg);
            }
        }
    }
}