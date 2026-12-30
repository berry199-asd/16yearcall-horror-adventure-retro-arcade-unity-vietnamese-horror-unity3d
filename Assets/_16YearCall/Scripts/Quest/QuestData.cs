using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "16YearCall/Quest Data", fileName = "NewQuestData")]
public class QuestData : ScriptableObject
{
    [Header("Thông tin nhiệm vụ")]
    [Tooltip("ID duy nhất của Quest (tự sinh từ tên file nếu để trống)")]
    public string questId;
    public string questTitle;
    [TextArea(2, 5)]
    public string questDescription;

    [Header("Thứ tự & Điều kiện mở khóa")]
    [Tooltip("Số càng nhỏ hiển thị càng cao trong Quest Tracker")]
    public int priority = 0;
    [Tooltip("Các nhiệm vụ bắt buộc phải hoàn thành trước khi nhiệm vụ này có thể kích hoạt")]
    public List<QuestData> prerequisiteQuests = new List<QuestData>();
    [Tooltip("Bật: tự động kích hoạt khi bắt đầu game (nếu không có điều kiện) hoặc ngay khi hoàn thành hết Prerequisite Quests. Tắt: kích hoạt thủ công qua Trigger/Code.")]
    public bool autoStart = true;

    [Header("Danh sách mục tiêu (chạy song song trong cùng Quest)")]
    public List<QuestObjectiveData> objectives = new List<QuestObjectiveData>();

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(questId) && !string.IsNullOrWhiteSpace(name))
        {
            questId = name.Trim().ToLowerInvariant().Replace(" ", "_");
        }

        if (objectives == null) return;

        var usedIds = new HashSet<string>();
        for (int i = 0; i < objectives.Count; i++)
        {
            QuestObjectiveData obj = objectives[i];
            if (obj == null) continue;

            if (obj.requiredAmount < 1)
                obj.requiredAmount = 1;

            if (string.IsNullOrWhiteSpace(obj.objectiveId) || !usedIds.Add(obj.objectiveId))
            {
                string baseId = string.IsNullOrWhiteSpace(questId) ? "quest" : questId;
                string generated = $"{baseId}_obj_{i + 1}";
                int suffix = 1;
                while (!usedIds.Add(generated))
                {
                    suffix++;
                    generated = $"{baseId}_obj_{i + 1}_{suffix}";
                }
                obj.objectiveId = generated;
            }
        }
    }
}
