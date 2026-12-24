using System;
using UnityEngine;
using UnityEngine.UI;

public class PauseMenuUI : MonoBehaviour, IUIScreen
{
    [Header("Root & Focus")]
    [SerializeField] private GameObject rootObject;
    [SerializeField] private GameObject firstSelected;

    [Header("4 Nút Pause")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button saveGameButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Tham chiếu liên quan")]
    [SerializeField] private PauseBlurController blurController;
    [SerializeField] private SettingsUI settingsUI;
    [SerializeField] private UIPopup popup;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private int currentChapterIndex = 1;
    [SerializeField] private string currentLocationName = "Hành lang tầng 1";

    public GameObject RootObject => rootObject != null ? rootObject : gameObject;
    public GameObject FirstSelected => firstSelected;

    private void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(() => UIStackManager.Instance?.PopScreen());
        if (saveGameButton != null) saveGameButton.onClick.AddListener(OnClickSaveManual);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnClickSettings);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnClickMainMenu);
    }

    public void OnOpen()
    {
        if (blurController != null) blurController.SetBlurActive(true);
    }

    public void OnClose()
    {
        if (blurController != null) blurController.SetBlurActive(false);
    }

    public void RequestClose()
    {
        if (popup != null && popup.gameObject.activeSelf)
        {
            popup.Close();
            return;
        }
        UIStackManager.Instance?.PopScreen();
    }

    private void OnClickSaveManual()
    {
        if (SaveSystem.Instance == null || popup == null) return;

        if (!SaveSystem.Instance.CanSaveNow(out string reason))
        {
            popup.ShowTwoButtons("Không thể lưu lúc này", reason, "Đóng", null, null, null);
            return;
        }

        TimeSpan span = TimeSpan.FromSeconds(SaveSystem.Instance.SessionPlayTime);
        int deaths = SaveSystem.Instance.CurrentData != null ? SaveSystem.Instance.CurrentData.deathCount : 0;
        string summary = $"Vị trí: {currentLocationName}\nThời gian chơi: {(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}\nSố lần chết: {deaths}";

        popup.ShowTwoButtons(
            "Lưu game thủ công?",
            summary,
            "Xác nhận", PerformManualSave,
            "Hủy", null);
    }

    private void PerformManualSave()
    {
        Camera cam = gameplayCamera != null ? gameplayCamera : Camera.main;
        bool ok = SaveSystem.Instance.SaveGameManual(currentChapterIndex, currentLocationName, cam);

        if (popup == null) return;
        if (ok)
        {
            popup.ShowTwoButtons("Lưu thành công", "Tiến độ của bạn đã được lưu lại.", "Đóng", null, null, null);
        }
        else
        {
            popup.ShowTwoButtons("Lỗi ghi file", "Không thể lưu dữ liệu. Vui lòng thử lại.", "Thử lại", PerformManualSave, "Đóng", null);
        }
    }

    private void OnClickSettings()
    {
        if (settingsUI == null || UIStackManager.Instance == null) return;
        UIStackManager.Instance.PushScreen(settingsUI);
    }

    private void OnClickMainMenu()
    {
        if (popup == null)
        {
            ReturnToMainMenu();
            return;
        }

        popup.ShowTwoButtons(
            "Thoát về Main Menu?",
            "Tiến độ chưa lưu sẽ bị mất. Bạn có chắc muốn quay về Main Menu không?",
            "Đồng ý", ReturnToMainMenu,
            "Hủy", null);
    }

    private void ReturnToMainMenu()
    {
        UIStackManager.Instance?.CloseAll();
        int chapter = SaveSystem.Instance != null && SaveSystem.Instance.CurrentData != null
            ? SaveSystem.Instance.CurrentData.chapterIndex
            : currentChapterIndex;

        if (SceneFlowManager.Instance != null)
            SceneFlowManager.Instance.LoadMainMenu(chapter);
    }
}
