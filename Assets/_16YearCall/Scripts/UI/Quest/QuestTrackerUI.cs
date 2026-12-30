using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class QuestTrackerUI : MonoBehaviour
{
    [Header("Thành phần UI (Neo góc trên-phải màn hình)")]
    [Tooltip("Tiêu đề 'MỤC TIÊU' / 'OBJECTIVES' (tự ẩn khi không có Quest nào đang hiện)")]
    [SerializeField] private GameObject headerRoot;
    [SerializeField] private Transform questsContainer;
    [SerializeField] private QuestTrackerEntryUI questEntryPrefab;
    [SerializeField] private QuestObjectiveUI objectiveRowPrefab;

    [Header("Âm thanh hoàn thành (tùy chọn)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip objectiveCompleteClip;
    [SerializeField] private AudioClip questCompleteClip;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.65f;

    private readonly Dictionary<string, QuestTrackerEntryUI> _activeEntries = new Dictionary<string, QuestTrackerEntryUI>();
    private readonly List<QuestTrackerEntryUI> _completingEntries = new List<QuestTrackerEntryUI>();

    private bool _subscribed;

    private void OnEnable()
    {
        TrySubscribeAndSync();
    }

    private void Start()
    {
        TrySubscribeAndSync();
    }

    private void Update()
    {
        if (!_subscribed && QuestManager.Instance != null)
        {
            TrySubscribeAndSync();
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void TrySubscribeAndSync()
    {
        if (_subscribed || QuestManager.Instance == null)
        {
            UpdateHeaderVisibility();
            return;
        }

        QuestManager.Instance.OnQuestStarted += HandleQuestStarted;
        QuestManager.Instance.OnObjectiveUpdated += HandleObjectiveUpdated;
        QuestManager.Instance.OnObjectiveCompleted += HandleObjectiveCompleted;
        QuestManager.Instance.OnQuestCompleted += HandleQuestCompleted;
        QuestManager.Instance.OnQuestsRestored += RebuildFromManager;
        _subscribed = true;

        RebuildFromManager();
    }

    private void Unsubscribe()
    {
        if (!_subscribed) return;
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestStarted -= HandleQuestStarted;
            QuestManager.Instance.OnObjectiveUpdated -= HandleObjectiveUpdated;
            QuestManager.Instance.OnObjectiveCompleted -= HandleObjectiveCompleted;
            QuestManager.Instance.OnQuestCompleted -= HandleQuestCompleted;
            QuestManager.Instance.OnQuestsRestored -= RebuildFromManager;
        }
        _subscribed = false;
    }

    /// <summary>
    /// Dựng lại toàn bộ Tracker từ QuestManager (dùng khi mới vào Scene hoặc sau khi Load Save / Reset).
    /// </summary>
    public void RebuildFromManager()
    {
        ClearAllEntries();

        if (QuestManager.Instance == null)
        {
            UpdateHeaderVisibility();
            return;
        }

        List<QuestInstance> activeQuests = QuestManager.Instance.GetActiveQuests();
        for (int i = 0; i < activeQuests.Count; i++)
        {
            AddQuestEntry(activeQuests[i], animateFadeIn: false);
        }

        SortActiveEntries();
        UpdateHeaderVisibility();
    }

    private void HandleQuestStarted(QuestInstance quest, bool showNotification)
    {
        if (quest == null) return;
        AddQuestEntry(quest, animateFadeIn: true);
        SortActiveEntries();
        UpdateHeaderVisibility();
    }

    private void HandleObjectiveUpdated(QuestInstance quest, QuestObjectiveRuntime obj)
    {
        if (quest == null || obj == null) return;
        if (_activeEntries.TryGetValue(quest.QuestId, out QuestTrackerEntryUI entry) && entry != null)
        {
            entry.HandleObjectiveUpdated(obj, objectiveRowPrefab);
        }
    }

    private void HandleObjectiveCompleted(QuestInstance quest, QuestObjectiveRuntime obj)
    {
        if (quest == null || obj == null) return;

        // Nếu mục tiêu cuối này đồng thời làm xong cả Quest, nhường âm thanh cho HandleQuestCompleted để không bị phát chồng 2 SFX cùng lúc
        if (!quest.AreAllRequiredObjectivesCompleted())
        {
            PlayClip(objectiveCompleteClip);
        }

        if (_activeEntries.TryGetValue(quest.QuestId, out QuestTrackerEntryUI entry) && entry != null)
        {
            entry.HandleObjectiveCompleted(obj);
        }
    }

    private void HandleQuestCompleted(QuestInstance quest)
    {
        if (quest == null) return;

        PlayClip(questCompleteClip != null ? questCompleteClip : objectiveCompleteClip);

        if (!_activeEntries.TryGetValue(quest.QuestId, out QuestTrackerEntryUI entry) || entry == null)
            return;

        _activeEntries.Remove(quest.QuestId);
        _completingEntries.Add(entry);

        entry.PlayQuestCompleteAndRemove(quest, finishedEntry =>
        {
            _completingEntries.Remove(finishedEntry);
            UpdateHeaderVisibility();
            RebuildContainerLayout();
        });
    }

    private void AddQuestEntry(QuestInstance quest, bool animateFadeIn)
    {
        if (quest == null || quest.Data == null) return;
        if (questsContainer == null || questEntryPrefab == null)
        {
            Debug.LogWarning("[QuestTrackerUI] Thiếu tham chiếu questsContainer hoặc questEntryPrefab trong Inspector.");
            return;
        }

        if (_activeEntries.ContainsKey(quest.QuestId)) return;

        QuestTrackerEntryUI entry = Instantiate(questEntryPrefab, questsContainer);
        entry.Bind(quest, objectiveRowPrefab, animateFadeIn);
        _activeEntries.Add(quest.QuestId, entry);
    }

    private void SortActiveEntries()
    {
        if (questsContainer == null || _activeEntries.Count <= 1) return;

        var list = new List<QuestTrackerEntryUI>(_activeEntries.Values);
        list.Sort((a, b) =>
        {
            int p = a.Priority.CompareTo(b.Priority);
            return p != 0 ? p : a.ActivationOrder.CompareTo(b.ActivationOrder);
        });

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
                list[i].transform.SetSiblingIndex(i);
        }

        RebuildContainerLayout();
    }

    private void ClearAllEntries()
    {
        foreach (var kvp in _activeEntries)
        {
            if (kvp.Value != null) Destroy(kvp.Value.gameObject);
        }
        _activeEntries.Clear();

        for (int i = 0; i < _completingEntries.Count; i++)
        {
            if (_completingEntries[i] != null) Destroy(_completingEntries[i].gameObject);
        }
        _completingEntries.Clear();

        if (questsContainer != null)
        {
            for (int i = questsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(questsContainer.GetChild(i).gameObject);
            }
        }
    }

    private void UpdateHeaderVisibility()
    {
        if (headerRoot != null)
        {
            headerRoot.SetActive(_activeEntries.Count > 0 || _completingEntries.Count > 0);
        }
    }

    private void RebuildContainerLayout()
    {
        if (questsContainer is RectTransform rt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip, sfxVolume);
        }
    }
}
