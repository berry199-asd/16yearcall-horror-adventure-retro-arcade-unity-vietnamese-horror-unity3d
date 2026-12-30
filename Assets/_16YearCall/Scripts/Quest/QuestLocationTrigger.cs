using UnityEngine;

[RequireComponent(typeof(Collider))]
public class QuestLocationTrigger : MonoBehaviour
{
    [Header("Mục tiêu ReachLocation")]
    [Tooltip("Khớp với Target Id của Objective có kiểu ReachLocation")]
    [SerializeField] private string locationId;
    [Tooltip("ID duy nhất để không kích hoạt trùng nhiều lần (tự tạo nếu để trống)")]
    [SerializeField] private string uniqueTriggerId;
    [SerializeField] private bool oneTimeOnly = true;
    [SerializeField] private string playerTag = "Player";

    [Header("Tùy chọn: Kích hoạt Quest thủ công khi vào khu vực")]
    [SerializeField] private QuestData questToStartOnEnter;

    private bool _triggered;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneTimeOnly && _triggered) return;
        if (other == null || (!other.CompareTag(playerTag) && !other.transform.root.CompareTag(playerTag)))
            return;

        if (QuestManager.Instance == null) return;

        bool didAnything = false;

        if (!string.IsNullOrWhiteSpace(locationId))
        {
            string eventKey = !string.IsNullOrWhiteSpace(uniqueTriggerId)
                ? $"loc:{uniqueTriggerId}"
                : $"loc:{gameObject.scene.name}:{locationId}:{GetEntityId()}";

            QuestManager.Instance.NotifyReachLocation(locationId, eventKey);
            didAnything = true;
        }

        if (questToStartOnEnter != null)
        {
            QuestManager.Instance.TryStartQuest(questToStartOnEnter);
            didAnything = true;
        }

        if (didAnything && oneTimeOnly)
        {
            _triggered = true;
        }
    }
}
