using System;
using System.Collections.Generic;

public class QuestInstance
{
    public QuestData Data { get; }
    public string QuestId => Data != null ? Data.questId : string.Empty;
    public int Priority => Data != null ? Data.priority : 0;
    public int ActivationOrder { get; }
    public List<QuestObjectiveRuntime> Objectives { get; } = new List<QuestObjectiveRuntime>();
    public bool IsCompleted { get; internal set; }

    public QuestInstance(QuestData data, int activationOrder)
    {
        Data = data;
        ActivationOrder = activationOrder;

        if (data != null && data.objectives != null)
        {
            foreach (QuestObjectiveData objDef in data.objectives)
            {
                if (objDef != null)
                {
                    Objectives.Add(new QuestObjectiveRuntime(objDef));
                }
            }
        }
    }

    public QuestObjectiveRuntime FindObjective(string objectiveId)
    {
        if (string.IsNullOrEmpty(objectiveId)) return null;
        for (int i = 0; i < Objectives.Count; i++)
        {
            if (Objectives[i].ObjectiveId == objectiveId)
                return Objectives[i];
        }
        return null;
    }

    /// <summary>
    /// Quest hoàn thành khi toàn bộ mục tiêu bắt buộc (isOptional == false) đều hoàn thành.
    /// </summary>
    public bool AreAllRequiredObjectivesCompleted()
    {
        int requiredCount = 0;
        for (int i = 0; i < Objectives.Count; i++)
        {
            QuestObjectiveRuntime obj = Objectives[i];
            if (obj == null || obj.IsOptional) continue;

            requiredCount++;
            if (!obj.isCompleted)
                return false;
        }

        return requiredCount > 0;
    }
}

[Serializable]
public class QuestObjectiveSaveEntry
{
    public string objectiveId;
    public int currentAmount;
    public bool isCompleted;
}

[Serializable]
public class QuestSaveEntry
{
    public string questId;
    public int activationOrder;
    public List<QuestObjectiveSaveEntry> objectives = new List<QuestObjectiveSaveEntry>();
}

[Serializable]
public class QuestSystemSaveData
{
    public bool hasSavedData;
    public int nextActivationOrder;
    public List<QuestSaveEntry> activeQuests = new List<QuestSaveEntry>();
    public List<string> completedQuestIds = new List<string>();
    public List<string> processedEventIds = new List<string>();
}
