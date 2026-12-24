using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Volume globalPostProcessVolume; // Kéo Global Volume trong scene nếu dùng chỉnh Gamma

    public GameConfigData SavedConfig { get; private set; }
    public GameConfigData WorkingConfig { get; private set; }

    private string ConfigPath => Path.Combine(Application.persistentDataPath, "config.json");
    private GameConfigData _videoBackupBeforePreview;
    private Coroutine _countdownCoroutine;

    public event Action OnConfigApplied;
    private void OnEnable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        globalPostProcessVolume = FindGlobalColorAdjustmentsVolume();
        if (SavedConfig != null) ApplyVideoOnly(SavedConfig);
    }

    private Volume FindGlobalColorAdjustmentsVolume()
    {
        Volume fallback = null;
        Volume[] volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
        foreach (var v in volumes)
        {
            if (v == null || !v.isGlobal || v.profile == null) continue;
            if (v.profile.Has<ColorAdjustments>()) return v;
            if (fallback == null) fallback = v;
        }
        return fallback;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadConfigFromDisk();
        ApplyConfig(SavedConfig);
    }

    public void LoadConfigFromDisk()
    {
        if (File.Exists(ConfigPath))
        {
            try
            {
                string json = File.ReadAllText(ConfigPath);
                SavedConfig = JsonUtility.FromJson<GameConfigData>(json) ?? new GameConfigData();
            }
            catch
            {
                SavedConfig = new GameConfigData();
            }
        }
        else
        {
            SavedConfig = new GameConfigData();
        }
        WorkingConfig = SavedConfig.Clone();
    }

    public void BeginEditing()
    {
        WorkingConfig = SavedConfig.Clone();
    }

    public bool HasUnsavedChanges()
    {
        return !WorkingConfig.ContentEquals(SavedConfig);
    }

    public void SaveWorkingConfig()
    {
        SavedConfig = WorkingConfig.Clone();
        File.WriteAllText(ConfigPath, JsonUtility.ToJson(SavedConfig, true));
        ApplyConfig(SavedConfig);
    }

    public void DiscardWorkingChanges()
    {
        WorkingConfig = SavedConfig.Clone();
        ApplyConfig(SavedConfig);
    }

    public void ResetToDefault()
    {
        WorkingConfig = new GameConfigData();
        ApplyConfig(WorkingConfig);
    }

    // Gọi khi đổi Độ phân giải hoặc Fullscreen để chạy Popup đếm ngược 15 giây
    public void PreviewVideoWithCountdown(int width, int height, FullScreenMode mode, Action<int> onTick, Action onExpired)
    {
        _videoBackupBeforePreview = WorkingConfig.Clone();

        WorkingConfig.resolutionWidth = width;
        WorkingConfig.resolutionHeight = height;
        WorkingConfig.fullScreenMode = (int)mode;
        ApplyVideoOnly(WorkingConfig);

        if (_countdownCoroutine != null) StopCoroutine(_countdownCoroutine);
        _countdownCoroutine = StartCoroutine(CountdownRoutine(onTick, onExpired));
    }

    public void ConfirmVideoPreview()
    {
        if (_countdownCoroutine != null) StopCoroutine(_countdownCoroutine);
        _videoBackupBeforePreview = null;
    }

    public void RevertVideoPreview()
    {
        if (_countdownCoroutine != null) StopCoroutine(_countdownCoroutine);
        if (_videoBackupBeforePreview != null)
        {
            WorkingConfig.resolutionWidth = _videoBackupBeforePreview.resolutionWidth;
            WorkingConfig.resolutionHeight = _videoBackupBeforePreview.resolutionHeight;
            WorkingConfig.fullScreenMode = _videoBackupBeforePreview.fullScreenMode;
            ApplyVideoOnly(WorkingConfig);
            _videoBackupBeforePreview = null;
        }
    }

    private IEnumerator CountdownRoutine(Action<int> onTick, Action onExpired)
    {
        for (int sec = 15; sec >= 1; sec--)
        {
            onTick?.Invoke(sec);
            yield return new WaitForSecondsRealtime(1f); // Không bị ảnh hưởng bởi Time.timeScale = 0
        }
        RevertVideoPreview();
        onExpired?.Invoke();
    }

    public void ApplyConfig(GameConfigData cfg)
    {
        ApplyVideoOnly(cfg);
        ApplyAudioOnly(cfg);
        OnConfigApplied?.Invoke();
    }

    public void ApplyVideoOnly(GameConfigData cfg)
    {
        Screen.SetResolution(cfg.resolutionWidth, cfg.resolutionHeight, (FullScreenMode)cfg.fullScreenMode);
        QualitySettings.vSyncCount = cfg.vSync ? 1 : 0;
        Application.targetFrameRate = cfg.vSync ? -1 : cfg.fpsLimit;
        int targetQuality = Mathf.Clamp(cfg.qualityLevel, 0, QualitySettings.names.Length - 1);
        if (QualitySettings.GetQualityLevel() != targetQuality)
            QualitySettings.SetQualityLevel(targetQuality, true);

        if (Camera.main != null)
            Camera.main.fieldOfView = Mathf.Clamp(cfg.fov, 50f, 100f);

        if (globalPostProcessVolume != null && globalPostProcessVolume.profile != null &&
            globalPostProcessVolume.profile.TryGet(out ColorAdjustments colorAdj))
            colorAdj.postExposure.value = cfg.gamma;
    }

    public void ApplyAudioOnly(GameConfigData cfg)
    {
        if (audioMixer == null) return;
        SetMixerVolume("MasterVol", cfg.masterVol);
        SetMixerVolume("MusicVol", cfg.musicVol);
        SetMixerVolume("SFXVol", cfg.sfxVol);
        SetMixerVolume("VoiceVol", cfg.voiceVol);
        SetMixerVolume("JumpscareVol", cfg.jumpscareVol);
        SetMixerVolume("AmbientVol", cfg.ambientVol);
    }

    private void SetMixerVolume(string paramName, float value0To100)
    {
        float linear = Mathf.Clamp(value0To100 / 100f, 0.0001f, 1f);
        audioMixer.SetFloat(paramName, Mathf.Log10(linear) * 20f);
    }

    public KeyCode GetKey(string actionId, KeyCode fallback)
    {
        var entry = SavedConfig.keyBindings.Find(x => x.actionId == actionId);
        return entry != null ? entry.key : fallback;
    }

    // Kiểm tra trùng phím khi Rebind (nếu trùng trả về tên action đang bị trùng)
    public string FindConflictingAction(string actionId, KeyCode newKey)
    {
        foreach (var entry in WorkingConfig.keyBindings)
        {
            if (entry.actionId != actionId && entry.key == newKey)
                return entry.actionId;
        }
        return null;
    }
}