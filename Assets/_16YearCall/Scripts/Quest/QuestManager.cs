using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Header("Danh sách Quest khả dụng")]
    [Tooltip("Kéo toàn bộ ScriptableObject QuestData vào đây để hệ thống quản lý & Save/Load")]
    [SerializeField] private List<QuestData> questDatabase = new List<QuestData>();

    [Header("Cấu hình tự kích hoạt")]
    [SerializeField] private bool autoStartEligibleOnGameplay = true;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string menuBackdropScenePrefix = "MenuBG_";
    [SerializeField] private bool debugLogs = false;

    private readonly Dictionary<string, QuestData> _registeredQuests = new Dictionary<string, QuestData>();
    private readonly List<QuestInstance> _activeQuests = new List<QuestInstance>();
    private readonly HashSet<string> _completedQuestIds = new HashSet<string>();
    private readonly HashSet<string> _processedEventIds = new HashSet<string>();

    private int _nextActivationOrder;
    private bool _subscribedToInventory;
    private bool _hasImportedSaveThisSession;
    private Coroutine _deferredAutoStartRoutine;

    /// <summary>
    /// Phát khi 1 Quest mới được kích hoạt: (questInstance, showCenterNotification).
    /// </summary>
    public event Action<QuestInstance, bool> OnQuestStarted;

    /// <summary>
    /// Phát khi 1 Objective trong Quest đang chạy thay đổi tiến độ.
    /// </summary>
    public event Action<QuestInstance, QuestObjectiveRuntime> OnObjectiveUpdated;

    /// <summary>
    /// Phát khi 1 Objective vừa đạt trạng thái hoàn thành.
    /// </summary>
    public event Action<QuestInstance, QuestObjectiveRuntime> OnObjectiveCompleted;

    /// <summary>
    /// Phát khi toàn bộ mục tiêu bắt buộc của Quest hoàn thành.
    /// </summary>
    public event Action<QuestInstance> OnQuestCompleted;

    /// <summary>
    /// Phát sau khi ImportFromSave hoặc ResetAllQuests để UI đồng bộ lại hoàn toàn mà không phát lại animation cũ.
    /// </summary>
    public event Action OnQuestsRestored;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        RebuildQuestRegistry();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryBindInventoryEvents();
    }

    private void Start()
    {
        TryBindInventoryEvents();
        ScheduleAutoStartIfGameplayScene(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindInventoryEvents();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            UnbindInventoryEvents();
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;

        TryBindInventoryEvents();
        ScheduleAutoStartIfGameplayScene(scene.name);
    }

    private void ScheduleAutoStartIfGameplayScene(string sceneName)
    {
        if (!autoStartEligibleOnGameplay || IsMenuScene(sceneName)) return;

        if (_deferredAutoStartRoutine != null)
            StopCoroutine(_deferredAutoStartRoutine);
        _deferredAutoStartRoutine = StartCoroutine(DeferredAutoStartRoutine());
    }

    /// <summary>
    /// Trì hoãn 1 frame để UI trong scene (QuestNotificationUI, QuestTrackerUI) và SaveSystem.ApplyLoadedStateToScene kịp khởi tạo trước khi tự kích hoạt Quest đầu game.
    /// </summary>
    private IEnumerator DeferredAutoStartRoutine()
    {
        yield return null;
        _deferredAutoStartRoutine = null;

        TryBindInventoryEvents();

        if (!_hasImportedSaveThisSession)
        {
            CheckAndUnlockEligibleQuests(showNotification: true);
        }
        else
        {
            // Sau khi Load Save, vẫn kiểm tra xem có Quest autoStart mới nào đủ điều kiện chưa
            CheckAndUnlockEligibleQuests(showNotification: true);
        }
    }

    private bool IsMenuScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return true;
        if (string.Equals(sceneName, mainMenuSceneName, StringComparison.OrdinalIgnoreCase)) return true;
        if (!string.IsNullOrEmpty(menuBackdropScenePrefix) &&
            sceneName.StartsWith(menuBackdropScenePrefix, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private void RebuildQuestRegistry()
    {
        _registeredQuests.Clear();
        if (questDatabase == null) return;

        for (int i = 0; i < questDatabase.Count; i++)
        {
            RegisterQuest(questDatabase[i]);
        }
    }

    private void TryBindInventoryEvents()
    {
        if (_subscribedToInventory || InventoryManager.Instance == null) return;

        InventoryManager.Instance.OnItemAdded += HandleInventoryItemAdded;
        InventoryManager.Instance.OnDocumentRead += HandleDocumentRead;
        _subscribedToInventory = true;
    }

    private void UnbindInventoryEvents()
    {
        if (!_subscribedToInventory) return;
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnItemAdded -= HandleInventoryItemAdded;
            InventoryManager.Instance.OnDocumentRead -= HandleDocumentRead;
        }
        _subscribedToInventory = false;
    }

    private void HandleInventoryItemAdded(ItemData item, int amount, string sourcePickupId)
    {
        NotifyItemCollected(item, amount, sourcePickupId);
    }

    private void HandleDocumentRead(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return;
        ProcessObjectiveEvent(
            QuestObjectiveType.FindDocument,
            itemId,
            1,
            uniqueEventId: $"doc_read:{itemId}",
            onlyRequireReadDocuments: true);
    }

    #region Public Registration & Query API

    public void RegisterQuest(QuestData quest)
    {
        if (quest == null || string.IsNullOrWhiteSpace(quest.questId)) return;

        if (_registeredQuests.ContainsKey(quest.questId))
        {
            if (_registeredQuests[quest.questId] != quest && debugLogs)
                Debug.LogWarning($"[QuestManager] Trùng Quest ID '{quest.questId}'. Giữ lại Quest đã đăng ký trước.");
            return;
        }

        _registeredQuests.Add(quest.questId, quest);
        if (questDatabase != null && !questDatabase.Contains(quest))
            questDatabase.Add(quest);
    }

    public void RegisterQuests(IEnumerable<QuestData> quests)
    {
        if (quests == null) return;
        foreach (QuestData q in quests)
            RegisterQuest(q);
    }

    public QuestData FindQuestData(string questId)
    {
        if (string.IsNullOrEmpty(questId)) return null;
        _registeredQuests.TryGetValue(questId, out QuestData data);
        return data;
    }

    public bool IsQuestActive(string questId)
    {
        return FindActiveQuest(questId) != null;
    }

    public bool IsQuestCompleted(string questId)
    {
        return !string.IsNullOrEmpty(questId) && _completedQuestIds.Contains(questId);
    }

    public QuestInstance FindActiveQuest(string questId)
    {
        if (string.IsNullOrEmpty(questId)) return null;
        for (int i = 0; i < _activeQuests.Count; i++)
        {
            if (_activeQuests[i].QuestId == questId)
                return _activeQuests[i];
        }
        return null;
    }

    public List<QuestInstance> GetActiveQuests()
    {
        var sorted = new List<QuestInstance>(_activeQuests);
        sorted.Sort((a, b) =>
        {
            int p = a.Priority.CompareTo(b.Priority);
            return p != 0 ? p : a.ActivationOrder.CompareTo(b.ActivationOrder);
        });
        return sorted;
    }

    public bool ArePrerequisitesMet(QuestData quest)
    {
        if (quest == null) return false;
        if (quest.prerequisiteQuests == null || quest.prerequisiteQuests.Count == 0)
            return true;

        for (int i = 0; i < quest.prerequisiteQuests.Count; i++)
        {
            QuestData prereq = quest.prerequisiteQuests[i];
            if (prereq == null) continue;
            if (!_completedQuestIds.Contains(prereq.questId))
                return false;
        }

        return true;
    }

    #endregion

    #region Quest Lifecycle

    /// <summary>
    /// Kích hoạt 1 Quest nếu chưa chạy, chưa hoàn thành và đã đủ điều kiện tiên quyết.
    /// </summary>
    public bool TryStartQuest(QuestData quest, bool suppressNotification = false)
    {
        if (quest == null || string.IsNullOrWhiteSpace(quest.questId)) return false;

        RegisterQuest(quest);

        if (IsQuestActive(quest.questId) || IsQuestCompleted(quest.questId))
            return false;

        if (!ArePrerequisitesMet(quest))
        {
            if (debugLogs)
                Debug.Log($"[QuestManager] Chưa đủ điều kiện tiên quyết để bắt đầu '{quest.questTitle}'.");
            return false;
        }

        var instance = new QuestInstance(quest, ++_nextActivationOrder);
        _activeQuests.Add(instance);

        // Đồng bộ vật phẩm/quest có sẵn trước khi phát event bắt đầu để Tracker hiển thị đúng số lượng ngay lập tức
        SyncInitialProgress(instance);

        if (debugLogs)
            Debug.Log($"[QuestManager] Bắt đầu Quest: {quest.questTitle} ({quest.questId})");

        OnQuestStarted?.Invoke(instance, !suppressNotification);

        // Nếu toàn bộ mục tiêu của Quest đã hoàn thành sẵn từ trước (vd người chơi đã nhặt đủ đồ trước khi nhận quest)
        if (instance.AreAllRequiredObjectivesCompleted())
        {
            CompleteQuestInternal(instance);
        }

        return true;
    }

    public bool TryStartQuestById(string questId, bool suppressNotification = false)
    {
        QuestData data = FindQuestData(questId);
        return data != null && TryStartQuest(data, suppressNotification);
    }

    /// <summary>
    /// Quét các Quest đã đăng ký có autoStart == true để tự động mở khóa khi đủ Prerequisite.
    /// </summary>
    public void CheckAndUnlockEligibleQuests(bool showNotification = true)
    {
        var candidates = new List<QuestData>();
        foreach (var kvp in _registeredQuests)
        {
            QuestData q = kvp.Value;
            if (q == null || !q.autoStart) continue;
            if (IsQuestActive(q.questId) || IsQuestCompleted(q.questId)) continue;
            if (ArePrerequisitesMet(q))
                candidates.Add(q);
        }

        candidates.Sort((a, b) =>
        {
            int p = a.priority.CompareTo(b.priority);
            return p != 0 ? p : string.Compare(a.questId, b.questId, StringComparison.Ordinal);
        });

        for (int i = 0; i < candidates.Count; i++)
        {
            TryStartQuest(candidates[i], suppressNotification: !showNotification);
        }
    }

    private void SyncInitialProgress(QuestInstance instance)
    {
        if (instance == null) return;

        for (int i = 0; i < instance.Objectives.Count; i++)
        {
            QuestObjectiveRuntime obj = instance.Objectives[i];
            if (obj == null || obj.definition == null || obj.isCompleted) continue;

            QuestObjectiveData def = obj.definition;
            string targetId = def.GetEffectiveTargetId();
            if (string.IsNullOrEmpty(targetId)) continue;

            if (def.objectiveType == QuestObjectiveType.CollectItem && def.syncExistingInventoryOnStart && InventoryManager.Instance != null)
            {
                int owned = InventoryManager.Instance.GetItemCountById(targetId);
                if (owned > 0)
                    obj.SetProgress(owned);
            }
            else if (def.objectiveType == QuestObjectiveType.FindDocument && def.syncExistingInventoryOnStart && InventoryManager.Instance != null)
            {
                if (def.requireReadingDocument)
                {
                    if (InventoryManager.Instance.ReadDocumentIds.Contains(targetId))
                        obj.SetProgress(obj.RequiredAmount, true);
                }
                else
                {
                    int owned = InventoryManager.Instance.GetItemCountById(targetId);
                    if (owned > 0)
                        obj.SetProgress(owned);
                }
            }
            else if (def.objectiveType == QuestObjectiveType.CompleteQuest)
            {
                if (IsQuestCompleted(targetId))
                    obj.SetProgress(obj.RequiredAmount, true);
            }
        }
    }

    private void CompleteQuestInternal(QuestInstance instance)
    {
        if (instance == null || instance.IsCompleted) return;

        instance.IsCompleted = true;
        _activeQuests.Remove(instance);
        _completedQuestIds.Add(instance.QuestId);

        if (debugLogs)
            Debug.Log($"[QuestManager] Hoàn thành Quest: {instance.Data.questTitle} ({instance.QuestId})");

        OnQuestCompleted?.Invoke(instance);

        // Cập nhật các Quest khác có mục tiêu CompleteQuest trỏ tới Quest vừa xong
        ProcessObjectiveEvent(
            QuestObjectiveType.CompleteQuest,
            instance.QuestId,
            1,
            uniqueEventId: $"quest_done:{instance.QuestId}",
            onlyRequireReadDocuments: false);

        // Tự mở khóa các Quest nối tiếp đã đủ điều kiện tiên quyết
        CheckAndUnlockEligibleQuests(showNotification: true);
    }

    #endregion

    #region Event Notification API (Item, Document, Interact, Location, Custom)

    public void NotifyItemCollected(ItemData item, int amount = 1, string uniqueEventId = null)
    {
        if (item == null || string.IsNullOrEmpty(item.itemId) || amount <= 0) return;

        if (!string.IsNullOrEmpty(uniqueEventId) && _processedEventIds.Contains(uniqueEventId))
            return;

        bool anyMatched = false;

        // Cập nhật cả CollectItem lẫn FindDocument (nếu mục tiêu FindDocument không yêu cầu phải đọc)
        anyMatched |= UpdateObjectivesOfType(QuestObjectiveType.CollectItem, item.itemId, amount, onlyRequireReadDocuments: false);
        anyMatched |= UpdateObjectivesOfType(QuestObjectiveType.FindDocument, item.itemId, amount, onlyRequireReadDocuments: false);

        if (!string.IsNullOrEmpty(uniqueEventId) && anyMatched)
        {
            _processedEventIds.Add(uniqueEventId);
        }
        else if (!string.IsNullOrEmpty(uniqueEventId) && uniqueEventId.StartsWith("pickup:", StringComparison.Ordinal))
        {
            // Luôn ghi nhận pickupId đã thu thập để chống phát trùng
            _processedEventIds.Add(uniqueEventId);
        }
    }

    public void NotifyDocumentFound(ItemData documentItem, string uniqueEventId = null)
    {
        if (documentItem == null || string.IsNullOrEmpty(documentItem.itemId)) return;
        ProcessObjectiveEvent(QuestObjectiveType.FindDocument, documentItem.itemId, 1, uniqueEventId, onlyRequireReadDocuments: false);
    }

    public void NotifyInteract(string interactableId, string uniqueEventId = null)
    {
        if (string.IsNullOrEmpty(interactableId)) return;
        ProcessObjectiveEvent(QuestObjectiveType.InteractWithObject, interactableId, 1, uniqueEventId, onlyRequireReadDocuments: false);
    }

    public void NotifyReachLocation(string locationId, string uniqueEventId = null)
    {
        if (string.IsNullOrEmpty(locationId)) return;
        ProcessObjectiveEvent(QuestObjectiveType.ReachLocation, locationId, 1, uniqueEventId, onlyRequireReadDocuments: false);
    }

    public void NotifyCustomEvent(string eventId, int amount = 1, string uniqueEventId = null)
    {
        if (string.IsNullOrEmpty(eventId) || amount <= 0) return;
        ProcessObjectiveEvent(QuestObjectiveType.CustomEvent, eventId, amount, uniqueEventId, onlyRequireReadDocuments: false);
    }

    private void ProcessObjectiveEvent(
        QuestObjectiveType type,
        string targetId,
        int amount,
        string uniqueEventId,
        bool onlyRequireReadDocuments)
    {
        if (string.IsNullOrEmpty(targetId) || amount <= 0) return;

        if (!string.IsNullOrEmpty(uniqueEventId) && _processedEventIds.Contains(uniqueEventId))
            return;

        bool anyMatched = UpdateObjectivesOfType(type, targetId, amount, onlyRequireReadDocuments);

        if (anyMatched && !string.IsNullOrEmpty(uniqueEventId))
        {
            _processedEventIds.Add(uniqueEventId);
        }
    }

    private bool UpdateObjectivesOfType(
        QuestObjectiveType type,
        string targetId,
        int amount,
        bool onlyRequireReadDocuments)
    {
        if (_activeQuests.Count == 0) return false;

        bool anyUpdated = false;
        // Tạo bản sao danh sách vì hoàn thành Quest sẽ thay đổi _activeQuests
        var snapshot = new List<QuestInstance>(_activeQuests);
        var questsToComplete = new List<QuestInstance>();

        for (int qIdx = 0; qIdx < snapshot.Count; qIdx++)
        {
            QuestInstance quest = snapshot[qIdx];
            if (quest == null || quest.IsCompleted) continue;

            bool questTouched = false;

            for (int oIdx = 0; oIdx < quest.Objectives.Count; oIdx++)
            {
                QuestObjectiveRuntime obj = quest.Objectives[oIdx];
                if (obj == null || obj.definition == null || obj.isCompleted) continue;
                if (obj.definition.objectiveType != type) continue;

                if (type == QuestObjectiveType.FindDocument)
                {
                    if (onlyRequireReadDocuments && !obj.definition.requireReadingDocument) continue;
                    if (!onlyRequireReadDocuments && obj.definition.requireReadingDocument) continue;
                }

                string expectedId = obj.definition.GetEffectiveTargetId();
                if (!string.Equals(expectedId, targetId, StringComparison.OrdinalIgnoreCase))
                    continue;

                bool wasCompleted = obj.isCompleted;
                if (obj.AddProgress(amount))
                {
                    anyUpdated = true;
                    questTouched = true;
                    OnObjectiveUpdated?.Invoke(quest, obj);

                    if (!wasCompleted && obj.isCompleted)
                    {
                        if (debugLogs)
                            Debug.Log($"[QuestManager] Hoàn thành mục tiêu: {obj.Description} ({quest.Data.questTitle})");
                        OnObjectiveCompleted?.Invoke(quest, obj);
                    }
                }
            }

            if (questTouched && quest.AreAllRequiredObjectivesCompleted())
            {
                questsToComplete.Add(quest);
            }
        }

        for (int i = 0; i < questsToComplete.Count; i++)
        {
            CompleteQuestInternal(questsToComplete[i]);
        }

        return anyUpdated;
    }

    #endregion

    #region Save & Load Integration

    public void ResetAllQuests()
    {
        _activeQuests.Clear();
        _completedQuestIds.Clear();
        _processedEventIds.Clear();
        _nextActivationOrder = 0;
        _hasImportedSaveThisSession = false;
        OnQuestsRestored?.Invoke();
    }

    public QuestSystemSaveData ExportToSave()
    {
        var save = new QuestSystemSaveData
        {
            hasSavedData = true,
            nextActivationOrder = _nextActivationOrder,
            completedQuestIds = new List<string>(_completedQuestIds),
            processedEventIds = new List<string>(_processedEventIds)
        };

        for (int i = 0; i < _activeQuests.Count; i++)
        {
            QuestInstance q = _activeQuests[i];
            if (q == null || q.Data == null) continue;

            var qEntry = new QuestSaveEntry
            {
                questId = q.QuestId,
                activationOrder = q.ActivationOrder
            };

            for (int j = 0; j < q.Objectives.Count; j++)
            {
                QuestObjectiveRuntime obj = q.Objectives[j];
                if (obj == null) continue;
                qEntry.objectives.Add(new QuestObjectiveSaveEntry
                {
                    objectiveId = obj.ObjectiveId,
                    currentAmount = obj.currentAmount,
                    isCompleted = obj.isCompleted
                });
            }

            save.activeQuests.Add(qEntry);
        }

        return save;
    }

    public void ImportFromSave(QuestSystemSaveData save)
    {
        _activeQuests.Clear();
        _completedQuestIds.Clear();
        _processedEventIds.Clear();
        _nextActivationOrder = 0;

        if (save == null || !save.hasSavedData)
        {
            _hasImportedSaveThisSession = false;
            OnQuestsRestored?.Invoke();
            return;
        }

        _hasImportedSaveThisSession = true;
        _nextActivationOrder = save.nextActivationOrder;

        if (save.completedQuestIds != null)
        {
            for (int i = 0; i < save.completedQuestIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(save.completedQuestIds[i]))
                    _completedQuestIds.Add(save.completedQuestIds[i]);
            }
        }

        if (save.processedEventIds != null)
        {
            for (int i = 0; i < save.processedEventIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(save.processedEventIds[i]))
                    _processedEventIds.Add(save.processedEventIds[i]);
            }
        }

        if (save.activeQuests != null)
        {
            for (int i = 0; i < save.activeQuests.Count; i++)
            {
                QuestSaveEntry entry = save.activeQuests[i];
                if (entry == null || string.IsNullOrEmpty(entry.questId)) continue;
                if (_completedQuestIds.Contains(entry.questId)) continue;

                QuestData data = FindQuestData(entry.questId);
                if (data == null)
                {
                    Debug.LogWarning($"[QuestManager] Không tìm thấy QuestData cho ID '{entry.questId}' trong questDatabase khi Load Save.");
                    continue;
                }

                var instance = new QuestInstance(data, entry.activationOrder);
                if (entry.objectives != null)
                {
                    for (int j = 0; j < entry.objectives.Count; j++)
                    {
                        QuestObjectiveSaveEntry savedObj = entry.objectives[j];
                        QuestObjectiveRuntime runtimeObj = instance.FindObjective(savedObj.objectiveId);
                        if (runtimeObj != null)
                        {
                            runtimeObj.SetProgress(savedObj.currentAmount, savedObj.isCompleted);
                        }
                    }
                }

                if (instance.AreAllRequiredObjectivesCompleted())
                {
                    instance.IsCompleted = true;
                    _completedQuestIds.Add(instance.QuestId);
                }
                else
                {
                    _activeQuests.Add(instance);
                }
            }
        }

        OnQuestsRestored?.Invoke();
    }

    #endregion
}
