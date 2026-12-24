using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIPopup : MonoBehaviour
{
    [Header("Nội dung")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text countdownText; // Chỉ dùng cho Popup giữ cài đặt Video 15s
    [SerializeField] private Slider countdownBar;    // Tùy chọn: thanh đếm ngược giảm dần

    [Header("Các nút")]
    [SerializeField] private Button primaryButton;
    [SerializeField] private TMP_Text primaryLabel;
    [SerializeField] private Button secondaryButton;
    [SerializeField] private TMP_Text secondaryLabel;
    [SerializeField] private Button thirdButton;     // Dùng cho Popup 3 nút (Lưu / Bỏ qua / Hủy)
    [SerializeField] private TMP_Text thirdLabel;

    private Coroutine countdownRoutine;
    private GameObject previousSelected;

    // 1. Popup 2 nút (Ghi đè, Thoát, Lưu game, Vứt bỏ...)
    public void ShowTwoButtons(
        string title, string message,
        string confirmText, Action onConfirm,
        string cancelText = "Hủy", Action onCancel = null)
    {
        PrepareOpen();
        SetupButtons(confirmText, onConfirm, cancelText, onCancel, null, null);
        FocusButton(secondaryButton != null ? secondaryButton.gameObject : primaryButton.gameObject);
    }

    // 2. Popup 3 nút (Thay đổi chưa lưu: Lưu / Bỏ qua / Hủy)
    public void ShowThreeButtons(
        string title, string message,
        string btn1Text, Action onBtn1,
        string btn2Text, Action onBtn2,
        string btn3Text, Action onBtn3)
    {
        PrepareOpen();
        SetupButtons(btn1Text, onBtn1, btn2Text, onBtn2, btn3Text, onBtn3);
        FocusButton(primaryButton.gameObject);
    }

    // 3. Popup đếm ngược 15 giây (Giữ cài đặt Video)
    public void ShowCountdown(
        string title, string message, float seconds,
        string keepText, Action onKeep,
        string revertText, Action onRevert)
    {
        PrepareOpen();
        SetupButtons(keepText, onKeep, revertText, onRevert, null, null);
        if (titleText != null) titleText.text = title;
        if (messageText != null) messageText.text = message;

        if (countdownRoutine != null) StopCoroutine(countdownRoutine);
        countdownRoutine = StartCoroutine(CountdownRoutine(seconds, onRevert));
        FocusButton(secondaryButton != null ? secondaryButton.gameObject : primaryButton.gameObject);
    }

    public void ShowTwoButtonsWithText(string title, string message,
        string confirmText, Action onConfirm, string cancelText, Action onCancel)
    {
        if (titleText != null) titleText.text = title;
        if (messageText != null) messageText.text = message;
        ShowTwoButtons(title, message, confirmText, onConfirm, cancelText, onCancel);
    }

    public void Close()
    {
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }
        gameObject.SetActive(false);

        if (EventSystem.current != null && previousSelected != null && previousSelected.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(previousSelected);
    }

    private void PrepareOpen()
    {
        previousSelected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        gameObject.SetActive(true);
        if (countdownText != null) countdownText.gameObject.SetActive(false);
        if (countdownBar != null) countdownBar.gameObject.SetActive(false);
    }

    private void SetupButtons(
        string text1, Action action1,
        string text2, Action action2,
        string text3, Action action3)
    {
        BindButton(primaryButton, primaryLabel, text1, action1);
        BindButton(secondaryButton, secondaryLabel, text2, action2);
        BindButton(thirdButton, thirdLabel, text3, action3);
    }

    private void BindButton(Button btn, TMP_Text label, string text, Action callback)
    {
        if (btn == null) return;
        bool visible = !string.IsNullOrEmpty(text);
        btn.gameObject.SetActive(visible);
        if (!visible) return;

        if (label != null) label.text = text;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            Close();
            callback?.Invoke();
        });
    }

    private IEnumerator CountdownRoutine(float duration, Action onTimeout)
    {
        if (countdownText != null) countdownText.gameObject.SetActive(true);
        if (countdownBar != null) countdownBar.gameObject.SetActive(true);

        float remaining = duration;
        while (remaining > 0f)
        {
            if (countdownText != null)
                countdownText.text = $"Hoàn tác sau {Mathf.CeilToInt(remaining)}s";
            if (countdownBar != null)
                countdownBar.value = remaining / duration;

            remaining -= Time.unscaledDeltaTime; // Đếm chuẩn cả khi Pause (timeScale = 0)
            yield return null;
        }

        Close();
        onTimeout?.Invoke();
    }

    private void FocusButton(GameObject target)
    {
        if (EventSystem.current == null || target == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(target);
    }
}