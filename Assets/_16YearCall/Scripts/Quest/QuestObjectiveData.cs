using System;
using UnityEngine;

public enum QuestObjectiveType
{
    CollectItem = 0,
    InteractWithObject = 1,
    ReachLocation = 2,
    FindDocument = 3,
    CompleteQuest = 4,
    CustomEvent = 5
}

[Serializable]
public class QuestObjectiveData
{
    [Header("Định danh & Mô tả")]
    [Tooltip("ID duy nhất trong phạm vi Quest (tự tạo nếu để trống)")]
    public string objectiveId;
    [TextArea(1, 3)]
    public string description;
    public QuestObjectiveType objectiveType = QuestObjectiveType.CollectItem;

    [Header("Mục tiêu (chọn theo Objective Type)")]
    [Tooltip("Dùng cho CollectItem hoặc FindDocument")]
    public ItemData targetItem;
    [Tooltip("Dùng cho CompleteQuest (ưu tiên hơn Target Id nếu được gán)")]
    public QuestData targetQuest;
    [Tooltip("Dùng cho InteractWithObject, ReachLocation, CustomEvent, hoặc ID dự phòng")]
    public string targetId;

    [Header("Tiến độ & Quy tắc")]
    [Min(1)] public int requiredAmount = 1;
    [Tooltip("Hiển thị bộ đếm (current/required) ở Tracker. Tự bật nếu Required Amount > 1")]
    public bool showProgressCounter = true;
    [Tooltip("Mục tiêu phụ không bắt buộc để hoàn thành Quest")]
    public bool isOptional = false;
    [Tooltip("Khi Quest bắt đầu, tự đồng bộ số vật phẩm người chơi đã có sẵn trong túi đồ")]
    public bool syncExistingInventoryOnStart = true;
    [Tooltip("Riêng cho FindDocument: bật nếu bắt buộc phải mở đọc tài liệu thay vì chỉ nhặt")]
    public bool requireReadingDocument = false;

    public string GetEffectiveTargetId()
    {
        switch (objectiveType)
        {
            case QuestObjectiveType.CollectItem:
            case QuestObjectiveType.FindDocument:
                return targetItem != null ? targetItem.itemId : targetId;

            case QuestObjectiveType.CompleteQuest:
                return targetQuest != null ? targetQuest.questId : targetId;

            default:
                return targetId;
        }
    }
}

[Serializable]
public class QuestObjectiveRuntime
{
    public QuestObjectiveData definition;
    public int currentAmount;
    public bool isCompleted;

    public string ObjectiveId => definition != null ? definition.objectiveId : string.Empty;
    public string Description => definition != null ? definition.description : string.Empty;
    public int RequiredAmount => definition != null ? Mathf.Max(1, definition.requiredAmount) : 1;
    public bool IsOptional => definition != null && definition.isOptional;

    public QuestObjectiveRuntime(QuestObjectiveData definition)
    {
        this.definition = definition;
        currentAmount = 0;
        isCompleted = false;
    }

    /// <summary>
    /// Cộng tiến độ an toàn, không bao giờ vượt quá RequiredAmount hoặc cộng thêm khi đã hoàn thành.
    /// Trả về true nếu có sự thay đổi tiến độ hoặc trạng thái hoàn thành.
    /// </summary>
    public bool AddProgress(int delta)
    {
        if (isCompleted || delta <= 0) return false;

        int prevAmount = currentAmount;
        currentAmount = Mathf.Clamp(currentAmount + delta, 0, RequiredAmount);
        if (currentAmount >= RequiredAmount)
        {
            isCompleted = true;
        }

        return currentAmount != prevAmount || isCompleted;
    }

    /// <summary>
    /// Đặt tiến độ tuyệt đối (dùng khi đồng bộ túi đồ có sẵn hoặc Load Save).
    /// </summary>
    public bool SetProgress(int absoluteAmount, bool forceCompleted = false)
    {
        int clamped = Mathf.Clamp(absoluteAmount, 0, RequiredAmount);
        bool nextCompleted = forceCompleted || clamped >= RequiredAmount;

        if (clamped == currentAmount && nextCompleted == isCompleted)
            return false;

        currentAmount = nextCompleted ? RequiredAmount : clamped;
        isCompleted = nextCompleted;
        return true;
    }

    public string GetFormattedText()
    {
        string desc = string.IsNullOrWhiteSpace(Description) ? ObjectiveId : Description;
        bool shouldShowCounter = RequiredAmount > 1 || (definition != null && definition.showProgressCounter);
        return shouldShowCounter ? $"{desc} ({currentAmount}/{RequiredAmount})" : desc;
    }
}
