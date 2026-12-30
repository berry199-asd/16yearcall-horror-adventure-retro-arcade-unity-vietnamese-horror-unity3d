using UnityEngine;
using UnityEngine.Events;

public class QuestInteractable : MonoBehaviour
{
    [Header("Thông tin tương tác")]
    [Tooltip("Khớp với Target Id của Objective kiểu InteractWithObject")]
    public string interactableId;
    [Tooltip("Nội dung hiển thị cạnh phím E (vd: 'Kiểm tra cửa hầm')")]
    public string promptText = "Kiểm tra";
    [Tooltip("ID duy nhất chống cộng trùng tiến độ (tự sinh nếu để trống)")]
    public string uniqueEventId;
    public bool oneTimeUse = true;

    [Header("Tùy chọn bổ sung")]
    [Tooltip("Kích hoạt 1 Quest thủ công khi tương tác")]
    public QuestData questToStartOnInteract;
    [Tooltip("Thông báo Toast tùy chọn sau khi tương tác")]
    public string toastMessage;
    public UnityEvent onInteracted;

    private bool _used;

    public bool CanInteract => !oneTimeUse || !_used;

    public void Interact()
    {
        if (!CanInteract) return;

        if (oneTimeUse) _used = true;

        if (QuestManager.Instance != null)
        {
            if (!string.IsNullOrWhiteSpace(interactableId))
            {
                string eventKey = !string.IsNullOrWhiteSpace(uniqueEventId)
                    ? $"interact:{uniqueEventId}"
                    : $"interact:{gameObject.scene.name}:{interactableId}:{GetEntityId()}";

                QuestManager.Instance.NotifyInteract(interactableId, eventKey);
            }

            if (questToStartOnInteract != null)
            {
                QuestManager.Instance.TryStartQuest(questToStartOnInteract);
            }
        }

        onInteracted?.Invoke();
    }
}
