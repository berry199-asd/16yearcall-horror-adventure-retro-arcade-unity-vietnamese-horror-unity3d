using UnityEngine;

/// <summary>
/// Component tiện ích để gọi sự kiện Quest (CustomEvent hoặc kích hoạt Quest thủ công) từ UnityEvent / Timeline / Cutscene mà không cần viết code.
/// </summary>
public class QuestEventTrigger : MonoBehaviour
{
    [SerializeField] private string customEventId;
    [Min(1)] [SerializeField] private int amount = 1;
    [SerializeField] private string uniqueEventId;
    [SerializeField] private QuestData questToStart;

    public void TriggerCustomEvent()
    {
        if (QuestManager.Instance == null || string.IsNullOrWhiteSpace(customEventId)) return;
        string key = string.IsNullOrWhiteSpace(uniqueEventId) ? null : $"custom:{uniqueEventId}";
        QuestManager.Instance.NotifyCustomEvent(customEventId, amount, key);
    }

    public void TriggerCustomEventById(string eventId)
    {
        if (QuestManager.Instance == null || string.IsNullOrWhiteSpace(eventId)) return;
        QuestManager.Instance.NotifyCustomEvent(eventId, 1);
    }

    public void StartConfiguredQuest()
    {
        if (QuestManager.Instance == null || questToStart == null) return;
        QuestManager.Instance.TryStartQuest(questToStart);
    }
}
