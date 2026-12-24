using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour, IUIScreen
{
    [Serializable]
    public class RebindSlotUI
    {
        public string actionId;
        public Button rebindButton;
        public TMP_Text keyLabel;
        public Graphic rowBackground;
    }

    [Header("Root & Popup")]
    [SerializeField] private GameObject rootObject;
    [SerializeField] private GameObject firstSelected;
    [SerializeField] private UIPopup popup;

    [Header("4 Tabs (Video, Âm thanh, Điều khiển, Accessibility)")]
    [SerializeField] private Button[] tabButtons;
    [SerializeField] private GameObject[] tabPanels;

    [Header("Tab 1: Video")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown screenModeDropdown;
    [SerializeField] private Toggle vSyncToggle;
    [SerializeField] private TMP_Dropdown fpsLimitDropdown;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Slider gammaSlider;
    [SerializeField] private TMP_Text gammaValueText;
    [SerializeField] private Slider fovSlider;
    [SerializeField] private TMP_Text fovValueText;

    [Header("Tab 2: Âm thanh (0..100)")]
    [SerializeField] private Slider masterVolSlider;
    [SerializeField] private Slider musicVolSlider;
    [SerializeField] private Slider sfxVolSlider;
    [SerializeField] private Slider voiceVolSlider;
    [SerializeField] private Slider jumpscareVolSlider;
    [SerializeField] private Slider ambientVolSlider;

    [Header("Tab 3: Điều khiển")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValueText;
    [SerializeField] private Toggle invertYToggle;
    [SerializeField] private Toggle crouchToggleModeToggle; // Bật = Toggle, Tắt = Hold
    [SerializeField] private RebindSlotUI[] rebindSlots;

    [Header("Tab 4: Accessibility")]
    [SerializeField] private Toggle photosensitivityToggle;
    [SerializeField] private TMP_Dropdown languageDropdown;
    [SerializeField] private Toggle subtitlesToggle;
    [SerializeField] private TMP_Dropdown subtitleSizeDropdown;

    [Header("Nút chung chân màn hình")]
    [SerializeField] private Button resetDefaultButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button saveAndBackButton;

    public GameObject RootObject => rootObject != null ? rootObject : gameObject;
    public GameObject FirstSelected => firstSelected;

    private readonly List<Resolution> _availableResolutions = new List<Resolution>();
    private readonly int[] _fpsOptions = { 30, 60, 120, -1 };
    private string _listeningActionId;
    private bool _isBindingUI;
    private bool _openedViaStack;
    private Action _onStandaloneClosed;

    private void Awake()
    {
        SetupStaticDropdowns();
        HookEvents();
    }

    // Dùng khi mở từ MainMenu (không nằm trong UIStackManager của Gameplay)
    public void OpenStandalone(Action onClosed = null)
    {
        _openedViaStack = false;
        _onStandaloneClosed = onClosed;
        RootObject.SetActive(true);
        OnOpen();
    }

    public void OnOpen()
    {
        _openedViaStack = UIStackManager.Instance != null && UIStackManager.Instance.ContainsScreen(this);
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.BeginEditing();

        SwitchTab(0);
        SyncUIFromWorkingConfig();
    }

    public void OnClose()
    {
        _listeningActionId = null;
    }

    public void RequestClose()
    {
        if (popup != null && popup.gameObject.activeSelf)
        {
            popup.Close();
            return;
        }

        if (!string.IsNullOrEmpty(_listeningActionId))
        {
            _listeningActionId = null;
            RefreshRebindLabels();
            return;
        }

        if (SettingsManager.Instance != null && SettingsManager.Instance.HasUnsavedChanges() && popup != null)
        {
            popup.ShowThreeButtons(
                "Thay đổi chưa lưu",
                "Bạn có thay đổi chưa lưu. Bạn có muốn lưu lại trước khi thoát không?",
                "Lưu", () => { SettingsManager.Instance.SaveWorkingConfig(); CloseSelf(); },
                "Bỏ qua", () => { SettingsManager.Instance.DiscardWorkingChanges(); CloseSelf(); },
                "Hủy", null);
            return;
        }

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.DiscardWorkingChanges();
        CloseSelf();
    }

    private void CloseSelf()
    {
        if (_openedViaStack && UIStackManager.Instance != null)
        {
            UIStackManager.Instance.PopScreen();
        }
        else
        {
            OnClose();
            RootObject.SetActive(false);
            _onStandaloneClosed?.Invoke();
            _onStandaloneClosed = null;
        }
    }

    private void Update()
    {
        if (string.IsNullOrEmpty(_listeningActionId) || !Input.anyKeyDown) return;

        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            if (key == KeyCode.None || key == KeyCode.Mouse0 || !Input.GetKeyDown(key)) continue;

            if (key == KeyCode.Escape)
            {
                _listeningActionId = null;
                RefreshRebindLabels();
                return;
            }

            string conflict = SettingsManager.Instance.FindConflictingAction(_listeningActionId, key);
            if (!string.IsNullOrEmpty(conflict))
            {
                SetRebindWarningColor(_listeningActionId, true);
                if (popup != null)
                {
                    popup.ShowTwoButtons(
                        "Xung đột phím",
                        $"Phím '{key}' đã được gán cho '{conflict}'. Vui lòng chọn phím khác.",
                        "Đóng", null, null, null);
                }
                _listeningActionId = null;
                RefreshRebindLabels();
                return;
            }

            var entry = SettingsManager.Instance.WorkingConfig.keyBindings.Find(x => x.actionId == _listeningActionId);
            if (entry != null) entry.key = key;
            SetRebindWarningColor(_listeningActionId, false);
            _listeningActionId = null;
            RefreshRebindLabels();
            return;
        }
    }

    private void SwitchTab(int index)
    {
        for (int i = 0; i < tabPanels.Length; i++)
        {
            if (tabPanels[i] != null) tabPanels[i].SetActive(i == index);
        }
    }

    private void SetupStaticDropdowns()
    {
        if (resolutionDropdown != null)
        {
            resolutionDropdown.ClearOptions();
            _availableResolutions.Clear();
            var labels = new List<string>();
            foreach (var r in Screen.resolutions)
            {
                string label = $"{r.width} x {r.height}";
                if (!labels.Contains(label))
                {
                    labels.Add(label);
                    _availableResolutions.Add(r);
                }
            }
            resolutionDropdown.AddOptions(labels);
        }

        if (screenModeDropdown != null)
        {
            screenModeDropdown.ClearOptions();
            screenModeDropdown.AddOptions(new List<string> { "Fullscreen", "Windowed", "Borderless" });
        }

        if (fpsLimitDropdown != null)
        {
            fpsLimitDropdown.ClearOptions();
            fpsLimitDropdown.AddOptions(new List<string> { "30 FPS", "60 FPS", "120 FPS", "Không giới hạn" });
        }

        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new List<string> { "Low", "Medium", "High", "Ultra" });
        }
    }

    private void HookEvents()
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int tabIdx = i;
            if (tabButtons[i] != null)
                tabButtons[i].onClick.AddListener(() => SwitchTab(tabIdx));
        }

        if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(_ => OnDisplayChanged());
        if (screenModeDropdown != null) screenModeDropdown.onValueChanged.AddListener(_ => OnDisplayChanged());
        if (vSyncToggle != null) vSyncToggle.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.vSync = v; ApplyVideoLive(); } });
        if (fpsLimitDropdown != null) fpsLimitDropdown.onValueChanged.AddListener(idx => { if (!_isBindingUI) { Working.fpsLimit = _fpsOptions[Mathf.Clamp(idx, 0, _fpsOptions.Length - 1)]; ApplyVideoLive(); } });
        if (qualityDropdown != null) qualityDropdown.onValueChanged.AddListener(idx => { if (!_isBindingUI) { Working.qualityLevel = idx; ApplyVideoLive(); } });
        if (gammaSlider != null) gammaSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.gamma = v; ApplyVideoLive(); } UpdateValueLabels(); });
        if (fovSlider != null) fovSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.fov = v; ApplyVideoLive(); } UpdateValueLabels(); });

        if (masterVolSlider != null) masterVolSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.masterVol = v; ApplyAudioLive(); } });
        if (musicVolSlider != null) musicVolSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.musicVol = v; ApplyAudioLive(); } });
        if (sfxVolSlider != null) sfxVolSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.sfxVol = v; ApplyAudioLive(); } });
        if (voiceVolSlider != null) voiceVolSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.voiceVol = v; ApplyAudioLive(); } });
        if (jumpscareVolSlider != null) jumpscareVolSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.jumpscareVol = v; ApplyAudioLive(); } });
        if (ambientVolSlider != null) ambientVolSlider.onValueChanged.AddListener(v => { if (!_isBindingUI) { Working.ambientVol = v; ApplyAudioLive(); } });

        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(v => { if (!_isBindingUI) Working.mouseSensitivity = v; UpdateValueLabels(); });
        if (invertYToggle != null) invertYToggle.onValueChanged.AddListener(v => { if (!_isBindingUI) Working.invertY = v; });
        if (crouchToggleModeToggle != null) crouchToggleModeToggle.onValueChanged.AddListener(v => { if (!_isBindingUI) Working.crouchIsToggle = v; });

        if (photosensitivityToggle != null) photosensitivityToggle.onValueChanged.AddListener(v => { if (!_isBindingUI) Working.photosensitivitySafe = v; });
        if (languageDropdown != null) languageDropdown.onValueChanged.AddListener(v => { if (!_isBindingUI) Working.languageIndex = v; });
        if (subtitlesToggle != null) subtitlesToggle.onValueChanged.AddListener(v => { if (!_isBindingUI) Working.subtitlesEnabled = v; });
        if (subtitleSizeDropdown != null) subtitleSizeDropdown.onValueChanged.AddListener(v => { if (!_isBindingUI) Working.subtitleSize = v; });

        foreach (var slot in rebindSlots)
        {
            if (slot?.rebindButton == null) continue;
            string actionId = slot.actionId;
            slot.rebindButton.onClick.AddListener(() =>
            {
                _listeningActionId = actionId;
                if (slot.keyLabel != null) slot.keyLabel.text = "Nhấn phím...";
            });
        }

        if (resetDefaultButton != null)
            resetDefaultButton.onClick.AddListener(() =>
            {
                SettingsManager.Instance?.ResetToDefault();
                SyncUIFromWorkingConfig();
            });

        if (cancelButton != null)
            cancelButton.onClick.AddListener(() =>
            {
                SettingsManager.Instance?.DiscardWorkingChanges();
                CloseSelf();
            });

        if (saveAndBackButton != null)
            saveAndBackButton.onClick.AddListener(() =>
            {
                SettingsManager.Instance?.SaveWorkingConfig();
                CloseSelf();
            });
    }

    private GameConfigData Working => SettingsManager.Instance != null ? SettingsManager.Instance.WorkingConfig : new GameConfigData();
    private void ApplyVideoLive() => SettingsManager.Instance?.ApplyVideoOnly(Working);
    private void ApplyAudioLive() => SettingsManager.Instance?.ApplyAudioOnly(Working);

    private void OnDisplayChanged()
    {
        if (_isBindingUI || SettingsManager.Instance == null) return;

        int resIdx = resolutionDropdown != null ? resolutionDropdown.value : 0;
        int w = Working.resolutionWidth, h = Working.resolutionHeight;
        if (resIdx >= 0 && resIdx < _availableResolutions.Count)
        {
            w = _availableResolutions[resIdx].width;
            h = _availableResolutions[resIdx].height;
        }

        FullScreenMode mode = FullScreenMode.FullScreenWindow;
        if (screenModeDropdown != null)
        {
            mode = screenModeDropdown.value switch
            {
                0 => FullScreenMode.ExclusiveFullScreen,
                1 => FullScreenMode.Windowed,
                _ => FullScreenMode.FullScreenWindow
            };
        }

        SettingsManager.Instance.PreviewVideoWithCountdown(w, h, mode, null, SyncUIFromWorkingConfig);

        if (popup != null)
        {
            popup.ShowCountdown(
                "Giữ cài đặt Video?",
                "Bạn có muốn giữ cài đặt hiển thị mới này không?",
                15f,
                "Có", () => SettingsManager.Instance.ConfirmVideoPreview(),
                "Không", () => { SettingsManager.Instance.RevertVideoPreview(); SyncUIFromWorkingConfig(); });
        }
    }

    private void SyncUIFromWorkingConfig()
    {
        if (SettingsManager.Instance == null) return;
        _isBindingUI = true;
        var cfg = SettingsManager.Instance.WorkingConfig;

        if (resolutionDropdown != null && _availableResolutions.Count > 0)
        {
            int idx = _availableResolutions.FindIndex(r => r.width == cfg.resolutionWidth && r.height == cfg.resolutionHeight);
            resolutionDropdown.value = idx >= 0 ? idx : _availableResolutions.Count - 1;
        }

        if (screenModeDropdown != null)
        {
            screenModeDropdown.value = (FullScreenMode)cfg.fullScreenMode switch
            {
                FullScreenMode.ExclusiveFullScreen => 0,
                FullScreenMode.Windowed => 1,
                _ => 2
            };
        }

        if (vSyncToggle != null) vSyncToggle.isOn = cfg.vSync;
        if (fpsLimitDropdown != null)
        {
            int fpsIdx = Array.IndexOf(_fpsOptions, cfg.fpsLimit);
            fpsLimitDropdown.value = fpsIdx >= 0 ? fpsIdx : 1;
        }
        if (qualityDropdown != null) qualityDropdown.value = Mathf.Clamp(cfg.qualityLevel, 0, 3);
        if (gammaSlider != null) gammaSlider.value = cfg.gamma;
        if (fovSlider != null) fovSlider.value = cfg.fov;

        if (masterVolSlider != null) masterVolSlider.value = cfg.masterVol;
        if (musicVolSlider != null) musicVolSlider.value = cfg.musicVol;
        if (sfxVolSlider != null) sfxVolSlider.value = cfg.sfxVol;
        if (voiceVolSlider != null) voiceVolSlider.value = cfg.voiceVol;
        if (jumpscareVolSlider != null) jumpscareVolSlider.value = cfg.jumpscareVol;
        if (ambientVolSlider != null) ambientVolSlider.value = cfg.ambientVol;

        if (sensitivitySlider != null) sensitivitySlider.value = cfg.mouseSensitivity;
        if (invertYToggle != null) invertYToggle.isOn = cfg.invertY;
        if (crouchToggleModeToggle != null) crouchToggleModeToggle.isOn = cfg.crouchIsToggle;

        if (photosensitivityToggle != null) photosensitivityToggle.isOn = cfg.photosensitivitySafe;
        if (languageDropdown != null) languageDropdown.value = cfg.languageIndex;
        if (subtitlesToggle != null) subtitlesToggle.isOn = cfg.subtitlesEnabled;
        if (subtitleSizeDropdown != null) subtitleSizeDropdown.value = cfg.subtitleSize;

        RefreshRebindLabels();
        UpdateValueLabels();
        _isBindingUI = false;
    }

    private void RefreshRebindLabels()
    {
        if (SettingsManager.Instance == null) return;
        foreach (var slot in rebindSlots)
        {
            if (slot == null || slot.keyLabel == null) continue;
            var entry = SettingsManager.Instance.WorkingConfig.keyBindings.Find(x => x.actionId == slot.actionId);
            slot.keyLabel.text = entry != null ? entry.key.ToString() : "None";
        }
    }

    private void SetRebindWarningColor(string actionId, bool warning)
    {
        foreach (var slot in rebindSlots)
        {
            if (slot != null && slot.actionId == actionId && slot.rowBackground != null)
            {
                slot.rowBackground.color = warning
                    ? new Color32(0xD9, 0xA4, 0x41, 0x66)
                    : new Color32(0x1A, 0x19, 0x19, 0xFF);
            }
        }
    }

    private void UpdateValueLabels()
    {
        if (gammaValueText != null && gammaSlider != null) gammaValueText.text = gammaSlider.value.ToString("0.0");
        if (fovValueText != null && fovSlider != null) fovValueText.text = $"{Mathf.RoundToInt(fovSlider.value)}";
        if (sensitivityValueText != null && sensitivitySlider != null) sensitivityValueText.text = sensitivitySlider.value.ToString("0.0");
    }
}
