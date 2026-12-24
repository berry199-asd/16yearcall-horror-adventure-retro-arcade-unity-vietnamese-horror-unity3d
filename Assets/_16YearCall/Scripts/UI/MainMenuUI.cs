using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Các nút chính")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TMP_Text versionText;

    [Header("Bảng thông tin Save (sau khi bấm Tiếp tục)")]
    [SerializeField] private GameObject saveInfoPanel;
    [SerializeField] private RawImage saveThumbnailImage;
    [SerializeField] private TMP_Text playTimeText;
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private TMP_Text saveStatusText;
    [SerializeField] private Button confirmContinueButton;
    [SerializeField] private Button cancelContinueButton;

    [Header("Màn hình & Popup dùng chung")]
    [SerializeField] private SettingsUI settingsUI;
    [SerializeField] private UIPopup popup;
    [SerializeField] private string firstGameplayScene = "level_1";

    private SaveData _cachedSaveData;
    private bool _usedBackup;
    private bool _hasValidSave;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (versionText != null)
            versionText.text = $"v{Application.version}";

        if (saveInfoPanel != null)
            saveInfoPanel.SetActive(false);

        BindButtons();
        RefreshSaveState();
        SelectDefaultButton();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (popup != null && popup.gameObject.activeSelf)
        {
            popup.Close();
            return;
        }

        if (settingsUI != null && settingsUI.RootObject.activeSelf)
        {
            settingsUI.RequestClose();
            return;
        }

        if (saveInfoPanel != null && saveInfoPanel.activeSelf)
        {
            CloseSaveInfoPanel();
        }
    }

    private void BindButtons()
    {
        if (continueButton != null) continueButton.onClick.AddListener(OnClickContinue);
        if (newGameButton != null) newGameButton.onClick.AddListener(OnClickNewGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnClickSettings);
        if (quitButton != null) quitButton.onClick.AddListener(OnClickQuit);
        if (confirmContinueButton != null) confirmContinueButton.onClick.AddListener(OnConfirmContinue);
        if (cancelContinueButton != null) cancelContinueButton.onClick.AddListener(CloseSaveInfoPanel);
    }

    public void RefreshSaveState()
    {
        bool anyFile = SaveSystem.Instance != null && SaveSystem.Instance.HasAnySaveFile();
        _hasValidSave = SaveSystem.Instance != null && SaveSystem.Instance.TryLoadForMenu(out _cachedSaveData, out _usedBackup);

        if (continueButton != null)
            continueButton.gameObject.SetActive(anyFile);
    }

    private void OnClickContinue()
    {
        RefreshSaveState();
        if (!_hasValidSave || _cachedSaveData == null)
        {
            if (popup != null)
            {
                popup.ShowTwoButtons(
                    "Save bị hỏng",
                    "Không thể đọc file lưu hoặc bản backup. Bạn muốn bắt đầu game mới không?",
                    "Chơi mới", StartFreshGame,
                    "Đóng", null);
            }
            return;
        }

        if (saveInfoPanel != null) saveInfoPanel.SetActive(true);

        if (saveThumbnailImage != null)
            saveThumbnailImage.texture = SaveSystem.Instance.LoadThumbnailTexture();

        if (playTimeText != null)
        {
            TimeSpan span = TimeSpan.FromSeconds(_cachedSaveData.playTimeSeconds);
            playTimeText.text = $"Thời gian chơi: {(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}";
        }

        if (locationText != null)
            locationText.text = $"Chương {_cachedSaveData.chapterIndex} — {_cachedSaveData.locationDisplayName}";

        if (saveStatusText != null)
        {
            saveStatusText.text = _usedBackup ? "Trạng thái: Đang dùng bản backup" : "Trạng thái: Bình thường";
            saveStatusText.color = _usedBackup
                ? new Color32(0xD9, 0xA4, 0x41, 0xFF)
                : new Color32(0xD8, 0xD0, 0xBD, 0xFF);
        }

        if (EventSystem.current != null && confirmContinueButton != null)
            EventSystem.current.SetSelectedGameObject(confirmContinueButton.gameObject);
    }

    private void OnConfirmContinue()
    {
        if (_cachedSaveData == null || SceneFlowManager.Instance == null) return;
        SceneFlowManager.Instance.ContinueGame(_cachedSaveData);
    }

    private void CloseSaveInfoPanel()
    {
        if (saveInfoPanel != null) saveInfoPanel.SetActive(false);
        SelectDefaultButton();
    }

    private void OnClickNewGame()
    {
        bool hasOldSave = SaveSystem.Instance != null && SaveSystem.Instance.HasAnySaveFile();
        if (hasOldSave && popup != null)
        {
            popup.ShowTwoButtons(
                "Bắt đầu mới",
                "Bắt đầu Game mới sẽ ghi đè tiến độ đã lưu, bạn có chắc chắn?",
                "Xác nhận", StartFreshGame,
                "Hủy", null);
        }
        else
        {
            StartFreshGame();
        }
    }

    private void StartFreshGame()
    {
        if (SaveSystem.Instance != null)
            SaveSystem.Instance.ResetForNewGame(1, firstGameplayScene);

        if (SceneFlowManager.Instance != null)
            SceneFlowManager.Instance.StartNewGame(firstGameplayScene);
    }

    private void OnClickSettings()
    {
        if (settingsUI == null) return;
        settingsUI.OpenStandalone(() => SelectDefaultButton());
    }

    private void OnClickQuit()
    {
        if (popup != null)
        {
            popup.ShowTwoButtons(
                "Thoát trò chơi",
                "Bạn có chắc chắn muốn đóng game?",
                "Đồng ý", QuitApplication,
                "Hủy", null);
        }
        else
        {
            QuitApplication();
        }
    }

    private void QuitApplication()
    {
        if (SettingsManager.Instance != null && SettingsManager.Instance.HasUnsavedChanges())
            SettingsManager.Instance.SaveWorkingConfig();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SelectDefaultButton()
    {
        if (EventSystem.current == null) return;
        GameObject first = (continueButton != null && continueButton.gameObject.activeSelf)
            ? continueButton.gameObject
            : (newGameButton != null ? newGameButton.gameObject : null);

        if (first != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(first);
        }
    }
}
