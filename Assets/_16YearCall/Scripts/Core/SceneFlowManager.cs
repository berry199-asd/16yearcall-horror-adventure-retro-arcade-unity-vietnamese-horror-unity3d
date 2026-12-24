using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFlowManager : MonoBehaviour
{
    public static SceneFlowManager Instance { get; private set; }

    [Header("Loading UI (nằm trên Canvas DontDestroyOnLoad)")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider progressBar;
    [SerializeField] private RectTransform spinnerIcon;
    [SerializeField] private float fadeDuration = 0.25f;

    private string _loadedBackdropScene;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void LoadMainMenu(int chapterForBackdrop)
    {
        StartCoroutine(LoadMainMenuRoutine(chapterForBackdrop));
    }

    public void LoadChapterBackdrop(int chapterIndex)
    {
        StartCoroutine(SwitchBackdropRoutine($"MenuBG_Ch{Mathf.Clamp(chapterIndex, 1, 4)}"));
    }

    public void StartNewGame(string firstLevelScene = "level_1")
    {
        StartCoroutine(LoadGameplayRoutine(firstLevelScene, loadFromSave: false, playIntro: true));
    }

    public void ContinueGame(SaveData saveData)
    {
        StartCoroutine(LoadGameplayRoutine(saveData.sceneName, loadFromSave: true, playIntro: false));
    }

    private IEnumerator SwitchBackdropRoutine(string newBackdropScene)
    {
        if (!string.IsNullOrEmpty(_loadedBackdropScene))
        {
            yield return SceneManager.UnloadSceneAsync(_loadedBackdropScene);
        }
        _loadedBackdropScene = newBackdropScene;
        yield return SceneManager.LoadSceneAsync(newBackdropScene, LoadSceneMode.Additive);
    }

    private IEnumerator LoadMainMenuRoutine(int chapterIndex)
    {
        yield return Fade(1f);
        if (loadingPanel != null) loadingPanel.SetActive(true);

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        AsyncOperation op = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        while (!op.isDone) yield return null;

        _loadedBackdropScene = $"MenuBG_Ch{Mathf.Clamp(chapterIndex, 1, 4)}";
        yield return SceneManager.LoadSceneAsync(_loadedBackdropScene, LoadSceneMode.Additive);

        if (loadingPanel != null) loadingPanel.SetActive(false);
        yield return Fade(0f);
    }

    private IEnumerator LoadGameplayRoutine(string sceneName, bool loadFromSave, bool playIntro)
    {
        yield return Fade(1f);
        if (loadingPanel != null) loadingPanel.SetActive(true);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
        {
            if (progressBar != null) progressBar.value = op.progress / 0.9f;
            if (spinnerIcon != null) spinnerIcon.Rotate(0f, 0f, -180f * Time.unscaledDeltaTime);
            yield return null;
        }

        if (progressBar != null) progressBar.value = 1f;
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        _loadedBackdropScene = null;

        if (loadFromSave && SaveSystem.Instance != null)
        {
            SaveSystem.Instance.ApplyLoadedStateToScene();
        }

        if (loadingPanel != null) loadingPanel.SetActive(false);
        yield return Fade(0f);

        if (playIntro)
        {
            var intro = FindFirstObjectByType<IntroCutsceneController>();
            if (intro != null)
            {
                intro.PlayIntro();
            }
        }
    }

    private IEnumerator Fade(float targetAlpha)
    {
        if (fadeOverlay == null) yield break;
        fadeOverlay.blocksRaycasts = true;
        float startAlpha = fadeOverlay.alpha;
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(startAlpha, targetAlpha, t / fadeDuration);
            yield return null;
        }
        fadeOverlay.alpha = targetAlpha;
        fadeOverlay.blocksRaycasts = targetAlpha > 0.01f;
    }
}