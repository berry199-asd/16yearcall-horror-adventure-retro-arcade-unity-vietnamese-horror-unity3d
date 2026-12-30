using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class QuestNotificationUI : MonoBehaviour
{
    [Header("Thành phần UI (Neo giữa màn hình)")]
    [Tooltip("Object hình ảnh con sẽ bật/tắt (nên tách riêng khỏi object gắn script này để Coroutine luôn chạy ổn định)")]
    [SerializeField] private GameObject notificationRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private string defaultHeaderLabel = "NHIỆM VỤ MỚI";

    [Header("Thời lượng Animation (giây)")]
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float displayDuration = 5.0f;
    [SerializeField] private float fadeOutDuration = 0.5f;
    [SerializeField] private float delayBetweenQueued = 0.25f;
    [SerializeField] private float delayAfterQuestCompletion = 0.6f;
    [Tooltip("Chờ hết Pause/Inventory (Time.timeScale > 0) mới hiện và đếm 5 giây để người chơi không bỏ lỡ thông báo")]
    [SerializeField] private bool waitUntilGameplayUnpaused = true;

    [Header("Âm thanh thông báo (tùy chọn)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip newQuestClip;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.7f;

    private readonly Queue<QuestData> _queue = new Queue<QuestData>();
    private readonly HashSet<string> _queuedIds = new HashSet<string>();

    private Coroutine _processRoutine;
    private bool _subscribed;
    private float _lastQuestCompletedTime = -999f;

    private void Awake()
    {
        if (canvasGroup == null)
        {
            canvasGroup = notificationRoot != null
                ? notificationRoot.GetComponent<CanvasGroup>()
                : GetComponent<CanvasGroup>();
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        SetVisualVisible(false);
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void Update()
    {
        if (!_subscribed && QuestManager.Instance != null)
        {
            TrySubscribe();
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

    private void TrySubscribe()
    {
        if (_subscribed || QuestManager.Instance == null) return;

        QuestManager.Instance.OnQuestStarted += HandleQuestStarted;
        QuestManager.Instance.OnQuestCompleted += HandleQuestCompleted;
        QuestManager.Instance.OnQuestsRestored += HandleQuestsRestored;
        _subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_subscribed) return;
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestStarted -= HandleQuestStarted;
            QuestManager.Instance.OnQuestCompleted -= HandleQuestCompleted;
            QuestManager.Instance.OnQuestsRestored -= HandleQuestsRestored;
        }
        _subscribed = false;
    }

    private void HandleQuestStarted(QuestInstance quest, bool showNotification)
    {
        if (!showNotification || quest == null || quest.Data == null) return;
        EnqueueNotification(quest.Data);
    }

    private void HandleQuestCompleted(QuestInstance quest)
    {
        _lastQuestCompletedTime = Time.unscaledTime;
    }

    private void HandleQuestsRestored()
    {
        ClearQueueAndHide();
    }

    /// <summary>
    /// Đưa thông báo Quest vào hàng đợi để hiển thị tuần tự, không bao giờ ghi đè thông báo đang chạy.
    /// </summary>
    public void EnqueueNotification(QuestData questData)
    {
        if (questData == null) return;

        string id = !string.IsNullOrEmpty(questData.questId) ? questData.questId : questData.questTitle;
        if (!string.IsNullOrEmpty(id) && !_queuedIds.Add(id))
            return;

        _queue.Enqueue(questData);

        if (_processRoutine == null && isActiveAndEnabled)
        {
            _processRoutine = StartCoroutine(ProcessQueueRoutine());
        }
    }

    public void ClearQueueAndHide()
    {
        _queue.Clear();
        _queuedIds.Clear();

        if (_processRoutine != null)
        {
            StopCoroutine(_processRoutine);
            _processRoutine = null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 0f;
        SetVisualVisible(false);
    }

    private IEnumerator ProcessQueueRoutine()
    {
        while (_queue.Count > 0)
        {
            // Nếu ngay trước đó vừa hoàn thành 1 Quest, chờ 1 nhịp ngắn để người chơi kịp thấy hiệu ứng gạch ngang hoàn thành
            float sinceCompletion = Time.unscaledTime - _lastQuestCompletedTime;
            if (sinceCompletion >= 0f && sinceCompletion < delayAfterQuestCompletion)
            {
                yield return WaitGameplaySeconds(delayAfterQuestCompletion - sinceCompletion);
            }

            if (waitUntilGameplayUnpaused)
            {
                while (Time.timeScale <= 0f)
                    yield return null;
            }

            if (_queue.Count == 0) break;

            QuestData current = _queue.Dequeue();
            if (current == null) continue;

            string id = !string.IsNullOrEmpty(current.questId) ? current.questId : current.questTitle;

            if (headerText != null && !string.IsNullOrEmpty(defaultHeaderLabel))
                headerText.text = defaultHeaderLabel;
            if (titleText != null)
                titleText.text = current.questTitle;
            if (descriptionText != null)
            {
                descriptionText.text = current.questDescription;
                descriptionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(current.questDescription));
            }

            SetVisualVisible(true);
            PlayNotificationSound();

            yield return FadeCanvas(0f, 1f, fadeInDuration);
            yield return WaitGameplaySeconds(displayDuration);
            yield return FadeCanvas(1f, 0f, fadeOutDuration);

            SetVisualVisible(false);

            if (!string.IsNullOrEmpty(id))
                _queuedIds.Remove(id);

            if (_queue.Count > 0 && delayBetweenQueued > 0f)
            {
                yield return WaitGameplaySeconds(delayBetweenQueued);
            }
        }

        _processRoutine = null;
    }

    private IEnumerator FadeCanvas(float from, float to, float duration)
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

    private void SetVisualVisible(bool visible)
    {
        if (notificationRoot != null && notificationRoot != gameObject)
        {
            notificationRoot.SetActive(visible);
        }
        else if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? canvasGroup.alpha : 0f;
        }
    }

    private void PlayNotificationSound()
    {
        if (audioSource != null && newQuestClip != null)
        {
            audioSource.PlayOneShot(newQuestClip, sfxVolume);
        }
    }
}
