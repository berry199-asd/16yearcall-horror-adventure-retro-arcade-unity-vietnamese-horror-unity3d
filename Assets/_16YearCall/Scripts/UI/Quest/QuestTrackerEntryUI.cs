using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestTrackerEntryUI : MonoBehaviour
{
    [Header("Thành phần UI của 1 khối Quest")]
    [SerializeField] private TMP_Text questTitleText;
    [SerializeField] private Transform objectivesContainer;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Màu sắc & Animation")]
    [SerializeField] private Color activeTitleColor = new Color32(0xFF, 0xF5, 0xE6, 0xFF);    // #FFF5E6
    [SerializeField] private Color completedTitleColor = new Color32(0x88, 0x84, 0x7B, 0xFF); // Xám trầm
    [SerializeField] private float fadeInDuration = 0.25f;
    [SerializeField] private float completeHoldDuration = 1.5f;
    [SerializeField] private float completeFadeOutDuration = 0.5f;
    [SerializeField] private bool waitUntilGameplayUnpaused = true;

    public string QuestId { get; private set; }
    public int Priority { get; private set; }
    public int ActivationOrder { get; private set; }
    public bool IsCompletingQuest { get; private set; }

    private readonly Dictionary<string, QuestObjectiveUI> _objectiveRows = new Dictionary<string, QuestObjectiveUI>();
    private Coroutine _fadeRoutine;

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    public void Bind(QuestInstance quest, QuestObjectiveUI objectivePrefab, bool animateFadeIn)
    {
        if (quest == null || quest.Data == null) return;

        QuestId = quest.QuestId;
        Priority = quest.Priority;
        ActivationOrder = quest.ActivationOrder;
        IsCompletingQuest = false;

        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }

        if (questTitleText != null)
        {
            questTitleText.fontStyle &= ~FontStyles.Strikethrough;
            questTitleText.color = activeTitleColor;
            questTitleText.text = quest.Data.questTitle;
        }

        ClearObjectives();

        if (objectivesContainer != null && objectivePrefab != null)
        {
            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                QuestObjectiveRuntime obj = quest.Objectives[i];
                if (obj == null || obj.isCompleted) continue;

                CreateObjectiveRow(obj, objectivePrefab);
            }
        }

        RefreshLayout();

        if (canvasGroup != null)
        {
            if (animateFadeIn && fadeInDuration > 0.001f && isActiveAndEnabled)
            {
                _fadeRoutine = StartCoroutine(FadeAlpha(0f, 1f, fadeInDuration));
            }
            else
            {
                canvasGroup.alpha = 1f;
            }
        }
    }

    private void CreateObjectiveRow(QuestObjectiveRuntime obj, QuestObjectiveUI objectivePrefab)
    {
        if (obj == null || string.IsNullOrEmpty(obj.ObjectiveId)) return;
        if (_objectiveRows.ContainsKey(obj.ObjectiveId)) return;

        QuestObjectiveUI row = Instantiate(objectivePrefab, objectivesContainer);
        row.Bind(obj);
        _objectiveRows.Add(obj.ObjectiveId, row);
    }

    public void HandleObjectiveUpdated(QuestObjectiveRuntime obj, QuestObjectiveUI objectivePrefab)
    {
        if (obj == null || string.IsNullOrEmpty(obj.ObjectiveId)) return;

        if (_objectiveRows.TryGetValue(obj.ObjectiveId, out QuestObjectiveUI row) && row != null)
        {
            row.UpdateProgress(obj);
        }
        else if (!obj.isCompleted && objectivePrefab != null && objectivesContainer != null)
        {
            CreateObjectiveRow(obj, objectivePrefab);
            RefreshLayout();
        }
    }

    public void HandleObjectiveCompleted(QuestObjectiveRuntime obj)
    {
        if (obj == null || string.IsNullOrEmpty(obj.ObjectiveId)) return;
        if (!_objectiveRows.TryGetValue(obj.ObjectiveId, out QuestObjectiveUI row) || row == null) return;

        if (IsCompletingQuest)
        {
            row.ApplyCompletedVisualImmediate(obj);
            return;
        }

        row.PlayCompleteAndRemove(obj, removed =>
        {
            if (removed != null && _objectiveRows.TryGetValue(removed.ObjectiveId, out QuestObjectiveUI current) && current == removed)
            {
                _objectiveRows.Remove(removed.ObjectiveId);
            }
            RefreshLayout();
        });
    }

    /// <summary>
    /// Chạy animation hoàn thành toàn bộ Quest (gạch ngang + giữ ngắn + fade out) rồi mới xóa khỏi Tracker.
    /// </summary>
    public void PlayQuestCompleteAndRemove(QuestInstance quest, Action<QuestTrackerEntryUI> onFinished)
    {
        if (IsCompletingQuest) return;
        IsCompletingQuest = true;

        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }

        if (questTitleText != null)
        {
            questTitleText.fontStyle |= FontStyles.Strikethrough;
            questTitleText.color = completedTitleColor;
        }

        // Chấm dứt coroutine fade riêng lẻ của các dòng mục tiêu còn lại để cả khối Quest mờ đi đồng bộ
        foreach (var kvp in _objectiveRows)
        {
            QuestObjectiveUI row = kvp.Value;
            if (row == null) continue;
            row.CancelAnimation();
            QuestObjectiveRuntime runtimeObj = quest != null ? quest.FindObjective(kvp.Key) : null;
            row.ApplyCompletedVisualImmediate(runtimeObj);
        }

        if (!isActiveAndEnabled)
        {
            onFinished?.Invoke(this);
            Destroy(gameObject);
            return;
        }

        _fadeRoutine = StartCoroutine(QuestCompleteRoutine(onFinished));
    }

    private IEnumerator QuestCompleteRoutine(Action<QuestTrackerEntryUI> onFinished)
    {
        float elapsed = 0f;
        while (elapsed < completeHoldDuration)
        {
            if (waitUntilGameplayUnpaused && Time.timeScale <= 0f)
            {
                yield return null;
                continue;
            }
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return FadeAlpha(canvasGroup != null ? canvasGroup.alpha : 1f, 0f, completeFadeOutDuration);

        onFinished?.Invoke(this);
        Destroy(gameObject);
    }

    private IEnumerator FadeAlpha(float from, float to, float duration)
    {
        if (canvasGroup == null) yield break;

        if (duration <= 0.001f)
        {
            canvasGroup.alpha = to;
            yield break;
        }

        canvasGroup.alpha = from;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (waitUntilGameplayUnpaused && Time.timeScale <= 0f)
            {
                yield return null;
                continue;
            }

            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private void ClearObjectives()
    {
        foreach (var kvp in _objectiveRows)
        {
            if (kvp.Value != null) Destroy(kvp.Value.gameObject);
        }
        _objectiveRows.Clear();

        if (objectivesContainer != null)
        {
            for (int i = objectivesContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(objectivesContainer.GetChild(i).gameObject);
            }
        }
    }

    private void RefreshLayout()
    {
        RectTransform rt = transform as RectTransform;
        if (rt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        if (transform.parent is RectTransform parentRt)
            LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
    }
}
