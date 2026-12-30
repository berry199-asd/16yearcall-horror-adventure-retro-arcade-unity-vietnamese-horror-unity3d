using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class QuestObjectiveUI : MonoBehaviour
{
    [Header("Thành phần UI")]
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Màu sắc & Định dạng (Gothic)")]
    [SerializeField] private Color activeColor = new Color32(0xD8, 0xD0, 0xBD, 0xFF);    // #D8D0BD
    [SerializeField] private Color completedColor = new Color32(0x88, 0x84, 0x7B, 0xFF); // Xám trầm
    [SerializeField] private string bulletPrefix = "- ";

    [Header("Animation hoàn thành mục tiêu")]
    [SerializeField] private float holdBeforeFadeDuration = 1.2f;
    [SerializeField] private float fadeOutDuration = 0.45f;
    [SerializeField] private bool waitUntilGameplayUnpaused = true;

    public string ObjectiveId { get; private set; }
    public bool IsAnimatingOut { get; private set; }

    private Coroutine _completeRoutine;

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

    public void Bind(QuestObjectiveRuntime runtime)
    {
        if (runtime == null) return;

        ObjectiveId = runtime.ObjectiveId;
        IsAnimatingOut = false;

        if (_completeRoutine != null)
        {
            StopCoroutine(_completeRoutine);
            _completeRoutine = null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 1f;

        if (objectiveText != null)
        {
            objectiveText.fontStyle &= ~FontStyles.Strikethrough;
            objectiveText.color = activeColor;
            objectiveText.text = FormatLine(runtime);
        }
    }

    public void UpdateProgress(QuestObjectiveRuntime runtime)
    {
        if (runtime == null || objectiveText == null) return;
        objectiveText.text = FormatLine(runtime);
    }

    /// <summary>
    /// Áp dụng ngay hiệu ứng gạch ngang và chuyển màu xám (dùng khi cả Quest đang fade-out chung).
    /// </summary>
    public void ApplyCompletedVisualImmediate(QuestObjectiveRuntime runtime)
    {
        if (objectiveText == null) return;
        if (runtime != null) objectiveText.text = FormatLine(runtime);
        objectiveText.fontStyle |= FontStyles.Strikethrough;
        objectiveText.color = completedColor;
    }

    /// <summary>
    /// Khi 1 mục tiêu riêng lẻ hoàn thành: gạch ngang -> đổi xám -> giữ ngắn -> fade out -> xóa khỏi tracker.
    /// </summary>
    public void PlayCompleteAndRemove(QuestObjectiveRuntime runtime, Action<QuestObjectiveUI> onFinished)
    {
        if (IsAnimatingOut) return;
        IsAnimatingOut = true;

        ApplyCompletedVisualImmediate(runtime);

        if (!isActiveAndEnabled)
        {
            onFinished?.Invoke(this);
            Destroy(gameObject);
            return;
        }

        if (_completeRoutine != null) StopCoroutine(_completeRoutine);
        _completeRoutine = StartCoroutine(CompleteAndFadeRoutine(onFinished));
    }

    public void CancelAnimation()
    {
        if (_completeRoutine != null)
        {
            StopCoroutine(_completeRoutine);
            _completeRoutine = null;
        }
        IsAnimatingOut = false;
    }

    private IEnumerator CompleteAndFadeRoutine(Action<QuestObjectiveUI> onFinished)
    {
        yield return WaitGameplaySeconds(holdBeforeFadeDuration);

        if (canvasGroup != null && fadeOutDuration > 0.001f)
        {
            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                if (waitUntilGameplayUnpaused && Time.timeScale <= 0f)
                {
                    yield return null;
                    continue;
                }

                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / fadeOutDuration));
                yield return null;
            }
            canvasGroup.alpha = 0f;
        }

        onFinished?.Invoke(this);
        Destroy(gameObject);
    }

    private IEnumerator WaitGameplaySeconds(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            if (waitUntilGameplayUnpaused && Time.timeScale <= 0f)
            {
                yield return null;
                continue;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private string FormatLine(QuestObjectiveRuntime runtime)
    {
        return $"{bulletPrefix}{runtime.GetFormattedText()}";
    }
}
