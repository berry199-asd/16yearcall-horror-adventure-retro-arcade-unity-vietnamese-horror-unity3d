using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class UIPanelBase : MonoBehaviour
{
    [Header("Điều hướng & Fade")]
    [SerializeField] private GameObject firstSelectedButton;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private bool keepFocusOnEmptyClick = true;

    private CanvasGroup canvasGroup;
    private Coroutine fadeRoutine;
    private GameObject lastValidSelection;

    protected virtual void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    protected virtual void Update()
    {
        if (!keepFocusOnEmptyClick || !gameObject.activeInHierarchy) return;
        if (EventSystem.current == null) return;

        GameObject current = EventSystem.current.currentSelectedGameObject;
        if (current != null && current.activeInHierarchy)
        {
            lastValidSelection = current;
        }
        else if (canvasGroup.interactable)
        {
            // Nếu lỡ click chuột ra vùng trống làm mất focus bàn phím -> khôi phục focus ngay
            GameObject fallback = (lastValidSelection != null && lastValidSelection.activeInHierarchy)
                ? lastValidSelection
                : firstSelectedButton;

            if (fallback != null && fallback.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(fallback);
        }
    }

    public virtual void Open()
    {
        gameObject.SetActive(true);
        StartFade(0f, 1f, true);
        FocusFirstButton();
    }

    public virtual void Close()
    {
        if (!gameObject.activeSelf) return;
        StartFade(canvasGroup.alpha, 0f, false);
    }

    public void FocusFirstButton()
    {
        if (EventSystem.current == null || firstSelectedButton == null) return;
        if (!firstSelectedButton.activeInHierarchy) return;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(firstSelectedButton);
        lastValidSelection = firstSelectedButton;
    }

    private void StartFade(float from, float to, bool activeAtEnd)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(from, to, activeAtEnd));
    }

    private IEnumerator FadeRoutine(float from, float to, bool activeAtEnd)
    {
        canvasGroup.alpha = from;
        canvasGroup.interactable = activeAtEnd;
        canvasGroup.blocksRaycasts = activeAtEnd;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime; // Không phụ thuộc Time.timeScale
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        canvasGroup.alpha = to;
        if (!activeAtEnd) gameObject.SetActive(false);
        fadeRoutine = null;
    }
}